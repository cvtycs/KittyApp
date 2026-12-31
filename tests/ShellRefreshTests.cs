using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void ShellRefreshTests()
    {
        string id = Guid.NewGuid().ToString("N");
        string key = @"Software\KittyApp-Test-Shell-" + id;
        string profile = Path.GetFullPath("artifacts/Shell-" + id);
        string windows = Path.Combine(profile, "TestWindows");
        string programs = Path.Combine(windows, "Programs");
        string extra = Path.Combine(programs, "KittyApp");
        string personal = Path.Combine(programs, "Visual Studio Code.lnk");
        string shared = Path.Combine(windows, "CommonPrograms", "Google Chrome.lnk");
        string settings = Path.Combine(extra, "Параметры.lnk");
        string documents = Path.Combine(windows, "Documents");
        try
        {
            Directory.CreateDirectory(programs);
            Directory.CreateDirectory(documents);
            Directory.CreateDirectory(Path.Combine(windows, "CommonPrograms"));
            using (var link = new ShellShortcut(personal))
            {
                link.TargetPath = Path.Combine(Environment.SystemDirectory, "notepad.exe");
                link.Save();
            }
            byte[] original = File.ReadAllBytes(personal);
            File.WriteAllBytes(shared, original);
            using (var hive = Registry.CurrentUser.CreateSubKey(key))
            {
                var events = new List<(ShellChange change, string path)>();
                var icons = new IconManager(hive, profile);
                bool extraWhenInvalidated = false;
                icons.TestNotification = (change, path) =>
                {
                    if (change == ShellChange.Associations) extraWhenInvalidated = Directory.Exists(extra);
                    events.Add((change, path));
                };
                void VerifyBatch()
                {
                    Check(events.Count(e => e.change == ShellChange.Associations && e.path == null) == 1 &&
                        events.Count(e => e.change == ShellChange.UpdateDirectory && e.path == null) == 1,
                        "Refresh the icon cache and virtual AppsFolder once per batch");
                    Check(events.Count(e => e.change == ShellChange.UpdateDirectory && e.path == programs) == 1 &&
                        events.Contains((ShellChange.UpdateDirectory, Path.Combine(windows, "CommonPrograms"))),
                        "Refresh personal and shared Programs directories");
                    Check(events.Count(e => e.change == ShellChange.UpdateDirectory && e.path == ShellRefresh.QuickAccess) == 1,
                        "Refresh Quick Access once per folder operation");
                    Check(events.Count(e => e.change == ShellChange.UpdateItem &&
                        e.path == "::{A8CDFF1C-4878-43BE-B5FD-F8091C1C60D0}") == 1,
                        "Refresh the Documents namespace item separately from desktop.ini");
                }

                var palette = Palette.All.First();
                var bytes = IconArt.FileBytes("pc", palette);
                icons.Apply(palette, IconArt.Roles.ToDictionary(role => role, role => bytes),
                    new HashSet<string> { "Пуск · Visual Studio Code", "Пуск / KittyApp · Параметры",
                        "Пуск / KittyApp · Google Chrome", "Папки · Документы" });
                VerifyBatch();
                Check(events.Contains((ShellChange.UpdateItem, personal)) && events.Contains((ShellChange.Create, settings))
                    && events.Contains((ShellChange.MakeDirectory, extra)) && extraWhenInvalidated &&
                    events.Contains((ShellChange.UpdateItem, documents)),
                    "Notify Start when creating a per-user shortcut");
                events.Clear();
                icons.Restore();
                VerifyBatch();
                Check(events.Contains((ShellChange.UpdateItem, personal)) && events.Contains((ShellChange.Delete, settings))
                    && events.Contains((ShellChange.RemoveDirectory, extra)) && !extraWhenInvalidated
                    && events.Contains((ShellChange.UpdateItem, shared)) && events.Contains((ShellChange.UpdateItem, documents))
                    && !events.Contains((ShellChange.UpdateDirectory, extra)),
                    "Notify deletion before refreshing the cache, after removing obsolete shortcuts");
                events.Clear();
                icons.RefreshIcons();
                VerifyBatch();
                Check(events.Contains((ShellChange.UpdateItem, personal)) &&
                    events.Contains((ShellChange.UpdateItem, shared)) && File.ReadAllBytes(shared).SequenceEqual(original) &&
                    events.All(e => e.change == ShellChange.Associations || e.change == ShellChange.UpdateItem ||
                        e.change == ShellChange.UpdateDirectory) && File.ReadAllBytes(personal).SequenceEqual(original)
                    && !Directory.Exists(extra) && !icons.CanRestore,
                    "Refresh without a backup must leave shortcuts and their original bytes untouched");
                Console.WriteLine("OK    Shell notifications for apply, restore and manual refresh without a journal.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(key, false);
            if (Directory.Exists(profile)) Directory.Delete(profile, true);
        }
    }
}
