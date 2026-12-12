// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorCrop
{
    internal sealed class CropPreview : Control
    {
        private SizeU panel;
        private RectL? region;
        internal CropPreview() { DoubleBuffered = true; BackColor = Color.White; }

        internal void Set(SizeU signal, RectL? image)
        {
            panel = signal;
            region = image;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float unit = g.DpiX / 96f;
            using (var background = Ui.Box(new RectangleF(0, 0, Width - 1, Height - 1), 10 * unit))
            using (var dark = new SolidBrush(Color.FromArgb(19, 34, 52)))
            using (var dot = new SolidBrush(Color.FromArgb(54, 75, 96)))
            {
                g.FillPath(dark, background);
                for (float j = 12 * unit; j < Width - 5; j += 14 * unit)
                    for (float k = 12 * unit; k < Height - 5; k += 14 * unit)
                        g.FillEllipse(dot, j, k, 1.5f * unit, 1.5f * unit);
            }
            if (panel.Width == 0 || panel.Height == 0) return;
            float scale = Math.Min((Width - 46 * unit) / panel.Width, (Height - 42 * unit) / panel.Height);
            float w = panel.Width * scale, h = panel.Height * scale;
            var outer = new RectangleF((Width - w) / 2, (Height - h) / 2, w, h);
            using (var pattern = new HatchBrush(HatchStyle.ForwardDiagonal, Color.FromArgb(247, 158, 111), Color.FromArgb(105, 63, 58)))
                g.FillRectangle(pattern, outer);
            if (region.HasValue)
            {
                RectL image = region.Value;
                var area = new RectangleF(outer.Left + image.Left * scale, outer.Top + image.Top * scale,
                    image.Width * scale, image.Height * scale);
                using (var fill = new LinearGradientBrush(area, Color.FromArgb(10, 119, 124), Color.FromArgb(13, 75, 94), 45f))
                using (var grid = new Pen(Color.FromArgb(42, 171, 255, 242)))
                using (var edge = new Pen(Color.FromArgb(105, 241, 213), 2 * unit))
                {
                    g.FillRectangle(fill, area);
                    for (int i = 1; i < 3; i++)
                    {
                        float x = area.X + i * area.Width / 3, y = area.Y + i * area.Height / 3;
                        g.DrawLine(grid, x, area.Top, x, area.Bottom);
                        g.DrawLine(grid, area.Left, y, area.Right, y);
                    }
                    g.DrawRectangle(edge, area.X, area.Y, area.Width, area.Height);
                }
                string title = image.Width + " × " + image.Height;
                using (var font = Ui.Type(15, true))
                {
                    Size text = TextRenderer.MeasureText(title, font);
                    if (text.Width < area.Width && text.Height < area.Height)
                        TextRenderer.DrawText(g, title, font, Rectangle.Round(area), Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            using (var border = new Pen(Color.FromArgb(213, 228, 237)))
                g.DrawRectangle(border, outer.X, outer.Y, outer.Width, outer.Height);
        }
    }
}
