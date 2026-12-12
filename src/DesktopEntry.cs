// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Windows.Forms;

namespace MonitorCrop
{
    internal static class DesktopEntry
    {
        [STAThread]
        private static int Main(string[] args)
        {
            DisplayNative.VerifyAbi();
            DisplayNative.SetProcessDpiAwarenessContext(new IntPtr(-4));
            TrialStore store = TrialStore.ForUser();
            Ui.ReadLanguage(store.Root);
            Guid id;
            if (args.Length == 2 && args[0] == "--worker" && Guid.TryParseExact(args[1], "N", out id))
                return new TrialEngine(store).Run(store.ForId(id));
            if (args.Length == 1 && args[0] == "--recover")
                return new TrialEngine(store).Recover(delegate { });
            if (args.Length != 0) return 64;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MonitorForm(store));
            return 0;
        }
    }
}
