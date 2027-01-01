using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace BowCursor
{
    [Flags]
    internal enum Decorations { None = 0, Explorer = 1, Settings = 2, Store = 4, Taskbar = 8,
        StartIcons = 16, TaskIcons = 32, Icons = StartIcons | TaskIcons }

    // The opt-in and its palette are one visible Startup Apps entry. No extra
    // scheduled task or background service is needed for the desktop companion.
    internal sealed class CompanionStartup
    {
        public const string Argument = "--companion";
        internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name = "KittyApp";
        readonly RegistryKey hive;
        readonly UpdateStore store;
        readonly Action<string, string> launch;
        readonly string instance;

        internal CompanionStartup(RegistryKey root, UpdateStore store, Action<string, string> launch)
        {
            hive = root;
            this.store = store;
            this.launch = launch;
            instance = @"Local\KittyApp.Companion." + Releases.Digest(
                Encoding.UTF8.GetBytes(store.Root.ToUpperInvariant())).Substring(7, 32);
        }

        internal const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        internal const string PolicyKey = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        internal enum Approval { Allowed, Disabled, Policy, Unknown }

        // These are Windows' settings. Never change them, even on repair.
        internal Approval Permission
        {
            get
            {
                try
                {
                    using (var policy = hive.OpenSubKey(PolicyKey))
                        if (policy?.GetValue("DisableCurrentUserRun") is int n && n != 0) return Approval.Policy;
                    using (var approval = hive.OpenSubKey(ApprovalKey))
                    {
                        var value = Read(approval);
                        if (value == null) return Approval.Allowed;
                        // StartupApproved is not a public API. Only recognize
                        // known records. An unfamiliar one is not consent.
                        if (value is byte[] data && data.Length == 12)
                        {
                            switch (BitConverter.ToUInt32(data, 0))
                            {
                                case 2: case 6: return Approval.Allowed;
                                case 3: case 7: return Approval.Disabled;
                            }
                        }
                        return Approval.Unknown;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                    ex is System.Security.SecurityException) { return Approval.Unknown; }
            }
        }

        public static CompanionStartup User() => new CompanionStartup(Registry.CurrentUser, UpdateStore.User(), null);
        internal bool Elevated => launch == null && UpdateStore.Elevated;

        void Start(string path, string arguments)
        {
            if (launch != null) { launch(path, arguments); return; }
            using (var child = Process.Start(new ProcessStartInfo(path, arguments)
            {
                // Do not hold an obsolete version directory open after an update.
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                UseShellExecute = false
            }))
            {
                if (child == null) throw new IOException(Strings.OpenAppFailed);
                if (arguments.Length == 0) return;
                // Process.Start can succeed even when the child immediately
                // exits. A racing login launch is fine if it owns the lease.
                var watch = Stopwatch.StartNew();
                while (watch.ElapsedMilliseconds < 5000 && !child.WaitForExit(50))
                    if (Running && State != TrimState.Starting) return;
                if (!Running) throw new IOException(Strings.DecorNotStarted);
            }
        }

        const Decorations All = Decorations.Explorer | Decorations.Settings | Decorations.Store | Decorations.Taskbar | Decorations.Icons;
        // 0.5.2 drew duplicate icons over Explorer (64) and plates on every
        // taskbar button (32). Neither choice opts into the new taskbar style.
        internal const int LegacyHome = 64;
        static readonly Version LegacyVersion = new Version(0, 5, 2);
        static readonly Version VersionedArguments = new Version(0, 6, 2);
        static bool Valid(Decorations options) => options != Decorations.None && (options & ~All) == 0;
        static string Args(Palette p, Decorations options, Palette icons) =>
            Argument + " v2 " + p.Key + " " + ((int)options).ToString(CultureInfo.InvariantCulture) +
            ((options & Decorations.Icons) != 0 ? " " + (icons ?? p).Key : "");
        static object Read(RegistryKey key) => key?.GetValue(Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

        // Never run or trust executable paths read from startup settings.
        bool TryParse(object value, out Version version,
            out (Palette Color, Decorations Options, Palette Icons) selection)
        {
            selection = default;
            version = null;
            const string separator = "\" " + Argument + " ";
            string prefix = "\"" + store.Root + Path.DirectorySeparatorChar;
            if (!(value is string text) || !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            int end = text.IndexOf(Path.DirectorySeparatorChar, prefix.Length);
            if (end < 0 || !Releases.ValidVersion(text.Substring(prefix.Length, end - prefix.Length), out version)) return false;
            string command = "\"" + store.AppPath(version) + separator;
            if (!text.StartsWith(command, StringComparison.OrdinalIgnoreCase)) return false;
            string payload = text.Substring(command.Length);
            if (version >= VersionedArguments)
            {
                if (!payload.StartsWith("v2 ", StringComparison.Ordinal)) return false;
                payload = payload.Substring(3);
            }
            string[] fields = payload.Split(' ');
            bool legacy = version == LegacyVersion;
            int allowed = (int)All | (legacy ? LegacyHome : 0);
            if (fields.Length < 2 || !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int bits)
                || bits == 0 || (bits & ~allowed) != 0) return false;
            bool extended = (bits & ((int)Decorations.Icons | LegacyHome)) != 0;
            if (fields.Length != (extended ? 3 : 2)) return false;
            // An obsolete palette still identifies an entry written by KittyApp.
            // Keep the other part of a mixed selection if it is still available.
            var color = Palette.All.FirstOrDefault(item => item.Key == fields[0]);
            var icons = extended ? Palette.All.FirstOrDefault(item => item.Key == fields[2]) : null;
            if (color == null && !Catalog.RetiredKeys.Contains(fields[0])) return false;
            if (extended && icons == null && !Catalog.RetiredKeys.Contains(fields[2])) return false;
            if (legacy) bits &= ~(LegacyHome | (int)Decorations.TaskIcons);
            var options = (Decorations)bits;
            if (icons == null) options &= ~Decorations.Icons;
            if (color == null) options &= Decorations.Icons;
            if ((options & Decorations.Icons) == 0) icons = null;
            if (options != Decorations.None) selection = (color ?? icons, options, icons);
            return true;
        }

        object Command()
        {
            using (var startup = hive.OpenSubKey(RunKey)) return Read(startup);
        }

        // Read a single snapshot. Mixed palette/flag values during a live
        // change can otherwise look like an opt-out to a running companion.
        internal (Palette Color, Decorations Options, Palette Icons) Selection()
        {
            TryParse(Command(), out _, out var selection);
            return selection;
        }

        (Palette Color, Decorations Options, Palette Icons) ForThisVersion()
        {
            return TryParse(Command(), out var version, out var selection) && version == UpdateStore.Current
                ? selection : default;
        }

        // A locked startup key should not stop the rest of the catalog from
        // opening. Writes, sign-in and the diagnostics panel use strict reads.
        internal (Palette Color, Decorations Options, Palette Icons) DisplayChoice
        {
            get
            {
                try { return Selection(); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                    ex is System.Security.SecurityException) { return default; }
            }
        }
        public Palette Active => DisplayChoice.Color;
        public Palette IconColor => DisplayChoice.Icons;
        public Decorations Options => DisplayChoice.Options;
        internal TrimState State => CompanionSession.Read(instance);
        internal bool RequestRefresh() => CompanionSession.RequestRefresh(instance);
        internal bool Running
        {
            get
            {
                if (!EventWaitHandle.TryOpenExisting(instance, out var running)) return false;
                using (running) return !running.WaitOne(0);
            }
        }

        public void SetIcons(Palette color, Decorations selected)
        {
            var state = Selection();
            var original = state.Options & ~Decorations.Icons;
            var combined = original | (selected & Decorations.Icons);
            if (combined == state.Options && selected == 0) return;
            if (combined == 0) Disable();
            else Enable(original != 0 ? state.Color : color, combined, color);
        }

        static void Save(RegistryKey key, object command)
        {
            if (command == null) key.DeleteValue(Name, false);
            else key.SetValue(Name, command, RegistryValueKind.String);
            key.Flush();
            if (!Equals(Read(key), command)) throw new IOException(Strings.DecorNotSaved);
        }

        string VerifiedPath() => store.AppPath(store.Installed() ??
            throw new IOException(Strings.ReopenInstaller));

        internal EventWaitHandle TryEnter()
        {
            // A previous process can signal shutdown just before releasing
            // its last lease handle. Only retry a signaled, retiring instance.
            var watch = Stopwatch.StartNew();
            do
            {
                var handle = new EventWaitHandle(false, EventResetMode.ManualReset, instance, out bool created);
                if (created) return handle;
                using (handle) if (!handle.WaitOne(0)) return null;
                Thread.Sleep(10);
            } while (watch.ElapsedMilliseconds < 500);
            return null;
        }

        public void Enable(Palette p, Decorations flags, Palette icons = null)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (!Palette.All.Contains(p) || (icons != null && !Palette.All.Contains(icons)))
                throw new ArgumentException(nameof(p));
            if (!Valid(flags)) throw new ArgumentOutOfRangeException(nameof(flags));
            if (Elevated) throw new InvalidOperationException(Strings.OpenAsUser);
            using (var startup = hive.CreateSubKey(RunKey))
            {
                object old = Read(startup);
                if (!TryParse(old, out var previous, out _) && old != null)
                    throw new IOException(Strings.StartupConflict);
                var version = store.Installed() ?? throw new IOException(Strings.ReopenInstaller);
                var path = store.AppPath(version);
                var args = Args(p, flags, icons);
                string command = "\"" + path + "\" " + args;
                if (command.Length > 260) throw new IOException(Strings.AppPathTooLong);
                if (!Equals(old, Read(startup))) throw new IOException(Strings.DecorNotSaved);
                try
                {
                    Save(startup, command);
                    // Do not override a decision in Windows Startup Apps.
                    if (Permission != Approval.Allowed) return;
                    if (old != null && previous != version)
                        WaitForExit();
                    if (!Running && Equals(Read(startup), command)) Start(path, args);
                }
                catch
                {
                    if (Equals(Read(startup), command)) Save(startup, old);
                    throw;
                }
            }
        }

        // An update may retarget an existing subscription, never create one.
        public void Refresh()
        {
            if (Elevated) return;
            var value = Command();
            if (!TryParse(value, out var old, out var selection) || old >= UpdateStore.Current) return;
            var (p, flags, icons) = selection;
            if (flags == Decorations.None)
            {
                using (var startup = hive.OpenSubKey(RunKey, true))
                {
                    if (startup == null || !Equals(Read(startup), value)) return;
                    Save(startup, null);
                }
                WaitForExit();
                return;
            }
            string path = VerifiedPath();
            var args = Args(p, flags, icons);
            string command = "\"" + path + "\" " + args;
            if (command.Length > 260) throw new IOException(Strings.StartupPathTooLong);
            EventWaitHandle.TryOpenExisting(instance, out var previous);
            using (previous)
            {
                using (var startup = hive.OpenSubKey(RunKey, true))
                {
                    if (startup == null || !Equals(Read(startup), value)) return;
                    // One replacement, never an empty Run value. The v2 marker
                    // makes older readers retire on their next preference poll.
                    // Newer readers also retire on an executable version change.
                    Save(startup, command);
                }
                if (previous == null) return;
                if (!previous.WaitOne(TimeSpan.FromSeconds(5))) throw new IOException(Strings.CloseCompanion);
            }
            if (!Running && Permission == Approval.Allowed && Equals(Command(), command)) Start(path, args);
        }

        // Only the interactive hub can recover a missed sign-in. A daily
        // update, saved preview, icon journal or missing Run entry cannot.
        internal void Resume()
        {
            if (Elevated || Running || Permission != Approval.Allowed) return;
            object value = Command();
            if (!TryParse(value, out var version, out var selection) || version != UpdateStore.Current ||
                selection.Options == Decorations.None) return;
            if (store.Installed() != version) throw new IOException(Strings.ReopenInstaller);
            if (Equals(Command(), value) && !Running && Permission == Approval.Allowed)
                Start(store.AppPath(version), Args(selection.Color, selection.Options, selection.Icons));
        }

        public void Disable() => Disable(true);
        void Disable(bool wait)
        {
            var value = Command();
            if (TryParse(value, out _, out _))
                using (var startup = hive.OpenSubKey(RunKey, true))
                    if (startup != null && Equals(Read(startup), value)) Save(startup, null);
            if (wait) WaitForExit();
        }

        void WaitForExit()
        {
            if (EventWaitHandle.TryOpenExisting(instance, out var running))
                using (running)
                    if (!running.WaitOne(TimeSpan.FromSeconds(5)))
                        throw new IOException(Strings.CloseCompanion);
        }

        // Invoked only for the separate companion process, without opening the hub.
        public bool Run(TaskbarTrim taskbar = null)
        {
            if (Elevated || ForThisVersion().Options == Decorations.None) return false;
            var permission = Permission;
            if (permission == Approval.Disabled || permission == Approval.Policy) return false;
            var handle = TryEnter();
            if (handle == null) return false;
            CompanionSession session = null;
            try
            {
                session = new CompanionSession(instance);
                var pet = new Companion(ForThisVersion, () => Start(VerifiedPath(), ""), () => Disable(false), session, taskbar);
                pet.Closed += (_, __) =>
                {
                    session.Dispose();
                    handle.Set();
                    handle.Dispose();
                    Application.Current.Shutdown();
                };
                pet.Start();
                return true;
            }
            catch { session?.Dispose(); handle.Dispose(); throw; }
        }
    }
}
