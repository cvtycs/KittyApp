using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void CleanupTests()
    {
        string id = Guid.NewGuid().ToString("N");
        string registry = @"Software\KittyApp-Test-Cleanup-" + id;
        string folder = Path.GetFullPath("artifacts/Cleanup-" + id);
        string desktop = Path.Combine(folder, "Desktop");
        var store = new UpdateStore(Path.Combine(folder, "App"));
        try
        {
            using (var hive = Registry.CurrentUser.CreateSubKey(registry))
            {
                var app = new Installation(store, hive, desktop);
                app.BeginSession();
                try
                {
                    store.MarkCurrent();
                    app.Register(true);
                    store.Enabled = false;
                    store.MarkChecked();

                    var companion = new CompanionStartup(hive, store, (_, __) => { });
                    var cursors = new SchemeManager(hive, folder, () => { });
                    var icons = new IconManager(hive, folder);
                    var palette = Palette.All.First();
                    var data = new[] { "favorites.txt", "view.txt", "theme-selection.txt",
                        "view.txt." + id + ".tmp", store.AppPath(UpdateStore.Current) + "." + id + ".download" }
                        .Select(s => Path.Combine(folder, s)).ToArray();
                    foreach (string path in data) File.WriteAllText(path, "example");
                    var mine = Path.Combine(folder, "view.txt.other.tmp");
                    File.WriteAllText(mine, "keep");
                    var cursor = cursors.PathFor(palette, Role.All.First());
                    var other = Path.Combine(Path.GetDirectoryName(cursor), "my-own.cur");
                    Directory.CreateDirectory(Path.GetDirectoryName(cursor));
                    File.WriteAllText(other, "keep");
                    var obsolete = Catalog.RetiredKeys.SelectMany(key => new[] {
                        Path.Combine(folder, "Themes", key, "Arrow.cur"),
                        Path.Combine(folder, "Icons", key, "folder.ico")
                    }).ToArray();
                    foreach (string path in obsolete)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        File.WriteAllText(path, "old art");
                    }
                    void Clear() => app.Reset(() => Cleanup.Restore(companion, cursors, icons));

                    using (app.Enter(false)) ExpectFailure(Clear);
                    using (store.TryLock()) ExpectFailure(Clear);
                    File.WriteAllText(cursors.BackupPath, "broken");
                    ExpectFailure(Clear);
                    Check(data.All(File.Exists) && File.Exists(cursors.BackupPath),
                        "Busy or failed reset must preserve settings and backup");
                    File.Delete(cursors.BackupPath);

                    using (var key = hive.CreateSubKey(RegistrySnapshot.Cursors))
                    {
                        key.SetValue("Arrow", cursor);
                        ExpectFailure(Clear);
                        Check(data.All(File.Exists), "Must not delete cursor files in use without a backup");
                        key.SetValue("Arrow", "my-original.cur");
                    }
                    var before = RegistrySnapshot.Capture(hive).Encode();
                    cursors.Apply(palette, 48, CursorFiles.Pack(palette));
                    var ico = IconArt.FileBytes("pc", palette);
                    icons.Apply(palette, IconArt.Roles.ToDictionary(role => role, role => ico));
                    companion.Enable(palette, Decorations.Explorer);
                    var iconBackup = Path.Combine(folder, "Icons", "original.bak");
                    var journal = File.ReadAllBytes(iconBackup);
                    int refreshed = 0;
                    icons.TestNotification = (change, path) =>
                    {
                        if (change == ShellChange.UpdateDirectory && path == null) refreshed++;
                    };
                    File.Delete(iconBackup);
                    ExpectFailure(Clear);
                    Check(refreshed == 0 && data.All(File.Exists) && icons.UsesOurFiles() && cursors.ReadState().CanRestore &&
                        companion.Active == palette, "Missing icon journal must stop cleanup before removing anything");
                    File.WriteAllBytes(iconBackup, journal);
                    icons.SetFolderDefault(palette);
                    Check(icons.HasFolderDefault && icons.FolderDefault == palette, "Prepare a machine folder theme in the isolated hive");
                    Clear();
                    Check(!icons.HasFolderDefault && icons.FolderDefault == null, "Cleanup restores ordinary folder icons");
                    Check(!obsolete.Any(File.Exists), "Cleanup removes old cursor and icon files after restore");
                    Check(refreshed == 1 && !data.Any(File.Exists) && !File.Exists(cursor) && !Directory.Exists(Path.Combine(folder, "Icons"))
                        && !cursors.ReadState().CanRestore && !icons.CanRestore && companion.Active == null,
                        "Reset must remove saved data and decorations");
                    Check(before.SequenceEqual(RegistrySnapshot.Capture(hive).Encode()) && !icons.UsesOurFiles(),
                        "Restore cursor and icon settings before removing files");
                    Check(!store.Enabled && !store.LastCheck.HasValue && store.Installed() == UpdateStore.Current &&
                        app.IsRegistered(out bool current) && current && File.Exists(Path.Combine(desktop, "KittyApp.lnk")),
                        "Reset must preserve installed version, shortcuts and update preference");
                    Clear();
                    Check(refreshed == 2, "Repeat cleanup after 0.5.1 must refresh Start even after the journal is gone");
                    Check(File.Exists(mine) && File.Exists(other), "Reset must leave unrelated files alone");
                    ExpectFailure(() => app.Remove(() => throw new Exception("Reset lost the hub session lock")));
                }
                finally { app.EndSession(); }
                app.Remove(() => { });
                Console.WriteLine("OK    Cleanup, restore, ownership, failure recovery and session locks.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(registry, false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
