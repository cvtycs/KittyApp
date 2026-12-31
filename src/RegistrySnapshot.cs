using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace BowCursor
{
    // Fixed allow-list. Paths and registry value names are never supplied by a backup.
    internal sealed class RegistrySnapshot
    {
        internal const string Cursors = @"Control Panel\Cursors";
        internal const string Schemes = Cursors + @"\Schemes";
        internal const string Themes = @"Software\Microsoft\Windows\CurrentVersion\Themes";
        internal const string Name = "KittyApp";
        internal const string LegacyName = "BowCursor";
        internal readonly string SchemeName;
        internal const string ThemeOption = "ThemeChangesMousePointers";

        sealed class Field
        {
            public readonly string Path, Key;
            public RegistryValueKind Kind;
            public object Value;
            public Field(string path, string key) { Path = path; Key = key; }
        }

        readonly List<Field> fields = Role.All.Select(r => new Field(Cursors, r.Key)).ToList();
        RegistrySnapshot(bool legacy)
        {
            SchemeName = legacy ? LegacyName : Name;
            fields.Add(new Field(Cursors, ""));
            fields.Add(new Field(Cursors, "Scheme Source"));
            fields.Add(new Field(Cursors, "CursorBaseSize"));
            fields.Add(new Field(Schemes, SchemeName));
            fields.Add(new Field(Themes, ThemeOption));
        }

        public static RegistrySnapshot Capture(RegistryKey root, bool legacy = false)
        {
            var snap = new RegistrySnapshot(legacy);
            foreach (var group in snap.fields.GroupBy(f => f.Path))
                using (var key = root.OpenSubKey(group.Key))
                {
                    if (key == null) continue;
                    foreach (var f in group)
                    {
                        f.Value = key.GetValue(f.Key, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (f.Value == null) continue;
                        f.Kind = key.GetValueKind(f.Key);
                        if (f.Kind != RegistryValueKind.ExpandString && f.Kind != RegistryValueKind.String && f.Kind != RegistryValueKind.DWord)
                            throw new InvalidDataException("Неизвестный тип настройки Windows «" + f.Key + "». Изменения отменены.");
                    }
                }
            return snap;
        }

        public void Write(RegistryKey root)
        {
            foreach (var group in fields.GroupBy(f => f.Path))
                using (var key = root.CreateSubKey(group.Key))
                {
                    foreach (var f in group)
                    {
                        if (f.Value == null) key.DeleteValue(f.Key, false);
                        else key.SetValue(f.Key, f.Value, f.Kind);
                    }
                    key.Flush();
                }
        }

        public byte[] Encode()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(SchemeName + "/1");
                foreach (var f in fields)
                {
                    writer.Write(f.Key);
                    writer.Write((int)f.Kind);
                    if (f.Value is string text) writer.Write(text);
                    if (f.Value is int n) writer.Write(n);
                }
                using (var sha = SHA256.Create()) writer.Write(sha.ComputeHash(stream.ToArray()));
                return stream.ToArray();
            }
        }

        public static RegistrySnapshot Read(string path)
        {
            var data = File.ReadAllBytes(path);
            if (data.Length < 32) throw InvalidBackup();
            using (var sha = SHA256.Create())
                if (!sha.ComputeHash(data, 0, data.Length - 32).SequenceEqual(data.Skip(data.Length - 32)))
                    throw InvalidBackup();
            using (var reader = new BinaryReader(new MemoryStream(data, 0, data.Length - 32), Encoding.UTF8))
            {
                var header = reader.ReadString();
                if (header != "BowCursor/1" && header != "KittyApp/1") throw InvalidBackup();
                var result = new RegistrySnapshot(header == "BowCursor/1");
                foreach (var f in result.fields)
                {
                    if (reader.ReadString() != f.Key) throw InvalidBackup();
                    f.Kind = (RegistryValueKind)reader.ReadInt32();
                    switch (f.Kind)
                    {
                        case RegistryValueKind.Unknown: break; // absent
                        case RegistryValueKind.String:
                        case RegistryValueKind.ExpandString: f.Value = reader.ReadString(); break;
                        case RegistryValueKind.DWord: f.Value = reader.ReadInt32(); break;
                        default: throw InvalidBackup();
                    }
                }
                return result;
            }
        }

        static InvalidDataException InvalidBackup() =>
            new InvalidDataException("Резервная копия повреждена. Настройки Windows оставлены без изменений.");
    }

    internal static class LocalFiles
    {
        public static void AtomicWrite(string path, byte[] data, bool replace)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.Write(data, 0, data.Length);
                    file.Flush(true);
                }
                if (replace && File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
