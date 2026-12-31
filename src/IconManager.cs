using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        // Original file bytes include link flags, arguments, window settings, etc.
        // Paths in this journal are *only* lookup keys for the current inventory.
        [DataContract]
        sealed class Record
        {
            [DataMember] public string Value;
            [DataMember] public int Type;
            [DataMember] public string Applied, Previous;
            public string Digest => Releases.Digest(Encoding.UTF8.GetBytes(Type + ":" + Value));
        }

        [DataContract]
        sealed class Journal
        {
            [DataMember] public string PaletteKey;
            [DataMember] public bool CreatedFolder;
            [DataMember] public Dictionary<string, Record> Entries = new Dictionary<string, Record>(StringComparer.OrdinalIgnoreCase);
        }

        string Backup => Path.Combine(storage, "original.bak");
        public bool CanRestore => File.Exists(Backup);
        public Palette Active => Status().Palette;
        public Group AppliedGroups => Status().Groups;

        // UI redraws need only two small fields. Always re-read and verify the
        // full backup for a change or restore, never use cached data to write.
        readonly object statusLock = new object();
        (DateTime Time, long Size, Palette Palette, Group Groups) status;
        (Palette Palette, Group Groups) Status()
        {
            lock (statusLock)
            {
                try
                {
                    var file = new FileInfo(Backup);
                    if (!file.Exists) { status = default; return default; }
                    if (status.Time != file.LastWriteTimeUtc || status.Size != file.Length)
                    {
                        var journal = ReadJournal();
                        Group groups = 0;
                        foreach (var id in journal.Entries.Keys)
                        {
                            if (id.StartsWith("Desktop|", StringComparison.Ordinal)) groups |= Group.Desktop;
                            else if (id.StartsWith("Folder|", StringComparison.Ordinal)) groups |= Group.Folders;
                            else if (id.StartsWith("Link|", StringComparison.Ordinal) || id.StartsWith("Extra|", StringComparison.Ordinal))
                                groups |= Group.Shortcuts;
                        }
                        status = (file.LastWriteTimeUtc, file.Length, Palette.All.FirstOrDefault(p => p.Key == journal.PaletteKey), groups);
                    }
                    return (status.Palette, status.Groups);
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
                { status = default; return default; }
            }
        }

        FileStream Lock()
        {
            Directory.CreateDirectory(storage);
            if (!Local(storage)) throw new IOException("Недоступна локальная папка иконок.");
            return new FileStream(Path.Combine(storage, "change.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        }

        byte[] Encode(Journal journal)
        {
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(Journal)).WriteObject(stream, journal);
                byte[] bytes = stream.ToArray();
                return Encoding.ASCII.GetBytes(Releases.Digest(bytes)).Concat(bytes).ToArray();
            }
        }

        Journal ReadJournal(byte[] bytes = null)
        {
            if (bytes == null) bytes = File.ReadAllBytes(Backup);
            if (bytes.Length >= 71 && Encoding.ASCII.GetString(bytes, 0, 71) == Releases.Digest(bytes.Skip(71).ToArray()))
            {
                try
                {
                    using (var stream = new MemoryStream(bytes, 71, bytes.Length - 71))
                    {
                        var journal = (Journal)new DataContractJsonSerializer(typeof(Journal)).ReadObject(stream);
                        if (journal?.Entries != null && journal.Entries.Count > 0)
                        {
                            journal.Entries = new Dictionary<string, Record>(journal.Entries, StringComparer.OrdinalIgnoreCase);
                            return journal;
                        }
                    }
                }
                catch (Exception ex) when (ex is SerializationException || ex is ArgumentException) { }
            }
            throw new InvalidDataException("Копия прежних иконок повреждена. Изменения отменены.");
        }

        Record Read(Target t)
        {
            if (t.Type == Kind.Desktop)
            {
                using (var key = root.OpenSubKey(t.Path))
                {
                    object value = key?.GetValue(t.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (key == null)
                        using (var parent = root.OpenSubKey(Path.GetDirectoryName(t.Path)))
                            return new Record { Type = parent == null ? -2 : -1 };
                    if (value == null) return new Record();
                    if (!(value is string text)) throw new InvalidDataException("Неизвестный тип значения " + t.Label);
                    return new Record { Value = text, Type = (int)key.GetValueKind(t.Name) };
                }
            }
            if (!File.Exists(t.Path)) return new Record();
            if (!Eligible(t.Path)) throw new IOException("Нет доступа к " + t.Label);
            return new Record { Value = Convert.ToBase64String(File.ReadAllBytes(t.Path)), Type = 1 };
        }

        void Write(Target t, Record value, bool replace = true)
        {
            if (t.Type == Kind.Desktop)
            {
                using (var key = root.CreateSubKey(t.Path))
                {
                    if (value.Value == null) key.DeleteValue(t.Name, false);
                    else key.SetValue(t.Name, value.Value, (RegistryValueKind)value.Type);
                    key.Flush();
                }
                if (value.Type < 0)
                {
                    foreach (string path in new[] { t.Path, Path.GetDirectoryName(t.Path) }.Take(-value.Type))
                    {
                        using (var sub = root.OpenSubKey(path))
                            if (sub == null || sub.ValueCount != 0 || sub.SubKeyCount != 0) break;
                        root.DeleteSubKey(path, false);
                    }
                }
                return;
            }
            if (t.Type == Kind.Extra && value.Value == null) { File.Delete(t.Path); return; }
            if (t.Type == Kind.Extra && !Directory.Exists(Extra)) Directory.CreateDirectory(Extra);
            if (!Local(Path.GetDirectoryName(t.Path))) throw new IOException("Недоступна папка " + t.Label);
            LocalFiles.AtomicWrite(t.Path, Convert.FromBase64String(value.Value), replace);
            Notify(t.Type == Kind.Folder ? Path.GetDirectoryName(t.Path) : t.Path);
        }

        static readonly Regex section = new Regex(@"(?im)^\s*\[\.ShellClassInfo\][ \t]*\r?\n(?<body>(?:[^\[\r\n][^\n]*\n?|\r?\n)*)");
        static readonly Regex resource = new Regex(@"(?im)^[ \t]*IconResource[ \t]*=[^\r\n]*\r?\n?");
        static byte[] EditFolder(byte[] bytes, string icon, byte[] original)
        {
            // Retain comments, localized names and other settings, including new edits.
            Encoding encoding = Encoding.Default;
            if (bytes.Take(2).SequenceEqual(Encoding.Unicode.GetPreamble())) encoding = Encoding.Unicode;
            else if (bytes.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble())) encoding = Encoding.UTF8;
            else if (bytes.Take(2).SequenceEqual(Encoding.BigEndianUnicode.GetPreamble())) encoding = Encoding.BigEndianUnicode;
            string text = encoding.GetString(bytes);
            var body = section.Match(text.TrimStart('\uFEFF')).Groups["body"];
            if (!body.Success) throw new InvalidDataException("Не удалось прочитать desktop.ini.");
            int start = body.Index + (text.StartsWith("\uFEFF", StringComparison.Ordinal) ? 1 : 0);
            string line = "IconResource=" + icon + "\r\n";
            if (original != null)
            {
                using (var reader = new StreamReader(new MemoryStream(original), Encoding.Default, true))
                    line = resource.Match(section.Match(reader.ReadToEnd()).Groups["body"].Value).Value;
            }
            string updated = text.Substring(0, start) + line + resource.Replace(body.Value, "") + text.Substring(start + body.Length);
            if (encoding.GetString(encoding.GetBytes(updated)) != updated)
                return Encoding.Unicode.GetBytes("\uFEFF" + updated.TrimStart('\uFEFF'));
            return encoding.GetBytes(updated);
        }

        // Edit a temporary copy. A COM failure cannot truncate an existing shortcut.
        byte[] EditLink(Target t, byte[] bytes, string icon, byte[] original)
        {
            if (bytes == null && t.Source != null) bytes = File.ReadAllBytes(t.Source);
            if (ShellShortcut.IsAdvertised(bytes))
                throw new NotSupportedException("Ярлык установщика Windows оставлен без изменений.");
            string temp = Path.Combine(storage, Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                if (original != null)
                {
                    File.WriteAllBytes(temp, original);
                    using (var old = new ShellShortcut(temp)) icon = old.IconLocation;
                }
                if (bytes != null) File.WriteAllBytes(temp, bytes);
                string target, arguments;
                using (var link = new ShellShortcut(temp))
                {
                    if (bytes == null)
                    {
                        link.TargetPath = t.Executable ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                        link.Arguments = t.Arguments;
                    }
                    target = link.TargetPath;
                    arguments = link.Arguments;
                    link.IconLocation = icon;
                    link.Save();
                }
                // Validate the persisted copy, not just the in-memory COM object.
                using (var saved = new ShellShortcut(temp))
                    if (!string.Equals(target, saved.TargetPath, StringComparison.OrdinalIgnoreCase) || arguments != saved.Arguments)
                        throw new NotSupportedException("Windows меняет назначение ярлыка вместе с иконкой.");
                return File.ReadAllBytes(temp);
            }
            finally
            {
                File.Delete(temp);
            }
        }

        Record Change(Target t, Record current, string icon, Record original = null)
        {
            if (t.Type == Kind.Desktop)
                return new Record { Value = icon, Type = (int)RegistryValueKind.String };
            byte[] data = current.Value == null ? null : Convert.FromBase64String(current.Value);
            byte[] prior = original?.Value == null ? null : Convert.FromBase64String(original.Value);
            var bytes = t.Type == Kind.Folder ? EditFolder(data, icon, prior) : EditLink(t, data, icon, prior);
            return new Record { Value = Convert.ToBase64String(bytes), Type = 1 };
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(uint type, uint flags, string path, IntPtr extra);
        void Notify(string path = null)
        {
            if (testRoot == null)
            {
                if (path == null) SHChangeNotify(0x08000000, 0, null, IntPtr.Zero); // SHCNE_ASSOCCHANGED
                else SHChangeNotify(0x2000, 5, path, IntPtr.Zero); // SHCNE_UPDATEITEM, SHCNF_PATHW
            }
        }
    }
}
