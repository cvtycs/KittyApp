using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        static IEnumerable<string> PinnedFolders(List<string> frequent)
        {
            // Home mixes explicit pins with transient, recently visited folders.
            // Query the property instead of matching localized context menu verbs.
            var result = new List<string>();
            dynamic shell = null, home = null, items = null;
            void Release(object value)
            {
                if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
            }
            try
            {
                var type = Type.GetTypeFromProgID("Shell.Application");
                if (type == null) return result;
                shell = Activator.CreateInstance(type);
                home = shell.NameSpace("shell:::{679f85cb-0220-4080-b29b-5540cc05aab6}");
                if (home == null) return result;
                items = home.Items();
                int count = items.Count;
                for (int i = 0; i < count; i++)
                {
                    dynamic item = null;
                    try
                    {
                        item = items.Item(i);
                        string path = item?.Path;
                        if (path == null || path.Length < 4 || path.Substring(1, 2) != @":\") continue;
                        if (item.ExtendedProperty("System.Home.IsPinned") is bool pinned)
                            (pinned ? result : frequent).Add(path);
                    }
                    catch (Exception ex) when (ex is COMException || ex is RuntimeBinderException) { }
                    finally { Release((object)item); }
                }
            }
            catch (Exception ex) when (ex is COMException || ex is RuntimeBinderException || ex is UnauthorizedAccessException) { }
            finally
            {
                Release((object)items);
                Release((object)home);
                Release((object)shell);
            }
            return result;
        }

        // Restrict additional pins to existing, visible directories underneath
        // this profile. Exclude AppData, cloud redirects, network and system paths.
        bool PersonalFolder(string directory)
        {
            string profile = testRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(profile) || string.IsNullOrEmpty(directory) ||
                !directory.StartsWith(profile + @"\", StringComparison.OrdinalIgnoreCase) ||
                directory.IndexOf(':', 2) >= 0 || !Local(profile)) return false;
            string relative = directory.Substring(profile.Length + 1);
            string part = profile;
            foreach (string segment in relative.Split('\\'))
            {
                if (segment.Length == 0 || segment.EndsWith(".") || segment.EndsWith(" ") ||
                    segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    segment.Equals("AppData", StringComparison.OrdinalIgnoreCase)) return false;
                part = Path.Combine(part, segment);
                var attributes = File.GetAttributes(part);
                if ((attributes & FileAttributes.Directory) == 0 || (attributes & (FileAttributes.System |
                    FileAttributes.Hidden | FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) return false;
            }
            return true;
        }

        void AddFolders(List<Target> targets, string desktop, Journal journal, bool checkReferences)
        {
            var protectedPaths = new[] {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
            };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Add(string path, string role, string label, bool recovery = false, bool frequent = false)
            {
                try
                {
                    // Leave room for desktop.ini and the atomic-write suffix under MAX_PATH.
                    if (string.IsNullOrEmpty(path) || path.Length < 4 || path.Length > 210 || seen.Contains(path)) return;
                    if (role == "folder" && !PersonalFolder(path)) return;
                    if (testRoot == null)
                        foreach (var system in protectedPaths)
                            if (!string.IsNullOrEmpty(system) && (path + @"\").StartsWith(system + @"\", StringComparison.OrdinalIgnoreCase)) return;
                    if (!Local(path) || !Directory.Exists(path)) return;
                    var file = Path.Combine(path, "desktop.ini");
                    if (File.Exists(file))
                    {
                        if (!Eligible(file, checkReferences)) return;
                    }
                    else if (recovery || checkReferences || Directory.Exists(file)) return;
                    seen.Add(path);
                    targets.Add(new Target { Type = Kind.Folder, Path = file, Role = role, Label = label,
                        RestoreOnly = recovery, Frequent = frequent });
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { }
            }

            // Home and the navigation pane use namespace items. Their PIDLs
            // contain these shell CLSIDs (not the filesystem KNOWNFOLDERIDs).
            // Pair each per-user DefaultIcon with its desktop.ini selection.
            void Known(string path, string role, string name, string clsid)
            {
                string label = "Папки · " + name;
                Add(path, role, label);
                var target = new Target
                {
                    Type = Kind.FolderIcon, Path = DesktopIcons + "{" + clsid + @"}\DefaultIcon",
                    Name = "", Label = label, Role = role, RestoreOnly = !seen.Contains(path),
                    ShellItem = "::{" + clsid + "}"
                };
                // Removing or redirecting a folder must not strand its registry override.
                if (!target.RestoreOnly || checkReferences || journal?.Entries.ContainsKey(target.Id) == true)
                    targets.Add(target);
            }
            Known(desktop, "desktop", "Рабочий стол", "B4BFCC3A-DB2C-424C-B029-7FE99A87C641");
            Known(Downloads(), "downloads", "Загрузки", "374DE290-123F-4565-9164-39C4925E467B");
            Known(Folder("Documents", Environment.SpecialFolder.MyDocuments), "documents", "Документы",
                "A8CDFF1C-4878-43BE-B5FD-F8091C1C60D0");
            Known(Folder("Pictures", Environment.SpecialFolder.MyPictures), "pictures", "Изображения",
                "3ADD1653-EB32-4CB0-BBD7-DFA0ABB5ACCA");
            Known(Folder("Music", Environment.SpecialFolder.MyMusic), "music", "Музыка",
                "1CF1260C-4DD0-4EBB-811F-33C572699FDE");
            Known(Folder("Videos", Environment.SpecialFolder.MyVideos), "videos", "Видео",
                "A0953C92-50DC-43BF-BE83-3742FED03C9C");
            var recent = new List<string>();
            foreach (var pin in testPins ?? PinnedFolders(recent))
                Add(pin, "folder", "Быстрый доступ · " + pin);
            foreach (var path in testFrequent ?? recent)
                Add(path, "folder", "Частые папки · " + path, frequent: true);

            if (Local(desktop))
            {
                try
                {
                    foreach (var dir in Directory.GetDirectories(desktop))
                        Add(dir, "folder", "Папки · " + dir, frequent: true);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }

            // Unpinning must not strand the customization. Original() will
            // leave an already-restored or replaced desktop.ini untouched.
            if (journal == null) return;
            foreach (var id in journal.Entries.Keys)
            {
                string[] fields = id.Split('|');
                if (fields.Length != 3 || fields[0] != "Folder" || fields[2] != "" ||
                    !fields[1].EndsWith(@"\desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                string path = fields[1].Substring(0, fields[1].Length - @"\desktop.ini".Length);
                Add(path, "folder", "Папки · " + path, true);
            }
        }
    }
}
