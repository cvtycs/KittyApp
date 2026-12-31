using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        static IEnumerable<string> PinnedFolders()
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
                        if (item.ExtendedProperty("System.Home.IsPinned") is bool pinned && pinned)
                            result.Add(path);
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
            void Add(string path, string role, string label, bool recovery = false)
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
                    targets.Add(new Target { Type = Kind.Folder, Path = file, Role = role, Label = label, RestoreOnly = recovery });
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { }
            }

            Add(desktop, "desktop", "Папки · Рабочий стол");
            Add(Downloads(), "downloads", "Папки · Загрузки");
            Add(Folder("Documents", Environment.SpecialFolder.MyDocuments), "documents", "Папки · Документы");
            Add(Folder("Pictures", Environment.SpecialFolder.MyPictures), "pictures", "Папки · Изображения");
            Add(Folder("Music", Environment.SpecialFolder.MyMusic), "music", "Папки · Музыка");
            Add(Folder("Videos", Environment.SpecialFolder.MyVideos), "videos", "Папки · Видео");
            foreach (var pin in testPins ?? PinnedFolders())
                Add(pin, "folder", "Быстрый доступ · " + pin);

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
