using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        const string DesktopIcons = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\";

        // Existing selection files hash the original labels. Only localize the
        // caption at the UI boundary, never the ID, shortcut name or folder path.
        internal static string DisplayLabel(string label)
        {
            if (!AppLanguage.English || string.IsNullOrEmpty(label)) return label;
            const string separator = " · ";
            int split = label.IndexOf(separator, StringComparison.Ordinal);
            if (split < 0) return label;
            string group = label.Substring(0, split);
            string name = label.Substring(split + separator.Length);
            switch (group)
            {
                case "Рабочий стол":
                    group = Strings.Desktop.Text;
                    switch (name)
                    {
                        case "Этот компьютер": name = Strings.ThisPC.Text; break;
                        case "Файлы пользователя": name = Strings.UserFiles; break;
                        case "Сеть": name = Strings.Network.Text; break;
                        case "Панель управления": name = Strings.ControlPanel.Text; break;
                        case "Корзина": name = Strings.Bin; break;
                    }
                    break;
                case "Папки":
                    group = Strings.Folders.Text;
                    switch (name)
                    {
                        case "Рабочий стол": name = Strings.Desktop.Text; break;
                        case "Загрузки": name = Strings.Downloads.Text; break;
                        case "Документы": name = Strings.Documents.Text; break;
                        case "Изображения": name = Strings.Pictures.Text; break;
                        case "Музыка": name = Strings.Music.Text; break;
                        case "Видео": name = Strings.Videos.Text; break;
                    }
                    break;
                case "Быстрый доступ": group = Strings.QuickAccess; break;
                case "Частые папки": group = Strings.FrequentFolders; break;
                case "Панель задач":
                    group = Strings.Taskbar.Text;
                    name = name.Replace(" (дополнительный ярлык", " (" + Strings.ExtraLink);
                    break;
                case "Пуск": group = Strings.Start; break;
                case "Пуск / KittyApp":
                    group = Strings.Start + " / KittyApp";
                    switch (name)
                    {
                        case "Параметры": name = Strings.WindowsSettings.Text; break;
                        case "Центр обновления Windows": name = Strings.WindowsUpdate; break;
                        case "Проводник": name = Strings.Explorer.Text; break;
                        case "Панель управления": name = Strings.ControlPanel.Text; break;
                        case "Калькулятор": name = Strings.Calculator.Text; break;
                        case "Блокнот": name = Strings.Notepad.Text; break;
                        case "Почта": name = Strings.Mail.Text; break;
                        case "Терминал": name = Strings.Terminal.Text; break;
                    }
                    break;
            }
            return group + separator + name;
        }
        readonly RegistryKey root;
        readonly string storage, testRoot;
        public static IconManager Windows() => new IconManager(Registry.CurrentUser, SchemeManager.UserFolder, true);

        readonly IEnumerable<string> testPins, testFrequent;
        internal IconManager(RegistryKey root, string folder, bool live = false, IEnumerable<string> pinned = null,
            IEnumerable<string> frequent = null)
        {
            this.root = root;
            storage = Path.GetFullPath(Path.Combine(folder, "Icons"));
            testRoot = live ? null : Path.GetFullPath(Path.Combine(folder, "TestWindows"));
            if (!live)
            {
                testPins = pinned ?? Array.Empty<string>();
                testFrequent = frequent ?? Array.Empty<string>();
            }
        }

        string Folder(string name, Environment.SpecialFolder folder) =>
            testRoot != null ? Path.Combine(testRoot, name) : Environment.GetFolderPath(folder);

        string Programs => Folder("Programs", Environment.SpecialFolder.Programs);
        string Extra => Path.Combine(Programs, "KittyApp");
        string Downloads()
        {
            if (testRoot != null) return Path.Combine(testRoot, "Downloads");
            var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
            int hr = SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out IntPtr name);
            try { return hr == 0 ? Marshal.PtrToStringUni(name) : null; }
            finally { Marshal.FreeCoTaskMem(name); }
        }

        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetPackagesByPackageFamily(string family, ref uint count, IntPtr names, ref uint length, IntPtr buffer);

        enum Kind { Desktop, Folder, FolderIcon, Link, Extra }
        sealed class Target
        {
            public Kind Type;
            public bool RestoreOnly, Frequent, Taskbar;
            public bool RegistryIcon => Type == Kind.Desktop || Type == Kind.FolderIcon;
            public Group Category => Type == Kind.Desktop ? Group.Desktop :
                Type == Kind.Folder || Type == Kind.FolderIcon ? Group.Folders : Group.Shortcuts;
            public string Path, Name, Role, Label, Source, Arguments, Executable, ShellItem;
            public string Id => Type + "|" + Path + "|" + Name;
        }

        static string AppRole(string name)
        {
            var matched = ShellIconMap.Role(name);
            if (matched != null && matched != "hub") return matched;
            var n = name.ToLowerInvariant();
            if (n.Contains("chrome")) return "chrome";
            if (n.Contains("visual studio code") || n.Contains("vscode")) return "vscode";
            if (n.Contains("microsoft edge")) return "edge";
            if (n == "microsoft store") return "store";
            if (n == "file explorer" || n == "explorer" || n == "проводник") return "explorer";
            if (n == "settings" || n == "параметры") return "settings";
            if (n == "windows update" || n == "центр обновления windows") return "windows";
            if (n == "control panel" || n == "панель управления") return "control";
            if (n.Contains("powershell") || n.Contains("terminal") || n.Contains("command prompt") || n == "командная строка" || n == "терминал") return "terminal";
            if (n == "notepad" || n == "блокнот") return "notepad";
            if (n == "paint") return "paint";
            if (n == "calculator" || n == "калькулятор") return "calculator";
            if (n == "почта" || n == "mail" || n.Contains("outlook")) return "mail";
            foreach (var role in new[] { "firefox", "telegram", "discord", "steam", "word", "excel", "powerpoint" })
                if (n == role || n.StartsWith(role + " ") || n.StartsWith("microsoft " + role) || n == "mozilla " + role)
                    return role;
            return "app";
        }

        // Only a single AppsFolder identity qualifies. Explorer can also
        // open files, folders and URLs, which must not be treated as apps.
        static string AppsFolderRole(string arguments)
        {
            const string prefix = @"shell:AppsFolder\";
            string value = arguments.Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                value = value.Substring(1, value.Length - 2);
            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            string id = value.Substring(prefix.Length);
            if (id.Any(c => !char.IsLetterOrDigit(c) && c != '.' && c != '_' && c != '-' && c != '!')) return null;
            return ShellIconMap.Role(id);
        }

        // A renamed shortcut can still point directly at a known program. Read
        // its raw target without launching it or resolving missing targets.
        static string ShortcutRole(string path, string name)
        {
            string role = AppRole(name);
            if (role != "app") return role;
            try
            {
                using (var link = new ShellShortcut(path))
                {
                    string target = link.TargetPath;
                    if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        string match = ShellIconMap.Role(target);
                        if (match == "explorer" && link.Arguments.Length > 0) match = AppsFolderRole(link.Arguments);
                        if (match != null && match != "hub") return match;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is COMException) { }
            return role;
        }

        // Never follow a junction, a cloud placeholder, or a network redirect.
        static bool Local(string path)
        {
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\")) return false;
            try
            {
                if (new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Fixed) return false;
                for (string part = path; part != null; part = Path.GetDirectoryName(part))
                    if ((File.GetAttributes(part) & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) return false;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }

        static bool Eligible(string path, bool includeReadOnly = false)
        {
            if (!Local(path)) return false;
            var file = new FileInfo(path);
            return file.Exists && file.Length <= 512 * 1024 && (includeReadOnly || !file.IsReadOnly);
        }

        static IEnumerable<string> Links(string directory, int depth, bool includeReadOnly = false, bool visibleOnly = false)
        {
            if (!Local(directory)) yield break;
            string[] files, subdirs;
            try
            {
                files = Directory.GetFiles(directory, "*.lnk");
                subdirs = depth > 0 ? Directory.GetDirectories(directory) : Array.Empty<string>();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { yield break; }
            foreach (string file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (name == "kittyapp" || name == "bowcursor" || name.Contains("uninstall") || name.Contains("удалить")) continue;
                if (Path.GetExtension(file).Equals(".lnk", StringComparison.OrdinalIgnoreCase) && Eligible(file, includeReadOnly)) yield return file;
            }
            foreach (string sub in subdirs)
            {
                var name = Path.GetFileName(sub).ToLowerInvariant();
                if (name == "startup" || name == "автозагрузка" || name == "kittyapp") continue;
                if (visibleOnly)
                {
                    try
                    {
                        if ((File.GetAttributes(sub) & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { continue; }
                }
                foreach (string file in Links(sub, depth - 1, includeReadOnly, visibleOnly)) yield return file;
            }
        }

        List<Target> Inventory(Journal journal = null, bool checkReferences = false)
        {
            var targets = new List<Target>();
            void Desktop(string clsid, string label, string role, string name = "")
            {
                targets.Add(new Target { Type = Kind.Desktop, Path = DesktopIcons + "{" + clsid + @"}\DefaultIcon",
                    Role = role, Name = name, Label = "Рабочий стол · " + label });
            }
            Desktop("20D04FE0-3AEA-1069-A2D8-08002B30309D", "Этот компьютер", "pc");
            Desktop("59031A47-3F72-44A7-89C5-5595FE6B30EE", "Файлы пользователя", "user");
            Desktop("F02C1A0D-BE21-4350-88B0-7367FC96EF3C", "Сеть", "network");
            Desktop("5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0", "Панель управления", "control");
            const string bin = "645FF040-5081-101B-9F08-00AA002F954E";
            Desktop(bin, "Корзина", "recycle-full");
            Desktop(bin, "Корзина", "recycle-full", "full");
            Desktop(bin, "Корзина", "recycle", "empty");

            string desktop = Folder("Desktop", Environment.SpecialFolder.DesktopDirectory);
            AddFolders(targets, desktop, journal, checkReferences);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Personal(string location, string dir, int depth = 0, bool taskbar = false, bool implicitPins = false)
            {
                bool onDesktop = dir == desktop;
                var files = Links(dir, depth, checkReferences, onDesktop && !checkReferences);
                if (implicitPins) files = files.OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
                foreach (var path in files)
                {
                    // Windows stores these links one folder per application.
                    // Loose files are checked for cleanup only, never themed.
                    if (implicitPins && !checkReferences &&
                        string.Equals(Path.GetDirectoryName(path), dir, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seen.Add(path)) continue;
                    var name = Path.GetFileNameWithoutExtension(path);
                    var label = location + " · " + name;
                    bool nested = onDesktop && !string.Equals(Path.GetDirectoryName(path), dir, StringComparison.OrdinalIgnoreCase);
                    if (nested) label = location + " · " + Path.ChangeExtension(path.Substring(dir.Length + 1), null);
                    if (implicitPins)
                    {
                        string prefix = label + " (дополнительный ярлык";
                        label = prefix + ")";
                        for (int n = 2; targets.Any(t => t.Label == label); n++) label = prefix + " " + n + ")";
                    }
                    targets.Add(new Target { Type = Kind.Link, Path = path, Taskbar = taskbar,
                        Role = checkReferences ? AppRole(name) : ShortcutRole(path, name), Label = label, Frequent = nested });
                }
            }
            Personal("Рабочий стол", desktop, 2);
            Personal("Пуск", Programs, 6);
            var existing = new HashSet<string>(targets.Where(t => t.Type == Kind.Link).Select(t => t.Role));
            var pins = testRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned");
            Personal("Панель задач", Path.Combine(pins, testRoot != null ? "Taskbar" : "TaskBar"), taskbar: true);
            Personal("Панель задач", Path.Combine(pins, "ImplicitAppShortcuts"), 1, taskbar: true, implicitPins: true);

            if (!Local(Programs) || (Directory.Exists(Extra) && !Local(Extra))) return targets;
            foreach (string path in Links(Extra, 0, checkReferences))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                var link = new Target { Type = Kind.Extra, Path = path, Role = checkReferences ? AppRole(name) : ShortcutRole(path, name), Label = "Пуск / KittyApp · " + name };
                existing.Add(link.Role);
                if (checkReferences || journal?.Entries.ContainsKey(link.Id) == true) targets.Add(link);
            }
            if (checkReferences) return targets;
            // No changes in ProgramData or the public desktop. Supply missing per-user
            // Start menu links so that shared shortcuts can keep their original appearance.
            void Add(string name, string role, string source = null, string args = "", string executable = null)
            {
                if (!existing.Add(role)) return;
                var file = Path.Combine(Extra, name + ".lnk");
                targets.Add(new Target { Type = Kind.Extra, Path = file, Role = role, Source = source,
                    Arguments = args, Executable = executable, Label = "Пуск / KittyApp · " + name });
            }
            Add("Параметры", "settings", null, "ms-settings:");
            Add("Центр обновления Windows", "windows", null, "ms-settings:windowsupdate");
            Add("Проводник", "explorer");
            void SystemApp(string name, string role, string exe)
            {
                string path = Path.Combine(Environment.SystemDirectory, exe);
                if (File.Exists(path)) Add(name, role, executable: path);
            }
            SystemApp("Калькулятор", "calculator", "calc.exe");
            SystemApp("Блокнот", "notepad", "notepad.exe");
            SystemApp("Paint", "paint", "mspaint.exe");
            SystemApp("Панель управления", "control", "control.exe");
            void Inbox(string name, string role, string package, string appId = "App")
            {
                if (testRoot != null || existing.Contains(role)) return;
                string family = "Microsoft." + package + "_8wekyb3d8bbwe";
                uint count = 0, length = 0;
                if (GetPackagesByPackageFamily(family, ref count, IntPtr.Zero, ref length, IntPtr.Zero) == 122 && count > 0)
                    Add(name, role, args: @"shell:AppsFolder\" + family + "!" + appId);
            }
            Inbox("Paint", "paint", "Paint");
            Inbox("Microsoft Store", "store", "WindowsStore");
            Inbox("Калькулятор", "calculator", "WindowsCalculator");
            Inbox("Блокнот", "notepad", "WindowsNotepad");
            Inbox("Почта", "mail", "OutlookForWindows", "Microsoft.OutlookforWindows");
            Inbox("Терминал", "terminal", "WindowsTerminal");
            SystemApp("Windows PowerShell", "terminal", @"WindowsPowerShell\v1.0\powershell.exe");
            foreach (var path in Links(Folder("CommonPrograms", Environment.SpecialFolder.CommonPrograms), 6)
                .Concat(Links(Folder("CommonDesktop", Environment.SpecialFolder.CommonDesktopDirectory), 0)))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var role = ShortcutRole(path, name);
                if (role != "app") Add(name, role, path);
            }
            return targets;
        }

        Target[] preview;
        HashSet<string> optionalTargets;
        static IEnumerable<string> SelectionIds(IEnumerable<Target> targets, HashSet<string> include) =>
            targets.Where(t => !t.RestoreOnly && (include != null ? include.Contains(t.Label) : !t.Frequent))
                .Select(t => t.Id + "|" + t.Label + "|" + t.Role + "|" + t.Source);
        // Creating a Start shortcut or editing an unpinned folder requires
        // an explicit selection on the confirmation page.
        internal bool NeedsOptIn(string label) => optionalTargets?.Contains(label) == true;
        [Flags]
        internal enum Group { Desktop = 1, Folders = 2, Shortcuts = 4, All = Desktop | Folders | Shortcuts }
        public string[] DescribeTargets(Group groups = Group.All, bool includeTaskbar = false)
        {
            var journal = CanRestore ? ReadJournal() : null;
            var targets = Inventory(journal);
            preview = targets.Where(t => !t.RestoreOnly && (groups.HasFlag(t.Category) || (includeTaskbar && t.Taskbar))).ToArray();
            optionalTargets = new HashSet<string>(targets.Where(t => (t.Frequent && journal?.Entries.ContainsKey(t.Id) != true) ||
                (t.Type == Kind.Extra && !File.Exists(t.Path)))
                .Select(t => t.Label), StringComparer.Ordinal);
            return preview
                .OrderByDescending(t => t.Taskbar).ThenBy(t => t.Label)
                .Select(t => t.Label).Distinct().ToArray();
        }
    }
}
