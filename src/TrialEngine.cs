// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace MonitorCrop
{
    internal sealed class TrialEngine
    {
        internal const int Seconds = 15;
        private readonly TrialStore store;
        private readonly Func<DisplaySnapshot> read;
        private readonly Func<DisplaySnapshot, int, bool> verifyGdi;
        private readonly Func<DisplayConfiguration, SetFlags, Action<string>, int> set;

        internal TrialEngine(TrialStore store) : this(store, DisplaySnapshot.Read, (snapshot, index) => snapshot.MatchesGdi(index),
            (config, action, log) => config.Set(action, log)) { }

        internal TrialEngine(TrialStore store, Func<DisplaySnapshot> read, Func<DisplaySnapshot, int, bool> verifyGdi,
            Func<DisplayConfiguration, SetFlags, Action<string>, int> set)
        {
            this.store = store;
            this.read = read;
            this.verifyGdi = verifyGdi;
            this.set = set;
        }

        internal int Run(TrialFiles files)
        {
            try
            {
                return WithLock(() =>
                {
                    if (files.Finished) return 0;
                    if (files.Armed) throw new InvalidOperationException(Ui.T("This trial is already armed. Use recovery.", "Rozpoczętą próbę można tylko odzyskać."));
                    try
                    {
                        if (files.KeepRequested) throw new InvalidOperationException(Ui.T("Unexpected confirmation before trial.", "Przedwczesne potwierdzenie próby."));
                        RecoverPending(files.Id, files.Log);
                        TrialRequest request = files.Load();
                        RunTrial(request, files);
                        return files.Finished ? 0 : 1;
                    }
                    catch (Exception ex)
                    {
                        // Only the owner of the display mutex may publish a terminal state.
                        // An armed, incomplete journal must remain eligible for recovery.
                        if (!files.Armed && !files.Finished) files.Finish(Ui.Redact(ex.Message));
                        throw;
                    }
                });
            }
            catch (Exception ex)
            {
                files.Log(ex.Message);
                return 1;
            }
        }

        internal int Recover(Action<string> log)
        {
            try { return WithLock(() => { RecoverPending(Guid.Empty, log); return 0; }); }
            catch (Exception ex) { log(ex.Message); return 1; }
        }

        private void RunTrial(TrialRequest request, TrialFiles files)
        {
            Action<string> log = files.Log;
            RequireCurrent(request.Original);
            DisplayConfiguration.Check(set(request.Original.Config, SetFlags.Validate, log), Ui.T("SDC_VALIDATE (backup)", "SDC_VALIDATE kopii wyjściowej"));
            DisplayConfiguration.Check(set(request.Candidate.Config, SetFlags.Validate, log), Ui.T("SDC_VALIDATE (trial)", "SDC_VALIDATE próby"));
            RequireCurrent(request.Original);
            if (!request.OwnerIsRunning() || files.CancelRequested)
            {
                files.Finish(Ui.T("Cancelled before applying changes.", "Próba anulowana przed zastosowaniem."));
                return;
            }

            files.Arm();
            // This process owns the absolute deadline. The on-disk value is for the UI only.
            long deadline = Stopwatch.GetTimestamp() + Seconds * Stopwatch.Frequency;
            bool saveAttempted = false;
            try
            {
                DisplayConfiguration.Check(set(request.Candidate.Config, SetFlags.Apply, log), Ui.T("SDC_APPLY (trial)", "SDC_APPLY próby"));
                if (!WaitForReadback(request, files, deadline))
                {
                    files.Log(Ui.T("CCD and GDI did not confirm the requested configuration in time.", "Próba nie uzyskała zgodnego odczytu CCD i GDI w czasie dostępnym na potwierdzenie."));
                }
                else
                {
                    if (files.KeepRequested)
                        throw new InvalidOperationException(Ui.T("Unexpected confirmation before verification.", "Potwierdzenie przed weryfikacją."));
                    files.Ready(deadline);
                    if (WaitForKeep(request, files, deadline))
                    {
                        Save(request, files, deadline, ref saveAttempted);
                        return;
                    }
                }
            }
            catch (Exception ex) { log(ex.Message); }

            if (Rollback(request, files, saveAttempted))
                files.Finish(Ui.T("Previous configuration restored.", "Przywrócono konfigurację sprzed próby."));
            else
                throw new InvalidOperationException(Ui.T("Could not verify restoration. The recovery journal is still available.", "Nie potwierdzono przywrócenia obrazu. Zapis próby pozostaje dostępny do odzyskania."));
        }

        private bool AllGdi(DisplaySnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Config.Paths.Length; i++)
                if (!verifyGdi(snapshot, i)) return false;
            return true;
        }

        private bool WaitForReadback(TrialRequest request, TrialFiles files, long deadline)
        {
            long until = Math.Min(deadline, Stopwatch.GetTimestamp() + 3 * Stopwatch.Frequency);
            do
            {
                if (files.CancelRequested || !request.OwnerIsRunning()) return false;
                if (request.Candidate.Matches(read()) && AllGdi(request.Candidate))
                {
                    var source = request.Candidate.Config.SourceAt(request.Selected).Value;
                    var signal = request.Candidate.Config.SignalAt(request.Selected).Value;
                    files.Log(string.Format(Ui.T("CCD and GDI verified. Desktop {0} × {1}, signal {2}, {3}.", "Odczyt CCD i GDI zgodny. Pulpit {0} × {1}, sygnał {2}, {3}."),
                        source.Width, source.Height, signal.ActiveSize, signal.VSync));
                    return true;
                }
                PauseUntil(until, 100);
            }
            while (Stopwatch.GetTimestamp() < until);
            return false;
        }

        private bool WaitForKeep(TrialRequest request, TrialFiles files, long deadline)
        {
            long nextCheck = Stopwatch.GetTimestamp();
            while (Stopwatch.GetTimestamp() < deadline && !files.CancelRequested && request.OwnerIsRunning())
            {
                if (Stopwatch.GetTimestamp() >= nextCheck)
                {
                    if (!request.Candidate.Matches(read()) || !AllGdi(request.Candidate))
                    {
                        files.Log(Ui.T("Display configuration changed. Save cancelled.", "Inna aplikacja zmieniła parametry wyświetlania. Anulowano zapis."));
                        return false;
                    }
                    nextCheck = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 4;
                }
                if (request.Intent != TrialIntent.Test && files.HasReadableConfirmation() && Stopwatch.GetTimestamp() < deadline) return true;
                PauseUntil(deadline, 50);
            }
            return false;
        }

        private static void PauseUntil(long deadline, int maximumMs)
        {
            long remaining = deadline - Stopwatch.GetTimestamp();
            if (remaining > 0) Thread.Sleep((int)Math.Min(maximumMs, remaining * 1000 / Stopwatch.Frequency));
        }

        private static void CheckConfirmation(TrialRequest request, TrialFiles files, long deadline)
        {
            if (!request.OwnerIsRunning() || !files.HasReadableConfirmation() || files.CancelRequested || Stopwatch.GetTimestamp() >= deadline)
                throw new InvalidOperationException(Ui.T("Confirmation expired or unavailable.", "Potwierdzenie wygasło lub jest niedostępne."));
        }

        private void Save(TrialRequest request, TrialFiles files, long deadline, ref bool saveAttempted)
        {
            RequireCurrent(request.Candidate);
            if (!AllGdi(request.Candidate)) throw new InvalidOperationException(Ui.T("Desktop size changed before saving.", "Rozmiar pulpitu zmienił się przed zapisem."));
            CheckConfirmation(request, files, deadline);
            if (request.Intent == TrialIntent.Apply) store.SaveBaseline(request);
            RequireCurrent(request.Candidate);
            CheckConfirmation(request, files, deadline);
            files.MarkSaving();
            CheckConfirmation(request, files, deadline);
            saveAttempted = true;
            DisplayConfiguration.Check(set(request.Candidate.Config, SetFlags.Apply | SetFlags.SaveToDatabase, files.Log), "SDC_SAVE_TO_DATABASE");
            RequireCurrent(request.Candidate);
            files.Finish(request.Intent == TrialIntent.Reset ? Ui.T("Original settings restored and saved.", "Przywrócono i zapisano oryginalną konfigurację monitora.") : Ui.T("Confirmed configuration saved.", "Zapisano potwierdzoną konfigurację."));
            if (request.Intent == TrialIntent.Reset)
            {
                try { store.RemoveBaseline(request.DevicePath); }
                catch (IOException ex) { files.Log(ex.Message); }
                catch (UnauthorizedAccessException ex) { files.Log(ex.Message); }
            }
        }

        private bool Rollback(TrialRequest request, TrialFiles files, bool restoreDatabase, bool interrupted = false)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    DisplaySnapshot live = read();
                    DisplaySnapshot restore = request.Original;
                    bool rebuild = !restore.SamePaths(live);
                    // An interrupted trial may be recovered much later. Matching
                    // device IDs do not imply that the other modes are still ours.
                    if (interrupted && !rebuild)
                    {
                        for (int i = 0; i < live.DevicePaths.Length; i++)
                            if (i != request.Selected && !restore.SameModes(i, live, i))
                            {
                                rebuild = true;
                                break;
                            }
                    }
                    if (rebuild)
                    {
                        int index = live.IndexOf(request.DevicePath);
                        if (index < 0)
                        {
                            files.Log(Ui.T("Display disconnected. Reconnect it to recover the configuration.", "Monitor z próby został odłączony. Migawka pozostaje do odzyskania po jego podłączeniu."));
                            return false;
                        }
                        restore = live.With(CropPlan.RestoreMonitor(live.Config, index, request.Original.Config, request.Selected));
                    }
                    if (restoreDatabase || !restore.Matches(live))
                    {
                        DisplayConfiguration.Check(set(restore.Config, SetFlags.Validate, files.Log), Ui.T("SDC_VALIDATE (restore)", "SDC_VALIDATE przywrócenia"));
                        SetFlags action = SetFlags.Apply;
                        if (restoreDatabase) action |= SetFlags.SaveToDatabase;
                        DisplayConfiguration.Check(set(restore.Config, action, files.Log), Ui.T("SDC_APPLY (restore)", "SDC_APPLY przywrócenia"));
                    }
                    if (restore.Matches(read()))
                    {
                        files.Log(Ui.T("CCD confirmed restoration.", "Odczyt CCD potwierdził przywrócenie."));
                        return true;
                    }
                    files.Log(Ui.T("Restored CCD configuration differs from the snapshot.", "Odczyt CCD po przywróceniu różni się od migawki."));
                }
                catch (Exception ex) { files.Log(ex.Message); }
                if (attempt < 2) Thread.Sleep(150);
            }
            return false;
        }

        private void RecoverPending(Guid except, Action<string> log)
        {
            foreach (TrialFiles files in store.Pending(except))
            {
                log(Ui.T("Recovering an interrupted trial.", "Odzyskiwanie niedokończonej próby."));
                if (!Rollback(files.Load(), files, files.Saving, interrupted: true))
                    throw new InvalidOperationException(Ui.T("Reconnect the previous display for recovery.", "Odzyskanie konfiguracji wymaga dostępu do monitora z poprzedniej próby."));
                files.Finish(Ui.T("Recovered an interrupted trial.", "Przywrócono konfigurację z niedokończonej próby."));
            }
        }

        private void RequireCurrent(DisplaySnapshot expected)
        {
            if (!expected.Matches(read())) throw new InvalidOperationException(Ui.T("The display configuration changed. Refresh the display list.", "Bieżąca konfiguracja ekranów zmieniła się od odczytu. Wczytaj monitory ponownie."));
        }

        private static int WithLock(Func<int> operation)
        {
            using (var mutex = new Mutex(false, @"Local\MonitorCrop.Display"))
            {
                bool acquired;
                try { acquired = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) throw new InvalidOperationException(Ui.T("Another trial is running in this session.", "Trwa już próba konfiguracji ekranu w tej sesji."));
                try { return operation(); }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
