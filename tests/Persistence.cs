using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Win32;
using BowCursor;
using static BowCursor.RegistrySnapshot;

static partial class Checks
{
    static void ExpectFailure(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is System.ComponentModel.Win32Exception) { return; }
        throw new Exception("Expected a failure");
    }

    static void Persistence()
    {
        var calls = new System.Collections.Generic.List<uint>();
        SchemeManager.ReloadWindows((action, param, data, flags) =>
        {
            Check(action == 0x57 && param == 0 && data == IntPtr.Zero, "SPI_SETCURSORS arguments");
            calls.Add(flags);
            return true;
        });
        Check(calls.SequenceEqual(new uint[] { 2 }), "Refresh should only send a change notification");
        calls.Clear();
        SchemeManager.ReloadWindows((action, param, data, flags) =>
        {
            calls.Add(flags);
            return flags == 0;
        });
        Check(calls.SequenceEqual(new uint[] { 2, 0 }), "Retry refresh without flags");
        ExpectFailure(() => SchemeManager.ReloadWindows((action, param, data, flags) => false));

        string id = Guid.NewGuid().ToString("N");
        string path = @"Software\BowCursor-Test-" + id;
        string folder = Path.GetFullPath("artifacts/test-" + id);
        try
        {
            using (var test = Registry.CurrentUser.CreateSubKey(path))
            {
                using (var cursors = test.CreateSubKey(Cursors))
                {
                    cursors.SetValue("", "Мои курсоры", RegistryValueKind.String);
                    cursors.SetValue("Arrow", @"%SystemRoot%\Cursors\aero_arrow.cur", RegistryValueKind.ExpandString);
                    cursors.SetValue("Hand", "", RegistryValueKind.String);
                    cursors.SetValue("Scheme Source", 2);
                    cursors.SetValue("GestureVisualization", 31);
                    cursors.SetValue("CursorBaseSize", 80);
                }
                using (var schemes = test.CreateSubKey(Schemes)) schemes.SetValue(Name, "old", RegistryValueKind.String);
                using (var themes = test.CreateSubKey(Themes)) themes.SetValue(ThemeOption, 1);
                byte[] original = Capture(test).Encode();
                int reloads = 0;
                bool fail = false;
                Action reload = () =>
                {
                    reloads++;
                    if (fail) { fail = false; throw new IOException("simulated failure"); }
                };
                var manager = new SchemeManager(test, folder, reload);
                var p = Palette.All.First();
                var files = CursorFiles.Pack(p);
                var corrupt = files.ToDictionary(pair => pair.Key, pair => pair.Value);
                corrupt[Role.All.Last()] = new byte[] { 1, 2 };
                ExpectFailure(() => manager.Apply(p, 32, corrupt));
                Check(reloads == 0 && !manager.ReadState().CanRestore, "Invalid pack should have no effect");
                fail = true;
                ExpectFailure(() => manager.Apply(p, 32, files));
                Check(reloads == 2 && !manager.ReadState().CanRestore && original.SequenceEqual(Capture(test).Encode()), "Failed apply must roll back");
                ExpectFailure(() => manager.Apply(p, 32, files, () => throw new IOException("Icon failure")));
                Check(!manager.ReadState().CanRestore && original.SequenceEqual(Capture(test).Encode()), "Failed icon change must roll cursors back");
                manager.Apply(p, 48, files);
                var applied = Capture(test).Encode();
                Check(original.SequenceEqual(File.ReadAllBytes(manager.BackupPath)), "Original snapshot missing");
                using (var schemes = test.OpenSubKey(Schemes))
                    Check(schemes.GetValue(Name).ToString().Split(',').SequenceEqual(Role.All.Select(r => manager.PathFor(p, r))), "Scheme order");
                using (var cursors = test.OpenSubKey(Cursors))
                {
                    Check((int)cursors.GetValue("Scheme Source") == 1, "Scheme source");
                    Check((int)cursors.GetValue("GestureVisualization") == 31, "Unexpected change");
                }
                using (var themes = test.OpenSubKey(Themes)) Check((int)themes.GetValue(ThemeOption) == 0, "Theme guard");
                manager = new SchemeManager(test, folder, reload);
                var read = manager.ReadState();
                Check(read.Active == p && read.CanRestore && read.Size == 48 && read.SavedForLogin, "Reopen");
                using (var schemes = test.OpenSubKey(Schemes, true)) schemes.DeleteValue(Name);
                Check(!manager.ReadState().SavedForLogin, "Missing named scheme went unnoticed");
                manager.Apply(p, 48, files);
                Check(manager.ReadState().SavedForLogin && original.SequenceEqual(File.ReadAllBytes(manager.BackupPath)), "Repair");
                fail = true;
                ExpectFailure(() => manager.Restore());
                Check(manager.ReadState().CanRestore && applied.SequenceEqual(Capture(test).Encode()), "Restore failure");
                var lilac = Palette.All.Last();
                manager.Apply(lilac, 64, CursorFiles.Pack(lilac));
                Check(manager.ReadState().Active == lilac && original.SequenceEqual(File.ReadAllBytes(manager.BackupPath)), "Second apply corrupted backup");
                File.WriteAllBytes(manager.BackupPath, new byte[] { 1 });
                ExpectFailure(() => manager.Restore());
                ExpectFailure(() => manager.Apply(p, 48, files));
                Check(manager.ReadState().Active == lilac, "Bad backup was used");
                File.WriteAllBytes(manager.BackupPath, original);
                manager.Restore();
                Check(!manager.ReadState().CanRestore && Capture(test).Encode().SequenceEqual(original), "Snapshot restore");
                using (var cursors = test.OpenSubKey(Cursors, true)) cursors.DeleteValue("CursorBaseSize");
                using (var schemes = test.OpenSubKey(Schemes, true)) schemes.DeleteValue(Name);
                using (var themes = test.OpenSubKey(Themes, true)) themes.DeleteValue(ThemeOption);
                original = Capture(test).Encode();
                manager.Apply(p, 32, files);
                manager.Restore();
                Check(original.SequenceEqual(Capture(test).Encode()), "Restoring absence of values");
                File.WriteAllBytes(manager.BackupPath, Capture(test, true).Encode());
                manager.Apply(p, 32, files);
                Check(manager.ReadState().SavedForLogin && manager.ReadState().Scheme == LegacyName, "Legacy scheme slot");
                manager.Restore();
                Check(original.SequenceEqual(Capture(test).Encode()), "Restored legacy backup");
                Console.WriteLine("OK    Isolated registry: install, restart of manager, second color, exact restore, missing values, corrupt backup, rollback after failed apply and restore.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    static void Export()
    {
        using (var file = File.Create("Hello-Kitty.zip"))
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            foreach (var p in Catalog.Collections[0].Variants)
            {
                var files = CursorFiles.Pack(p);
                foreach (var pair in files)
                {
                    string temp = Path.Combine("artifacts", pair.Key.FileName);
                    File.WriteAllBytes(temp, pair.Value);
                    foreach (var size in CursorFiles.Sizes)
                        using (var h = CursorFiles.Load(temp, size))
                        {
                            Check(GetIconInfo(h, out var info), "Missing icon info");
                            DeleteObject(info.Color); DeleteObject(info.Mask);
                            Check(info.X == pair.Key.HotX(size) && info.Y == pair.Key.HotY(size), "Hotspot mismatch");
                        }
                }
                CursorFiles.WritePack(zip, p.Folder, files);
            }
        }
        using (var archive = ZipFile.OpenRead("Hello-Kitty.zip")) Check(archive.Entries.Count == 102, "ZIP count");
        Console.WriteLine("OK    Export: 102 cursors, 816 images checked via Win32.");
        using (var file = File.Create("Hello-Kitty-Icons.zip"))
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            foreach (var p in Catalog.Collections[0].Variants)
                foreach (var icon in IconArt.Pack(p))
                {
                    using (var entry = zip.CreateEntry(p.Folder + icon.Key + ".ico").Open())
                        entry.Write(icon.Value, 0, icon.Value.Length);
                }
        }
        using (var zip = ZipFile.OpenRead("Hello-Kitty-Icons.zip"))
        {
            Check(zip.Entries.Count == Palette.All.Length * IconArt.Roles.Length, "ICO count");
            foreach (var entry in zip.Entries)
                using (var data = entry.Open())
                {
                    var decoder = new System.Windows.Media.Imaging.IconBitmapDecoder(data,
                        System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                    Check(decoder.Frames.Select(f => f.PixelWidth).OrderBy(x => x).SequenceEqual(IconArt.Sizes), "ICO sizes");
                }
            Console.WriteLine($"OK    Export: {zip.Entries.Count} multi-size icons.");
        }
    }
}
