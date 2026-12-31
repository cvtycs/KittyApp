using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using static BowCursor.RegistrySnapshot;

namespace BowCursor
{
    internal sealed class DesktopState
    {
        public string Scheme;
        public Palette Active;
        public int Size;
        public bool CanRestore;
        public bool UsesOurFiles;
        public bool SavedForLogin;
    }

    internal sealed class SchemeManager
    {
        static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        // Keep absolute paths of active cursor files when upgrading from BowCursor.
        public static readonly string UserFolder = Path.Combine(Local,
            Directory.Exists(Path.Combine(Local, "BowCursor")) && !Directory.Exists(Path.Combine(Local, "KittyApp"))
                ? "BowCursor" : "KittyApp");
        public static SchemeManager Windows() => new SchemeManager(Registry.CurrentUser, UserFolder, ReloadWindows);
        readonly RegistryKey root;
        readonly string folder;
        readonly Action reload;
        internal string BackupPath => Path.Combine(folder, "original.bak");

        internal SchemeManager(RegistryKey root, string folder, Action reload)
        {
            this.root = root; this.folder = Path.GetFullPath(folder); this.reload = reload;
        }

        string ThemeDir(Palette p) => Path.Combine(folder, "Themes", p.Key);
        internal string PathFor(Palette p, Role r) => Path.Combine(ThemeDir(p), r.FileName);

        public DesktopState ReadState()
        {
            var state = new DesktopState { CanRestore = File.Exists(BackupPath), Size = 32, Scheme = "Windows" };
            using (var key = root.OpenSubKey(Cursors))
            {
                if (key == null) return state;
                var name = key.GetValue("") as string;
                state.Scheme = string.IsNullOrWhiteSpace(name) ? "Своя схема" : name;
                if (key.GetValue("CursorBaseSize") is int size && size >= 32 && size <= 256) state.Size = size;
                var paths = Role.All.Select(r => key.GetValue(r.Key) as string ?? "").ToArray();
                string themeFolder = Path.Combine(folder, "Themes") + Path.DirectorySeparatorChar;
                state.UsesOurFiles = paths.Any(f => f.StartsWith(themeFolder, StringComparison.OrdinalIgnoreCase));
                if (state.UsesOurFiles)
                {
                    state.Active = Palette.All.FirstOrDefault(p => paths.SequenceEqual(
                        Role.All.Select(r => PathFor(p, r)), StringComparer.OrdinalIgnoreCase) && paths.All(File.Exists));
                    using (var schemes = root.OpenSubKey(Schemes))
                    using (var themes = root.OpenSubKey(Themes))
                        state.SavedForLogin = state.Active != null && (name == Name || name == LegacyName) &&
                            Equals(key.GetValue("Scheme Source"), 1) &&
                            Equals(themes?.GetValue(ThemeOption), 0) &&
                            string.Equals(schemes?.GetValue(name) as string, string.Join(",", paths), StringComparison.OrdinalIgnoreCase);
                }
            }
            return state;
        }

