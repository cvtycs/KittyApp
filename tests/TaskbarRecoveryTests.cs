using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void FolderRefusalUi()
    {
        Guid id = Guid.NewGuid();
        string folder = ProfilePath(id);
        var store = new UpdateStore(Path.Combine(folder, "App"));
        try
        {
            using (var hive = Registry.CurrentUser.CreateSubKey(ProfileKey(id)))
            {
                var other = Palette.All[5];
                string directory = Path.Combine(folder, "MachineIcons");
                MachineFolders.Set(hive, directory, other, "second-account");
                store.MarkCurrent();
                var manager = new SchemeManager(hive, folder, () => { });
                var icons = new IconManager(hive, folder);
                var pet = new CompanionStartup(hive, store, (_, __) => { });
                var w = ShowForTest(new MainWindow(manager, icons, pet, Path.Combine(folder, "view.txt")));
                Press(w.ThemeTab);
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Press((Button)w.Parts.Children[7]);
                Press(w.ApplyButton); WaitForWork(w);
                w.FolderDefaultCheck.IsChecked = true;
                foreach (CheckBox item in w.Locations.Children) item.IsChecked = false;
                Press(w.ConfirmApply); WaitForWork(w, expectDialog: true);
                Check(w.InfoText.Text.Contains(Strings.OtherChanges) && w.InfoText.Text.Contains(Strings.RestoreOtherAccount),
                    "Explain which changes were saved after a declined all-users operation");
                Check(pet.Options == Decorations.Taskbar && manager.ReadState().SavedForLogin &&
                    MachineFolders.Owned(hive, "second-account") && MachineFolders.Current(hive) == other,
                    "A refused machine change leaves personal decorations saved and another account untouched");
                Press(w.DialogClose);
                Press(w.RestoreButton); WaitForWork(w);
                Check(pet.Options == Decorations.None && !manager.ReadState().CanRestore && MachineFolders.Current(hive) == other,
                    "Personal restore preserves another account's folder icon");
                w.Close();
                MachineFolders.Set(hive, directory, null, "second-account");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(ProfileKey(id), false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        Console.WriteLine("OK    UI: refused machine-wide folder change preserves the user's taskbar, cursors and restore.");
    }

    static void TaskbarSettingsUi(MainWindow w, CompanionStartup pet, RegistryKey hive, byte[] original)
    {
        Press(w.SettingsButton);
        Press(w.SettingsTaskbar);
        Check(w.TaskbarPanel.IsVisible && w.TaskbarStatus.Text == "Декор выключен" && !w.RemoveTaskbar.IsVisible &&
            w.TaskbarIconHint.Text.Contains("Панель задач · другие приложения"),
            "The hub shows a missing registration even if the native icon files exist");
        RenderFrame(w, "Taskbar");
        Press(w.RepairTaskbar); WaitForWork(w);
        Check(pet.Options == Decorations.Taskbar && w.RemoveTaskbar.IsVisible &&
            w.TaskbarStatus.Text == Strings.DecorStopped && w.TaskbarLogin.Text == Strings.DecorLogin,
            "Enable just the lace and distinguish a saved preference from a running process");
        Press(w.RemoveTaskbar); WaitForWork(w);
        Check(pet.Options == Decorations.None && !w.RemoveTaskbar.IsVisible, "Remove only taskbar decoration");
        pet.Enable(Palette.All[2], Decorations.Explorer | Decorations.StartIcons, Palette.All[4]);
        Press(w.RepairTaskbar); WaitForWork(w);
        Check(pet.Options == (Decorations.Explorer | Decorations.StartIcons | Decorations.Taskbar) &&
            pet.Active == Palette.All[2] && pet.IconColor == Palette.All[4], "Keep separate palettes during taskbar repair");
        Press(w.RemoveTaskbar); WaitForWork(w);
        Check(pet.Options == (Decorations.Explorer | Decorations.StartIcons) && pet.IconColor == Palette.All[4],
            "Removing lace keeps the other approved surfaces");
        var plain = w.TaskbarPreview.Source;
        var silver = Palette.All.Single(p => p.Key == "vesper-v1-silver");
        pet.Enable(Palette.All[2], Decorations.TaskIcons, silver);
        Press(w.TaskbarBack);
        Press(w.SettingsTaskbar);
        Check(w.TaskbarIconHint.Text.Contains(silver.Label) && w.TaskbarStatus.Text == Strings.PatternOff &&
            w.TaskbarLogin.Text == Strings.DecorLogin && w.TaskbarPreview.Source != plain,
            "Report the selected icon palette separately when the pattern is off");
        var expected = TaskbarTrim.Preview(Palette.All[2], 660, 80, replaceIcons: true, iconPalette: silver);
        Check(RenderButtonStrip(1, w.TaskbarPreview.Source).SequenceEqual(RenderButtonStrip(1, expected)),
            "The pattern preview must use the selected button palette");
        using (var key = hive.CreateSubKey(CompanionStartup.ApprovalKey))
        {
            var data = new byte[12];
            data[0] = 3;
            key.SetValue("KittyApp", data);
            Press(w.TaskbarBack);
            Press(w.SettingsTaskbar);
            Check(!w.RepairTaskbar.IsEnabled && w.StartupSettings.IsVisible &&
                w.TaskbarLogin.Text == Strings.DecorWindows, "Explain disabled startup without overriding it");
            key.DeleteValue("KittyApp");
        }
        pet.Disable();
        Press(w.TaskbarBack);
        Check(w.SettingsPanel.IsVisible && !w.DisableTrim.IsVisible, "Settings reflect the actual companion subscription");
        Press(w.DialogClose);
        Check(!w.RestoreButton.IsEnabled && w.CurrentTheme.Text == Strings.OriginalWindows,
            "The hub should reflect an opt-out from outside the settings panel");
        Check(!MachineFolders.Owned(hive, "test") && RegistrySnapshot.Capture(hive).Encode().SequenceEqual(original),
            "Repair must not change cursors or all-user folders");
        Console.WriteLine("OK    UI: taskbar-only repair, independent icon colors, Windows startup status and opt-out.");
    }

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wp, IntPtr lp);

    static void ShellBroadcastTests()
    {
        if (SystemParameters.HighContrast) return;
        var tray = TestTray(1);
        int windows = 0, layouts = 0;
        var trim = new TaskbarTrim(() => { layouts++; return new[] { tray }; },
            () => { windows++; return new Window { Opacity = 0 }; });
        var pet = new Companion(() => (Palette.All[0], Decorations.Taskbar, null), () => { }, () => { }, taskbar: trim);
        void WaitForLayout(int before)
        {
            var until = DateTime.UtcNow.AddSeconds(3);
            while (layouts == before && DateTime.UtcNow < until)
            {
                ProcessUi();
                System.Threading.Thread.Sleep(10);
            }
            Check(layouts > before && trim.State == TrimState.Visible, "Re-evaluate taskbar after shell notification");
        }
        try
        {
            pet.Start();
            var receiver = new WindowInteropHelper(pet).Handle;
            int message = RegisterWindowMessage("TaskbarCreated");
            Check(receiver != IntPtr.Zero && message != 0 && !pet.IsVisible && windows == 1,
                "A lace-only helper has a hidden shell notification receiver");
            var count = layouts;
            // Only our own invisible window receives these messages.
            for (int i = 0; i < 5; i++) SendMessage(receiver, message, IntPtr.Zero, IntPtr.Zero);
            WaitForLayout(count);
            Check(windows == 1, "Repeated Explorer broadcasts must keep healthy surfaces");
            count = layouts;
            tray = TestTray(2);
            SendMessage(receiver, message, IntPtr.Zero, IntPtr.Zero);
            WaitForLayout(count);
            Check(windows == 2, "Replace the surface when the tray handle actually changes");
        }
        finally { pet.Close(); }
        Console.WriteLine("OK    Companion: hidden receiver, repeated TaskbarCreated, actual tray replacement.");
    }

    static void TaskbarIconRecoveryTests()
    {
        var tray = TestTray(4);
        bool playing = false;
        var movie = new IntPtr(8803);
        var coverage = new TaskbarTrim.Coverage((x, y) => playing ? movie : tray.Handle,
            _ => tray.Monitor, _ => false);
        var palette = Palette.All.Single(p => p.Key == "vesper-v1-silver");
        var windows = new List<Window>();
        int calls = 0;
        using (var release = new ManualResetEventSlim())
        using (var returned = new ManualResetEventSlim())
        {
            TaskbarTrim.ButtonInfo[] Read(IntPtr handle)
            {
                int n = Interlocked.Increment(ref calls);
                if (n == 2) return Array.Empty<TaskbarTrim.ButtonInfo>();
                if (n == 3)
                {
                    // Finish the obsolete call only after a fresh layout is visible.
                    release.Wait(12000);
                    returned.Set();
                }
                return new[] { new TaskbarTrim.ButtonInfo(
                    new Rect(tray.Bar.X + (n < 4 ? 160 : 300), tray.Bar.Y, 44, 48),
                    "Taskbar.TaskListButtonAutomationPeer", n < 4 ? "Spotify" : "Telegram") };
            }
            using (var bar = new TaskbarTrim(() => new[] { tray },
                () => { var w = new Window { Opacity = 0 }; windows.Add(w); return w; }, Read, coverage))
            {
                void Frame() { bar.Update(palette, true, false); ProcessUi(); }
                Image Layer(int i) => (Image)((Grid)windows.Single().Content).Children[i];
                void Until(Func<bool> done, bool keepVisible)
                {
                    var end = DateTime.UtcNow.AddSeconds(8);
                    do
                    {
                        Frame();
                        if (keepVisible) Check(windows.Count == 1 && windows[0].IsVisible &&
                            Layer(1).Source != null && Layer(2).Source != null, "Keep icons and masks during a delayed read");
                        if (done()) return;
                        Thread.Sleep(12);
                    } while (DateTime.UtcNow < end);
                    throw new Exception("Taskbar icon recovery timed out, reads " + Volatile.Read(ref calls));
                }
                try
                {
                    Until(() => windows.Single().IsVisible && Layer(2).Source != null, false);
                    var original = Layer(2).Source;
                    var mask = Layer(1).Source;
                    bar.ShellChanged();
                    Until(() => Volatile.Read(ref calls) >= 4 && Layer(2).Source != original, true);
                    var fresh = Layer(2).Source;
                    Check(Layer(1).Source != mask, "Move the background and artwork together");
                    release.Set();
                    Check(returned.Wait(2000), "Let the stale worker exit");
                    bar.ShellChanged();
                    Until(() => Volatile.Read(ref calls) >= 5, true);
                    for (int i = 0; i < 10; ++i) { Frame(); Thread.Sleep(10); }
                    Check(Layer(2).Source == fresh && !windows[0].IsActive, "Ignore late results and reuse unchanged art");
                    playing = true;
                    bar.ShellChanged();
                    Frame();
                    int suspendedAt = Volatile.Read(ref calls);
                    for (int i = 0; i < 10; ++i) Frame();
                    Check(!windows[0].IsVisible && !IsWindowVisible(new WindowInteropHelper(windows[0]).Handle) &&
                        Volatile.Read(ref calls) == suspendedAt, "No floating app icons or new probes over a movie");
                    playing = false;
                    Frame();
                    Check(windows.Count == 1 && windows[0].IsVisible && Layer(2).Source == fresh &&
                        Layer(1).Source != null, "Bring back icons and masks together after a brief fullscreen switch");
                    bar.Update(palette, false, true);
                    Check(Layer(1).Source == null && Layer(2).Source == null && Layer(0).Source != null,
                        "Disabling other apps removes both layers and keeps the trim");
                    bar.Update(null);
                    Check(!windows[0].IsVisible, "Remove icon surfaces on opt-out");
                }
                finally { release.Set(); }
            }
        }
        Console.WriteLine("OK    Live icon layers: delayed provider, missing IDs, moved buttons, stale reply and opt-out.");
    }

    static void TaskbarRecoveryTests()
    {
        CheckOverlaySizing();
        var trays = new List<TaskbarTrim.Tray>();
        var surfaces = new List<Window>();
        var palette = Palette.All[0];
        bool fail = false;
        Window MakeWindow()
        {
            if (fail) { fail = false; throw new InvalidOperationException("Simulated display transition"); }
            var window = new Window { Opacity = 0 };
            surfaces.Add(window);
            return window;
        }
        IntPtr Handle(int index) => new WindowInteropHelper(surfaces[index]).Handle;
        void Verify(int index, TaskbarTrim.Tray tray)
        {
            var handle = Handle(index);
            var expected = TaskbarTrim.SurfaceBounds(tray.Bar, tray.Scale, 0, true);
            Check(handle != IntPtr.Zero && IsWindowVisible(handle) && surfaces[index].IsVisible, "Missing native taskbar surface");
            Check(GetWindowRect(handle, out var r) && new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top) == expected,
                "The taskbar must recover even when only the native window moved");
            const int styles = 0x08000000 | 0x80 | 0x20 | 8;
            Check((GetWindowLong(handle, -20) & styles) == styles, "A visible layer must be click-through, non-activating and topmost");
        }

        using (var trim = new TaskbarTrim(() => trays, MakeWindow))
        {
            trim.Update(palette);
            Check(trim.State == TrimState.WaitingForExplorer && surfaces.Count == 0, "Sign-in before Explorer");
            trays.Add(TestTray(1));
            trays.Add(TestTray(2, 72, 1.5));
            fail = true;
            trim.Update(palette);
            Check(trim.State == TrimState.Retrying && surfaces.Count == 1, "One failed monitor must not block other displays");
            Verify(0, trays[1]);
            trim.Update(palette);
            ProcessUi();
            Verify(1, trays[0]);
            Verify(0, trays[1]);
            Check(trim.State == TrimState.Visible, "Recover a failed monitor on the next layout");

            var first = Handle(1);
            Check(SetWindowPos(first, new IntPtr(-2), -15000, -8000, 7, 7, 16), "Perturb only the isolated test surface");
            for (int i = 0; i < 10; ++i) trim.Update(palette);
            Verify(1, trays[0]);
            Check(surfaces.Count == 2, "Unchanged layouts must reuse surfaces");
            ShowWindow(first, 0);
            trim.Update(palette);
            trim.Update(palette);
            ProcessUi();
            int newest = surfaces.Count - 1;
            Verify(newest, trays[0]);
            Verify(0, trays[1]);
            trays[0] = TestTray(1, 60, 1.25);
            trim.Update(Palette.All[1]);
            Verify(newest, trays[0]);
            var before = Handle(newest);
            trays[0] = TestTray(3, 60, 1.25);
            trim.Update(palette);
            Check(!IsWindow(before), "Forget a stale Explorer HWND");
            Verify(surfaces.Count - 1, trays[0]);
            var normal = trays[0];
            trays[0] = new TaskbarTrim.Tray(normal.Handle, normal.Bar, normal.Monitor, normal.Monitor, normal.Scale);
            trim.Update(palette);
            Check(!IsWindowVisible(Handle(surfaces.Count - 1)), "A hidden tray never leaves a floating overlay");
            trays[0] = new TaskbarTrim.Tray(normal.Handle, normal.Bar, normal.Monitor, normal.Monitor, normal.Scale, true);
            trim.Update(palette);
            Verify(surfaces.Count - 1, trays[0]);
            trim.Update(null);
            Check(surfaces.All(w => !w.IsVisible), "No visible trim after opt-out");
        }
        Console.WriteLine("OK    Taskbar recovery: 2 monitors, late shell, native drift, hide, DPI, new handles and auto-hide.");
        ShellBroadcastTests();
        TaskbarIconRecoveryTests();
        TaskbarFullscreenRecoveryTests();
    }
}
