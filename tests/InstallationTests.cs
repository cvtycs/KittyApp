using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void InstallationTests()
    {
        string id = Guid.NewGuid().ToString("N");
        string registry = @"Software\KittyApp-Test-" + id;
        string folder = Path.GetFullPath("artifacts/Installation test " + id);
        var store = new UpdateStore(Path.Combine(folder, "App"));
        string desktop = Path.Combine(folder, "Рабочий стол"), programs = Path.Combine(folder, "Programs");
        string link = Path.Combine(desktop, "KittyApp.lnk");
        string menu = Path.Combine(programs, "KittyApp.lnk");
        string exe = store.AppPath(UpdateStore.Current);
        try
        {
            using (var testHive = Registry.CurrentUser.CreateSubKey(registry))
            {
                var legacyProfile = Directory.CreateDirectory(Path.Combine(folder, "BowCursor")).FullName;
                var currentProfile = Path.Combine(folder, "KittyApp");
                Check(SchemeManager.ProfileFolder(folder, testHive) == legacyProfile, "Legacy profile");
                Directory.CreateDirectory(currentProfile);
                using (var key = testHive.CreateSubKey(Installation.Key))
                {
                    key.SetValue("InstallLocation", Path.Combine(legacyProfile, "App"));
                    Check(SchemeManager.ProfileFolder(folder, testHive) == legacyProfile, "An empty second folder must not break sign-in");
                    key.SetValue("InstallLocation", Path.Combine(currentProfile, "App"));
                    Check(SchemeManager.ProfileFolder(folder, testHive) == currentProfile, "Current installation stays current");
                    key.SetValue("InstallLocation", Path.Combine(folder, "Other"));
                    Check(SchemeManager.ProfileFolder(folder, testHive) == currentProfile, "Never redirect to a foreign installation");
                }
                testHive.DeleteSubKey(Installation.Key);
                Directory.Delete(legacyProfile);
                Directory.Delete(currentProfile);
                var app = new Installation(store, testHive, desktop, programs);
                Check(!app.IsRegistered(out _), "No consent on a fresh install");
                using (app.Enter(false))
                using (app.Enter(false))
                {
                    store.MarkCurrent();
                    Check(store.Installed() == UpdateStore.Current, "Local install");
                    app.Register(true);
                    Check(app.IsRegistered(out bool current) && current, "Installation registration");
                    Check(File.Exists(link) && File.Exists(menu), "Missing shortcuts");
                    using (var key = testHive.OpenSubKey(Installation.Key))
                    {
                        Check((string)key.GetValue("DisplayVersion") == Releases.Display(UpdateStore.Current),
                            "Installed apps should show the same version as the hub");
                        Check((string)key.GetValue("UninstallString") == "\"" + exe + "\" --uninstall", "Uninstall path quoting");
                    }
                    ExpectFailure(() => app.Remove(() => throw new Exception("Uninstall raced another session")));
                }
                var old = new Version(1, 0, 42);
                var oldExe = Path.Combine(store.Root, old.ToString(), "BowCursor.exe");
                string path = Path.GetDirectoryName(oldExe);
                Directory.CreateDirectory(path);
                var assembly = AppDomain.CurrentDomain.DefineDynamicAssembly(
                    new AssemblyName("BowCursor") { Version = old }, AssemblyBuilderAccess.Save, path);
                assembly.DefineDynamicModule("Older", "BowCursor.exe");
                assembly.Save("BowCursor.exe");
                File.WriteAllText(Path.Combine(store.Root, "installed.txt"), old + "\n" + Releases.Digest(File.ReadAllBytes(oldExe)));
                Check(store.Installed() == null, "BowCursor 1.x must not supersede KittyApp 0.5");
                store.MarkCurrent();
                Check(store.Installed() == UpdateStore.Current, "Replace legacy version pointer");
                var unrelated = Path.Combine(path, "personal.txt");
                File.WriteAllText(unrelated, "mine");
                string foreignExe = store.AppPath(new Version(1, 0, 99));
                Directory.CreateDirectory(Path.GetDirectoryName(foreignExe));
                File.WriteAllText(foreignExe, "not a KittyApp installation");
                app.CleanVersions(UpdateStore.Current);
                Check(!File.Exists(oldExe) && File.Exists(exe) && File.Exists(unrelated) && File.Exists(foreignExe),
                    "Old version cleanup must leave user files and the current application alone");
                ExpectFailure(() => app.Remove(() => throw new IOException("Restore failed")));
                Check(app.IsRegistered(out _) && File.Exists(link) && File.Exists(exe), "Preserve install on failed restore");
                bool restored = false;
                app.Remove(() => restored = File.Exists(link) && File.Exists(exe));
                Check(restored && !app.IsRegistered(out _) && !File.Exists(link) && !File.Exists(menu)
                    && !File.Exists(exe) && File.Exists(unrelated) && File.Exists(foreignExe), "Uninstall ownership");
                Console.WriteLine("OK    Isolated installation, shortcuts, version cleanup, session lock, restore failure and uninstall.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(registry, false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
