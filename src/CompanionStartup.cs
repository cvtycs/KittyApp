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

        public static CompanionStartup User() => new CompanionStartup(Registry.CurrentUser, UpdateStore.User(),
            (path, args) =>
            {
                using (var child = Process.Start(new ProcessStartInfo(path, args)
                {
                    // Do not hold an obsolete version directory open after an update.
                    WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    UseShellExecute = false
                }))
                    if (child == null) throw new IOException("Не удалось открыть KittyApp.");
            });

        const Decorations All = Decorations.Explorer | Decorations.Settings | Decorations.Store | Decorations.Taskbar | Decorations.Icons;
        // 0.5.2 drew duplicate icons over Explorer (64) and plates on every
        // taskbar button (32). Neither choice opts into the new taskbar style.
        internal const int LegacyHome = 64;
        static readonly Version LegacyVersion = new Version(0, 5, 2);
        static bool Valid(Decorations options) => options != Decorations.None && (options & ~All) == 0;
        static string Args(Palette p, Decorations options, Palette icons) =>
            Argument + " " + p.Key + " " + ((int)options).ToString(CultureInfo.InvariantCulture) +
            ((options & Decorations.Icons) != 0 ? " " + (icons ?? p).Key : "");
        static object Read(RegistryKey key) => key?.GetValue(Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

        // Never run or trust executable paths read from startup settings.
        Palette Parse(object value, out Version version, out Decorations options) =>
            Parse(value, out version, out options, out _);

        Palette Parse(object value, out Version version, out Decorations options, out Palette icons)
        {
            icons = null;
            version = null;
            options = Decorations.None;
            const string separator = "\" " + Argument + " ";
            string prefix = "\"" + store.Root + Path.DirectorySeparatorChar;
            if (!(value is string text) || !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            int end = text.IndexOf(Path.DirectorySeparatorChar, prefix.Length);
            if (end < 0 || !Releases.ValidVersion(text.Substring(prefix.Length, end - prefix.Length), out version)) return null;
            string command = "\"" + store.AppPath(version) + separator;
            if (!text.StartsWith(command, StringComparison.OrdinalIgnoreCase)) return null;
            string[] fields = text.Substring(command.Length).Split(' ');
            bool legacy = version == LegacyVersion;
            int allowed = (int)All | (legacy ? LegacyHome : 0);
            if (fields.Length < 2 || !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int bits)
                || bits == 0 || (bits & ~allowed) != 0) return null;
            bool extended = (bits & ((int)Decorations.Icons | LegacyHome)) != 0;
            if (fields.Length != (extended ? 3 : 2)) return null;
            if (extended)
            {
                icons = Palette.All.FirstOrDefault(item => item.Key == fields[2]);
                if (icons == null) return null;
            }
            if (legacy) bits &= ~(LegacyHome | (int)Decorations.TaskIcons);
            if ((bits & (int)Decorations.Icons) == 0) icons = null;
            var p = Palette.All.FirstOrDefault(item => item.Key == fields[0]);
            if (p != null) options = (Decorations)bits;
            return p;
        }

        Palette Preference(out Decorations options)
        {
            using (var startup = hive.OpenSubKey(RunKey)) return Parse(Read(startup), out _, out options);
        }
        public Palette Active => Preference(out _);
        public Palette IconColor
        {
            get
            {
                using (var startup = hive.OpenSubKey(RunKey))
                    return Parse(Read(startup), out _, out _, out var icons) != null ? icons : null;
            }
        }

        public void SetIcons(Palette color, Decorations selected)
        {
            var active = Preference(out var flags);
            var original = flags & ~Decorations.Icons;
            var combined = original | (selected & Decorations.Icons);
            if (combined == flags && selected == 0) return;
            if (combined == 0) Disable();
            else Enable(original != 0 ? active : color, combined, color);
        }
        public Decorations Options { get { Preference(out var flags); return flags; } }

        string VerifiedPath() => store.AppPath(store.Installed() ??
            throw new IOException("Не удалось проверить установленную копию KittyApp. Откройте установщик заново."));

        internal EventWaitHandle TryEnter()
        {
            var handle = new EventWaitHandle(false, EventResetMode.ManualReset, instance, out bool created);
            if (created) return handle;
            handle.Dispose();
            return null;
        }

        public void Enable(Palette p, Decorations flags, Palette icons = null)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (!Valid(flags)) throw new ArgumentOutOfRangeException(nameof(flags));
            using (var startup = hive.CreateSubKey(RunKey))
            {
                object old = Read(startup);
                if (old != null && Parse(old, out _, out _) == null)
                    throw new IOException("Название KittyApp в автозагрузке уже занято. Эта запись сохранена.");
                string path = VerifiedPath();
                string command = "\"" + path + "\" " + Args(p, flags, icons);
                if (command.Length > 260) throw new IOException("Путь к приложению слишком длинный для автозагрузки.");
                startup.SetValue(Name, command);
                try
                {
                    // A running companion reads palette changes itself.
                    if (EventWaitHandle.TryOpenExisting(instance, out var running)) running.Dispose();
                    else launch(path, Args(p, flags, icons));
                }
                catch
                {
                    if (Equals(Read(startup), command))
                    {
                        if (old == null) startup.DeleteValue(Name, false);
                        else startup.SetValue(Name, old);
                    }
                    throw;
                }
            }
        }

        // An update may retarget an existing subscription, never create one.
        public void Refresh()
        {
            object value;
            using (var startup = hive.OpenSubKey(RunKey)) value = Read(startup);
            var p = Parse(value, out var old, out var flags, out var icons);
            if (p == null || old >= UpdateStore.Current) return;
            // A legacy subscription with only the retired overlays must
            // stop instead of starting a companion with no work to do.
            if (flags == Decorations.None)
            {
                using (var startup = hive.OpenSubKey(RunKey, true))
                {
                    if (startup == null || !Equals(Read(startup), value)) return;
                    startup.DeleteValue(Name, false);
                }
                WaitForExit();
                return;
            }
            string path = VerifiedPath();
            string command = "\"" + path + "\" " + Args(p, flags, icons);
            if (command.Length > 260) throw new IOException("Слишком длинный путь для автозагрузки.");
            using (var startup = hive.OpenSubKey(RunKey, true))
            {
                if (startup == null || !Equals(Read(startup), value)) return;
                if (!EventWaitHandle.TryOpenExisting(instance, out var running))
                {
                    startup.SetValue(Name, command);
                    return;
                }

                // Version 0.5 observes removal of its opt-in once a second.
                // Ask only an already-running instance to exit and switch to
                // the verified new build, without killing another process.
                bool stopped;
                using (running)
                {
                    startup.DeleteValue(Name, false);
                    try { stopped = running.WaitOne(TimeSpan.FromSeconds(3)); }
                    finally { if (Read(startup) == null) startup.SetValue(Name, command); }
                }
                if (stopped && Equals(Read(startup), command)) launch(path, Args(p, flags, icons));
            }
        }

        public void Disable() => Disable(true);
        void Disable(bool wait)
        {
            if (Active != null)
                using (var startup = hive.OpenSubKey(RunKey, true))
                    if (Parse(Read(startup), out _, out _) != null) startup.DeleteValue(Name, false);
            if (wait) WaitForExit();
        }

        void WaitForExit()
        {
            if (EventWaitHandle.TryOpenExisting(instance, out var running))
                using (running)
                    if (!running.WaitOne(TimeSpan.FromSeconds(5)))
                        throw new IOException("Закройте помощника KittyApp на рабочем столе и повторите попытку.");
        }

        // Invoked only for the separate companion process, without opening the hub.
        public bool Run()
        {
            if (UpdateStore.Elevated || Options == Decorations.None) return false;
            var handle = TryEnter();
            if (handle == null) return false;
            try
            {
                var pet = new Companion(() => Active, () => launch(VerifiedPath(), ""), () => Disable(false), () => Options, () => IconColor);
                pet.Closed += (_, __) =>
                {
                    handle.Set();
                    handle.Dispose();
                    Application.Current.Shutdown();
                };
                pet.Start();
                return true;
            }
            catch { handle.Dispose(); throw; }
        }
    }
}
