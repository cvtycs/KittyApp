using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        const FileAttributes IniFlags = FileAttributes.Hidden | FileAttributes.System;
        const FileAttributes ManagedFlags = IniFlags | FileAttributes.ReadOnly;
        const string ShellSection = "[.ShellClassInfo]";

        static List<string> FolderLines(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return new List<string>();
            string text;
            try
            {
                // Honor Unicode BOMs, but also accept a UTF-8 file saved without one.
                using (var stream = new MemoryStream(bytes))
                using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
                    text = reader.ReadToEnd();
            }
            catch (DecoderFallbackException) { text = Encoding.Default.GetString(bytes); }
            if (text.Contains('\0') || text.Contains('\uFFFD')) throw new InvalidDataException("Не удалось прочитать desktop.ini.");
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').ToList();
        }

        static string IconKey(string line)
        {
            int equals = line.IndexOf('=');
            if (equals <= 0) return null;
            var key = line.Substring(0, equals).Trim().ToLowerInvariant();
            return key == "iconfile" || key == "iconindex" || key == "iconresource" ? key : null;
        }

        // All three keys can be present at once. Explorer and older readers
        // should resolve the same ICO, even on a localized known folder.
        static List<string> IconLines(List<string> lines, out int index)
        {
            int start = lines.FindIndex(line => line.Trim().Equals(ShellSection, StringComparison.OrdinalIgnoreCase));
            index = start + 1;
            var result = new List<string>();
            if (start < 0) return result;
            for (int i = index; i < lines.Count && !lines[i].TrimStart().StartsWith("[");)
            {
                if (IconKey(lines[i]) == null) { i++; continue; }
                result.Add(lines[i]);
                lines.RemoveAt(i);
            }
            return result;
        }

        Record EditFolder(byte[] bytes, string icon, Record original)
        {
            var lines = FolderLines(bytes);
            var active = IconLines(lines, out int index);
            if (index == 0)
            {
                if (original != null) throw new InvalidDataException("Не найдена секция значка в desktop.ini.");
                lines.Insert(0, ShellSection);
                index = 1;
            }
            if (original == null)
            {
                lines.InsertRange(index, new[] {
                    "IconResource=" + icon,
                    "IconFile=" + icon.Substring(0, icon.LastIndexOf(',')),
                    "IconIndex=0"
                });
            }
            else
            {
                // A user edited the file since installation. Keep those edits,
                // reinstating only the previous icon keys that we own.
                var old = FolderLines(original.Value == null ? null : Convert.FromBase64String(original.Value));
                var previous = IconLines(old, out int prior);
                var other = active.Where(line => IconKey(line) != "iconindex" &&
                    line.IndexOf(storage + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) < 0).ToList();
                if (other.Count != 0)
                {
                    other.AddRange(active.Where(line => IconKey(line) == "iconindex"));
                    previous = other;
                }
                lines.InsertRange(index, previous);
                if (prior == 0 && !lines.Skip(index).TakeWhile(line => !line.TrimStart().StartsWith("[")).Any(line => !string.IsNullOrWhiteSpace(line)))
                    lines.RemoveAt(index - 1);
            }
            string text = string.Join("\r\n", lines);
            if (!text.EndsWith("\r\n", StringComparison.Ordinal)) text += "\r\n";
            return new Record
            {
                Type = 1,
                Value = Convert.ToBase64String(Encoding.Unicode.GetBytes("\uFEFF" + text)),
                FolderFlags = original == null ? ManagedFlags : original.FolderFlags
            };
        }

        static void SetBits(string path, FileAttributes mask, FileAttributes flags)
        {
            var current = File.GetAttributes(path);
            var desired = (current & ~mask) | (flags & mask);
            if (current != desired) File.SetAttributes(path, desired == 0 ? FileAttributes.Normal : desired);
        }

        static void WriteFolder(string path, Record record, bool replace)
        {
            if (File.Exists(path) && !Eligible(path)) throw new IOException("Нет доступа к desktop.ini.");
            if (record.Value == null) File.Delete(path);
            else LocalFiles.AtomicWrite(path, Convert.FromBase64String(record.Value), replace);
            if (!record.FolderFlags.HasValue) return;
            var flags = record.FolderFlags.Value;
            if (record.Value != null) SetBits(path, IniFlags, flags);
            SetBits(Path.GetDirectoryName(path), FileAttributes.ReadOnly, flags);
        }
    }
}
