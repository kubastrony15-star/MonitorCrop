// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace MonitorCrop
{
    internal static partial class TrialChecks
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, FileShare share,
            IntPtr security, uint creation, uint flags, IntPtr template);

        // Model the DELETE access held between renaming a file and closing the handle.
        // Never set the delete-on-close flag, and never modify the journal contents.
        private static int HoldFiles(string[] args)
        {
            var held = new List<IDisposable>();
            try
            {
                for (int i = 2; i < args.Length; i++)
                {
                    if (args[1] == "rename")
                    {
                        const uint deleteAccess = 0x10000, openExisting = 3;
                        var handle = CreateFileW(args[i], deleteAccess, FileShare.ReadWrite | FileShare.Delete,
                            IntPtr.Zero, openExisting, 0, IntPtr.Zero);
                        if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
                        held.Add(handle);
                    }
                    else if (args[1] == "exclusive")
                        held.Add(new FileStream(args[i], FileMode.Open, FileAccess.Read, FileShare.None));
                    else if (args[1] == "range")
                    {
                        var stream = new FileStream(args[i], FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                        held.Add(stream);
                        stream.Lock(0, 1);
                    }
                    else throw new ArgumentException("Unknown lock type");
                }
                Console.WriteLine("held");
                Console.ReadLine(); // release also on parent process exit
                return 0;
            }
            finally { foreach (var item in held) item.Dispose(); }
        }

        private sealed class FileHolder : IDisposable
        {
            private readonly Process child;
            internal FileHolder(string kind, params string[] paths)
            {
                string args = "--hold " + kind + " \"" + string.Join("\" \"", paths) + "\"";
                var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true, RedirectStandardOutput = true
                };
                child = Process.Start(start);
                try
                {
                    var ready = child.StandardOutput.ReadLineAsync();
                    Assert(ready.Wait(5000) && ready.Result == "held", "could not start " + kind + " holder");
                }
                catch { Dispose(); throw; }
            }

            public void Dispose()
            {
                try
                {
                    child.StandardInput.Close();
                    if (!child.WaitForExit(3000)) child.Kill();
                }
                finally { child.Dispose(); }
            }
        }

        private static void VerifyFileSharing(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "io"));
            var files = store.Create(fixture.Request(TrialIntent.Apply));
            string deadline = Path.Combine(files.DirectoryPath, "deadline.bin");
            string result = Path.Combine(files.DirectoryPath, "result.bin");
            files.Arm();
            files.Ready(123456);
            files.Finish("complete");
            using (var locked = new FileHolder("rename", deadline, result, files.RequestPath))
            {
                bool oldConflict = false;
                try { using (File.OpenRead(deadline)) { } }
                catch (IOException ex) { oldConflict = ex.HResult == unchecked((int)0x80070020); }
                Assert(oldConflict, "control did not reproduce ERROR_SHARING_VIOLATION");
                Assert(files.Deadline() == 123456 && files.Result() == "complete" &&
                    files.Load().Original.Matches(fixture.Original), "snapshot reader conflicts with rename handle");
            }
            foreach (string kind in new[] { "exclusive", "range" })
            {
                using (var locked = new FileHolder(kind, deadline, result))
                {
                    Assert(files.Deadline() == 0 && files.Finished && files.Result() == null, "locked signal trusted");
                    Assert(!store.Pending(Guid.Empty).Any(), "completed trial considered pending");
                    bool busy = false;
                    try { DurableFile.Read(deadline, reader => reader.ReadInt64()); }
                    catch (IOException error)
                    {
                        busy = DurableFile.IsBusy(error) &&
                            (error.HResult & 0xFFFF) == (kind == "exclusive" ? 32 : 33);
                    }
                    Assert(busy, "unexpected required read error for " + kind);
                }
                Assert(files.Deadline() == 123456 && files.Result() == "complete", "signals unreadable after unlock");
            }

            files.Log("first");
            using (var reader = new FileStream(files.LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                files.Log("second");
            using (var writer = new FileStream(files.LogPath, FileMode.Append, FileAccess.Write, FileShare.Read | FileShare.Delete))
                Assert(files.ReadLog().Contains("second"), "diagnostic log sharing");

            var invalid = store.Create(fixture.Request(TrialIntent.Test));
            File.WriteAllBytes(Path.Combine(invalid.DirectoryPath, "deadline.bin"), new byte[] { 1 });
            bool rejected = false;
            try { invalid.Deadline(); } catch (EndOfStreamException) { rejected = true; }
            Assert(rejected, "corruption treated as a sharing conflict");

            var signals = store.Create(fixture.Request(TrialIntent.Apply));
            signals.Arm();
            signals.Ready(Stopwatch.GetTimestamp() + Stopwatch.Frequency * 15);
            signals.Keep();
            Assert(signals.HasReadableConfirmation(), "valid confirmation missing");
            using (var locked = new FileHolder("exclusive", Path.Combine(signals.DirectoryPath, "keep")))
            {
                Assert(!signals.HasReadableConfirmation(), "unreadable confirmation accepted");
                Parallel.Invoke(signals.Cancel, signals.Cancel);
                Assert(signals.CancelRequested, "concurrent cancellation lost");
            }
            signals.Finish("cancelled");

            // Real publish/read race using the production File.Move and polling code.
            for (int i = 0; i < 32; i++)
            {
                var race = store.ForId(Guid.NewGuid());
                long value = Stopwatch.GetTimestamp();
                var publish = Task.Run(() => { race.Ready(value); race.Finish("published"); });
                Assert(SpinWait.SpinUntil(() => race.Deadline() == value && race.Result() == "published", 5000),
                    "publication race");
                publish.Wait();
            }
            Console.WriteLine("IPC control 0x80070020, shared rename, exclusive and byte-range locks, journal, log and 32 publications passed.");
        }

        private static void VerifyFormClose(string root, Fixture fixture)
        {
            var store = new TrialStore(Path.Combine(root, "close"));
            var display = new SimulatedDisplay(fixture.Original);
            TrialFiles files = store.Create(fixture.Request(TrialIntent.Apply));
            using (var form = new MonitorForm(store))
            {
                // Create the window handle without showing it or running real display discovery.
                Assert(form.Handle != IntPtr.Zero, "no form handle");
                typeof(MonitorForm).GetField("trial", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(form, files);
                var run = Task.Run(() => display.Engine(store).Run(files));
                WaitForReady(files);
                using (var locked = new FileHolder("exclusive", Path.Combine(files.DirectoryPath, "deadline.bin")))
                {
                    form.Close();
                    Assert(files.CancelRequested && !files.KeepRequested, "form failed to cancel");
                    Assert(run.Wait(3000) && run.Result == 0 && display.Live.Matches(fixture.Original) &&
                        !display.Saved && files.Finished, "UI close failed to restore");
                }
            }
            Console.WriteLine("Form.Close with locked deadline restored the simulated desktop without saving.");
        }

        // Only used in -UI mode. A completed worker and its journal are simulated.
        // PollWorker may refresh the actual display list but cannot apply a mode.
        private static void VerifyResultUi(MonitorForm form, string root, bool releaseEarly)
        {
            var store = new TrialStore(root);
            var files = store.Create(new Fixture().Request(TrialIntent.Apply));
            files.Arm();
            files.Finish("simulated completion");
            var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--exit")
                { UseShellExecute = false, CreateNoWindow = true };
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Type t = typeof(MonitorForm);
            var poll = t.GetMethod("PollWorker", flags);
            using (var exited = Process.Start(info))
            {
                Assert(exited.WaitForExit(5000) && exited.ExitCode == 0, "test worker exit");
                t.GetField("worker", flags).SetValue(form, exited);
                t.GetField("trial", flags).SetValue(form, files);
                t.GetField("resultReadUntil", flags).SetValue(form, 0L);
                using (var locked = new FileHolder("exclusive", Path.Combine(files.DirectoryPath, "result.bin")))
                {
                    poll.Invoke(form, null);
                    Assert(Field<Process>(form, "worker") == exited && !Field<Button>(form, "keep").Enabled, "unexpected recovery");
                    if (!releaseEarly)
                    {
                        Thread.Sleep(1050);
                        poll.Invoke(form, null);
                    }
                }
                if (releaseEarly) poll.Invoke(form, null);
                string text = Field<Label>(form, "status").Text;
                Assert(Field<Process>(form, "worker") == null && Field<TrialFiles>(form, "trial") == null &&
                    (releaseEarly ? text == "simulated completion" : text.Contains("Nie można odczytać wyniku")),
                    "wrong terminal status for locked result");
            }
        }
    }
}
