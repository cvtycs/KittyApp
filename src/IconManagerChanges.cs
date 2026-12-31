using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        string IconPath(Palette p, string role) => Path.Combine(storage, p.Key, role + ".ico");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr LoadImage(IntPtr module, string path, uint type, int width, int height, uint flags);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icon);

        void SaveIcons(Palette p, IEnumerable<string> roles, Func<string, byte[]> render)
        {
            if (!Palette.All.Contains(p) || storage.Contains(","))
                throw new IOException("Недоступен путь для сохранения иконок.");
            string dir = Path.Combine(storage, p.Key);
            Directory.CreateDirectory(dir);
            if (!Local(dir)) throw new IOException("Недоступна папка иконок.");
            foreach (string role in roles.Distinct())
            {
                byte[] bytes = render(role);
                if (bytes == null || bytes.Length < 22)
                    throw new InvalidDataException("Нет файла иконки " + role);
                string path = IconPath(p, role);
                if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(bytes)) continue;
                string test = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".ico");
                try
                {
                    using (var stream = new FileStream(test, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(true);
                    }
                    var handle = LoadImage(IntPtr.Zero, test, 1, 32, 32, 0x10);
                    if (handle == IntPtr.Zero) throw new InvalidDataException("Повреждена иконка " + role);
                    DestroyIcon(handle);
                    if (File.Exists(path)) File.Replace(test, path, null);
                    else File.Move(test, path);
                }
                finally { File.Delete(test); }
            }
        }

        bool ReferencesIcons(byte[] data)
        {
            if (data.Length == 0) return false;
            string prefix = storage + Path.DirectorySeparatorChar;
            bool HasPath(string text) => text.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0;
            // Shell links can contain unaligned UTF-16 strings. desktop.ini
            // can be Unicode in either byte order, UTF-8, or the system code page.
            return HasPath(Encoding.Unicode.GetString(data)) ||
                   HasPath(Encoding.Unicode.GetString(data, 1, data.Length - 1)) ||
                   HasPath(Encoding.Default.GetString(data)) ||
                   (data[0] == 0xFE && HasPath(Encoding.BigEndianUnicode.GetString(data))) ||
                   (data[0] == 0xEF && HasPath(Encoding.UTF8.GetString(data)));
        }

        // Even when a backup was removed or a themed shortcut was renamed,
        // cleanup must not delete an icon still in use by the Windows shell.
        public bool UsesOurFiles()
        {
            string prefix = storage + Path.DirectorySeparatorChar;
            foreach (var target in Inventory(checkReferences: true))
            {
                if (target.RegistryIcon)
                {
                    if (Read(target).Value?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true) return true;
                }
                else if (ReferencesIcons(File.ReadAllBytes(target.Path))) return true;
            }
            return false;
        }

        // If another program changed a themed link, preserve that change and
        // remove only the icon reference. Never restore an unrelated replacement.
        Record Original(Target target, Record current, Record old)
        {
            if (target.RestoreOnly && !target.RegistryIcon &&
                (current.Value == null || !ReferencesIcons(Convert.FromBase64String(current.Value))))
                return current;
            if (old.Applied == current.Digest || old.Previous == current.Digest) return old;
            if (current.Value == null) return current;
            string prefix = storage + Path.DirectorySeparatorChar;
            if (target.RegistryIcon)
                return current.Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? old : current;
            if (!ReferencesIcons(Convert.FromBase64String(current.Value))) return current;
            return Change(target, current, ",0", old);
        }

        sealed class Edit
        {
            public Target Target;
            public Record Before, After;
        }

        static void CheckInventory(Journal journal, List<Target> targets)
        {
            // A missing file may have been deleted. If a surviving item was
            // redirected or became read-only, keep its backup and ICO files.
            var live = new HashSet<string>(targets.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);
            foreach (string id in journal.Entries.Keys)
            {
                if (live.Contains(id)) continue;
                string[] parts = id.Split('|');
                if (parts.Length != 3 || parts[0] == "Desktop" || parts[1].Length < 3 ||
                    parts[1].Substring(1, 2) != @":\") throw new InvalidDataException("Список прежних иконок изменился.");
                try { File.GetAttributes(parts[1]); }
                catch (FileNotFoundException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                throw new IOException("Не удалось получить доступ к «" + Path.GetFileName(parts[1]) +
                    "». Проверьте права на файл и повторите операцию. Копия сохранена.");
            }
        }

        public int ApplySelected(Palette p, HashSet<string> include) =>
            Apply(p, role => IconArt.FileBytes(role, p), include);

        public int Apply(Palette p, Dictionary<string, byte[]> files, HashSet<string> include = null) =>
            Apply(p, role => files.TryGetValue(role, out var bytes) ? bytes : null, include);

        static bool Unavailable(Exception error) =>
            error is UnauthorizedAccessException || error is FileNotFoundException ||
            error is DirectoryNotFoundException || (error is IOException &&
                ((error.HResult & 0xFFFF) == 32 || (error.HResult & 0xFFFF) == 33)); // sharing or lock violation

        int Apply(Palette p, Func<string, byte[]> render, HashSet<string> include)
        {
            using (Lock())
            {
                byte[] previous = CanRestore ? File.ReadAllBytes(Backup) : null;
                var journal = previous == null ? new Journal { CreatedFolder = !Directory.Exists(Extra) } : ReadJournal(previous);
                var targets = Inventory(journal);
                if (preview != null && !preview.SetEquals(targets.Where(t => !t.Frequent && !t.RestoreOnly).Select(t => t.Id)))
                    throw new IOException("Список ярлыков изменился. Откройте список ещё раз перед применением.");
                preview = null;
                CheckInventory(journal, targets);
                var edits = new List<Edit>();
                foreach (var t in targets)
                {
                    if (t.RestoreOnly || (t.Frequent && include == null) || (include != null && !include.Contains(t.Label))) continue;
                    journal.Entries.TryGetValue(t.Id, out var saved);
                    Record before, after;
                    try
                    {
                        before = Read(t);
                        if (t.Type == Kind.Extra && before.Value != null &&
                            (saved == null || (saved.Applied != before.Digest && saved.Previous != before.Digest))) continue;
                        if (t.Type == Kind.Link && before.Value == null) continue;
                        after = Change(t, before, IconPath(p, t.Role) + ",0");
                    }
                    // Skip unavailable new files only during preparation. Once
                    // committed, a failure must roll back the entire operation.
                    catch (Exception ex) when (saved == null && !t.RegistryIcon && Unavailable(ex)) { continue; }
                    catch (NotSupportedException) when (t.Type == Kind.Link || t.Type == Kind.Extra) { continue; }
                    catch (COMException) when (saved == null) { continue; } // unsupported shortcut
                    catch (InvalidDataException) when (saved == null && t.Type == Kind.Folder) { continue; }
                    var original = saved == null ? before : Original(t, before, saved);
                    original.Previous = before.Digest;
                    original.Applied = after.Digest;
                    journal.Entries[t.Id] = original;
                    edits.Add(new Edit { Target = t, Before = before, After = after });
                }
                if (edits.Count == 0) throw new IOException("Нет доступных объектов для выбранных иконок.");
                SaveIcons(p, edits.Select(edit => edit.Target.Role), render);
                journal.PaletteKey = p.Key;
                LocalFiles.AtomicWrite(Backup, Encode(journal), previous != null);
                var applied = new Stack<Edit>();
                IEnumerable<Edit> notify = applied;
                bool extraExisted = Directory.Exists(Extra);
                try
                {
                    foreach (var edit in edits)
                    {
                        if (edit.Before.Digest == edit.After.Digest) continue;
                        var current = Read(edit.Target);
                        if (current.Digest != edit.Before.Digest && (current.Value != null || edit.Before.Value != null))
                            throw new IOException("Во время применения изменился объект " + edit.Target.Label);
                        applied.Push(edit);
                        Write(edit.Target, edit.After, edit.Before.Value != null);
                    }
                    // A pin can retain the same path while its .ico or the shell's
                    // cached image changes. Notify once, without adding rollback work.
                    notify = applied.Union(edits.Where(e => e.Target.Taskbar));
                }
                catch (Exception failure)
                {
                    var errors = new List<Exception> { failure };
                    foreach (var edit in applied)
                        try
                        {
                            var current = Read(edit.Target);
                            if (current.Digest == edit.Before.Digest) continue;
                            if (current.Digest != edit.After.Digest)
                                throw new IOException("Объект изменился: " + edit.Target.Label);
                            Write(edit.Target, edit.Before);
                        }
                        catch (Exception error) { errors.Add(error); }
                    if (errors.Count > 1)
                        throw new AggregateException("Не все иконки восстановлены. Копия сохранена. Повторите восстановление.", errors);
                    if (previous != null) LocalFiles.AtomicWrite(Backup, previous, true);
                    else { File.Delete(Backup); Clean(journal); }
                    throw;
                }
                finally
                {
                    lock (statusLock) status = default;
                    // Report what actually remains, including after a rollback.
                    RefreshIcons(notify.Select(e => (e.Target, e.Before.Value != null)), extraExisted);
                }
                return edits.Select(e => e.Target.Label).Distinct().Count();
            }
        }

        public void Restore()
        {
            using (Lock())
            {
                var journal = ReadJournal();
                var targets = Inventory(journal);
                CheckInventory(journal, targets);
                var errors = new List<Exception>();
                var changed = new List<(Target, bool)>();
                bool extraExisted = Directory.Exists(Extra);
                try
                {
                    foreach (var t in targets)
                    {
                        if (!journal.Entries.TryGetValue(t.Id, out var old)) continue;
                        try
                        {
                            var current = Read(t);
                            var desired = Original(t, current, old);
                            if (current.Digest == desired.Digest) continue;
                            if (Read(t).Digest != current.Digest) throw new IOException("Объект изменился. Повторите восстановление.");
                            changed.Add((t, current.Value != null));
                            Write(t, desired);
                        }
                        catch (Exception ex) { errors.Add(new IOException(t.Label + " — " + ex.Message, ex)); }
                    }
                    if (errors.Count > 0)
                        throw new AggregateException("Не все иконки восстановлены. Копия сохранена. " + errors[0].Message, errors);
                    if (UsesOurFiles())
                        throw new IOException("Сохранились ссылки на иконки KittyApp. Верните перемещённые ярлыки на место или смените их значки и повторите восстановление. Копия сохранена.");
                    File.Delete(Backup);
                    lock (statusLock) status = default;
                    Clean(journal);
                }
                finally { RefreshIcons(changed, extraExisted); }
            }
        }

        void Clean(Journal journal)
        {
            void RemoveEmpty(string path)
            {
                if (Local(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path);
            }
            try
            {
                if (journal.CreatedFolder) RemoveEmpty(Extra);
                foreach (var p in Palette.All)
                {
                    string dir = Path.Combine(storage, p.Key);
                    if (!Local(dir)) continue;
                    foreach (var role in IconArt.Roles) File.Delete(IconPath(p, role));
                    RemoveEmpty(dir);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }
    }
}
