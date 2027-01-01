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
                Check(starts == 1 && path == store.AppPath(UpdateStore.Current) && args == "--companion v2 " + p.Key + " 9",
                    "Companion must launch only the installed executable with selected options");
                Check(pet.Active == p && pet.Options == options, "Companion preferences");
                using (var approval = testHive.CreateSubKey(CompanionStartup.ApprovalKey))
                using (var policy = testHive.CreateSubKey(CompanionStartup.PolicyKey))
                {
                    foreach (var tag in new byte[] { 3, 7, 42 })
                    {
                        var data = new byte[12];
                        data[0] = tag;
                        approval.SetValue("KittyApp", data);
                        Check(pet.Permission == (tag == 42 ? CompanionStartup.Approval.Unknown : CompanionStartup.Approval.Disabled),
                            "Detect disabled and unknown Startup Apps states");
                        pet.Resume();
                        pet.Enable(p, options);
                        Check(starts == 1 && ((byte[])approval.GetValue("KittyApp"))[0] == tag &&
                            pet.Options == options, "Never bypass or overwrite the Windows startup choice");
                    }
                    approval.DeleteValue("KittyApp");
                    foreach (byte tag in new byte[] { 2, 6 })
                    {
                        var data = new byte[12];
                        data[0] = tag;
                        approval.SetValue("KittyApp", data);
                        Check(pet.Permission == CompanionStartup.Approval.Allowed, "Recognize enabled Windows startup records");
                    }
                    approval.DeleteValue("KittyApp");
                    policy.SetValue("DisableCurrentUserRun", 1);
                    pet.Resume();
                    Check(starts == 1 && pet.Permission == CompanionStartup.Approval.Policy && !pet.Run(),
                        "Respect Windows logon policy");
                    policy.DeleteValue("DisableCurrentUserRun");
                }
                using (var lease = pet.TryEnter())
                {
                    Check(lease != null && pet.TryEnter() == null, "A single companion instance");
                    pet.Resume();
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
                    string current = "\"" + path + "\" --companion v2 " + p.Key + " 4";
                    foreach (var color in Palette.All)
                    {
                        for (int mask = 1; mask <= 63; mask++)
                        {
                            bool hasIcons = ((Decorations)mask & Decorations.Icons) != 0;
                            string command = "\"" + path + "\" --companion v2 " + color.Key + " " + mask +
                                (hasIcons ? " " + p.Key : "");
                            startup.SetValue("KittyApp", command);
                            var parsed = pet.Selection();
                            Check(parsed.Color == color && parsed.Options == (Decorations)mask &&
                                parsed.Icons == (hasIcons ? p : null), "Round-trip every combination of decorations for " + color.Key);
                        }
                    }
                    startup.SetValue("KittyApp", current.Replace(path, store.AppPath(new Version(0, 6, 1))).Replace(" v2 ", " "));
                    pet.Refresh();
                    Check((string)startup.GetValue("KittyApp") == current && pet.Options == Decorations.Store,
                        "A new release retargets the existing startup entry");
                    Check(starts == beforeUpdate, "Do not start a stopped helper on update");
                    startup.SetValue("KittyApp", current.Replace(path, store.AppPath(new Version(0, 6, 1))).Replace(" v2 ", " "));
                    using (var running = pet.TryEnter())
                    {
                        var oldHelper = Task.Run(() =>
                        {
                            if (SpinWait.SpinUntil(() =>
                            {
                                string value = (string)startup.GetValue("KittyApp");
                                Check(value != null, "Upgrade must never unregister the sign-in choice");
                                return value.Contains("--companion v2 ");
                            }, 2500)) running.Set();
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
                    string next = "\"" + path + "\" --companion v2 " + p.Key + " ";
                    var accent = Palette.All[2];
                    var previouslyStarted = starts;
                    string prior = "\"" + store.AppPath(new Version(0, 7, 11)) + "\" --companion v2 ";
                    foreach (var key in Catalog.RetiredKeys)
                    {
                        startup.SetValue("KittyApp", prior + key + " 63 " + key);
                        pet.Refresh();
                        Check(startup.GetValue("KittyApp") == null && pet.Active == null, "Remove retired startup art " + key);
                        startup.SetValue("KittyApp", prior + key + " 63 " + p.Key);
                        pet.Refresh();
                        Check((string)startup.GetValue("KittyApp") == next + "48 " + p.Key,
                            "Keep independent icon selection when decoration is retired");
                        startup.SetValue("KittyApp", prior + p.Key + " 63 " + key);
                        pet.Refresh();
                        Check((string)startup.GetValue("KittyApp") == next + "15",
                            "Keep active window and taskbar decorations when icon set is retired");
                    }
                    Check(starts == previouslyStarted, "Migrating retired keys must not launch a stopped helper");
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
                            if (SpinWait.SpinUntil(() =>
                            {
                                string value = (string)startup.GetValue("KittyApp");
                                Check(value != null, "Upgrade must never unregister the sign-in choice");
                                return value.Contains("--companion v2 ");
                            }, 2500)) running.Set();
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
                        current.Replace(" v2 ", " v3 "), current.Replace(" v2 ", " "), current.Replace(p.Key, "unknown"),
                        legacy + "64", legacy + "64 unknown", legacy + "128 " + p.Key, next + "64 " + p.Key })
                    {
                        startup.SetValue("KittyApp", foreign);
                        Check(pet.Active == null && pet.Options == Decorations.None, "Foreign command");
                        ExpectFailure(() => pet.Enable(p, options));
                        int before = starts;
                        pet.Resume();
                        pet.Refresh();
                        pet.Disable();
                        Check((string)startup.GetValue("KittyApp") == foreign && before == starts, "Do not run or replace unrelated entries");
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
