// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace MonitorCrop
{
    internal sealed class DisplaySnapshot
    {
        internal readonly DisplayConfiguration Config;
        internal readonly string[] DevicePaths;

        internal DisplaySnapshot(DisplayConfiguration config, string[] devicePaths)
        {
            config.CheckComplete();
            if (devicePaths.Length != config.Paths.Length || devicePaths.Any(string.IsNullOrWhiteSpace) ||
                devicePaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != devicePaths.Length)
                throw new InvalidOperationException(Ui.T("Windows did not return unique identifiers for active displays.", "Windows nie zwrócił jednoznacznych identyfikatorów aktywnych monitorów."));
            Config = config;
            DevicePaths = devicePaths;
        }

        internal static DisplaySnapshot From(DisplayConfiguration config, List<Monitor> monitors)
        {
            return new DisplaySnapshot(config, monitors.Select(m => m.DevicePath).ToArray());
        }

        internal static DisplaySnapshot Read()
        {
            DisplayConfiguration config = DisplayConfiguration.Read();
            return From(config, config.ReadMonitors(delegate { }));
        }

        internal DisplaySnapshot With(DisplayConfiguration config) { return new DisplaySnapshot(config, DevicePaths); }

        internal int IndexOf(string devicePath)
        {
            return Array.FindIndex(DevicePaths, p => string.Equals(p, devicePath, StringComparison.OrdinalIgnoreCase));
        }

        internal bool SamePaths(DisplaySnapshot other)
        {
            if (!DevicePaths.SequenceEqual(other.DevicePaths, StringComparer.OrdinalIgnoreCase)) return false;
            for (int i = 0; i < DevicePaths.Length; i++)
            {
                DisplayPath a = Config.Paths[i], b = other.Config.Paths[i];
                if (a.Source.Id != b.Source.Id || a.Target.Id != b.Target.Id ||
                    !a.Source.Adapter.Equals(b.Source.Adapter) || !a.Target.Adapter.Equals(b.Target.Adapter)) return false;
            }
            return true;
        }

        internal bool Matches(DisplaySnapshot actual)
        {
            if (!SamePaths(actual)) return false;
            for (int i = 0; i < DevicePaths.Length; i++)
                if (!SameModes(i, actual, i)) return false;
            return true;
        }

        internal bool SameModes(int index, DisplaySnapshot other, int otherIndex)
        {
            DisplayPath a = Config.Paths[index], b = other.Config.Paths[otherIndex];
            return a.Flags == b.Flags && a.Target.Output == b.Target.Output && a.Target.Rotation == b.Target.Rotation &&
                a.Target.Scaling == b.Target.Scaling && a.Target.ScanLineOrdering == b.Target.ScanLineOrdering &&
                a.Target.RefreshRate.Equals(b.Target.RefreshRate) &&
                Nullable.Equals(Config.SourceAt(index), other.Config.SourceAt(otherIndex)) &&
                Nullable.Equals(Config.SignalAt(index), other.Config.SignalAt(otherIndex)) &&
                Nullable.Equals(Config.ImageAt(index), other.Config.ImageAt(otherIndex));
        }

        internal bool MatchesGdi(int index)
        {
            DisplayPath path = Config.Paths[index];
            var name = new SourceName { Header = DeviceInfoHeader.Create<SourceName>(1, path.Source.Adapter, path.Source.Id) };
            if (DisplayNative.DisplayConfigGetDeviceInfo(ref name) != 0 || string.IsNullOrWhiteSpace(name.GdiName)) return false;
            var mode = new DevMode { Size = 220 };
            SourceMode expected = Config.SourceAt(index).Value;
            if (!DisplayNative.EnumDisplaySettingsExW(name.GdiName, -1, ref mode, 0) ||
                mode.Width != expected.Width || mode.Height != expected.Height ||
                mode.PositionX != expected.Position.X || mode.PositionY != expected.Position.Y) return false;
            RectL bounds = expected.Bounds;
            IntPtr handle = DisplayNative.MonitorFromPoint(new PointL(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), 0);
            var info = new MonitorInfo { Size = (uint)Marshal.SizeOf(typeof(MonitorInfo)) };
            return handle != IntPtr.Zero && DisplayNative.GetMonitorInfoW(handle, ref info) &&
                string.Equals(name.GdiName, info.Name, StringComparison.OrdinalIgnoreCase) && bounds.Equals(info.Bounds) &&
                info.WorkArea.Width > 0 && info.WorkArea.Height > 0 && bounds.Contains(info.WorkArea);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(DevicePaths.Length);
            foreach (string path in DevicePaths) writer.Write(path);
            WriteArray(writer, Config.Paths);
            WriteArray(writer, Config.Modes);
        }

        internal static DisplaySnapshot Read(BinaryReader reader)
        {
            int count = ReadCount(reader, 128);
            var devicePaths = new string[count];
            for (int i = 0; i < count; i++) devicePaths[i] = reader.ReadString();
            var config = new DisplayConfiguration(ReadArray<DisplayPath>(reader, 128), ReadArray<DisplayMode>(reader, 1024));
            return new DisplaySnapshot(config, devicePaths);
        }

        private static int ReadCount(BinaryReader reader, int max)
        {
            int count = reader.ReadInt32();
            if (count < 1 || count > max) throw new InvalidDataException(Ui.T("Invalid array length in the display backup.", "Nieprawidłowy rozmiar tablicy w kopii konfiguracji."));
            return count;
        }

        private static void WriteArray<T>(BinaryWriter writer, T[] values) where T : struct
        {
            writer.Write(values.Length);
            var bytes = new byte[Marshal.SizeOf(typeof(T))];
            IntPtr buffer = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                foreach (T value in values)
                {
                    Marshal.StructureToPtr(value, buffer, false);
                    Marshal.Copy(buffer, bytes, 0, bytes.Length);
                    writer.Write(bytes);
                }
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        private static T[] ReadArray<T>(BinaryReader reader, int max) where T : struct
        {
            var values = new T[ReadCount(reader, max)];
            int size = Marshal.SizeOf(typeof(T));
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                for (int i = 0; i < values.Length; i++)
                {
                    byte[] bytes = reader.ReadBytes(size);
                    if (bytes.Length != size) throw new EndOfStreamException();
                    Marshal.Copy(bytes, 0, buffer, size);
                    values[i] = (T)Marshal.PtrToStructure(buffer, typeof(T));
                }
                return values;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }
}
