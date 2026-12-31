using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static Process SignInStage(string stage, Guid id)
    {
        var child = Process.Start(new ProcessStartInfo
        {
            FileName = typeof(Checks).Assembly.Location,
            Arguments = stage + " " + id.ToString("N"),
            UseShellExecute = false, CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden, RedirectStandardOutput = true
        });
        child.OutputDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine(stage + " " + e.Data); };
        child.BeginOutputReadLine();
        return child;
    }

    static void SignInChild(Guid id, bool interrupt)
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var folder = ProfilePath(id);
        var store = new UpdateStore(Path.Combine(folder, "App"));
        using (var hive = Registry.CurrentUser.OpenSubKey(ProfileKey(id), true))
        {
            Check(hive != null, "Missing isolated login profile");
            var pet = new CompanionStartup(hive, store, (_, __) => { });
            if (!interrupt)
            {
                // A real dispatcher, sign-in branch, preferences and lease.
                // Only the shell and monitor are synthetic. Never cover the
                // tester's taskbar or decorate real Explorer windows.
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
                timer.Tick += (_, __) => app.Shutdown(10);
                timer.Start();
                int windows = 0;
                var trim = new TaskbarTrim(() => File.Exists(Path.Combine(folder, "tray"))
                    ? new[] { TestTray(1) } : Array.Empty<TaskbarTrim.Tray>(),
                    () =>
                    {
                        if (++windows == 3) File.WriteAllText(Path.Combine(folder, "refreshed"), "ok");
                        return new Window { Opacity = 0 };
                    });
                trim.RecoveryError += e => Console.WriteLine("Tray recovery: " + e);
                Check(pet.Options == Decorations.Taskbar && pet.Run(trim), "Start an approved taskbar-only companion");
                Check(!pet.Run(trim), "No duplicate companion at simultaneous sign-in");
                int code = app.Run();
                Check(code == 0 && (SystemParameters.HighContrast || windows >= 3), "Late tray, shell replacement and refresh all create a surface");
                return;
            }

            var manager = new SchemeManager(hive, folder, () => { });
            var icons = new IconManager(hive, folder);
            store.MarkCurrent();
            foreach (var name in new[] { "Desktop", "Documents", "Downloads", "Music", "Pictures", "Videos", "Taskbar" })
                Directory.CreateDirectory(Path.Combine(folder, "TestWindows", name));
            using (var pin = new ShellShortcut(Path.Combine(folder, "TestWindows", "Taskbar", "Google Chrome.lnk")))
            {
                pin.TargetPath = Path.Combine(Environment.SystemDirectory, "notepad.exe");
                pin.Save();
            }
            var w = ShowForTest(new MainWindow(manager, icons, pet, Path.Combine(folder, "view.txt"), () => { }));
            Press(w.ThemeTab);
            Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
            for (int i = 4; i < 8; i++) Press((Button)w.Parts.Children[i]);
            Press((Button)w.Swatches.Children[3]);
            Press(w.ApplyButton); WaitForWork(w);
            w.FolderDefaultCheck.IsChecked = w.BarTiles.IsChecked = w.StartTiles.IsChecked = true;
            icons.TestNotification = (_, __) =>
            {
                // Stop only this disposable test child at the first event
                // following completion of the simulated all-users operation.
                if (icons.HasFolderDefault) Environment.Exit(23);
            };
            Press(w.ConfirmApply); WaitForWork(w);
            throw new Exception("Test did not reach the simulated all-users prompt");
        }
    }

    static TaskbarTrim.Tray TestTray(int index, int height = 48, double scale = 1)
    {
        var monitor = new Rect(-15000 + index * 1600, -8000, 1440, 900);
        var work = new Rect(monitor.X, monitor.Y, monitor.Width, monitor.Height - height);
        var bar = new Rect(monitor.X, work.Bottom, monitor.Width, height);
        return new TaskbarTrim.Tray(new IntPtr(9000 + index), bar, monitor, work, scale);
    }

    static void DecorationLoginTests()
    {
        var id = Guid.NewGuid();
        string folder = ProfilePath(id);
        var store = new UpdateStore(Path.Combine(folder, "App"));
        try
        {
            using (var hive = Registry.CurrentUser.CreateSubKey(ProfileKey(id)))
            {
                using (var child = SignInStage("--interrupt-theme", id))
                {
                    Check(child.WaitForExit(60000), "Interrupted install timed out");
                    Check(child.ExitCode == 23, "Expected interruption after folder confirmation, got exit code " + child.ExitCode);
                }
                var icons = new IconManager(hive, folder);
                var manager = new SchemeManager(hive, folder, () => { });
                var color = Palette.All[3];
                int requested = 0;
                var pet = new CompanionStartup(hive, store, (_, __) => requested++);
                Check(icons.FolderDefault == color && icons.Active == color && manager.ReadState().SavedForLogin &&
                    manager.ReadState().Active == color, "User profile is committed before the machine-wide change");
                Check((int)pet.Options == 63 && pet.Active == color && pet.IconColor == color &&
                    File.ReadAllLines(Path.Combine(folder, "theme-selection.txt"))[1] == "1111" &&
                    File.ReadAllLines(Path.Combine(folder, "view.txt"))[0] == color.Key, "Sign-in settings survive immediate restart");
                Console.WriteLine("Login profile persisted before all-users confirmation.");
                pet.Refresh();
                Check(requested == 0, "A silent update must not start a stopped helper");
                pet.Resume();
                Check(requested == 1, "Opening the hub recovers a missed login");
                pet.Enable(color, Decorations.Taskbar);
                string tray = Path.Combine(folder, "tray");
                using (var child = SignInStage("--login-theme", id))
                {
                    try
                    {
                        void Await(TrimState expected)
                        {
                            Check(SpinWait.SpinUntil(() => child.HasExited || (pet.Running && pet.State == expected), 7000),
                                "Waiting for " + expected + ", current state " + pet.State + ", running " + pet.Running);
                            if (child.HasExited) throw new Exception("Sign-in process exited with code " + child.ExitCode);
                            Console.WriteLine("Login companion reached " + expected);
                        }
                        if (!SystemParameters.HighContrast)
                        {
                            Await(TrimState.WaitingForExplorer);
                            File.WriteAllText(tray, "one");
                            Await(TrimState.Visible);
                            File.Delete(tray);
                            Await(TrimState.WaitingForExplorer);
                            File.WriteAllText(tray, "two");
                            Await(TrimState.Visible);
                            Check(pet.RequestRefresh(), "Signal the existing companion, no second process");
                            // Wait for this request to be consumed before opt-out.
                            Check(SpinWait.SpinUntil(() => File.Exists(Path.Combine(folder, "refreshed")), 3000),
                                "The live helper rebuilt its taskbar on request");
                            Await(TrimState.Visible);
                        }
                        else Await(TrimState.HighContrast);
                        pet.Resume();
                        Check(requested == 2, "Reopening an active helper does not duplicate it");
                        pet.Disable();
                        Check(child.WaitForExit(7000) && child.ExitCode == 0, "Clean companion exit " +
                            (child.HasExited ? child.ExitCode.ToString() : "timed out"));
                    }
                    catch (Exception ex) { Console.WriteLine("Login stage failure: " + ex); throw; }
                    finally
                    {
                        if (!child.HasExited) { pet.Disable(); child.WaitForExit(5000); }
                    }
                }
                Check(!pet.Running && pet.Active == null, "Sign-out releases the lease");
                pet.Resume();
                Check(requested == 2, "A saved theme never silently grants sign-in permission");
                Cleanup.Restore(pet, manager, icons);
                Check(!icons.HasFolderDefault && !manager.ReadState().CanRestore && !icons.CanRestore,
                    "Exact restore remains available after simulated shutdown");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(ProfileKey(id), false);
            // Abrupt termination intentionally leaves themed folder flags.
            // Clear them only on the synthetic directories, so teardown
            // never masks a failure in the preceding sign-in assertions.
            string windows = Path.Combine(folder, "TestWindows");
            if (Directory.Exists(windows))
                foreach (string dir in Directory.GetDirectories(windows))
                    File.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.ReadOnly);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        Console.WriteLine("OK    Sign-in: abrupt exit after confirmation, fresh process, late Explorer, restart, refresh and opt-out.");
    }
}
