// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace MonitorCrop
{
    [Flags]
    internal enum QueryFlags : uint
    {
        ActivePaths = 0x2,
        VirtualModeAware = 0x10,
        VirtualRefreshRateAware = 0x40
    }

    [Flags]
    internal enum SetFlags : uint
    {
        UseSupplied = 0x20,
        Validate = 0x40,
        Apply = 0x80,
        SaveToDatabase = 0x200,
        VirtualModeAware = 0x8000,
        VirtualRefreshRateAware = 0x20000
    }

    internal enum ModeType : uint { Source = 1, Target = 2, DesktopImage = 3 }
    internal enum Scaling : uint { Identity = 1, Centered = 2, Stretched = 3, AspectRatioCentered = 4, Custom = 5, Preferred = 128 }
    internal enum Rotation : uint { Identity = 1, Rotate90 = 2, Rotate180 = 3, Rotate270 = 4 }
    internal enum OutputTechnology : uint { Hdmi = 5, DisplayPort = 10, EmbeddedDisplayPort = 11, Internal = 0x80000000 }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Luid
    {
        public uint LowPart;
        public int HighPart;
        public override string ToString() { return string.Format("{0:X8}:{1:X8}", HighPart, LowPart); }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PointL
    {
        public int X, Y;
        public PointL(int x, int y) { X = x; Y = y; }
        public override string ToString() { return string.Format("({0}, {1})", X, Y); }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RectL
    {
        public int Left, Top, Right, Bottom;
        public RectL(int left, int top, int right, int bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
        public bool Contains(RectL other) { return Left <= other.Left && Top <= other.Top && Right >= other.Right && Bottom >= other.Bottom; }
        public override string ToString() { return string.Format("[{0}, {1}, {2}, {3})", Left, Top, Right, Bottom); }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SizeU
    {
        public uint Width, Height;
        public override string ToString() { return string.Format("{0} × {1}", Width, Height); }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rational
    {
        public uint Numerator, Denominator;
        public override string ToString()
        {
            return Denominator == 0 ? "—" : string.Format(CultureInfo.InvariantCulture,
                "{0:0.###} Hz ({1}/{2})", (double)Numerator / Denominator, Numerator, Denominator);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathSource
    {
        public Luid Adapter;
        public uint Id, ModeIndices, Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathTarget
    {
        public Luid Adapter;
        public uint Id, ModeIndices;
        public OutputTechnology Output;
        public Rotation Rotation;
        public Scaling Scaling;
        public Rational RefreshRate;
        public uint ScanLineOrdering, Available, Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DisplayPath
    {
        public PathSource Source;
        public PathTarget Target;
        public uint Flags;

        public bool Active { get { return (Flags & 1) != 0; } }
        public bool SupportsVirtual { get { return (Flags & 8) != 0; } }
        public uint SourceIndex { get { return DecodeModeIndex(Source.ModeIndices); } }
        public uint TargetIndex { get { return DecodeModeIndex(Target.ModeIndices); } }
        public uint ImageIndex { get { return SupportsVirtual ? Target.ModeIndices & 0xFFFF : 0xFFFF; } }

        private uint DecodeModeIndex(uint value) { return SupportsVirtual ? value >> 16 : value; }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SourceMode
    {
        public uint Width, Height, PixelFormat;
        public PointL Position;

        public RectL Bounds
        {
            get { return new RectL(Position.X, Position.Y, checked(Position.X + (int)Width), checked(Position.Y + (int)Height)); }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct VideoSignal
    {
        public ulong PixelRate;
        public Rational HSync, VSync;
        public SizeU ActiveSize, TotalSize;
        public uint SignalInfo, ScanLineOrdering;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DesktopImage
    {
        public PointL PathSourceSize;
        public RectL DesktopImageRegion, DesktopImageClip;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct ModeData
    {
        [FieldOffset(0)] public SourceMode Source;
        [FieldOffset(0)] public VideoSignal Signal;
        [FieldOffset(0)] public DesktopImage Image;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DisplayMode
    {
        public ModeType Type;
        public uint Id;
        public Luid Adapter;
        public ModeData Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceInfoHeader
    {
        public uint Type, Size;
        public Luid Adapter;
        public uint Id;

        public static DeviceInfoHeader Create<T>(uint type, Luid adapter, uint id)
        {
            return new DeviceInfoHeader { Type = type, Size = (uint)Marshal.SizeOf(typeof(T)), Adapter = adapter, Id = id };
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct TargetName
    {
        public DeviceInfoHeader Header;
        public uint Flags;
        public OutputTechnology Output;
        public ushort EdidManufacturer, EdidProduct;
        public uint ConnectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string FriendlyName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DevicePath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SourceName
    {
        public DeviceInfoHeader Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string GdiName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DisplayDevice
    {
        public uint Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Explicit, Size = 220)]
    internal struct DevMode
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(70)] public ushort DriverExtra;
        [FieldOffset(72)] public uint Fields;
        [FieldOffset(76)] public int PositionX;
        [FieldOffset(80)] public int PositionY;
        [FieldOffset(172)] public uint Width;
        [FieldOffset(176)] public uint Height;
        [FieldOffset(184)] public uint Frequency;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MonitorInfo
    {
        public uint Size;
        public RectL Bounds, WorkArea;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
    }

    internal static class DisplayNative
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern int GetDisplayConfigBufferSizes(QueryFlags flags, out uint paths, out uint modes);

        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern int QueryDisplayConfig(QueryFlags flags, ref uint pathCount, [Out] DisplayPath[] paths,
            ref uint modeCount, [Out] DisplayMode[] modes, IntPtr topologyId);

        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern int SetDisplayConfig(uint pathCount, [In] DisplayPath[] paths,
            uint modeCount, [In] DisplayMode[] modes, SetFlags flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern int DisplayConfigGetDeviceInfo(ref TargetName request);

        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern int DisplayConfigGetDeviceInfo(ref SourceName request);

        [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool EnumDisplayDevicesW(string name, uint index, ref DisplayDevice device, uint flags);

        [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool EnumDisplaySettingsExW(string deviceName, int modeNumber, ref DevMode mode, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);

        [DllImport("user32.dll", ExactSpelling = true)]
        internal static extern IntPtr MonitorFromPoint(PointL point, uint flags);

        [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);

        internal static void VerifyAbi()
        {
            if (IntPtr.Size != 8 || Marshal.SizeOf(typeof(DisplayPath)) != 72 || Marshal.SizeOf(typeof(DisplayMode)) != 64 ||
                Marshal.SizeOf(typeof(PathSource)) != 20 || Marshal.SizeOf(typeof(PathTarget)) != 48 ||
                Marshal.SizeOf(typeof(SourceMode)) != 20 || Marshal.SizeOf(typeof(VideoSignal)) != 48 ||
                Marshal.SizeOf(typeof(DevMode)) != 220 || Marshal.OffsetOf(typeof(DevMode), "Fields").ToInt32() != 72 ||
                Marshal.OffsetOf(typeof(DisplayPath), "Target").ToInt32() != 20 || Marshal.OffsetOf(typeof(DisplayPath), "Flags").ToInt32() != 68 ||
                Marshal.OffsetOf(typeof(PathSource), "ModeIndices").ToInt32() != 12 || Marshal.OffsetOf(typeof(PathTarget), "ModeIndices").ToInt32() != 12 ||
                Marshal.OffsetOf(typeof(PathTarget), "RefreshRate").ToInt32() != 28 || Marshal.OffsetOf(typeof(VideoSignal), "VSync").ToInt32() != 16 ||
                Marshal.OffsetOf(typeof(DesktopImage), "DesktopImageRegion").ToInt32() != 8 ||
                Marshal.OffsetOf(typeof(DesktopImage), "DesktopImageClip").ToInt32() != 24 ||
                Marshal.OffsetOf(typeof(DisplayMode), "Data").ToInt32() != 16 || Marshal.SizeOf(typeof(DesktopImage)) != 40 ||
                Marshal.SizeOf(typeof(TargetName)) != 420 || Marshal.SizeOf(typeof(SourceName)) != 84 ||
                Marshal.SizeOf(typeof(DisplayDevice)) != 840 || Marshal.SizeOf(typeof(MonitorInfo)) != 104)
                throw new PlatformNotSupportedException(Ui.T("Unexpected x64 Windows Display API structure layout.", "Nieoczekiwany układ struktur Windows Display API dla x64."));
        }
    }
}
