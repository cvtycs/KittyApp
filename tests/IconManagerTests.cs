using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void IconManagement()
    {
        string id = Guid.NewGuid().ToString("N");
        string path = @"Software\KittyApp-Test-Icons-" + id;
        string folder = Path.GetFullPath("artifacts/test-icons-" + id);
        string simulation = Path.Combine(folder, "TestWindows");
        string Link(string location, string name, string program = null, string arguments = "example.txt")
        {
            string target = Path.Combine(simulation, location, name + ".lnk");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            using (var link = new ShellShortcut(target))
            {
                link.TargetPath = program ?? Path.Combine(Environment.SystemDirectory, "notepad.exe");
                link.Arguments = arguments;
                link.Description = "Проверка";
                link.Save();
                return target;
            }
        }
        try
        {
            using (var test = Registry.CurrentUser.CreateSubKey(path))
            {
                const string classes = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID";
                const string pc = classes + @"\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon";
                using (var key = test.CreateSubKey(pc)) key.SetValue("", "%WINDIR%\\pc.ico,0", RegistryValueKind.ExpandString);
                var manager = new IconManager(test, folder);
                string programs = Path.Combine(simulation, "Programs");
                var links = new[] { Link("Desktop", "Visual Studio Code"), Link("Taskbar", "Google Chrome"), Link("Programs", "Microsoft Edge") };
                var originals = links.Select(File.ReadAllBytes).ToArray();
                string common = Link("CommonPrograms", "Google Chrome");
                var shared = File.ReadAllBytes(common);
                string extra = Path.Combine(programs, "KittyApp", "Google Chrome.lnk");
                string custom = Link(Path.Combine("Programs", "KittyApp"), "Параметры");
                var previousCustom = File.ReadAllBytes(custom);
                string doc = Directory.CreateDirectory(Path.Combine(simulation, "Documents")).FullName;
                File.SetAttributes(doc, File.GetAttributes(doc) | FileAttributes.ReadOnly);
                string ini = Path.Combine(doc, "desktop.ini");
                File.WriteAllText(ini, "\r\n[.ShellClassInfo]\r\nIconResource=user.ico,0\r\nInfoTip=Тест\r\n" +
                    "IconFile=%SystemRoot%\\system32\\shell32.dll\r\nIconIndex=-235\r\n[ViewState]\r\nMode=1\r\n", Encoding.Unicode);
                File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
                var desktop = File.ReadAllBytes(ini);
                var inventory = manager.DescribeTargets();
                Check(inventory.Any(t => t.Contains("Документы")), "Folder inventory");
                Check(inventory.Any(manager.NeedsOptIn) && inventory.Where(manager.NeedsOptIn).All(t => t.StartsWith("Пуск / KittyApp")),
                    "Creating Start menu copies requires an explicit selection");
                var palette = Palette.All.First();
                var icon = IconArt.FileBytes("pc", palette);
                var pack = IconArt.Roles.ToDictionary(role => role, role => icon);
                string newcomer = Link("Desktop", "New");
                ExpectFailure(() => manager.Apply(palette, pack));
                Check(!manager.CanRestore, "Refuse to change an unconfirmed target");
                File.Delete(newcomer);
                manager.Apply(palette, pack);
                Check(manager.Active == palette && manager.CanRestore, "Icon state after install");
                Check(manager.AppliedGroups == IconManager.Group.All && manager.UsesOurFiles(), "Recover applied groups from journal");
                Check(links.All(s => File.Exists(s)) && !File.ReadAllBytes(links[0]).SequenceEqual(originals[0]), "Shortcut changed");
                using (var link = new ShellShortcut(links[0]))
                    Check(link.Arguments == "example.txt" && link.IconLocation.EndsWith("vscode.ico,0") &&
                        Path.GetFileName(link.TargetPath).Equals("notepad.exe", StringComparison.OrdinalIgnoreCase), "Preserve shortcut metadata");
                var docLines = File.ReadAllLines(ini);
                string docIcon = Path.Combine(folder, "Icons", palette.Key, "documents.ico");
                Check(docLines.Contains("IconResource=" + docIcon + ",0") && docLines.Contains("IconFile=" + docIcon) &&
                    docLines.Contains("IconIndex=0") && docLines.Contains("InfoTip=Тест") && docLines.Contains("Mode=1") &&
                    !docLines.Any(line => line.Contains("shell32.dll") || line.Contains("-235")), "Consistent folder icon keys and metadata");
                Check(File.Exists(extra) && File.ReadAllBytes(common).SequenceEqual(shared), "Public shortcut never edited");
                string edited = Path.Combine(programs, "KittyApp", "Центр обновления Windows.lnk");
                File.WriteAllBytes(edited, previousCustom);
                var previous = File.ReadAllBytes(Path.Combine(folder, "Icons", "original.bak"));
                File.WriteAllText(Path.Combine(folder, "Icons", "original.bak"), "bad");
                Check(manager.Active == null && manager.AppliedGroups == 0, "Invalidate cached icon status on corruption");
                ExpectFailure(() => manager.Restore());
                File.WriteAllBytes(Path.Combine(folder, "Icons", "original.bak"), previous);
                manager = new IconManager(test, folder);
                manager.Apply(Palette.All.Last(), pack);
                Check(manager.Active == Palette.All.Last(), "Recolor icons");
                File.Delete(common);
                var attrs = File.GetAttributes(links[0]);
                File.SetAttributes(links[0], attrs | FileAttributes.ReadOnly);
                try
                {
                    ExpectFailure(() => manager.Restore());
                    Check(manager.CanRestore, "Read-only link must keep backup");
                }
                finally { File.SetAttributes(links[0], attrs); }
                manager.Restore();
                Check(!manager.CanRestore && manager.Active == null && !File.Exists(extra), "Removed added links on restore");
                Check(File.ReadAllBytes(custom).SequenceEqual(previousCustom) && File.ReadAllBytes(edited).SequenceEqual(previousCustom),
                    "Preserved user links and replacements");
                Check(links.Select((s, i) => File.ReadAllBytes(s).SequenceEqual(originals[i])).All(b => b), "Original shortcut bytes");
                Check(File.ReadAllBytes(ini).SequenceEqual(desktop), "Restored desktop.ini");
                using (var key = test.OpenSubKey(pc))
                    Check((string)key.GetValue("", null, RegistryValueOptions.DoNotExpandEnvironmentNames) == "%WINDIR%\\pc.ico,0"
                        && key.GetValueKind("") == RegistryValueKind.ExpandString, "Restored original icon type and value");
                using (var key = test.OpenSubKey(classes)) Check(key.SubKeyCount == 1, "Removed only added keys");
                Check(!manager.UsesOurFiles() && manager.AppliedGroups == 0, "No references after restore");

                // Simulate the Windows Installer flag without invoking an installer.
                string msiLink = Link("Desktop", "Installer entry");
                var advertised = File.ReadAllBytes(msiLink);
                advertised[21] |= 0x10;
                File.WriteAllBytes(msiLink, advertised);
                // A locked or advertised shortcut should not cancel unrelated selections.
                var selected = new HashSet<string>(manager.DescribeTargets(IconManager.Group.Shortcuts)
                    .Where(label => label.Contains("Visual Studio Code") || label.Contains("Microsoft Edge") || label.Contains("Installer entry")));
                using (File.Open(links[2], FileMode.Open, FileAccess.Read, FileShare.None))
                    Check(manager.ApplySelected(palette, selected) == 1, "Skip an unavailable shortcut during preparation");
                Check(selected.Count == 3 && File.ReadAllBytes(msiLink).SequenceEqual(advertised), "Leave installer shortcuts intact");
                string ico = Path.Combine(folder, "Icons", palette.Key, "vscode.ico");
                Check(File.Exists(ico) && Directory.GetFiles(Path.GetDirectoryName(ico), "*.ico").Length == 1,
                    "Only render and persist the selected icon");
                manager = new IconManager(test, folder);
                Check(manager.Active == palette && manager.AppliedGroups == IconManager.Group.Shortcuts && manager.UsesOurFiles(),
                    "Persist a selective application across restarts");
                string moved = Path.Combine(simulation, "Desktop", "Renamed.lnk");
                File.Move(links[0], moved);
                File.SetAttributes(moved, attrs | FileAttributes.ReadOnly);
                try
                {
                    ExpectFailure(() => manager.Restore());
                    Check(manager.CanRestore && manager.UsesOurFiles() && File.Exists(ico),
                        "A moved, read-only shortcut must retain its icon and recovery copy");
                }
                finally { File.SetAttributes(moved, attrs); }
                File.Move(moved, links[0]);
                manager.Restore();
                Check(!manager.UsesOurFiles() && !File.Exists(ico) && File.ReadAllBytes(links[0]).SequenceEqual(originals[0]),
                    "Restore the original shortcut after moving it back");
                PinnedFolderIcons(test, folder, simulation, palette, pack);
                KnownFolderIcons(test, folder, simulation, palette, pack);
                var nested = Link(@"Desktop\Games\Online", "Play", @"C:\Games\RobloxPlayerBeta.exe", "");
                var duplicate = Link(@"Desktop\Games", "Play", @"C:\Games\WinRAR.exe", "");
                var customStart = Link("Programs", "My IDE", @"C:\Editor\devenv.exe", "");
                var beforeNested = File.ReadAllBytes(nested);
                var untouched = File.ReadAllBytes(duplicate);
                var initialStart = File.ReadAllBytes(customStart);
                var choices = manager.DescribeTargets();
                var games = choices.Single(s => s.EndsWith(@"Desktop\Games"));
                var play = choices.Single(s => s.EndsWith(@"Games\Online\Play"));
                Check(manager.NeedsOptIn(games) && manager.NeedsOptIn(play) &&
                    choices.Any(s => s.EndsWith(@"Games\Play")), "Nested labels and optional desktop folders");
                var gamesIni = Path.Combine(simulation, @"Desktop\Games\desktop.ini");
                Check(manager.ApplySelected(palette, new HashSet<string> { games, play, "Пуск · My IDE" }) == 3 &&
                    File.Exists(gamesIni) && untouched.SequenceEqual(File.ReadAllBytes(duplicate)), "Only selected nested links");
                using (var game = new ShellShortcut(nested))
                using (var ide = new ShellShortcut(customStart))
                    Check(game.IconLocation.EndsWith("roblox.ico,0") && ide.IconLocation.EndsWith("visualstudio.ico,0"),
                        "Renamed desktop and Start targets");
                new IconManager(test, folder).Restore();
                Check(!File.Exists(gamesIni) && beforeNested.SequenceEqual(File.ReadAllBytes(nested)) &&
                    initialStart.SequenceEqual(File.ReadAllBytes(customStart)), "Restore nested selection after restart");
                var renamedPin = Link("Taskbar", "My custom pin");
                var originalPin = File.ReadAllBytes(renamedPin);
                string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                const string args = "\"shell:AppsFolder\\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App\"";
                var storePin = Link("Taskbar", "My packaged app", explorer, args);
                var originalStorePin = File.ReadAllBytes(storePin);
                var folderPin = Link("Taskbar", "My folder", explorer, @"C:\Sample\Chrome");
                var pinLabels = manager.DescribeTargets(0, includeTaskbar: true);
                Check(pinLabels.Length == 4 && pinLabels.All(label => label.StartsWith("Панель задач · ")),
                    "Taskbar-only selection omits other shortcuts");
                var events = new List<(ShellChange change, string file)>();
                manager.TestNotification = (change, file) => events.Add((change, file));
                var unselected = Link("Desktop", "Unrelated change");
                var unrelated = File.ReadAllBytes(unselected);
                File.Delete(renamedPin);
                ExpectFailure(() => manager.Apply(palette, pack, new HashSet<string>(pinLabels)));
                Check(!manager.CanRestore, "A removed confirmed pin must block the batch");
                File.WriteAllBytes(renamedPin, originalPin);
                manager.Apply(palette, pack, new HashSet<string>(pinLabels));
                Check(unrelated.SequenceEqual(File.ReadAllBytes(unselected)), "An unrelated new shortcut cannot block or join a taskbar selection");
                File.Delete(unselected);
                using (var pin = new ShellShortcut(renamedPin))
                    Check(pin.IconLocation.EndsWith("notepad.ico,0") && pin.Arguments == "example.txt",
                        "A renamed pin keeps its target and gets the correct app artwork");
                string calculator = Path.Combine(folder, "Icons", palette.Key, "calculator.ico");
                using (var pin = new ShellShortcut(storePin))
                    Check(pin.IconLocation == calculator + ",0" && pin.Arguments == args &&
                        string.Equals(pin.TargetPath, explorer, StringComparison.OrdinalIgnoreCase),
                        "A renamed AppsFolder pin preserves its quoted identity and gets the packaged app artwork");
                using (var pin = new ShellShortcut(folderPin))
                    Check(pin.IconLocation.EndsWith("app.ico,0"), "Explorer folder arguments are not app identities");
                Check(events.Count(e => e == (ShellChange.UpdateItem, storePin)) == 1, "Notify a changed pin only once");
                events.Clear();
                var themed = File.ReadAllBytes(storePin);
                File.Delete(calculator);
                manager.Apply(palette, pack, new HashSet<string> { "Панель задач · My packaged app" });
                Check(File.Exists(calculator) && File.ReadAllBytes(storePin).SequenceEqual(themed) &&
                    events.Where(e => e.change == ShellChange.UpdateItem).Select(e => e.file).SequenceEqual(new[] { storePin }) &&
                    events.Contains((ShellChange.UpdateDirectory, Path.GetDirectoryName(storePin))),
                    "Reapply refreshes the selected pin and its directory without rewriting the shortcut");
                manager.Restore();
                Check(originalPin.SequenceEqual(File.ReadAllBytes(renamedPin)), "Renamed pin restored byte for byte");
                Check(originalStorePin.SequenceEqual(File.ReadAllBytes(storePin)), "Reapplied AppsFolder pin restored byte for byte");

                const string implicitPins = "ImplicitAppShortcuts";
                var ordinary = Link("Taskbar", "Microsoft Edge");
                var first = Link(Path.Combine(implicitPins, "001"), "Microsoft Edge");
                var second = Link(Path.Combine(implicitPins, "002"), "Microsoft Edge");
                var steam = Link(Path.Combine(implicitPins, "003"), "Steam");
                Link(implicitPins, "Loose file");
                Link(Path.Combine(implicitPins, "003", "Nested"), "Nested file");
                var edgeFiles = new[] { ordinary, first, second };
                var edgeBytes = edgeFiles.Select(File.ReadAllBytes).ToArray();
                var allPins = manager.DescribeTargets(0, includeTaskbar: true);
                var edgeLabels = allPins.Where(label => label.StartsWith("Панель задач · Microsoft Edge")).ToArray();
                Check(edgeLabels.Length == 3 && edgeLabels.Contains("Панель задач · Microsoft Edge") &&
                    !allPins.Any(label => label.Contains("Loose file") || label.Contains("Nested file")),
                    "Offer distinct regular and implicit taskbar links at exactly one level");
                string firstLabel = edgeLabels.Single(label => label.EndsWith("(дополнительный ярлык)"));
                manager.Apply(palette, pack, new HashSet<string> { firstLabel });
                using (var pin = new ShellShortcut(first))
                    Check(pin.IconLocation.EndsWith("edge.ico,0") && edgeBytes[0].SequenceEqual(File.ReadAllBytes(ordinary)) &&
                        edgeBytes[2].SequenceEqual(File.ReadAllBytes(second)), "Only the selected implicit link changes");
                var flags = File.GetAttributes(first);
                File.SetAttributes(first, flags | FileAttributes.ReadOnly);
                try { Check(manager.UsesOurFiles(), "Cleanup must see read-only implicit icon references"); }
                finally { File.SetAttributes(first, flags); }
                manager.Restore();
                Check(edgeBytes[1].SequenceEqual(File.ReadAllBytes(first)) && !manager.UsesOurFiles(),
                    "Restore the original implicit shortcut byte for byte");
                manager.Apply(palette, pack, new HashSet<string> { allPins.Single(label => label.StartsWith("Панель задач · Steam")) });
                using (var pin = new ShellShortcut(steam)) Check(pin.IconLocation.EndsWith("steam.ico,0"), "Implicit Steam role");
                File.Delete(steam);
                manager.Restore();
                Check(!File.Exists(steam), "Do not recreate an implicit shortcut removed by Windows");
                Console.WriteLine("OK    Icons: isolated registry, shortcuts, folder, recolor, corruption, exact restore.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
            if (Directory.Exists(simulation))
                foreach (string dir in Directory.GetDirectories(simulation, "*", SearchOption.AllDirectories))
                    File.SetAttributes(dir, FileAttributes.Directory);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    static void PinnedFolderIcons(RegistryKey test, string folder, string simulation, Palette palette, Dictionary<string, byte[]> pack)
    {
        string Create(string name) => Directory.CreateDirectory(Path.Combine(simulation, name)).FullName;
        var plain = Create(@"Desktop\Example\assets");
        var custom = Create(@"Desktop\Example\content");
        var other = Create(@"Desktop\Example\other");
        string config = Path.Combine(custom, "desktop.ini");
        string added = Path.Combine(plain, "desktop.ini");
        File.WriteAllText(config, "[ViewState]\r\nFolderType=Generic\r\n", Encoding.UTF8);
        var bytes = File.ReadAllBytes(config);
        var flags = File.GetAttributes(plain);
        var iniFlags = File.GetAttributes(config);
        var pins = new[] { plain, custom, plain, Create("Documents"), Create(@"AppData\Private"), folder, @"\\remote\share" };
        var manager = new IconManager(test, folder, pinned: pins, frequent: new[] { plain, other, folder, pins[4], pins[6] });
        var labels = manager.DescribeTargets(IconManager.Group.Folders);
        var optional = labels.Single(s => s.StartsWith("Частые папки"));
        Check(manager.NeedsOptIn(optional) && optional.EndsWith(other), "Frequent folders are opt-in and deduplicated against pins");
        var selected = new HashSet<string>(labels.Where(s => s.StartsWith("Быстрый доступ")));
        Check(selected.Count == 2 && manager.Apply(palette, pack, selected) == 2, "Only eligible, pinned personal folders");
        Check(!File.Exists(Path.Combine(other, "desktop.ini")) && File.GetAttributes(plain).HasFlag(FileAttributes.ReadOnly)
            && File.GetAttributes(added).HasFlag(FileAttributes.Hidden | FileAttributes.System)
            && File.ReadAllBytes(added).Take(2).SequenceEqual(Encoding.Unicode.GetPreamble())
            && File.ReadAllText(added).Contains("folder.ico,0") && File.ReadAllText(config).Contains("FolderType=Generic"),
            "Shell attributes, Unicode and existing sections");
        var reopened = new IconManager(test, folder); // user has unpinned both and restarted
        Check(!reopened.DescribeTargets().Any(s => s.EndsWith(plain) || s.EndsWith(custom)), "Former pins are restore-only");
        reopened.Restore();
        Check(!File.Exists(added) && File.GetAttributes(plain) == flags && File.GetAttributes(config) == iniFlags &&
            File.ReadAllBytes(config).SequenceEqual(bytes), "Restore unpinned folders and exact file flags");
        selected.Add(optional);
        Check(manager.Apply(palette, pack, selected) == 3 && File.Exists(Path.Combine(other, "desktop.ini")),
            "Apply an explicitly selected recent folder");
        manager.DescribeTargets(IconManager.Group.Folders);
        Check(!manager.NeedsOptIn(optional), "A recent folder selected earlier can be recolored with its group");
        File.AppendAllText(added, "InfoTip=Сохранить\r\n", Encoding.Unicode);
        File.Delete(config);
        File.WriteAllText(config, "[.ShellClassInfo]\r\nIconResource=user.ico,0\r\n", Encoding.Unicode);
        var replacement = File.ReadAllBytes(config);
        new IconManager(test, folder).Restore();
        Check(!File.Exists(Path.Combine(other, "desktop.ini")) && File.GetAttributes(other) == flags,
            "Restore even after a folder drops out of recent items");
        Check(File.ReadAllBytes(config).SequenceEqual(replacement), "Leave a manually replaced unpinned desktop.ini intact");
        Check(File.ReadAllText(added).Contains("InfoTip=Сохранить") && !File.ReadAllText(added).Contains("IconResource=") &&
            !File.ReadAllText(added).Contains("folder.ico"), "Restore preserves unrelated desktop.ini edits");
    }

    static void KnownFolderIcons(RegistryKey test, string folder, string simulation, Palette palette, Dictionary<string, byte[]> pack)
    {
        const string prefix = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\";
        var folders = new Dictionary<string, string>
        {
            ["Desktop"] = "B4BFCC3A-DB2C-424C-B029-7FE99A87C641",
            ["Downloads"] = "374DE290-123F-4565-9164-39C4925E467B",
            ["Documents"] = "A8CDFF1C-4878-43BE-B5FD-F8091C1C60D0",
            ["Pictures"] = "3ADD1653-EB32-4CB0-BBD7-DFA0ABB5ACCA",
            ["Music"] = "1CF1260C-4DD0-4EBB-811F-33C572699FDE",
            ["Videos"] = "A0953C92-50DC-43BF-BE83-3742FED03C9C"
        };
        string Key(string name) => prefix + "{" + folders[name] + @"}\DefaultIcon";
        foreach (var name in folders.Keys) Directory.CreateDirectory(Path.Combine(simulation, name));
        using (var key = test.CreateSubKey(Key("Downloads")))
            key.SetValue("", @"%WINDIR%\previous.ico,0", RegistryValueKind.ExpandString);
        var manager = new IconManager(test, folder);
        var selection = new HashSet<string>(manager.DescribeTargets(IconManager.Group.Folders).Where(s => !manager.NeedsOptIn(s)));
        Check(selection.Count == 6 && manager.Apply(palette, pack, selection) == 6, "One choice per physical and virtual folder pair");
        foreach (var name in folders.Keys)
        {
            string icon = Path.Combine(folder, "Icons", palette.Key, name.ToLowerInvariant() + ".ico") + ",0";
            using (var key = test.OpenSubKey(Key(name)))
                Check((string)key?.GetValue("") == icon, "Home namespace icon for " + name);
            Check(File.ReadAllLines(Path.Combine(simulation, name, "desktop.ini")).Contains("IconResource=" + icon),
                "Matching filesystem icon for " + name);
        }
        manager = new IconManager(test, folder);
        Check(manager.AppliedGroups == IconManager.Group.Folders, "Home icons stay in the folder group after reopening");
        using (var key = test.OpenSubKey(Key("Videos"), true)) key.SetValue("", "external.ico,0");
        manager.Restore();
        using (var key = test.OpenSubKey(Key("Downloads")))
            Check(key.GetValueKind("") == RegistryValueKind.ExpandString &&
                (string)key.GetValue("", null, RegistryValueOptions.DoNotExpandEnvironmentNames) == @"%WINDIR%\previous.ico,0",
                "Restore the original Home icon and type");
        using (var key = test.OpenSubKey(Key("Videos"))) Check((string)key.GetValue("") == "external.ico,0", "Preserve later Home edits");
        using (var key = test.OpenSubKey(Key("Music"))) Check(key == null, "Remove only generated Home keys");
    }
}
