using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Text;

namespace BowCursor
{
    // Keep each release in a separate directory. Even an old copy left in
    // Downloads forwards to the latest verified local version on the next run.
    internal sealed class UpdateStore
    {
        public static readonly string Executable = typeof(UpdateStore).Assembly.Location;
        public static readonly Version Current = new Version(typeof(UpdateStore).Assembly.GetName().Version.ToString(3));
        public readonly string Root;
        public UpdateStore(string root) { Root = Path.GetFullPath(root); }
        public static UpdateStore User() => new UpdateStore(Path.Combine(SchemeManager.UserFolder, "App"));
        string ActiveFile => Path.Combine(Root, "installed.txt");
        string CheckedFile => Path.Combine(Root, "checked.txt");
        string DisabledFile => Path.Combine(Root, "manual-only");
        public string AppPath(Version v) => Path.Combine(Root, v.ToString(3), "KittyApp.exe");

        void WriteCurrent(string digest) => LocalFiles.AtomicWrite(ActiveFile,
            Encoding.UTF8.GetBytes(Current.ToString(3) + "\n" + digest), true);

        public void MarkCurrent()
        {
            Directory.CreateDirectory(Root);
            using (var gate = TryLock())
            {
                if (gate == null || Installed() >= Current) return;
                string path = CopyCurrent();
                if (!ValidAssembly(path, Current)) throw new InvalidDataException(Strings.VerifyVersion);
                var digest = Releases.Digest(File.ReadAllBytes(path));
                WriteCurrent(digest);
            }
        }

        // Reopening the downloaded installer can recover a missing version
        // record after an interrupted write. Never bless an installed binary
        // based only on its version or replace a different same-version build.
        internal bool RecoverRecord()
        {
            string path = AppPath(Current);
            if (string.Equals(path, Executable, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return false;
            using (var gate = TryLock())
            {
                if (gate == null || Installed() != null) return false;
                Cleanup.CheckPath(Path.GetDirectoryName(path));
                Cleanup.CheckPath(path);
                Cleanup.CheckPath(ActiveFile);
                var source = new FileInfo(Executable);
                if (source.Length > 32 * 1024 * 1024 || source.Length != new FileInfo(path).Length) return false;
                string digest = Releases.Digest(File.ReadAllBytes(Executable));
                if (Releases.Digest(File.ReadAllBytes(path)) != digest || !ValidAssembly(path, Current)) return false;
                WriteCurrent(digest);
                return true;
            }
        }

        public bool Enabled
        {
            get => !File.Exists(DisabledFile);
            set
            {
                Directory.CreateDirectory(Root);
                if (value) File.Delete(DisabledFile);
                else LocalFiles.AtomicWrite(DisabledFile, Array.Empty<byte>(), true);
            }
        }

        public DateTime? LastCheck
        {
            get
            {
                try
                {
                    if (File.Exists(CheckedFile) && DateTime.TryParseExact(File.ReadAllText(CheckedFile), "O",
                        CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)) return date.ToLocalTime();
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return null;
            }
        }
        public bool Due => LastCheck?.Date != DateTime.Today;
        public void MarkChecked() => LocalFiles.AtomicWrite(CheckedFile, Encoding.UTF8.GetBytes(
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)), true);
        public FileStream TryLock()
        {
            try
            {
                return new FileStream(Path.Combine(Root, "check.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
            catch (IOException) { return null; }
        }

        static bool ValidAssembly(string file, Version version)
        {
            var info = AssemblyName.GetAssemblyName(file);
            return info.Name == "KittyApp" && info.Version.ToString(3) == version.ToString(3);
        }

        public Version Installed() => Installed(out _);

        internal Version Installed(out string digest)
        {
            digest = null;
            try
            {
                if (!File.Exists(ActiveFile) || new FileInfo(ActiveFile).Length > 1024) return null;
                var fields = File.ReadAllLines(ActiveFile);
                if (fields.Length != 2 || !Releases.ValidVersion(fields[0], out var v)) return null;
                var file = AppPath(v);
                if (!File.Exists(file) || new FileInfo(file).Length > 32 * 1024 * 1024 ||
                    fields[1] != Releases.Digest(File.ReadAllBytes(file)) || !ValidAssembly(file, v)) return null;
                digest = fields[1];
                return v;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is BadImageFormatException) { return null; }
        }

        public void Install(Version version, Releases.Asset asset, byte[] bytes, bool repair = false)
        {
            if (bytes.Length != asset.size || Releases.Digest(bytes) != asset.digest)
                throw new InvalidDataException(Strings.ChecksumMismatch);
            var file = AppPath(version);
            if (repair && (version != Current || Installed() != version))
                throw new InvalidDataException(Strings.InstalledChanged);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".download";
            string backup = repair ? file + "." + Guid.NewGuid().ToString("N") + ".tmp" : null;
            try
            {
                LocalFiles.AtomicWrite(temp, bytes, false);
                if (!ValidAssembly(temp, version)) throw new InvalidDataException(Strings.VersionMismatch);
                if (repair)
                {
                    // The running hub or companion may still have the installed image mapped.
                    // Never write to it in place, or try to force a running process to quit.
                    try
                    {
                        using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                        File.Replace(temp, file, backup);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        throw new InvalidDataException(Releases.CloseInstalled, e);
                    }
                }
                else if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
                try
                {
                    LocalFiles.AtomicWrite(ActiveFile, Encoding.UTF8.GetBytes(version.ToString(3) + "\n" + asset.digest), true);
                }
                catch
                {
                    if (repair) File.Replace(backup, file, null);
                    throw;
                }
                if (repair) File.Delete(backup);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public static bool Elevated
        {
            get
            {
                using (var identity = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public bool StartNewer(bool daily, string approvedDigest = null, System.Windows.Window owner = null)
        {
            if (Elevated) return false;
            var installed = Installed(out var digest);
            if (installed == null || installed < Current ||
                (installed == Current && (daily || digest != approvedDigest))) return false;
            using (var child = Process.Start(new ProcessStartInfo
            {
                FileName = AppPath(installed),
                Arguments = daily ? "--daily-check" : UpdateDisplay.Arguments(owner),
                WorkingDirectory = Path.GetDirectoryName(AppPath(installed)),
                UseShellExecute = false
            }))
                return child != null;
        }

        public string LocalRunner()
        {
            // Registering the daily task must not copy an external build over a
            // verified installation of the same version and invalidate installed.txt.
            var installed = Installed();
            if (installed == null) throw new IOException(Strings.VerifyCopy);
            return AppPath(installed);
        }

        string CopyCurrent()
        {
            var target = AppPath(Current);
            if (string.Equals(target, Executable, StringComparison.OrdinalIgnoreCase)) return target;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!File.Exists(target) || Releases.Digest(File.ReadAllBytes(Executable)) != Releases.Digest(File.ReadAllBytes(target)))
                LocalFiles.AtomicWrite(target, File.ReadAllBytes(Executable), true);
            return target;
        }
    }
}
