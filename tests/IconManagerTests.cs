using System;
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
                File.WriteAllText(ini, "\r\n[.ShellClassInfo]\r\nIconResource=user.ico,0\r\nInfoTip=Тест\r\n", Encoding.Unicode);
                File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
                var desktop = File.ReadAllBytes(ini);
                Check(manager.DescribeTargets().Any(t => t.Contains("Документы")), "Folder inventory");
                var palette = Palette.All.First();
                var icon = IconArt.FileBytes("pc", palette);
                var pack = IconArt.Roles.ToDictionary(role => role, role => icon);
                string newcomer = Link("Desktop", "New");
                ExpectFailure(() => manager.Apply(palette, pack));
                Check(!manager.CanRestore, "Refuse to change an unconfirmed target");
                File.Delete(newcomer);
                manager.Apply(palette, pack);
                Check(manager.Active == palette && manager.CanRestore, "Icon state after install");
                Check(links.All(s => File.Exists(s)) && !File.ReadAllBytes(links[0]).SequenceEqual(originals[0]), "Shortcut changed");
                using (var link = new ShellShortcut(links[0]))
                    Check(link.Arguments == "example.txt" && link.IconLocation.EndsWith("vscode.ico,0") &&
                        Path.GetFileName(link.TargetPath).Equals("notepad.exe", StringComparison.OrdinalIgnoreCase), "Preserve shortcut metadata");
                Check(File.ReadAllText(ini).Contains("documents.ico,0") && File.ReadAllText(ini).Contains("InfoTip=Тест"), "Folder metadata");
                Check(File.Exists(extra) && File.ReadAllBytes(common).SequenceEqual(shared), "Public shortcut never edited");
                string edited = Path.Combine(programs, "KittyApp", "Центр обновления Windows.lnk");
                File.WriteAllBytes(edited, previousCustom);
                var previous = File.ReadAllBytes(Path.Combine(folder, "Icons", "original.bak"));
                File.WriteAllText(Path.Combine(folder, "Icons", "original.bak"), "bad");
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
                Console.WriteLine("OK    Icons: isolated registry, shortcuts, folder, recolor, corruption, exact restore.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
            string doc = Path.Combine(simulation, "Documents");
            if (Directory.Exists(doc)) File.SetAttributes(doc, FileAttributes.Directory);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
