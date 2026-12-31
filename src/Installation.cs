using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace BowCursor
{
    // All paths are derived from known Windows folders, never from registry values.
    internal sealed class Installation
    {
        internal const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KittyApp";
        static string Busy => Strings.InstallBusy;
        readonly UpdateStore store;
        readonly RegistryKey hive;
        readonly string[] linkFolders;
        FileStream session;
        internal static Installation Running { get; private set; }
        string FileName => store.AppPath(UpdateStore.Current);
        string Command => "\"" + FileName + "\" --uninstall";
        string Profile => Path.GetDirectoryName(store.Root);
        string Session => Path.Combine(store.Root, "session.lock");

        internal Installation(UpdateStore store, RegistryKey hive, params string[] linkFolders)
        {
            this.store = store;
            this.hive = hive;
            this.linkFolders = linkFolders;
        }

        static Installation User(UpdateStore store) => new Installation(store, Registry.CurrentUser,
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs));

        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        static bool Redirected(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        internal static void RemoveEmpty(string path)
        {
            if (Directory.Exists(path) && !Redirected(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                Directory.Delete(path);
        }

        void CheckStore()
        {
            Cleanup.CheckPath(Profile);
            Cleanup.CheckPath(store.Root);
            Cleanup.CheckPath(Session);
            Cleanup.CheckPath(Path.Combine(store.Root, "check.lock"));
        }

        // Cleanup and uninstall both need exclusive access to the profile.
        internal FileStream Enter(bool exclusive, string busy = null)
        {
            CheckStore();
            Directory.CreateDirectory(store.Root);
            try
            {
                return new FileStream(Session, FileMode.OpenOrCreate, exclusive ? FileAccess.ReadWrite : FileAccess.Read,
                    exclusive ? FileShare.None : FileShare.Read, 1, exclusive ? FileOptions.DeleteOnClose : FileOptions.None);
            }
            catch (IOException ex) { throw new IOException(busy ?? Busy, ex); }
        }

        internal void BeginSession() => session = Enter(false);
        internal void EndSession()
        {
            session?.Dispose();
            session = null;
        }

        internal void Reset(Action restore)
        {
            string retry = Strings.InstallRetry;
            // Hold the updater lock across both transitions. A second hub still
            // holding a shared session prevents any changes to the profile.
            CheckStore();
            using (var gate = store.TryLock() ?? throw new IOException(retry))
            {
                if (session == null || !IsRegistered(out bool current) || !current ||
                    store.Installed() != UpdateStore.Current)
                    throw new IOException(Strings.ReopenInstalled);
                EndSession();
                try
                {
                    using (Enter(true, retry))
                    {
                        Cleanup.Clear(Profile, restore);
                        CleanVersions(UpdateStore.Current);
                    }
                }
                finally { BeginSession(); }
            }
        }

        public static bool Prepare(UpdateStore store, bool daily)
        {
            if (UpdateStore.Elevated) return !daily;
            try
            {
                var app = User(store);
                var registered = app.IsRegistered(out bool current);
                if (!registered)
                {
                    if (daily) return true; // An existing BowCursor task cannot give installation consent.
                    if (new InstallationDialog(false, store.Enabled).ShowDialog() != true) return false;
                }
                app.BeginSession();
                Running = app;
                Application.Current.Exit += (_, __) => app.EndSession();
                if (!current || !File.Exists(app.FileName))
                {
                    store.MarkCurrent();
                    if (store.Installed() != UpdateStore.Current) throw new IOException(Busy);
                    app.Register(!registered);
                }
                else if (!daily && !Same(UpdateStore.Executable, app.FileName) && store.Installed() == null)
                {
                    if (!store.RecoverRecord() && store.Installed() == null) throw new IOException(Strings.ReopenInstaller);
                }
                // Never remove the old task's executable before moving its target.
                try
                {
                    CompanionStartup.User().Refresh();
                    if (store.Enabled) DailySchedule.Set(store, true);
                    app.CleanVersions(UpdateStore.Current);
                }
                catch (Exception) { /* Retry cleanup next launch. The Updates panel reports scheduling failures. */ }
                return true;
            }
            catch (Exception ex)
            {
                if (!daily) MessageBox.Show(ex.Message, Strings.InstallTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        internal bool IsRegistered(out bool current)
        {
            using (var key = hive.OpenSubKey(Key))
            {
                current = false;
                if (key == null) return false;
                if (!Same(key.GetValue("InstallLocation") as string, store.Root))
                    throw new IOException(Strings.InstallConflict);
                current = Same(key.GetValue("UninstallString") as string, Command);
                return true;
            }
        }

        internal void Register(bool first)
        {
            if (!File.Exists(FileName)) throw new FileNotFoundException(Strings.InstallationMissing);
            if (IsRegistered(out var current) && current) return;
            ChangeLinks(false, first);
            using (var key = hive.CreateSubKey(Key))
            {
                key.SetValue("InstallLocation", store.Root);
                key.SetValue("DisplayName", "KittyApp");
                key.SetValue("DisplayVersion", Releases.Display(UpdateStore.Current));
                key.SetValue("DisplayIcon", "\"" + FileName + "\",0");
                key.SetValue("NoModify", 1);
                key.SetValue("NoRepair", 1);
                key.SetValue("UninstallString", Command);
                key.Flush();
            }
        }

        bool OwnedTarget(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            var folder = Path.GetDirectoryName(path);
            return folder != null && Releases.ValidVersion(Path.GetFileName(folder), out var version)
                && Same(path, store.AppPath(version));
        }

        void ChangeLinks(bool remove, bool first)
        {
            foreach (var dir in linkFolders.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(dir)) continue;
                string path = Path.Combine(dir, "KittyApp.lnk");
                bool exists = File.Exists(path);
                if ((!exists && !first) || (exists && Redirected(path))) continue;
                if (!exists) Directory.CreateDirectory(dir);
                using (var link = new ShellShortcut(path))
                {
                    if (exists && (!OwnedTarget((string)link.TargetPath) || !string.IsNullOrEmpty((string)link.Arguments)))
                        continue; // An unrelated shortcut with the same name belongs to the user.
                    if (remove) File.Delete(path);
                    else
                    {
                        link.TargetPath = FileName;
                        link.Description = "KittyApp";
                        link.WorkingDirectory = Path.GetDirectoryName(FileName);
                        link.IconLocation = FileName + ",0";
                        link.Save();
                    }
                }
            }
        }

        // Delete only known application binaries in matching numeric version folders.
        // No recursive deletion, including on uninstall. Ignore foreign files and links.
        internal void CleanVersions(Version keepFrom)
        {
            foreach (var dir in Directory.EnumerateDirectories(store.Root).OrderBy(d => Same(d, Path.GetDirectoryName(FileName))))
            {
                if (!Releases.ValidVersion(Path.GetFileName(dir), out var version) || Redirected(dir)) continue;
                // BowCursor 1.x predates KittyApp 0.5, regardless of numeric version.
                string legacy = Path.Combine(dir, "BowCursor.exe");
                if (version.Major == 1 && File.Exists(legacy)) CleanBinary(legacy, version, keepFrom);
                if (keepFrom == null || version < keepFrom) CleanBinary(store.AppPath(version), version, keepFrom);
            }
        }

        void CleanBinary(string path, Version version, Version keepFrom)
        {
            try
            {
                if (File.Exists(path) && !Redirected(path))
                {
                    var info = AssemblyName.GetAssemblyName(path);
                    if (info.Name != Path.GetFileNameWithoutExtension(path) || info.Version.ToString(3) != version.ToString()) return;
                    if (Same(path, UpdateStore.Executable))
                    {
                        // Windows cannot delete a mapped executable. Rename ONLY the
                        // confirmed installed copy into the user's temp directory.
                        if (keepFrom == null) File.Move(path, Path.Combine(Path.GetTempPath(), "KittyApp-" + Guid.NewGuid().ToString("N") + ".tmp"));
                    }
                    else File.Delete(path);
                }
                RemoveEmpty(Path.GetDirectoryName(path));
            }
            catch (BadImageFormatException) { }
            catch (IOException) when (keepFrom != null) { } // An old version may be open.
            catch (UnauthorizedAccessException) when (keepFrom != null) { }
        }

        public static bool HandleStartup(UpdateStore store, string[] args)
        {
            if (args.Length != 1 || args[0] != "--uninstall") return false;
            try
            {
                var app = User(store);
                if (UpdateStore.Elevated || !app.IsRegistered(out bool current) || !current || !Same(UpdateStore.Executable, app.FileName))
                    throw new IOException(Strings.UninstallAsUser);
                if (new InstallationDialog(true, store.Enabled).ShowDialog() != true) return true;
                Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                app.Remove(() =>
                {
                    Cleanup.RestoreWindows();
                    DailySchedule.Set(store, false);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Strings.UninstallTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return true;
        }

        internal void Remove(Action restore)
        {
            CheckStore();
            using (var gate = store.TryLock() ?? throw new IOException(Busy))
            using (Enter(true))
            {
                if (!IsRegistered(out bool current) || !current) throw new IOException(Busy);
                Cleanup.Clear(Profile, restore);
                ChangeLinks(true, false);
                foreach (var name in new[] { "manual-only", "installed.txt" }) File.Delete(Path.Combine(store.Root, name));
                CleanVersions(null);
                hive.DeleteSubKey(Key, false);
            }
            RemoveEmpty(store.Root);
            RemoveEmpty(Profile);
        }
    }
}