        // A per-profile file lock also serializes two copies opened from different folders.
        FileStream Lock()
        {
            Directory.CreateDirectory(folder);
            return new FileStream(Path.Combine(folder, "apply.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }

        public void Apply(Palette palette, int size, Dictionary<Role, byte[]> files, Action applyIcons = null)
        {
            if (size < 32 || size > 256) throw new ArgumentOutOfRangeException(nameof(size));
            using (Lock())
            {
                var old = ReadState();
                if (old.UsesOurFiles && !old.CanRestore)
                    throw new InvalidOperationException("Не найдена копия прежней схемы. Сначала выберите другую схему в параметрах мыши Windows.");
                bool legacy = old.CanRestore && Read(BackupPath).SchemeName == LegacyName;
                Directory.CreateDirectory(ThemeDir(palette));
                var paths = Role.All.Select(r => PathFor(palette, r)).ToArray();
                if (paths.Any(f => f.IndexOf(',') >= 0))
                    throw new InvalidOperationException("Windows не поддерживает запятую в пути к файлам схемы курсоров.");
                // Validate all files with User32 before modifying any registry values.
                foreach (var role in Role.All)
                {
                    var path = PathFor(palette, role);
                    var bytes = files[role];
                    if (!File.Exists(path) || !bytes.SequenceEqual(File.ReadAllBytes(path)))
                        LocalFiles.AtomicWrite(path, bytes, true);
                    using (CursorFiles.Load(path, size)) { }
                }
                var before = Capture(root, legacy);
                if (!old.CanRestore)
                {
                    LocalFiles.AtomicWrite(BackupPath, before.Encode(), false);
                    Read(BackupPath);
                }
                try
                {
                    Commit(before, () =>
                    {
                        using (var key = root.CreateSubKey(Schemes))
                        {
                            key.SetValue(before.SchemeName, string.Join(",", paths), RegistryValueKind.ExpandString);
                            key.Flush();
                        }
                        using (var key = root.CreateSubKey(Themes))
                        {
                            key.SetValue(ThemeOption, 0, RegistryValueKind.DWord);
                            key.Flush();
                        }
                        using (var key = root.CreateSubKey(Cursors))
                        {
                            foreach (var role in Role.All)
                                key.SetValue(role.Key, PathFor(palette, role), RegistryValueKind.ExpandString);
                            key.SetValue("", before.SchemeName, RegistryValueKind.String);
                            key.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                            key.SetValue("CursorBaseSize", size, RegistryValueKind.DWord);
                            key.Flush();
                        }
                    }, () =>
                    {
                        var state = ReadState();
                        return state.Active == palette && state.Size == size && state.SavedForLogin;
                    }, applyIcons);
                }
                catch (Exception ex) when (!(ex is AggregateException))
                {
                    if (!old.CanRestore) File.Delete(BackupPath);
                    throw;
                }
            }
        }

        public void Restore()
        {
            using (Lock())
            {
                var original = Read(BackupPath);
                bool legacy = original.SchemeName == LegacyName;
                var before = Capture(root, legacy);
                Commit(before, () => original.Write(root), () => Capture(root, legacy).Encode().SequenceEqual(original.Encode()));
                File.Delete(BackupPath);
            }
        }

        void Commit(RegistrySnapshot before, Action write, Func<bool> verify, Action afterVerify = null)
        {
            try
            {
                write();
                reload();
                if (!verify()) throw new IOException("Windows не сохранила все изменения схемы.");
                // Keep the cursor transaction open while the second part of a theme commits.
                afterVerify?.Invoke();
            }
            catch (Exception failure)
            {
                try
                {
                    before.Write(root);
                    reload();
                }
                catch (Exception rollback)
                {
                    throw new AggregateException("Не удалось применить изменения. " + failure.Message +
                        "\nПри восстановлении возникла ошибка. " + rollback.Message +
                        "\nКопия сохранена. Нажмите «Вернуть прежние».", failure, rollback);
                }
                throw;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);

        static void ReloadWindows() => ReloadWindows(SystemParametersInfo);

        internal static void ReloadWindows(Func<uint, uint, IntPtr, uint, bool> refresh)
        {
            // The profile is already saved above. On Windows 11 build 26300,
            // SPIF_UPDATEINIFILE makes SPI_SETCURSORS return FALSE with error 0.
            const uint SPI_SETCURSORS = 0x57, SPIF_SENDCHANGE = 2;
            if (refresh(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE) ||
                refresh(SPI_SETCURSORS, 0, IntPtr.Zero, 0)) return;
            int error = Marshal.GetLastWin32Error();
            throw new Win32Exception(error, "Windows не смогла перечитать схему курсоров." +
                (error == 0 ? "" : $" Код {error}. {new Win32Exception(error).Message}"));
        }
    }
}
