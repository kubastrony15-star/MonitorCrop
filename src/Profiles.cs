// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.IO;

namespace MonitorCrop
{
    // Independent of monitor IDs. Only reuse pixel coordinates on the same signal size.
    internal sealed class Profile
    {
        internal readonly string Name;
        internal readonly Margins Edges;
        internal readonly SizeU Signal;

        internal Profile(string name, SizeU signal, int width, int height, int x, int y)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) name = width + " × " + height;
            if (name.Length > 20 || Array.Exists(name.ToCharArray(), char.IsControl))
                throw new ArgumentException(Ui.T("Use a name of up to 20 characters.", "Podaj nazwę do 20 znaków."));
            if (x < 0 || y < 0 || width < 1 || height < 1 || (long)x + width > signal.Width || (long)y + height > signal.Height)
                throw new ArgumentException(Ui.T("The desktop must fit inside the signal.", "Pulpit musi mieścić się w obszarze sygnału."));
            Name = name;
            Signal = signal;
            Edges = new Margins(x, y, checked((int)signal.Width - width - x), checked((int)signal.Height - height - y));
        }

        internal static bool Matches(Monitor monitor, Margins edges)
        {
            if (monitor == null || !monitor.Signal.HasValue || !monitor.Source.HasValue || !monitor.Image.HasValue ||
                monitor.Path.Target.Scaling != Scaling.Identity) return false;
            SizeU size = monitor.Signal.Value.ActiveSize;
            RectL region = edges.Region(size);
            var image = monitor.Image.Value;
            return monitor.Source.Value.Width == region.Width && monitor.Source.Value.Height == region.Height &&
                image.DesktopImageRegion.Equals(region) && image.PathSourceSize.Equals(new PointL((int)size.Width, (int)size.Height)) &&
                image.DesktopImageClip.Equals(new RectL(0, 0, region.Width, region.Height));
        }
    }

    internal sealed class ProfileStore
    {
        internal const int Slots = 3;
        private readonly string root;
        internal ProfileStore(string root) { this.root = Path.Combine(root, "Shortcuts"); }

        private string FileName(SizeU size, int slot)
        {
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException("slot");
            return Path.Combine(root, size.Width + "x" + size.Height + "-" + slot + ".profile");
        }

        internal void Save(int slot, Profile profile)
        {
            string path = FileName(profile.Signal, slot);
            RectL region = profile.Edges.Region(profile.Signal);
            DurableFile.Write(path, writer =>
            {
                writer.Write(1);
                writer.Write(profile.Name);
                writer.Write(region.Width);
                writer.Write(region.Height);
                writer.Write(region.Left);
                writer.Write(region.Top);
            }, true);
        }

        internal void Delete(SizeU signal, int slot)
        {
            string path = FileName(signal, slot);
            if (File.Exists(path)) File.Delete(path);
        }

        internal Profile Load(SizeU signal, int slot)
        {
            string path = FileName(signal, slot);
            if (!File.Exists(path)) return null;
            return DurableFile.Read(path, reader =>
            {
                if (reader.ReadInt32() != 1) throw new InvalidDataException(Ui.T("Unknown profile format.", "Nieznany format profilu."));
                return new Profile(reader.ReadString(), signal, reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            });
        }
    }

    internal sealed class ModeList
    {
        private readonly HashSet<SizeU> sizes = new HashSet<SizeU>();
        internal bool? Contains(RectL region)
        {
            if (sizes.Count == 0) return null;
            return sizes.Contains(new SizeU { Width = (uint)region.Width, Height = (uint)region.Height });
        }

        internal void Add(uint width, uint height)
        {
            if (width > 0 && height > 0) sizes.Add(new SizeU { Width = width, Height = height });
        }

        internal static ModeList Read(string device)
        {
            var result = new ModeList();
            if (!string.IsNullOrEmpty(device))
            {
                for (int i = 0; ; i++)
                {
                    var mode = new DevMode { Size = 220 };
                    if (!DisplayNative.EnumDisplaySettingsExW(device, i, ref mode, 0)) break;
                    result.Add(mode.Width, mode.Height);
                }
            }
            return result;
        }
    }
}
