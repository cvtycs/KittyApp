using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void CompanionStartupTests()
    {
        string id = Guid.NewGuid().ToString("N");
        string registry = @"Software\KittyApp-Test-" + id;
        string folder = Path.GetFullPath("artifacts/Companion test " + id);
        var store = new UpdateStore(Path.Combine(folder, "App"));
        try
        {
            using (var testHive = Registry.CurrentUser.CreateSubKey(registry))
            {
                int starts = 0;
                string path = null, args = null;
                var pet = new CompanionStartup(testHive, store, (file, command) =>
                {
                    starts++;
                    path = file;
                    args = command;
                });
                store.MarkCurrent();
                pet.Refresh();
                Check(pet.Active == null && pet.Options == Decorations.None && !pet.Run(), "Companion requires consent");
                var p = Palette.All[0];
                var options = Decorations.Explorer | Decorations.Taskbar;
                pet.Enable(p, options);
                Check(starts == 1 && path == store.AppPath(UpdateStore.Current) && args == "--companion " + p.Key + " 9",
                    "Companion must launch only the installed executable with selected options");
                Check(pet.Active == p && pet.Options == options, "Companion preferences");
                using (var lease = pet.TryEnter())
                {
                    Check(lease != null && pet.TryEnter() == null, "A single companion instance");
                    pet.Enable(Palette.All[1], Decorations.Settings);
                    Check(starts == 1 && pet.Active == Palette.All[1] && pet.Options == Decorations.Settings, "Live change");
                }
                pet.SetIcons(Palette.All[2], Decorations.Icons);
                Check(pet.Active == Palette.All[1] && pet.IconColor == Palette.All[2] &&
                    pet.Options == (Decorations.Settings | Decorations.Icons), "Preserve window color for independent icons");
                pet.SetIcons(null, Decorations.None);
                Check(pet.Active == Palette.All[1] && pet.IconColor == null &&
                    pet.Options == Decorations.Settings, "Icon restore leaves window frame active");
                int beforeUpdate = starts;
                using (var startup = testHive.OpenSubKey(CompanionStartup.RunKey, true))
                {
                    string current = "\"" + path + "\" --companion " + p.Key + " 4";
                    startup.SetValue("KittyApp", current.Replace(path, store.AppPath(new Version(0, 0, 1))));
                    pet.Refresh();
                    Check((string)startup.GetValue("KittyApp") == current && pet.Options == Decorations.Store,
                        "A new release retargets the existing startup entry");
                    Check(starts == beforeUpdate, "Do not start a stopped helper on update");
                    startup.SetValue("KittyApp", current.Replace(path, store.AppPath(new Version(0, 0, 1))));
                    using (var running = pet.TryEnter())
                    {
                        var oldHelper = Task.Run(() =>
                        {
                            if (SpinWait.SpinUntil(() => pet.Active == null, 2500)) running.Set();
                        });
                        pet.Refresh();
                        oldHelper.GetAwaiter().GetResult();
                    }
                    Check(starts == beforeUpdate + 1 && path == store.AppPath(UpdateStore.Current) && pet.Active == p &&
                        pet.Options == Decorations.Store, "Running decorations switch version and keep selections");
                    var fail = new CompanionStartup(testHive, store, (file, command) => throw new IOException("Launch failed"));
                    ExpectFailure(() => fail.Enable(Palette.All[2], options));
                    Check(pet.Active == p && pet.Options == Decorations.Store, "Failed launch restored the previous settings");
                    pet.Disable();
                    Check(pet.Active == null && startup.GetValue("KittyApp") == null, "Restore removes startup entry");
                    string legacy = "\"" + store.AppPath(new Version(0, 5, 2)) + "\" --companion " + p.Key + " ";
                    string next = "\"" + path + "\" --companion " + p.Key + " ";
                    var accent = Palette.All[2];
                    var previouslyStarted = starts;
                    foreach (int retired in new[] { 32, 64, 96 })
                    {
                        startup.SetValue("KittyApp", legacy + retired + " " + accent.Key);
                        pet.Refresh();
                        Check(pet.Active == null && startup.GetValue("KittyApp") == null && starts == previouslyStarted,
                            "Retired overlays must not restart at login");
                    }
                    startup.SetValue("KittyApp", legacy + "104 " + accent.Key);
                    pet.Refresh();
                    Check((string)startup.GetValue("KittyApp") == next + "8" && pet.IconColor == null,
                        "Migrate lace without the old taskbar layer or leftover icon palette");
                    startup.SetValue("KittyApp", legacy + "127 " + accent.Key);
                    using (var running = pet.TryEnter())
                    {
                        var oldHelper = Task.Run(() =>
                        {
                            if (SpinWait.SpinUntil(() => pet.Active == null, 2500)) running.Set();
                        });
                        pet.Refresh();
                        oldHelper.GetAwaiter().GetResult();
                    }
                    Check(starts == previouslyStarted + 1 && (string)startup.GetValue("KittyApp") == next + "31 " + accent.Key &&
                        pet.IconColor == accent && pet.Active == p && (int)pet.Options == 31, "Migrate a running 0.5.2 helper");
                    pet.Enable(p, Decorations.TaskIcons, accent);
                    pet.Refresh();
                    Check(pet.Options == Decorations.TaskIcons && pet.IconColor == accent, "Keep new taskbar opt-in");
                    pet.Disable();
                    foreach (string foreign in new[] { "other.exe", current + " extra", current + "0", current.Replace(path, "D:\\Other.exe"),
                        legacy + "64", legacy + "64 unknown", legacy + "128 " + p.Key, next + "64 " + p.Key })
                    {
                        startup.SetValue("KittyApp", foreign);
                        Check(pet.Active == null && pet.Options == Decorations.None, "Foreign command");
                        ExpectFailure(() => pet.Enable(p, options));
                        pet.Refresh();
                        pet.Disable();
                        Check((string)startup.GetValue("KittyApp") == foreign, "Do not replace unrelated startup entries");
                    }
                }
                Console.WriteLine("OK    Companion: opt-in, palette, decorations, single instance, update, rollback and opt-out.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(registry, false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
