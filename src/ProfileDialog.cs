// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorCrop
{
    internal sealed class ProfileDialog : Form
    {
        private readonly TextBox name;
        private readonly NumericUpDown width, height, x, y;
        private readonly Label summary;
        private readonly SizeU signal;
        private readonly ComboBox position;
        private bool updating;
        internal Profile Result;
        internal bool Remove;

        internal ProfileDialog(SizeU panel, RectL initial, Profile existing)
        {
            Ui.Prepare(this, 458, 467);
            signal = panel;
            string title = existing == null ? Ui.T("New shortcut", "Nowy skrót") : Ui.T("Edit shortcut", "Edytuj skrót");
            Text = title + "   ·   MonitorCrop";
            Ui.Label(this, title, 23, 12, 252, 37, 15, true);
            Ui.Label(this, panel.ToString(), 277, 14, 155, 32).TextAlign = ContentAlignment.MiddleRight;
            var card = Ui.Put(this, new Card(), 20, 59, 418, 333);
            Ui.Label(card, Ui.T("Name (optional)", "Nazwa (opcjonalna)"), 20, 10, 360, 24);
            name = Ui.Put(card, new TextBox { MaxLength = 20, BorderStyle = BorderStyle.FixedSingle,
                AccessibleName = Ui.T("Name", "Nazwa"), Text = existing == null ? "" : existing.Name }, 22, 38, 374, 28);
            width = Number(card, 22, 77, Ui.T("Width (px)", "Szerokość (px)"), 1, (int)signal.Width, initial.Width);
            height = Number(card, 218, 77, Ui.T("Height (px)", "Wysokość (px)"), 1, (int)signal.Height, initial.Height);
            Ui.Label(card, Ui.T("Alignment", "Wyrównanie"), 20, 148, 370, 23);
            position = Ui.Put(card, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Ui.T("Alignment", "Wyrównanie") }, 22, 174, 374, 30);
            position.Items.AddRange(Ui.Polish ?
                new string[] { "Własne przesunięcie", "Do prawej u góry", "Do lewej u góry", "Na środku", "Do prawej u dołu", "Do lewej u dołu" } :
                new string[] { "Custom offset", "Top right", "Top left", "Center", "Bottom right", "Bottom left" });
            x = Number(card, 22, 211, Ui.T("Left offset X (px)", "Od lewej X (px)"), 0, (int)panel.Width - initial.Width, initial.Left);
            y = Number(card, 218, 211, Ui.T("Top offset Y (px)", "Od góry Y (px)"), 0, (int)panel.Height - initial.Height, initial.Top);
            summary = Ui.Label(card, "", 20, 283, 380, 35, 9.5f, true);
            summary.ForeColor = Ui.Accent;
            width.ValueChanged += UpdateOffsets;
            height.ValueChanged += UpdateOffsets;
            position.SelectedIndexChanged += UpdateOffsets;
            x.ValueChanged += Custom;
            y.ValueChanged += Custom;
            position.SelectedIndex = existing == null && initial.Width == panel.Width && initial.Height == panel.Height ? 1 : 0;
            var save = Ui.Button(this, Ui.T("Save shortcut", "Zapisz skrót"), 281, 405, 157, 41, 1);
            save.Click += delegate
            {
                try
                {
                    Result = new Profile(name.Text, signal, (int)width.Value, (int)height.Value, (int)x.Value, (int)y.Value);
                    DialogResult = DialogResult.OK;
                }
                catch (ArgumentException ex) { summary.ForeColor = Ui.Warning; summary.Text = ex.Message; }
            };
            var cancel = Ui.Button(this, Ui.T("Cancel", "Anuluj"), 165, 405, 106, 41);
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            AcceptButton = save;
            if (existing != null)
            {
                var delete = Ui.Button(this, Ui.T("Delete", "Usuń"), 20, 405, 97, 41, 3);
                delete.Click += delegate
                {
                    if (MessageBox.Show(this, Ui.T("Delete this shortcut?", "Usunąć ten skrót?"), Text,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    Remove = true;
                    DialogResult = DialogResult.OK;
                };
            }
            Ui.Finish(this);
        }

        private static NumericUpDown Number(Control parent, int left, int top, string label, int min, int max, int value)
        {
            Ui.Label(parent, label, left - 2, top, 180, 23);
            var input = Ui.Number(parent, left, top + 24, 178, label);
            input.Maximum = max;
            input.Minimum = min;
            input.Value = value;
            return input;
        }

        private void Custom(object sender, EventArgs e)
        {
            if (updating) return;
            position.SelectedIndex = 0;
            UpdateOffsets(sender, e);
        }

        private void UpdateOffsets(object sender, EventArgs e)
        {
            if (updating) return;
            updating = true;
            try
            {
                x.Maximum = signal.Width - width.Value;
                y.Maximum = signal.Height - height.Value;
                int anchor = position.SelectedIndex;
                if (anchor > 0)
                {
                    x.Value = anchor == 3 ? Math.Floor(x.Maximum / 2) : anchor == 1 || anchor == 4 ? x.Maximum : 0;
                    y.Value = anchor == 3 ? Math.Floor(y.Maximum / 2) : anchor >= 4 ? y.Maximum : 0;
                }
                summary.Text = string.Format(Ui.T("Remaining    Right {0} px    Bottom {1} px", "Pozostało    Z prawej {0} px    Z dołu {1} px"),
                    x.Maximum - x.Value, y.Maximum - y.Value);
            }
            finally { updating = false; }
        }
    }
}
