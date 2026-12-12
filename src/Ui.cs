// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace MonitorCrop
{
    internal static class Ui
    {
        internal static bool Polish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl";
        internal static string T(string en, string pl) { return Polish ? pl : en; }

        internal static readonly Color Ink = Color.FromArgb(22, 38, 57), Muted = Color.FromArgb(77, 97, 119),
            Line = Color.FromArgb(211, 221, 231), Canvas = Color.FromArgb(241, 245, 249), Accent = Color.FromArgb(0, 111, 101),
            Soft = Color.FromArgb(221, 245, 240), Warning = Color.FromArgb(154, 67, 14);

        internal static string Redact(string message)
        {
            return System.Text.RegularExpressions.Regex.Replace(message ?? "", @"(?i)(?:[a-z]:\\|\\\\)[^\r\n]*", "[…]");
        }

        internal static void ReadLanguage(string root)
        {
            try
            {
                string file = Path.Combine(root, "language.txt");
                if (!File.Exists(file) || new FileInfo(file).Length > 8) return;
                string language = File.ReadAllText(file).Trim();
                if (language == "en" || language == "pl") Polish = language == "pl";
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static Font Type(float size, bool strong = false)
        {
            return new Font(strong ? "Segoe UI Semibold" : "Segoe UI", size);
        }

        internal static GraphicsPath Box(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        internal static TControl Put<TControl>(Control parent, TControl item, int x, int y, int w, int h) where TControl : Control
        {
            item.SetBounds(x, y, w, h);
            parent.Controls.Add(item);
            return item;
        }

        internal static Label Label(Control parent, string text, int x, int y, int w, int h, float size = 10, bool strong = false)
        {
            return Put(parent, new Label { Text = text, AutoEllipsis = true, UseMnemonic = false, Font = Type(size, strong),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = strong ? Ink : Muted, BackColor = Color.Transparent }, x, y, w, h);
        }

        internal static ActionButton Button(Control parent, string text, int x, int y, int w, int h, int style = 0)
        {
            return Put(parent, new ActionButton { Text = text, Kind = style }, x, y, w, h);
        }

        internal static NumericUpDown Number(Control parent, int x, int y, int w, string label)
        {
            var frame = Put(parent, new Card { Radius = 7 }, x, y, w, 38);
            var n = Put(frame, new NumericUpDown { BorderStyle = BorderStyle.None, Font = Type(12, true),
                ForeColor = Ink, TextAlign = HorizontalAlignment.Left, AccessibleName = label, Maximum = 0 }, 10, 7, w - 17, 26);
            n.Enter += delegate { frame.Highlight = true; frame.Invalidate(); n.Select(0, n.Text.Length); };
            n.Leave += delegate { frame.Highlight = false; frame.Invalidate(); };
            return n;
        }

        internal static void Prepare(Form form, int width, int height)
        {
            form.SuspendLayout();
            form.AutoScaleDimensions = new SizeF(96, 96);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.Font = Type(10);
            form.StartPosition = FormStartPosition.CenterParent;
            form.Text = "MonitorCrop";
            form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            form.ClientSize = new Size(width, height);
            form.BackColor = Canvas;
            form.ForeColor = Ink;
            form.MaximizeBox = false;
            form.FormBorderStyle = FormBorderStyle.FixedSingle;
            form.AutoScroll = true;
        }

        internal static void Finish(Form form)
        {
            form.ResumeLayout(true);
            form.Shown += delegate
            {
                Rectangle bounds = Screen.FromControl(form).WorkingArea;
                if (form.Width > bounds.Width || form.Height > bounds.Height)
                {
                    form.Size = new Size(Math.Min(bounds.Width, form.Width + SystemInformation.VerticalScrollBarWidth),
                        Math.Min(bounds.Height, form.Height + SystemInformation.HorizontalScrollBarHeight));
                    form.Location = new Point(bounds.Left + (bounds.Width - form.Width) / 2, bounds.Top + (bounds.Height - form.Height) / 2);
                }
            };
        }
    }

    internal sealed class Card : Panel
    {
        internal int Radius = 13;
        internal bool Highlight;

        internal Card() { BackColor = Color.White; DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = Ui.Box(new RectangleF(1, 1, Width - 3, Height - 3), Radius * g.DpiX / 96f))
            using (var border = new Pen(Highlight ? Ui.Accent : Ui.Line, Highlight ? 2 : 1))
            {
                g.FillPath(Brushes.White, shape);
                g.DrawPath(border, shape);
            }
        }
    }

    internal sealed class ActionButton : Button
    {
        internal int Kind;
        private bool hot, pressed;

        internal ActionButton()
        {
            FlatStyle = FlatStyle.Flat;
            Font = Ui.Type(10, true);
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Kind == 1 ? Ui.Accent : Kind == 2 ? Ui.Soft : Kind == 3 ? Parent.BackColor : Color.White;
            Color ink = Kind == 1 ? Color.White : Kind == 0 ? Ui.Ink : Ui.Accent;
            if (!Enabled) { bg = Color.FromArgb(230, 235, 241); ink = Color.FromArgb(112, 128, 146); }
            else if (hot || pressed) bg = ControlPaint.Dark(bg, pressed ? 0.13f : 0.035f);
            using (var path = Ui.Box(new RectangleF(1, 1, Width - 3, Height - 3), 8 * g.DpiX / 96f))
            using (var fill = new SolidBrush(bg))
            using (var edge = new Pen(Focused && ShowFocusCues ? Color.DodgerBlue : Kind == 0 ? Ui.Line : bg, Focused && ShowFocusCues ? 2 : 1))
            {
                g.FillPath(fill, path);
                g.DrawPath(edge, path);
            }
            TextRenderer.DrawText(g, Text, Font, Rectangle.Inflate(ClientRectangle, -5, 0), ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
