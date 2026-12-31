using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        // Original file bytes include link flags, arguments, window settings, etc.
        // A former Quick Access pin must also pass the profile/path checks and
        // still reference our icon before it can become a restore-only target.
        [DataContract]
        sealed class Record
        {
            [DataMember] public string Value;
            [DataMember] public int Type;
            [DataMember] public string Applied, Previous;
            [DataMember(EmitDefaultValue = false)] public FileAttributes? FolderFlags;
            // Older versions only handled already customized folders. Retain
            // their content digests for a byte-exact restore after upgrading.
            public string Digest => Releases.Digest(Encoding.UTF8.GetBytes(Type + ":" + Value +
                (FolderFlags.HasValue && FolderFlags != ManagedFlags ? ":" + (int)FolderFlags.Value : "")));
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
                            else if (id.StartsWith("Folder|", StringComparison.Ordinal) || id.StartsWith("FolderIcon|", StringComparison.Ordinal))
                                groups |= Group.Folders;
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
            if (t.RegistryIcon)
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
            var record = new Record();
            if (t.Type == Kind.Folder) record.FolderFlags = File.GetAttributes(Path.GetDirectoryName(t.Path)) & FileAttributes.ReadOnly;
            if (!File.Exists(t.Path)) return record;
            if (!Eligible(t.Path)) throw new IOException("Нет доступа к " + t.Label);
            if (t.Type == Kind.Folder) record.FolderFlags |= File.GetAttributes(t.Path) & IniFlags;
            record.Value = Convert.ToBase64String(File.ReadAllBytes(t.Path));
            record.Type = 1;
            return record;
        }

        void Write(Target t, Record value, bool replace = true)
        {
            if (t.RegistryIcon)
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
            if (t.Type == Kind.Folder) { WriteFolder(t.Path, value, replace); return; }
            LocalFiles.AtomicWrite(t.Path, Convert.FromBase64String(value.Value), replace);
        }

        // Edit a temporary copy. A COM failure cannot truncate an existing shortcut.
        byte[] EditLink(Target t, byte[] bytes, string icon, Record original)
        {
            if (bytes == null && t.Source != null) bytes = File.ReadAllBytes(t.Source);
            if (ShellShortcut.IsAdvertised(bytes))
                throw new NotSupportedException("Ярлык установщика Windows оставлен без изменений.");
            string temp = Path.Combine(storage, Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                if (original?.Value != null)
                {
                    File.WriteAllBytes(temp, Convert.FromBase64String(original.Value));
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
                    else if (t.Taskbar && original == null && string.Equals(link.IconLocation, icon, StringComparison.OrdinalIgnoreCase))
                        return bytes; // Reapply refreshes the shell without rewriting the pin.
                    target = link.TargetPath;
                    arguments = link.Arguments;
                    link.IconLocation = icon;
                    link.Save();
                }
                // Validate the persisted copy, not just the in-memory COM object.
                using (var saved = new ShellShortcut(temp))
                {
                    if (!string.Equals(target, saved.TargetPath, StringComparison.OrdinalIgnoreCase) || arguments != saved.Arguments)
                        throw new NotSupportedException("Windows меняет назначение ярлыка вместе с иконкой.");
                    if (original == null && !string.Equals(icon, saved.IconLocation, StringComparison.OrdinalIgnoreCase))
                        throw new NotSupportedException("Windows не сохранила выбранную иконку ярлыка.");
                }
                return File.ReadAllBytes(temp);
            }
            finally
            {
                File.Delete(temp);
            }
        }

        Record Change(Target t, Record current, string icon, Record original = null)
        {
            if (t.RegistryIcon)
                return new Record { Value = icon, Type = (int)RegistryValueKind.String };
            byte[] data = current.Value == null ? null : Convert.FromBase64String(current.Value);
            if (t.Type == Kind.Folder) return EditFolder(data, icon, original);
            var bytes = EditLink(t, data, icon, original);
            return new Record { Value = Convert.ToBase64String(bytes), Type = 1 };
        }
    }
}
