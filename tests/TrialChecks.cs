// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace MonitorCrop
{
    internal static partial class TrialChecks
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                DisplayNative.VerifyAbi();
                if (args.Length == 1 && args[0] == "--exit") return 0;
                if (args.Length == 2 && args[0] == "--owner") return StartOwner(args[1]);
                if (args.Length > 2 && args[0] == "--hold") return HoldFiles(args);
                Fixture fixture = new Fixture();
                VerifyPlan(fixture);
                string root = Path.Combine(args[0], "state", Path.GetRandomFileName());
                VerifyProfile(root, fixture);
                VerifyLongBackup(root);
                if (args.Length == 2 && args[1] == "--ui") return CheckUi(root, args[0]);
                VerifyFileSharing(root, fixture);
                VerifyFormClose(root, fixture);
                VerifyTimeout(root, fixture);
                VerifyOwnerExit(root, fixture);
                VerifyKeepAndReset(root, fixture);
                VerifyLostProfile(root, fixture);
                VerifyRejectedValidation(root, fixture);
                VerifyTestOnly(root, fixture);
                VerifyFailedReadback(root, fixture);
                VerifyJournalOtherMonitor(root);
                VerifyJournalRecovery(root, fixture);
                Console.WriteLine("Geometry, timeout, owner death, confirmed save, reset, rejected validation, invalid readback and journal recovery passed.");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine("HRESULT=0x{0:X8} {1}", ex.HResult, ex); return 1; }
        }

        private static void VerifyLongBackup(string root)
        {
            string path = Path.Combine(root, new string('a', Math.Max(1, 154 - root.Length)), new string('b', 64) + ".bin");
            DurableFile.Write(path, writer => writer.Write(42));
            Assert(DurableFile.Read(path, reader => reader.ReadInt32()) == 42, "long backup name");
        }

        private static int StartOwner(string root)
        {
            var fixture = new Fixture();
            TrialFiles files = new TrialStore(root).Create(fixture.Request(TrialIntent.Apply));
            Console.WriteLine(files.Id.ToString("N"));
            Thread.Sleep(Timeout.Infinite);
            return 0;
        }

        private static void VerifyPlan(Fixture fixture)
        {
            Assert(fixture.Original.SameModes(0, fixture.Candidate, 0), "first monitor affected");
            Assert(fixture.Candidate.Config.SourceAt(1).Value.Bounds.Equals(new RectL(1920, 0, 3518, 1080)), "logical bounds");
            DesktopImage image = fixture.Candidate.Config.ImageAt(1).Value;
            Assert(image.PathSourceSize.Equals(new PointL(1920, 1080)), "path source size");
            Assert(image.DesktopImageRegion.Equals(new RectL(322, 0, 1920, 1080)), "physical region");
            Assert(image.DesktopImageClip.Equals(new RectL(0, 0, 1598, 1080)), "desktop clip");
            Assert(fixture.Candidate.Config.SignalAt(1).Equals(fixture.Original.Config.SignalAt(1)), "signal changed");
            var left = new Fixture(-1920);
            Assert(left.Candidate.Config.SourceAt(1).Value.Position.X == -1598, "desktop seam lost");
        }

        private static void VerifyProfile(string root, Fixture fixture)
        {
            var profileStore = new ProfileStore(root);
            var custom = new Profile("Wide", fixture.Panel, 1600, 900, 200, 80);
            profileStore.Save(2, custom);
            var item = profileStore.Load(fixture.Panel, 2);
            Assert(item.Edges.Equals(new Margins(200, 80, 120, 100)) && item.Name == "Wide", "four independent margins");
            Assert(profileStore.Load(new SizeU { Width = 2560, Height = 1440 }, 2) == null, "profile leaked into another signal size");
            var list = new ModeList();
            var rect = item.Edges.Region(fixture.Panel);
            Assert(list.Contains(rect) == null, "unavailable mode list");
            list.Add(1920, 1080);
            Assert(list.Contains(rect) == false, "missing size");
            list.Add(1600, 900);
            Assert(list.Contains(rect) == true, "listed size");
            var plan = CropPlan.Create(fixture.Original.Config, fixture.Second, item.Edges);
            Assert(plan.Region.Equals(new RectL(200, 80, 1800, 980)) && fixture.Original.SameModes(0, fixture.Original.With(plan.Candidate), 0),
                "geometry or unrelated display changed");
            var c = plan.Candidate;
            Func<Monitor> read = () => new Monitor(1, c.Paths[1], "Display2", "Test", "other", "GPU",
                c.SourceAt(1), c.SignalAt(1), c.ImageAt(1));
            Assert(Profile.Matches(read(), custom.Edges), "correct profile not recognized");
            c.Paths[1].Target.Scaling = Scaling.Stretched;
            Assert(!Profile.Matches(read(), custom.Edges), "stretch accepted");
            c = CropPlan.Create(c, read(), custom.Edges).Candidate;
            Assert(Profile.Matches(read(), custom.Edges), "stretch not corrected");
            c.Modes[c.Paths[1].ImageIndex].Data.Image.DesktopImageRegion = new RectL(160, 90, 1760, 990);
            Assert(!Profile.Matches(read(), custom.Edges), "centered accepted");
            profileStore.Save(2, new Profile("", fixture.Panel, 1598, 1080, 322, 0));
            Assert(profileStore.Load(fixture.Panel, 2).Name == "1598 × 1080", "rename failed");
            profileStore.Delete(fixture.Panel, 2);
            Assert(profileStore.Load(fixture.Panel, 2) == null, "delete failed");
            bool rejected = false;
            try { new Profile("", fixture.Panel, 1900, 900, 100, 0); } catch (ArgumentException) { rejected = true; }
            Assert(rejected, "out-of-bounds offset accepted");
            Assert(Ui.Redact("Test " + Path.GetFullPath("secret")).IndexOf("secret") < 0, "private path in log");
            var primaryPath = fixture.Original.Config.Paths[0];
            var single = new DisplayConfiguration(new[] { primaryPath }, (DisplayMode[])fixture.Original.Config.Modes.Clone());
            var main = new Monitor(0, primaryPath, "Display1", "Test", "monitor-1", "GPU",
                single.SourceAt(0), single.SignalAt(0), single.ImageAt(0));
            Assert(main.Primary && CropPlan.Create(single, main, item.Edges).Candidate.SourceAt(0).Value.Position.Equals(new PointL()), "single display moved");
            single.Paths[0].Target.Rotation = Rotation.Rotate90;
            rejected = false;
            try { CropPlan.Create(single, main, item.Edges); } catch (InvalidOperationException) { rejected = true; }
            Assert(rejected, "rotation accepted");
            Console.WriteLine("Profiles, exact geometry, mode detection, stretch and centering, primary and rotation checks passed.");
        }

        private static T Field<T>(Form form, string name)
        {
            return (T)form.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
        }

        private static void Capture(Form form, string file)
        {
            form.PerformLayout();
            using (var picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(0, 0, picture.Width, picture.Height));
                picture.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        // Opt-in. Reads the current OS configuration and validates a candidate without applying it.
        private static int CheckUi(string root, string output)
        {
            DisplayNative.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            Ui.Polish = true;
            using (var form = new MonitorForm(new TrialStore(root)))
            {
                form.ShowInTaskbar = false;
                form.Opacity = 0;
                form.Show();
                Application.DoEvents();
                var picker = Field<ComboBox>(form, "displays");
                var display = picker.SelectedItem as Monitor;
                Assert(display != null && display.Signal.HasValue, "No display");
                SizeU size = display.Signal.Value.ActiveSize;
                var inputs = Field<NumericUpDown[]>(form, "inputs");
                var apply = Field<Button>(form, "apply");
                var test = Field<Button>(form, "test");
                Assert(!test.Enabled && !apply.Enabled, "unvalidated actions enabled");
                Capture(form, Path.Combine(output, "ui-pl.png"));
                var full = new RectL(0, 0, (int)size.Width, (int)size.Height);
                using (var dialog = new ProfileDialog(size, full, null))
                {
                    dialog.ShowInTaskbar = false;
                    dialog.Opacity = 0;
                    dialog.Show();
                    int cut = Math.Min(322, full.Width - 1);
                    Field<NumericUpDown>(dialog, "width").Value = full.Width - cut;
                    Assert(Field<NumericUpDown>(dialog, "x").Value == cut, "right alignment");
                    Capture(dialog, Path.Combine(output, "editor.png"));
                    ((Button)dialog.AcceptButton).PerformClick();
                    Assert(dialog.Result != null && dialog.Result.Edges.Left == cut, "editor confirmation");
                    new ProfileStore(root).Save(0, dialog.Result);
                }
                Field<Button>(form, "language").PerformClick();
                Assert(!Ui.Polish && Field<Button>(form, "validate").Text == "Validate", "language switch");
                Field<ActionButton[]>(form, "slots")[0].PerformClick();
                Application.DoEvents();
                Console.WriteLine("Validation: " + Field<Label>(form, "status").Text);
                Capture(form, Path.Combine(output, "ui-en.png"));
                Assert(inputs[0].Value == Math.Min(322, full.Width - 1) && test.Enabled == apply.Enabled, "shortcut activation");
                Field<Button>(form, "language").PerformClick();
                Field<ActionButton[]>(form, "slots")[0].PerformClick();
                Capture(form, Path.Combine(output, "shortcut-pl.png"));
                inputs[0].Value = full.Width - 1;
                inputs[2].Value = 1;
                Assert(!apply.Enabled && !test.Enabled && Field<Label>(form, "desktop").Text.Length == 0, "stale validation");
                inputs[0].Value = inputs[2].Value = 0;
                VerifyResultUi(form, root, true);
                VerifyResultUi(form, root, false);
                Console.WriteLine("Temporary and persistent result locks handled without starting recovery.");
                form.Close();
            }
            Console.WriteLine("UI checks passed. No live apply was requested.");
            return 0;
        }

        private static void VerifyLostProfile(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "profile-loss"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            Task<int> run = Task.Run(() => display.Engine(store).Run(files));
            WaitForReady(files);
            var altered = new DisplayConfiguration((DisplayPath[])fixture.Candidate.Config.Paths.Clone(), fixture.Candidate.Config.Modes);
            altered.Paths[1].Target.Scaling = Scaling.Stretched;
            display.Live = fixture.Candidate.With(altered);
            Assert(run.Wait(3000) && run.Result == 0 && !display.Saved && display.Live.Matches(fixture.Original),
                "lost crop saved or not reverted");
            Console.WriteLine("External display change during confirmation rolled back without saving.");
        }

        private static void VerifyTimeout(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "timeout"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            var elapsed = Stopwatch.StartNew();
            Task<int> run = Task.Run(() => display.Engine(store).Run(files));
            WaitForReady(files);
            long deadline = files.Deadline();
            Assert(TrialEngine.Seconds == 15 && deadline <= Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency, "watchdog budget changed");
            using (var locked = new FileHolder("exclusive", Path.Combine(files.DirectoryPath, "deadline.bin")))
            {
                files.Keep();
                Assert(!files.KeepRequested && files.Deadline() == 0, "unreadable deadline accepted");
                Assert(run.Wait(18000) && run.Result == 0, "locked deadline prevented rollback");
            }
            Assert(elapsed.Elapsed.TotalSeconds >= 14.8 && elapsed.Elapsed.TotalSeconds < 23, "15-second timeout missed");
            Assert(display.RestoredAt >= deadline && display.RestoredAt - deadline < Stopwatch.Frequency, "rollback missed deadline");
            Assert(display.Live.Matches(fixture.Original) && !display.Saved && !store.HasBaseline(fixture.Second.DevicePath), "timeout wrote permanent settings");
            Console.WriteLine("Locked deadline rollback after {0:F3} s. Delay from due time {1:F2} ms.",
                (display.RestoredAt - display.AppliedAt) / (double)Stopwatch.Frequency,
                (display.RestoredAt - deadline) * 1000.0 / Stopwatch.Frequency);
        }

        private static void VerifyOwnerExit(string root, Fixture fixture)
        {
            string directory = Path.Combine(root, "owner-exit");
            var store = new TrialStore(directory);
            var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--owner \"" + directory + "\"")
            {
                UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            };
            using (Process owner = Process.Start(info))
            {
                try
                {
                    Task<string> line = owner.StandardOutput.ReadLineAsync();
                    Assert(line.Wait(5000), "owner failed to start");
                    TrialFiles files = store.ForId(Guid.ParseExact(line.Result, "N"));
                    var display = new SimulatedDisplay(fixture.Original);
                    Task<int> run = Task.Run(() => display.Engine(store).Run(files));
                    WaitForReady(files);
                    Assert(display.Live.Matches(fixture.Candidate) && !display.Saved, "owner test was not applied temporarily");
                    using (var locked = new FileHolder("exclusive", Path.Combine(files.DirectoryPath, "deadline.bin"), files.RequestPath))
                    {
                        owner.Kill();
                        Assert(run.Wait(5000) && run.Result == 0 && display.Live.Matches(fixture.Original) && !display.Saved, "owner death did not restore display");
                    }
                }
                finally { if (!owner.HasExited) owner.Kill(); }
            }
        }

        private static void VerifyKeepAndReset(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "keep"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            Task<int> run = Task.Run(() => display.Engine(store).Run(files));
            WaitForReady(files);
            Assert(!display.Saved && !store.HasBaseline(fixture.Second.DevicePath), "persisted before confirmation");
            files.Keep();
            Assert(run.Wait(5000) && run.Result == 0 && display.Live.Matches(fixture.Candidate) && display.Saved, "confirmed save failed");
            DisplaySnapshot original = store.LoadBaseline(fixture.Second.DevicePath);
            Assert(original.Matches(fixture.Original), "baseline changed");

            DisplayConfiguration restored = CropPlan.RestoreMonitor(display.Live.Config, 1, original.Config, 1);
            TrialFiles reset = store.Create(new TrialRequest(TrialIntent.Reset, 1, display.Live, display.Live.With(restored)));
            Task<int> resetRun = Task.Run(() => display.Engine(store).Run(reset));
            WaitForReady(reset);
            reset.Keep();
            Assert(resetRun.Wait(5000) && resetRun.Result == 0 && display.Live.Matches(fixture.Original), "confirmed reset failed");
            Assert(!store.HasBaseline(fixture.Second.DevicePath), "reset left an obsolete baseline");
        }

        private static void VerifyFailedReadback(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "readback"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            files.Keep();
            Assert(!files.KeepRequested, "early confirmation accepted");
            Assert(display.Engine(store, false).Run(files) == 0, "failed readback did not finish");
            Assert(files.Deadline() == 0 && display.Live.Matches(fixture.Original) && !display.Saved, "mismatched readback was committable");
        }

        private static void VerifyTestOnly(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "preview"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Test));
            Task<int> run = Task.Run(() => display.Engine(store).Run(files));
            WaitForReady(files);
            files.Keep();
            Thread.Sleep(150);
            Assert(!run.IsCompleted && !files.Saving, "test accepted confirmation");
            files.Cancel();
            Assert(run.Wait(3000) && display.Live.Matches(fixture.Original) && !display.Saved, "cancel failed");
        }

        private static void VerifyRejectedValidation(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "validation"));
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            var calls = new List<SetFlags>();
            var engine = new TrialEngine(store, () => fixture.Original, (snapshot, index) => true, (config, action, log) =>
            {
                calls.Add(action);
                return calls.Count == 1 ? 0 : 31;
            });
            Assert(engine.Run(files) != 0 && !files.Armed && calls.SequenceEqual(new[] { SetFlags.Validate, SetFlags.Validate }),
                "rejected mode reached apply");
        }

        private static void VerifyJournalOtherMonitor(string root)
        {
            var fixture = new Fixture();
            var store = new TrialStore(Path.Combine(root, "journal-other"));
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Test));
            files.Arm();

            // The same displays are still connected, but another setting changed
            // after the trial was interrupted. Only display 2 belongs to this trial.
            var changed = new Fixture().Candidate;
            var config = changed.Config;
            config.Paths[0].Target.RefreshRate.Numerator = 120;
            config.Modes[config.Paths[0].TargetIndex].Data.Signal.VSync.Numerator = 120;
            var display = new SimulatedDisplay(changed);
            Assert(display.Engine(store).Recover(delegate { }) == 0 && files.Finished, "pending trial failed");
            Assert(display.Live.SameModes(0, changed, 0), "recovery overwrote an unrelated refresh rate");
            Assert(display.Live.SameModes(1, fixture.Original, 1) && !display.Saved, "wrong target after recovery");
            Console.WriteLine("Journal recovery preserved the other display's new refresh rate.");
        }

        private static void VerifyJournalRecovery(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "journal"));
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Test));
            files.Arm();
            var display = new SimulatedDisplay(fixture.Candidate);
            using (var blocked = new FileHolder("exclusive", files.RequestPath))
            {
                Assert(display.Engine(store).Recover(delegate { }) != 0 && !files.Finished && store.Pending(Guid.Empty).Any(),
                    "locked request lost its recovery journal");
            }
            Assert(display.Engine(store).Recover(Console.WriteLine) == 0, "journal recovery failed");
            Assert(files.Finished && display.Live.Matches(fixture.Original) && !display.Saved, "journal recovery did not restore the original state");
        }

        private static void WaitForReady(TrialFiles files)
        {
            Assert(SpinWait.SpinUntil(() => files.Deadline() > 0 || files.Finished, 5000) && files.Deadline() > 0,
                "guarded trial was not ready: " + files.Result());
        }

        private static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        private sealed class SimulatedDisplay
        {
            internal volatile DisplaySnapshot Live;
            internal volatile bool Saved;
            internal long AppliedAt, RestoredAt;

            internal SimulatedDisplay(DisplaySnapshot initial) { Live = initial; }

            internal TrialEngine Engine(TrialStore store, bool readback = true)
            {
                return new TrialEngine(store, () => Live, (snapshot, index) => readback, (config, action, log) =>
                {
                    if ((action & SetFlags.Apply) != 0)
                    {
                        if (AppliedAt == 0) AppliedAt = Stopwatch.GetTimestamp();
                        else RestoredAt = Stopwatch.GetTimestamp();
                        Live = Live.With(config);
                    }
                    if ((action & SetFlags.SaveToDatabase) != 0) Saved = true;
                    log(action.ToString());
                    return 0;
                });
            }
        }

        private sealed class Fixture
        {
            private readonly Luid adapter = new Luid { LowPart = 17 };
            internal readonly SizeU Panel = new SizeU { Width = 1920, Height = 1080 };
            internal readonly DisplaySnapshot Original, Candidate;
            internal readonly Monitor Second;

            internal Fixture(int secondX = 1920)
            {
                var paths = new[] { PathFor(0, 256, 5, 3, 1, 144), PathFor(1, 265, 2, 0, 4, 240) };
                var modes = new[] { Target(265, 240), Image(256), Source(1, secondX), Target(256, 144), Image(265), Source(0, 0) };
                var config = new DisplayConfiguration(paths, modes);
                Original = new DisplaySnapshot(config, new[] { "monitor-1", "monitor-2" });
                Second = new Monitor(1, paths[1], @"\\.\DISPLAY2", "Sample", "monitor-2", "GPU", config.SourceAt(1), config.SignalAt(1), config.ImageAt(1));
                Candidate = Original.With(CropPlan.Create(config, Second, new Margins(322, 0, 0, 0)).Candidate);
            }

            internal TrialRequest Request(TrialIntent action) { return new TrialRequest(action, 1, Original, Candidate); }

            private DisplayPath PathFor(uint source, uint target, uint sourceIndex, uint targetIndex, uint imageIndex, uint refresh)
            {
                return new DisplayPath
                {
                    Flags = 9,
                    Source = new PathSource { Adapter = adapter, Id = source, ModeIndices = sourceIndex << 16 | 0xFFFF },
                    Target = new PathTarget { Adapter = adapter, Id = target, ModeIndices = targetIndex << 16 | imageIndex, Available = 1,
                        Rotation = Rotation.Identity, Scaling = Scaling.Identity, RefreshRate = new Rational { Numerator = refresh, Denominator = 1 } }
                };
            }

            private DisplayMode Target(uint id, uint hz)
            {
                return new DisplayMode { Adapter = adapter, Id = id, Type = ModeType.Target, Data = new ModeData
                    { Signal = new VideoSignal { ActiveSize = Panel, VSync = new Rational { Numerator = hz, Denominator = 1 } } } };
            }

            private DisplayMode Image(uint id)
            {
                var full = new RectL(0, 0, (int)Panel.Width, (int)Panel.Height);
                return new DisplayMode { Adapter = adapter, Id = id, Type = ModeType.DesktopImage, Data = new ModeData
                    { Image = new DesktopImage { PathSourceSize = new PointL(full.Width, full.Height), DesktopImageRegion = full, DesktopImageClip = full } } };
            }

            private DisplayMode Source(uint id, int x)
            {
                return new DisplayMode { Adapter = adapter, Id = id, Type = ModeType.Source, Data = new ModeData
                    { Source = new SourceMode { Width = Panel.Width, Height = Panel.Height, Position = new PointL(x, 0), PixelFormat = 4 } } };
            }
        }
    }
}
