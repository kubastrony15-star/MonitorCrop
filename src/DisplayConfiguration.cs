// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;

namespace MonitorCrop
{
    internal sealed class DisplayConfiguration
    {
        private const QueryFlags QueryOptions = QueryFlags.ActivePaths | QueryFlags.VirtualModeAware | QueryFlags.VirtualRefreshRateAware;
        private const SetFlags SetOptions = SetFlags.UseSupplied | SetFlags.VirtualModeAware | SetFlags.VirtualRefreshRateAware;
        private const int InsufficientBuffer = 122;

        internal readonly DisplayPath[] Paths;
        internal readonly DisplayMode[] Modes;

        internal DisplayConfiguration(DisplayPath[] paths, DisplayMode[] modes) { Paths = paths; Modes = modes; }

        internal static DisplayConfiguration Read()
        {
            return Read(QueryOptions);
        }

        internal static DisplayConfiguration Read(QueryFlags options)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                uint paths, modes;
                Check(DisplayNative.GetDisplayConfigBufferSizes(options, out paths, out modes), "GetDisplayConfigBufferSizes");
                var pathArray = new DisplayPath[Math.Max(paths, 1)];
                var modeArray = new DisplayMode[Math.Max(modes, 1)];
                int result = DisplayNative.QueryDisplayConfig(options, ref paths, pathArray, ref modes, modeArray, IntPtr.Zero);
                if (result == InsufficientBuffer) continue;
                Check(result, "QueryDisplayConfig");
                Array.Resize(ref pathArray, checked((int)paths));
                Array.Resize(ref modeArray, checked((int)modes));
                return new DisplayConfiguration(pathArray, modeArray);
            }
            throw new Win32Exception(InsufficientBuffer, Ui.T("QueryDisplayConfig failed while the display layout was changing.", "QueryDisplayConfig: topologia ekranów zmienia się podczas odczytu."));
        }

        internal int Set(SetFlags action, Action<string> log, bool virtualRefresh = true)
        {
            SetFlags flags = SetOptions | action;
            if (!virtualRefresh) flags &= ~SetFlags.VirtualRefreshRateAware;
            int result = DisplayNative.SetDisplayConfig((uint)Paths.Length, Paths, (uint)Modes.Length, Modes, flags);
            log(string.Format("SetDisplayConfig [{0}] flags=0x{1:X5} → {2}", action, (uint)flags, Error(result)));
            return result;
        }

        internal DisplayMode? ModeAt(uint index, ModeType type)
        {
            return index < Modes.Length && Modes[index].Type == type ? Modes[index] : (DisplayMode?)null;
        }

        internal SourceMode? SourceAt(int index)
        {
            DisplayPath path = Paths[index];
            DisplayMode? mode = ModeAt(path.SourceIndex, ModeType.Source);
            if (!mode.HasValue || mode.Value.Id != path.Source.Id || !mode.Value.Adapter.Equals(path.Source.Adapter)) return null;
            return mode.Value.Data.Source;
        }

        internal VideoSignal? SignalAt(int index)
        {
            DisplayPath path = Paths[index];
            DisplayMode? mode = ModeAt(path.TargetIndex, ModeType.Target);
            if (!mode.HasValue || mode.Value.Id != path.Target.Id || !mode.Value.Adapter.Equals(path.Target.Adapter)) return null;
            return mode.Value.Data.Signal;
        }

        internal DesktopImage? ImageAt(int index)
        {
            DisplayPath path = Paths[index];
            DisplayMode? mode = ModeAt(path.ImageIndex, ModeType.DesktopImage);
            if (!path.SupportsVirtual || !mode.HasValue || mode.Value.Id != path.Target.Id ||
                !mode.Value.Adapter.Equals(path.Target.Adapter)) return null;
            return mode.Value.Data.Image;
        }

        internal void CheckComplete()
        {
            if (Paths.Length == 0) throw new InvalidOperationException(Ui.T("No active display paths.", "Brak aktywnych ścieżek ekranu."));
            for (int index = 0; index < Paths.Length; index++)
            {
                DisplayPath path = Paths[index];
                if (!path.Active || path.Target.Available == 0 || !SourceAt(index).HasValue || !SignalAt(index).HasValue ||
                    (path.SupportsVirtual && path.ImageIndex != 0xFFFF && !ImageAt(index).HasValue))
                    throw new InvalidOperationException(Ui.T("Incomplete or changing configuration on path ", "Niepełna lub zmieniająca się konfiguracja na ścieżce ") + (index + 1) + ".");
            }
        }

        internal List<Monitor> ReadMonitors(Action<string> log)
        {
            var adapters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (uint index = 0; ; index++)
            {
                var device = new DisplayDevice { Size = (uint)Marshal.SizeOf(typeof(DisplayDevice)) };
                if (!DisplayNative.EnumDisplayDevicesW(null, index, ref device, 0)) break;
                adapters[device.Name] = device.Description;
            }

            var monitors = new List<Monitor>();
            for (int index = 0; index < Paths.Length; index++)
            {
                DisplayPath path = Paths[index];
                var target = new TargetName { Header = DeviceInfoHeader.Create<TargetName>(2, path.Target.Adapter, path.Target.Id) };
                var source = new SourceName { Header = DeviceInfoHeader.Create<SourceName>(1, path.Source.Adapter, path.Source.Id) };
                int targetResult = DisplayNative.DisplayConfigGetDeviceInfo(ref target);
                int sourceResult = DisplayNative.DisplayConfigGetDeviceInfo(ref source);
                if (targetResult != 0) log("DisplayConfigGetDeviceInfo(GET_TARGET_NAME) → " + Error(targetResult));
                if (sourceResult != 0) log("DisplayConfigGetDeviceInfo(GET_SOURCE_NAME) → " + Error(sourceResult));
                string adapter;
                adapters.TryGetValue(source.GdiName ?? "", out adapter);
                monitors.Add(new Monitor(index, path, source.GdiName, target.FriendlyName, target.DevicePath, adapter,
                    SourceAt(index), SignalAt(index), ImageAt(index)));
            }
            return monitors;
        }

        internal static void Check(int result, string operation)
        {
            if (result != 0) throw new Win32Exception(result, operation + " → " + Error(result));
        }

        internal static string Error(int result)
        {
            switch (result)
            {
                case 0: return "0 (ERROR_SUCCESS)";
                case 5: return Ui.T("5 (ERROR_ACCESS_DENIED). An interactive desktop session with display access is required.", "5 (ERROR_ACCESS_DENIED). Wymagana jest interaktywna sesja pulpitu z dostępem do konfiguracji ekranów.");
                case 31: return "31 (ERROR_GEN_FAILURE)";
                default: return string.Format("{0} (0x{0:X8}) {1}", result, new Win32Exception(result).Message);
            }
        }
    }

    internal sealed class Monitor
    {
        internal readonly int Index;
        internal readonly DisplayPath Path;
        internal readonly string GdiName, Name, DevicePath, Adapter;
        internal readonly SourceMode? Source;
        internal readonly VideoSignal? Signal;
        internal readonly DesktopImage? Image;

        internal Monitor(int index, DisplayPath path, string gdiName, string name, string devicePath, string adapter,
            SourceMode? source, VideoSignal? signal, DesktopImage? image)
        {
            Index = index;
            Path = path;
            GdiName = gdiName;
            Name = string.IsNullOrWhiteSpace(name) ? "Monitor " + (index + 1) : name;
            DevicePath = devicePath;
            Adapter = adapter;
            Source = source;
            Signal = signal;
            Image = image;
        }

        internal bool Primary { get { return Source.HasValue && Source.Value.Position.Equals(new PointL()); } }

        public override string ToString()
        {
            string id = string.IsNullOrEmpty(GdiName) ? (Index + 1).ToString() : GdiName.Replace(@"\\.\DISPLAY", "");
            return id + "    " + Name + (Primary ? Ui.T("  ·  Primary", "  ·  Główny") : "");
        }

        internal void Describe(Action<string> log)
        {
            log(string.Format("#{0}   {1}   {2}   {3}   flags=0x{4:X}   S/T/I={5}/{6}/{7}",
                Index + 1, Adapter, Path.Target.Output, Path.Target.Scaling, Path.Flags, Path.SourceIndex, Path.TargetIndex, Path.ImageIndex));
            if (Source.HasValue) log("  CCD source " + Source.Value.Bounds);
            if (Signal.HasValue) log("  CCD target " + Signal.Value.ActiveSize + "   " + Signal.Value.VSync);
            if (Image.HasValue) log(string.Format("  PathSourceSize={0}  DesktopImageRegion={1}  DesktopImageClip={2}",
                Image.Value.PathSourceSize, Image.Value.DesktopImageRegion, Image.Value.DesktopImageClip));
        }
    }
}
