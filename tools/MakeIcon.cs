// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// The logo is drawn from primitives so building requires no third-party artwork.
internal static class MakeIcon
{
    private static byte[] Draw(int size)
    {
        using (var bitmap = new Bitmap(size, size))
        using (var graphics = Graphics.FromImage(bitmap))
        using (var path = new GraphicsPath())
        using (var white = new Pen(Color.White, 4))
        using (var mint = new Pen(Color.FromArgb(95, 250, 201), 4))
        using (var fill = new LinearGradientBrush(new Point(0, 0), new Point(32, 32),
            Color.FromArgb(4, 137, 120), Color.FromArgb(10, 52, 75)))
        using (var data = new MemoryStream())
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.ScaleTransform(size / 32f, size / 32f);
            path.AddArc(0, 0, 16, 16, 180, 90);
            path.AddArc(16, 0, 16, 16, 270, 90);
            path.AddArc(16, 16, 16, 16, 0, 90);
            path.AddArc(0, 16, 16, 16, 90, 90);
            path.CloseFigure();
            graphics.FillPath(fill, path);
            graphics.DrawLines(white, new[] { new Point(8, 4), new Point(8, 24), new Point(28, 24) });
            graphics.DrawLines(mint, new[] { new Point(13, 8), new Point(24, 8), new Point(24, 19) });
            bitmap.Save(data, ImageFormat.Png);
            return data.ToArray();
        }
    }

    private static void Main(string[] args)
    {
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        using (var writer = new BinaryWriter(File.Create(args[0])))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);
            var images = Array.ConvertAll(sizes, Draw);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                writer.Write((byte)sizes[i]);
                writer.Write((byte)sizes[i]);
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(images[i].Length);
                writer.Write(offset);
                offset += images[i].Length;
            }
            foreach (var image in images) writer.Write(image);
        }
    }
}
