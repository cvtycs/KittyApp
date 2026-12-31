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
        string Link(string location, string name)
        {
            string target = Path.Combine(simulation, location, name + ".lnk");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            using (var link = new ShellShortcut(target))
            {
                link.TargetPath = Path.Combine(Environment.SystemDirectory, "notepad.exe");
                link.Arguments = "example.txt";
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
                Check(inventory.Any(manager.IsNewCopy) && inventory.Where(manager.IsNewCopy).All(t => t.StartsWith("Пуск / KittyApp")),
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
        var manager = new IconManager(test, folder, pinned: pins);
        var selected = new HashSet<string>(manager.DescribeTargets(IconManager.Group.Folders)
            .Where(s => s.StartsWith("Быстрый доступ")));
        Check(selected.Count == 2 && manager.Apply(palette, pack, selected) == 2, "Only eligible, pinned personal folders");
        Check(!File.Exists(Path.Combine(other, "desktop.ini")) && File.GetAttributes(plain).HasFlag(FileAttributes.ReadOnly)
            && File.GetAttributes(added).HasFlag(FileAttributes.Hidden | FileAttributes.System)
            && File.ReadAllBytes(added).Take(2).SequenceEqual(Encoding.Unicode.GetPreamble())
            && File.ReadAllText(added).Contains("folder.ico,0") && File.ReadAllText(config).Contains("FolderType=Generic"),
            "Shell attributes, Unicode and existing sections");
        var reopened = new IconManager(test, folder); // user has unpinned both and restarted
        Check(!reopened.DescribeTargets().Any(s => s.Contains("Example")), "Former pins are restore-only");
        reopened.Restore();
        Check(!File.Exists(added) && File.GetAttributes(plain) == flags && File.GetAttributes(config) == iniFlags &&
            File.ReadAllBytes(config).SequenceEqual(bytes), "Restore unpinned folders and exact file flags");
        manager.Apply(palette, pack, selected);
        File.AppendAllText(added, "InfoTip=Сохранить\r\n", Encoding.Unicode);
        File.Delete(config);
        File.WriteAllText(config, "[.ShellClassInfo]\r\nIconResource=user.ico,0\r\n", Encoding.Unicode);
        var replacement = File.ReadAllBytes(config);
        new IconManager(test, folder).Restore();
        Check(File.ReadAllBytes(config).SequenceEqual(replacement), "Leave a manually replaced unpinned desktop.ini intact");
        Check(File.ReadAllText(added).Contains("InfoTip=Сохранить") && !File.ReadAllText(added).Contains("IconResource=") &&
            !File.ReadAllText(added).Contains("folder.ico"), "Restore preserves unrelated desktop.ini edits");
    }
}
