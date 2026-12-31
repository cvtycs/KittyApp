using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BowCursor
{
    internal static class Cleanup
    {
        public static void Run()
        {
            var app = Installation.Running;
            if (app == null || UpdateStore.Elevated)
                throw new IOException("Откройте KittyApp без прав администратора и повторите очистку.");
            app.Reset(RestoreWindows);
        }

        internal static void RestoreWindows() =>
            Restore(CompanionStartup.User(), SchemeManager.Windows(), IconManager.Windows());

        internal static void Restore(CompanionStartup companion, SchemeManager cursors, IconManager icons)
        {
            var state = cursors.ReadState();
            if (!state.CanRestore && state.UsesOurFiles) throw CursorError();
            // Validate both backups before changing either part of a mixed theme.
            if (state.CanRestore) RegistrySnapshot.Read(cursors.BackupPath);
            bool restoreIcons = icons.CanRestore;
            if (!restoreIcons && icons.UsesOurFiles())
                throw new IOException("Иконки KittyApp ещё используются, а копия прежних иконок не найдена. Файлы сохранены.");
            if (icons.HasFolderDefault) icons.SetFolderDefault(null);
            if (restoreIcons) icons.Restore();
            if (state.CanRestore) cursors.Restore();
            if (cursors.ReadState().UsesOurFiles) throw CursorError();
            companion.Disable();
            // 0.5.1 could already have deleted the journal and extra shortcuts
            // while Start retained their icons. A second cleanup must refresh too.
            if (!restoreIcons) icons.RefreshIcons();
        }

        static IOException CursorError() =>
            new IOException("Сначала выберите другую схему курсоров в параметрах мыши Windows.");

        internal static void CheckPath(string path)
        {
            if ((Directory.Exists(path) || File.Exists(path)) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Путь к данным KittyApp перенаправлен. Очистка остановлена.");
        }

        // A failed restore must leave the journal and all still-referenced files
        // available for a retry. Only the restore operations can retire journals.
        internal static void Clear(string profile, Action restore)
        {
            var themes = Path.Combine(profile, "Themes");
            var icons = Path.Combine(profile, "Icons");
            var app = Path.Combine(profile, "App");
            var backups = new[] { Path.Combine(profile, "original.bak"), Path.Combine(icons, "original.bak") };
            foreach (var dir in new[] { profile, app, themes, icons }) CheckPath(dir);
            foreach (var file in backups) CheckPath(file);
            foreach (var palette in Palette.All)
            {
                CheckPath(Path.Combine(themes, palette.Key));
                CheckPath(Path.Combine(icons, palette.Key));
            }
            restore();
            if (backups.Any(File.Exists))
                throw new IOException("Не удалось восстановить всё оформление Windows. Копии сохранены.");

            foreach (var palette in Palette.All)
            {
                ClearFolder(Path.Combine(themes, palette.Key), Role.All.Select(r => r.FileName));
                ClearFolder(Path.Combine(icons, palette.Key), IconArt.Roles.Select(r => r + ".ico"), ".ico");
            }
            Installation.RemoveEmpty(themes);
            ClearFolder(icons, Array.Empty<string>(), ".lnk", "original.bak");
            ClearFolder(profile, new[] { "favorites.txt", "view.txt", "theme-selection.txt", AppearanceOptions.FileName, AppearanceOptions.PictureName }, null, "original.bak");
            if (!Directory.Exists(app)) return;
            foreach (var dir in Directory.GetDirectories(app))
                if (Releases.ValidVersion(Path.GetFileName(dir), out _) &&
                    (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0)
                    ClearFolder(dir, Array.Empty<string>(), null, "KittyApp.exe", "BowCursor.exe");
            ClearFolder(app, new[] { "checked.txt" }, null, "installed.txt", "manual-only");
        }

        // Never delete a whole tree. Restrict interrupted writes to exact names
        // produced by LocalFiles.AtomicWrite and the temporary icon/link editors.
        static void ClearFolder(string folder, IEnumerable<string> names, string scratchExtension = null,
            params string[] tempOnly)
        {
            if (!Directory.Exists(folder)) return;
            CheckPath(folder);
            var owned = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
            foreach (var path in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(path);
                bool remove = owned.Contains(name);
                if (!remove && scratchExtension != null && Path.GetExtension(name) == scratchExtension)
                    remove = Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _);
                var target = OriginalName(name, ".tmp");
                if (target != null && (owned.Contains(target) || tempOnly.Contains(target))) remove = true;
                var download = OriginalName(target ?? name, ".download");
                if (download != null && tempOnly.Contains(download) && download.EndsWith(".exe")) remove = true;
                if (!remove) continue;
                CheckPath(path);
                File.Delete(path);
            }
            Installation.RemoveEmpty(folder);
        }

        static string OriginalName(string name, string extension)
        {
            if (Path.GetExtension(name) != extension) return null;
            string stem = Path.GetFileNameWithoutExtension(name);
            return Guid.TryParseExact(Path.GetExtension(stem).TrimStart('.'), "N", out _)
                ? Path.GetFileNameWithoutExtension(stem) : null;
        }
    }
}
