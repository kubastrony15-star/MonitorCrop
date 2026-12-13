// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MonitorCrop
{
    internal sealed class MonitorForm : Form
    {
        private readonly TrialStore store;
        private readonly ProfileStore profiles;
        private readonly ComboBox displays = new ComboBox();
        private readonly NumericUpDown[] inputs = new NumericUpDown[4];
        private readonly CropPreview preview = new CropPreview();
        private readonly Timer timer = new Timer { Interval = 200 }, displayCheck = new Timer { Interval = 2000 };
        private readonly StringBuilder details = new StringBuilder();
        private readonly List<Action> translate = new List<Action>();
        private readonly ActionButton[] slots = new ActionButton[ProfileStore.Slots], edits = new ActionButton[ProfileStore.Slots];
        private readonly Profile[] saved = new Profile[ProfileStore.Slots];
        private readonly ToolTip hint = new ToolTip();
        private Label status, signal, desktop, live, mode;
        private ActionButton refresh, validate, test, apply, reset, keep, cancel, guide, language, diagnostics, zero;
        private DisplayConfiguration config;
        private List<Monitor> monitors = new List<Monitor>();
        private ModeList modes = new ModeList();
        private CropPlan plan;
        private Process worker;
        private TrialFiles trial;
        private TrialIntent intent;
        private int trialLogLength;
        private long keepAfter, resultReadUntil;
        private string trialDevicePath;
        private bool updating;
        private Monitor Current { get { return displays.SelectedItem as Monitor; } }
        private SizeU PanelSize { get { return Current != null && Current.Signal.HasValue ? Current.Signal.Value.ActiveSize : new SizeU(); } }
        private static string T(string en, string pl) { return Ui.T(en, pl); }

        internal MonitorForm(TrialStore store)
        {
            this.store = store;
            profiles = new ProfileStore(store.Root);
            Ui.Prepare(this, 940, 652);
            Text = "MonitorCrop   ·   v0.1.0-beta";
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BuildLayout();
            Ui.Finish(this);
            displays.SelectedIndexChanged += delegate { if (!updating) Guard(() => LoadInputs(null)); };
            timer.Tick += delegate { Guard(PollWorker); };
            displayCheck.Tick += delegate { Guard(CheckDisplayChange); };
            Shown += delegate
            {
                Guard(() =>
                {
                    if (store.Pending(Guid.Empty).Any()) StartRecovery();
                    else ReadDisplays(false);
                });
                displayCheck.Start();
            };
            KeyDown += (sender, e) => { if (e.KeyCode == Keys.Escape && trial != null) SignalTrial(false); };
            FormClosing += delegate { if (trial != null && !trial.Finished) SignalTrial(false); };
            SetButtons();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                displayCheck.Dispose();
                hint.Dispose();
                if (worker != null) worker.Dispose();
            }
            base.Dispose(disposing);
        }

        private void Bind(Control control, string en, string pl)
        {
            Action set = () => control.Text = T(en, pl);
            translate.Add(set);
            set();
        }

        private void BuildLayout()
        {
            Ui.Put(this, new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom }, 25, 16, 36, 36);
            Ui.Label(this, "MonitorCrop", 69, 9, 168, 45, 18, true);
            Ui.Label(this, "v0.1.0-beta", 232, 15, 113, 36, 9.5f);
            diagnostics = Ui.Button(this, "", 539, 15, 144, 37, 3);
            Bind(diagnostics, "Diagnostics", "Diagnostyka");
            diagnostics.Click += delegate { Guard(ShowDiagnostics); };
            guide = Ui.Button(this, "", 690, 15, 137, 37);
            Bind(guide, "SRE guide", "Instrukcja SRE");
            guide.Click += delegate { Guard(ShowGuide); };
            language = Ui.Button(this, "", 835, 15, 81, 37);
            Bind(language, "PL", "EN");
            language.AccessibleName = "English / Polski";
            language.Click += delegate { Guard(ChangeLanguage); };

            var picker = Ui.Put(this, new Card(), 22, 66, 896, 68);
            Bind(Ui.Label(picker, "", 18, 12, 88, 42, 11, true), "Display", "Monitor");
            displays.DropDownStyle = ComboBoxStyle.DropDownList;
            displays.Font = Ui.Type(11);
            Ui.Put(picker, displays, 112, 19, 356, 33);
            signal = Ui.Label(picker, "", 484, 10, 277, 46, 10);
            signal.TextAlign = ContentAlignment.MiddleCenter;
            refresh = Ui.Button(picker, "", 765, 14, 111, 40);
            Bind(refresh, "Refresh", "Odśwież");
            refresh.Click += delegate { Guard(() => { if (store.Pending(Guid.Empty).Any()) StartRecovery(); else ReadDisplays(true); }); };

            var margins = Ui.Put(this, new Card(), 22, 146, 358, 294);
            Bind(Ui.Label(margins, "", 18, 12, 222, 32, 13, true), "Margins (px)", "Marginesy (px)");
            zero = Ui.Button(margins, "", 249, 11, 92, 33, 3);
            Bind(zero, "Clear", "Wyzeruj");
            zero.Click += delegate { Guard(() => LoadInputs(new Margins())); };
            string[] en = { "Left", "Top", "Right", "Bottom" }, pl = { "Lewy", "Górny", "Prawy", "Dolny" };
            for (int i = 0; i < inputs.Length; i++)
            {
                int n = i, left = 20 + i % 2 * 166, top = 51 + i / 2 * 77;
                Bind(Ui.Label(margins, "", left - 2, top, 153, 24), en[i], pl[i]);
                inputs[i] = Ui.Number(margins, left, top + 25, 152, T(en[i], pl[i]));
                translate.Add(() => inputs[n].AccessibleName = T(en[n], pl[n]));
                inputs[i].ValueChanged += delegate { if (!updating) Guard(UpdatePreview); };
            }
            desktop = Ui.Label(margins, "", 19, 209, 322, 36, 13, true);
            mode = Ui.Label(margins, "", 19, 247, 322, 32, 9.5f);
            var view = Ui.Put(this, new Card(), 392, 146, 526, 294);
            Bind(Ui.Label(view, "", 17, 10, 145, 35, 13, true), "Preview", "Podgląd");
            var legend = Ui.Label(view, "", 166, 12, 341, 31, 9.5f);
            legend.TextAlign = ContentAlignment.MiddleRight;
            Bind(legend, "Hatched area is excluded", "Paski oznaczają wyłączony obszar");
            Ui.Put(view, preview, 18, 51, 489, 190);
            live = Ui.Label(view, "", 16, 248, 493, 33, 9.5f, true);
            live.TextAlign = ContentAlignment.MiddleCenter;

            var bar = Ui.Put(this, new Card(), 22, 452, 896, 76);
            Bind(Ui.Label(bar, "", 17, 14, 130, 45, 11, true), "Shortcuts", "Moje skróty");
            for (int i = 0; i < slots.Length; i++)
            {
                int n = i;
                slots[i] = Ui.Button(bar, "", 145 + i * 246, 17, 193, 42);
                edits[i] = Ui.Button(bar, "•••", 339 + i * 246, 17, 43, 42);
                slots[i].Click += delegate { Guard(() => UseShortcut(n)); };
                edits[i].Click += delegate { Guard(() => EditShortcut(n)); };
            }
            status = Ui.Label(this, "", 23, 532, 893, 50, 10);
            reset = Ui.Button(this, "Reset", 22, 585, 112, 44);
            reset.Click += delegate { Guard(StartReset); };
            Bind(Ui.Label(this, "", 146, 585, 312, 44, 9.5f), "Auto-restore after 15 seconds", "Automatyczne cofnięcie po 15 sekundach");
            validate = Ui.Button(this, "", 473, 585, 142, 44);
            Bind(validate, "Validate", "Sprawdź");
            test = Ui.Button(this, "Test", 622, 585, 127, 44, 2);
            apply = Ui.Button(this, "", 756, 585, 162, 44, 1);
            Bind(apply, "Apply", "Zastosuj");
            validate.Click += delegate { Guard(ValidatePlan); };
            test.Click += delegate { Guard(() => StartPlanned(TrialIntent.Test)); };
            apply.Click += delegate { Guard(() => StartPlanned(TrialIntent.Apply)); };
            cancel = Ui.Button(this, "", 538, 585, 194, 44);
            Bind(cancel, "Revert now (Esc)", "Cofnij teraz (Esc)");
            keep = Ui.Button(this, "", 740, 585, 178, 44, 1);
            Bind(keep, "Keep changes", "Zachowaj");
            keep.Click += delegate { SignalTrial(true); };
            cancel.Click += delegate { SignalTrial(false); };
            translate.Add(() =>
            {
                displays.AccessibleName = T("Display", "Monitor");
                preview.AccessibleName = T("Desktop preview", "Podgląd pulpitu");
                hint.SetToolTip(reset, T("Restore the backup made before the first confirmed change.", "Odtwórz kopię sprzed pierwszej zatwierdzonej zmiany."));
            });
            foreach (var action in translate) action();
        }

        private void ChangeLanguage()
        {
            Ui.Polish = !Ui.Polish;
            foreach (var action in translate) action();
            ReadDisplays(true);
            Directory.CreateDirectory(store.Root);
            File.WriteAllText(Path.Combine(store.Root, "language.txt"), Ui.Polish ? "pl" : "en", new UTF8Encoding(false));
        }

        private void ReadDisplays(bool preserve)
        {
            string id = Current == null ? null : Current.DevicePath;
            SizeU was = PanelSize;
            Margins? previous = preserve && id != null ? ReadMargins() : (Margins?)null;
            plan = null;
            config = DisplayConfiguration.Read();
            monitors = config.ReadMonitors(Log);
            Log("QueryDisplayConfig [0x52] → 0   paths=" + config.Paths.Length + "   modes=" + config.Modes.Length);
            foreach (var item in monitors) item.Describe(Log);
            updating = true;
            try
            {
                displays.Items.Clear();
                displays.Items.AddRange(monitors.Cast<object>().ToArray());
                var match = monitors.FirstOrDefault(m => id != null && string.Equals(m.DevicePath, id, StringComparison.OrdinalIgnoreCase));
                var preferred = match ?? monitors.FirstOrDefault(m => !m.Primary) ?? monitors.FirstOrDefault();
                if (preferred != null) displays.SelectedIndex = preferred.Index;
                if (match == null || !was.Equals(PanelSize)) previous = null;
            }
            finally { updating = false; }
            LoadInputs(previous);
        }

        private void CheckDisplayChange()
        {
            if (worker != null || config == null || Current == null || !Enabled || WindowState == FormWindowState.Minimized) return;
            var now = DisplayConfiguration.Read();
            if (config.Paths.SequenceEqual(now.Paths) && config.Modes.SequenceEqual(now.Modes)) return;
            ReadDisplays(true);
            Say(T("Display settings changed. Check the preview and validate again.", "Ustawienia ekranu zmieniły się. Sprawdź podgląd i ponów walidację."), true);
        }

        private void LoadInputs(Margins? preferred)
        {
            plan = null;
            var panel = PanelSize;
            var initial = preferred.GetValueOrDefault();
            if (!preferred.HasValue && Current != null && Current.Image.HasValue && Current.Path.Target.Scaling == Scaling.Identity)
            {
                var rect = Current.Image.Value.DesktopImageRegion;
                if (rect.Left >= 0 && rect.Top >= 0 && rect.Width > 0 && rect.Height > 0 && rect.Right <= panel.Width && rect.Bottom <= panel.Height)
                    initial = new Margins(rect.Left, rect.Top, (int)panel.Width - rect.Right, (int)panel.Height - rect.Bottom);
            }
            modes = ModeList.Read(Current == null ? null : Current.GdiName);
            updating = true;
            try
            {
                int[] values = { initial.Left, initial.Top, initial.Right, initial.Bottom };
                for (int i = 0; i < values.Length; i++)
                {
                    inputs[i].Maximum = Math.Max(0, (int)(i % 2 == 0 ? panel.Width : panel.Height) - 1);
                    inputs[i].Value = Math.Min(inputs[i].Maximum, values[i]);
                }
            }
            finally { updating = false; }
            signal.Text = Current == null || !Current.Signal.HasValue ? "—" : panel + "   ·   " +
                Frequency(Current.Signal.Value.VSync) + "   ·   " + (Current.Path.Target.Output == OutputTechnology.Hdmi ? "HDMI" : Current.Path.Target.Output.ToString());
            ShowLive(Current);
            LoadShortcuts();
            UpdatePreview();
        }

        private static string Frequency(Rational rate)
        {
            return rate.Denominator == 0 ? "—" : string.Format("{0:0.###} Hz", (double)rate.Numerator / rate.Denominator);
        }

        private void ShowLive(Monitor monitor)
        {
            if (monitor == null || !monitor.Source.HasValue) { live.Text = "—"; return; }
            var src = monitor.Source.Value;
            var rect = monitor.Image.GetValueOrDefault().DesktopImageRegion;
            live.Text = T("Now   ", "Teraz   ") + src.Width + " × " + src.Height +
                (monitor.Image.HasValue ? "    ·    X " + rect.Left + "    Y " + rect.Top : "") +
                "    ·    " + (monitor.Path.Target.Scaling == Scaling.Identity ? "1:1" : T("GPU scaling", "Skalowanie GPU"));
        }

        private Margins ReadMargins()
        {
            return new Margins((int)inputs[0].Value, (int)inputs[1].Value, (int)inputs[2].Value, (int)inputs[3].Value);
        }

        private void UpdatePreview()
        {
            plan = null;
            SetButtons();
            var size = PanelSize;
            preview.Set(size, null);
            desktop.Text = mode.Text = "";
            if (size.Width == 0 || size.Height == 0)
            {
                Say(T("No active signal. Refresh the display list.", "Brak aktywnego sygnału. Odśwież listę monitorów."), true);
                return;
            }
            Margins edges = ReadMargins();
            var region = edges.Region(size);
            preview.Set(size, region);
            desktop.Text = T("Desktop   ", "Pulpit   ") + region.Width + " × " + region.Height;
            bool? listed = modes.Contains(region);
            mode.Text = listed == false ? T("Missing in Windows    ·    See SRE guide", "Brak w Windows    ·    Zobacz instrukcję SRE")
                : listed == true ? T("Listed in Windows", "Dostępna w Windows") : T("Mode list unavailable", "Lista trybów niedostępna");
            mode.ForeColor = listed == false ? Ui.Warning : listed == true ? Ui.Accent : Ui.Muted;
            if (Profile.Matches(Current, edges))
                Say(T("Preview matches the current desktop. Set the damaged edges or choose a shortcut.",
                    "Podgląd odpowiada ustawieniom pulpitu. Wpisz rozmiar uszkodzonych krawędzi lub wybierz skrót."));
            else Say(T("Validate to check these dimensions without changing the display.",
                    "Wybierz Sprawdź, aby zweryfikować wymiary bez zmiany obrazu."));
        }

        private void LoadShortcuts()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                saved[i] = null;
                try { saved[i] = profiles.Load(PanelSize, i); }
                catch (Exception ex) { Log(ex.Message); }
                var item = saved[i];
                slots[i].Text = item == null ? T("+  New shortcut", "+  Dodaj skrót") : item.Name;
                slots[i].Kind = item == null ? 0 : 2;
                slots[i].Width = item == null ? edits[i].Right - slots[i].Left : edits[i].Left - slots[i].Left - 1;
                slots[i].Invalidate();
                edits[i].Visible = item != null;
                hint.SetToolTip(slots[i], item == null ? T("Enter resolution and offset", "Wpisz rozdzielczość i przesunięcie") :
                    item.Edges.Region(PanelSize).ToString() + "   " + item.Edges);
                edits[i].AccessibleName = T("Edit shortcut ", "Edytuj skrót ") + (i + 1);
                hint.SetToolTip(edits[i], T("Edit or delete", "Edytuj lub usuń"));
            }
        }

        private void UseShortcut(int slot)
        {
            if (saved[slot] == null) { EditShortcut(slot); return; }
            LoadInputs(saved[slot].Edges);
            ValidatePlan();
        }

        private void EditShortcut(int slot)
        {
            SizeU panel = PanelSize;
            var item = saved[slot];
            RectL initial;
            try { initial = (item == null ? ReadMargins() : item.Edges).Region(panel); }
            catch (ArgumentException) { initial = new Margins().Region(panel); }
            using (var dialog = new ProfileDialog(panel, initial, item))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (dialog.Remove) { profiles.Delete(panel, slot); LoadShortcuts(); SetButtons(); return; }
                profiles.Save(slot, dialog.Result);
                LoadInputs(dialog.Result.Edges);
                ValidatePlan();
            }
        }

        private DisplaySnapshot CheckedSnapshot()
        {
            var original = DisplaySnapshot.From(config, monitors);
            if (!original.Matches(DisplaySnapshot.Read()))
                throw new InvalidOperationException(T("Display configuration changed. Refresh first.", "Konfiguracja ekranów zmieniła się. Odśwież listę."));
            return original;
        }

        private void ValidatePlan()
        {
            UpdatePreview();
            CheckedSnapshot();
            var edges = ReadMargins();
            var exact = CropPlan.Validate(config, Current, edges, Log);
            if (Profile.Matches(Current, edges))
                Say(T("Already active. No change needed.", "Te ustawienia są już aktywne."));
            else
            {
                plan = exact;
                Say(T("Windows accepted these settings. Test reverts automatically. Apply requires confirmation.",
                    "Windows zaakceptował ustawienia. Test cofnie zmianę automatycznie. Zastosuj wymaga potwierdzenia."));
            }
            SetButtons();
        }

        private void StartPlanned(TrialIntent action)
        {
            if (plan != null && plan.Margins.Equals(ReadMargins())) StartTrial(action, plan.Candidate);
        }

        private void StartReset()
        {
            var backup = store.LoadBaseline(Current.DevicePath);
            StartTrial(TrialIntent.Reset, CropPlan.RestoreMonitor(config, Current.Index, backup.Config, backup.IndexOf(Current.DevicePath)));
        }

        private void StartTrial(TrialIntent action, DisplayConfiguration candidate)
        {
            if (worker != null) return;
            if (Current.Primary && MessageBox.Show(this, T("This is your primary display. Start a protected 15-second trial?",
                "To jest monitor główny. Rozpocząć chronioną próbę na 15 sekund?"), Text, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            var original = CheckedSnapshot();
            TrialFiles files = store.Create(new TrialRequest(action, Current.Index, original, original.With(candidate)));
            worker = StartWorker("--worker " + files.Id.ToString("N"));
            trial = files;
            intent = action;
            trialDevicePath = original.DevicePaths[Current.Index];
            trialLogLength = 0;
            resultReadUntil = 0;
            // Do not let a double-click on Apply also confirm the new layout.
            keepAfter = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
            plan = null;
            Say(T("Checking the configuration and preparing recovery…", "Sprawdzam ustawienia i przygotowuję kopię…"));
            timer.Start();
            SetButtons();
            cancel.Focus();
        }

        private void StartRecovery()
        {
            worker = StartWorker("--recover");
            Say(T("Recovering an interrupted trial…", "Przywracam ustawienia po przerwanej próbie…"));
            timer.Start();
            SetButtons();
        }

        private static Process StartWorker(string arguments)
        {
            var process = Process.Start(new ProcessStartInfo(Application.ExecutablePath, arguments) { UseShellExecute = false, CreateNoWindow = true });
            if (process == null) throw new InvalidOperationException(T("Could not start recovery process.", "Nie udało się uruchomić procesu przywracania."));
            return process;
        }

        private void SignalTrial(bool confirm)
        {
            Guard(() =>
            {
                if (trial == null || trial.Finished) return;
                if (!confirm) trial.Cancel();
                else if (keep.Enabled) trial.Keep();
                SetButtons();
            });
        }

        private void PollWorker()
        {
            if (worker == null) return;
            if (trial != null) AppendTrialLog();
            if (!worker.HasExited)
            {
                long deadline = trial == null ? 0 : trial.Deadline();
                SetButtons(deadline);
                if (trial == null) return;
                if (deadline <= 0)
                {
                    Say(T("Waiting for verification. Automatic recovery is independent of this window.",
                        "Czekam na weryfikację. Automatyczne cofanie działa niezależnie od tego okna."));
                    return;
                }
                var remaining = (deadline - Stopwatch.GetTimestamp()) / (double)Stopwatch.Frequency;
                int seconds = Math.Max(0, (int)Math.Ceiling(remaining));
                if (trial.KeepRequested) Say(T("Saving confirmed settings…", "Zapisuję potwierdzone ustawienia…"));
                else if (trial.CancelRequested || seconds == 0) Say(T("Restoring previous settings…", "Przywracam poprzednie ustawienia…"));
                else
                {
                    Say((intent == TrialIntent.Test ? T("Test. Automatic restore in ", "Test. Automatyczne przywrócenie za ")
                        : T("Check the picture. Keep changes within ", "Sprawdź obraz i wybierz Zachowaj w ciągu ")) + seconds + " s.");
                    var current = DisplayConfiguration.Read().ReadMonitors(Log);
                    ShowLive(current.FirstOrDefault(m => m.DevicePath == Current.DevicePath));
                }
                return;
            }

            int result = worker.ExitCode;
            string message = null;
            bool unreadable = false;
            if (trial != null && trial.Finished)
            {
                // The worker has already exited. Do not recover a completed trial just
                // because its human-readable result is temporarily locked.
                SetButtons();
                try { message = trial.Result(); }
                catch (Exception ex) { Log(ex.Message); unreadable = true; }
                if (message == null)
                {
                    if (resultReadUntil == 0) resultReadUntil = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
                    if (!unreadable && Stopwatch.GetTimestamp() < resultReadUntil) return;
                    unreadable = true;
                    message = T("Trial ended. Cannot read the result. Check the current display settings.",
                        "Próba zakończona. Nie można odczytać wyniku. Sprawdź bieżące ustawienia ekranu.");
                }
            }
            worker.Dispose();
            worker = null;
            timer.Stop();
            TrialFiles completed = trial;
            trial = null;
            if (completed != null && !completed.Finished && completed.Armed)
            {
                StartRecovery();
                return;
            }
            ReadDisplays(completed != null && intent != TrialIntent.Reset);
            if (completed != null && !unreadable && result == 0 && intent == TrialIntent.Test && completed.Deadline() > 0 &&
                Current != null && trialDevicePath == Current.DevicePath) ValidatePlan();
            if (completed == null)
                message = result == 0 ? T("Previous configuration recovered.", "Odzyskano poprzednią konfigurację.")
                    : T("Recovery failed. Reconnect the previous monitor and refresh.", "Nie udało się przywrócić obrazu. Podłącz poprzedni monitor i odśwież.");
            Say(message ?? T("Trial process exited with code ", "Proces próby zakończył się z kodem ") + result, unreadable || result != 0);
            Log(status.Text);
            SetButtons();
        }

        private void AppendTrialLog()
        {
            if (!File.Exists(trial.LogPath)) return;
            try
            {
                string text = trial.ReadLog();
                if (text.Length > trialLogLength) Log(text.Substring(trialLogLength).TrimEnd());
                trialLogLength = text.Length;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void SetButtons(long deadline = 0)
        {
            bool idle = worker == null;
            bool available = idle && Current != null && Current.Source.HasValue && PanelSize.Width > 0 && PanelSize.Height > 0;
            displays.Enabled = refresh.Enabled = diagnostics.Enabled = guide.Enabled = language.Enabled = idle;
            foreach (NumericUpDown input in inputs) input.Enabled = available;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Enabled = available;
                edits[i].Enabled = available && saved[i] != null;
            }
            validate.Enabled = zero.Enabled = available;
            test.Enabled = apply.Enabled = available && plan != null;
            reset.Enabled = idle && Current != null && store.HasBaseline(Current.DevicePath);
            validate.Visible = test.Visible = apply.Visible = idle;
            keep.Visible = trial != null && intent != TrialIntent.Test;
            keep.Enabled = trial != null && intent != TrialIntent.Test && Stopwatch.GetTimestamp() >= keepAfter &&
                deadline > Stopwatch.GetTimestamp() &&
                !trial.KeepRequested && !trial.CancelRequested && !trial.Finished;
            cancel.Visible = trial != null;
            cancel.Enabled = trial != null && !trial.Finished && !trial.KeepRequested && !trial.CancelRequested;
        }

        private void ShowGuide()
        {
            string target = desktop.Text;
            string en = "Windows lists source sizes separately from the physical signal. A missing size may explain error 31. Only validation can approve a trial.\n\n" +
                "1. Note the desktop size above. Save your work. Open ToastyX’s Scaled Resolution Editor (SRE) from its official page.\n\n" +
                "2. Select the GPU driving this display. Export the current list. Add the exact desktop width and height in pixels. Leave existing entries intact.\n\n" +
                "3. Click OK, restart Windows, refresh this display and validate again. Test before applying.\n\n" +
                "SRE is separate and may require administrator rights. Its author lists AMD/ATI and NVIDIA, excluding Intel. This does not establish MonitorCrop compatibility. To undo, restore the export or use Default in SRE, then reboot. Use Safe Mode if needed.";
            string pl = "Lista rozdzielczości pulpitu jest niezależna od sygnału. Brak rozmiaru może tłumaczyć błąd 31. O dopuszczeniu próby decyduje walidacja.\n\n" +
                "1. Zanotuj rozmiar pulpitu powyżej. Zapisz pracę i otwórz Scaled Resolution Editor (SRE) z oficjalnej strony ToastyX.\n\n" +
                "2. Wybierz kartę obsługującą ten ekran. Zapisz listę przez Export. Dodaj dokładną szerokość i wysokość pulpitu w pikselach. Zachowaj pozostałe wpisy.\n\n" +
                "3. Wybierz OK, uruchom Windows ponownie, odśwież monitor i kliknij Sprawdź. Przed zastosowaniem wykonaj Test.\n\n" +
                "SRE to osobne narzędzie, które może wymagać uprawnień administratora. Autor wymienia AMD/ATI i NVIDIA, wyklucza Intel. Zgodność MonitorCrop wymaga osobnego testu. Aby cofnąć zmiany, przywróć eksport lub wybierz Default w SRE i uruchom Windows ponownie. W razie potrzeby użyj trybu awaryjnego.";
            ShowText("Scaled Resolution Editor", target + Environment.NewLine + Environment.NewLine +
                T(en, pl).Replace("\n", Environment.NewLine), true);
        }

        private void ShowDiagnostics()
        {
            ShowText(T("Diagnostics", "Diagnostyka"), details.ToString(), false);
        }

        private void ShowText(string heading, string body, bool sre)
        {
            using (var dialog = new Form())
            {
                Ui.Prepare(dialog, 700, 530);
                dialog.Text = heading;
                Ui.Label(dialog, heading, 20, 12, 647, 38, 15, true);
                var content = Ui.Put(dialog, new TextBox { Multiline = true, WordWrap = sre, ReadOnly = true,
                    AccessibleName = heading, ScrollBars = sre ? ScrollBars.Vertical : ScrollBars.Both, Text = body, BackColor = Color.White,
                    ForeColor = Ui.Ink, Font = sre ? Ui.Type(11) : new Font("Consolas", 9.5f) }, 22, 59, 656, 388);
                content.Select(0, 0);
                if (sre)
                {
                    Ui.Button(dialog, T("Official SRE page ↗", "Strona autora SRE ↗"), 22, 466, 200, 40, 2).Click +=
                        delegate { Guard(() => Process.Start(new ProcessStartInfo("https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE") { UseShellExecute = true })); };
                }
                else
                {
                    Ui.Button(dialog, T("Copy log", "Kopiuj log"), 22, 466, 142, 40, 2).Click +=
                        delegate { Guard(() => { if (body.Length > 0) Clipboard.SetText(body); }); };
                    Ui.Button(dialog, "GPL-3.0", 174, 466, 114, 40).Click += delegate
                    {
                        using (Stream stream = typeof(MonitorForm).Assembly.GetManifestResourceStream("LICENSE"))
                        using (var reader = new StreamReader(stream))
                            content.Text = reader.ReadToEnd().Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                    };
                }
                var close = Ui.Button(dialog, T("Close", "Zamknij"), 555, 466, 124, 40, 1);
                close.DialogResult = DialogResult.OK;
                dialog.CancelButton = close;
                Ui.Finish(dialog);
                dialog.ShowDialog(this);
            }
        }

        private void Say(string text, bool warning = false)
        {
            status.ForeColor = warning ? Ui.Warning : Ui.Accent;
            status.Text = text;
        }

        private void Log(string message)
        {
            if (details.Length > 40000) details.Remove(0, 20000);
            details.AppendLine(DateTime.Now.ToString("HH:mm:ss") + "   " + Ui.Redact(message));
        }

        private void Guard(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                plan = null;
                string error = Ui.Redact(ex.Message);
                Say(error, true);
                Log(error);
                SetButtons();
            }
        }
    }
}
