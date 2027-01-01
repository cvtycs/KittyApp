using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Windows;
using Microsoft.Win32;

namespace BowCursor
{
    internal sealed partial class IconManager
    {
        internal bool HasFolderDefault => testRoot == null ? MachineFolders.CanRestore : MachineFolders.Owned(root, "test");
        internal Palette FolderDefault => testRoot == null ? MachineFolders.Active : MachineFolders.Current(root);
        internal void SetFolderDefault(Palette color)
        {
            if (testRoot == null) MachineFolders.Request(color);
            else
            {
                MachineFolders.Set(root, Path.Combine(testRoot, "MachineIcons"), color);
                TestNotification?.Invoke(ShellChange.Associations, null);
                TestNotification?.Invoke(ShellChange.UpdateDirectory, ShellRefresh.QuickAccess);
            }
        }
    }

    // One opt-in, machine-wide pair of generic shell icons. No traversal of
    // user folders, changes to thumbnails, or modification of Explorer files.
    internal static class MachineFolders
    {
        internal const string ShellPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons";
        const string Backup = @"SOFTWARE\KittyApp\FolderIcons";
        const string Argument = "--folder-icons";
        static readonly string[] Slots = { "3", "4" };
        static RegistryKey Machine() => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        static string User()
        {
            using (var identity = WindowsIdentity.GetCurrent()) return identity.User.Value;
        }

        static string FileName(string directory, string key) => Path.Combine(directory, "folder-" + key + ".ico");
        static object Value(RegistryKey key, string name) =>
            key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

        // A missing value is distinct from an empty string or a REG_EXPAND_SZ.
        static (string Text, RegistryValueKind Kind) Read(RegistryKey key, string name, bool saved = false)
        {
            var value = Value(key, name);
            if (saved ? value is int n && n == 0 : value == null) return default;
            if (value is string text) return (text, key.GetValueKind(name));
            throw new InvalidDataException(Strings.FolderReadFailed);
        }

        static void Write(RegistryKey key, string name, (string Text, RegistryValueKind Kind) value, bool save = false)
        {
            if (value.Text != null) key.SetValue(name, value.Text, value.Kind);
            else if (save) key.SetValue(name, 0, RegistryValueKind.DWord);
            else key.DeleteValue(name, false);
        }

        internal static Palette Current(RegistryKey root)
        {
            using (var state = root.OpenSubKey(Backup))
            using (var shell = root.OpenSubKey(ShellPath))
            {
                string key = Value(state, "Palette") as string;
                var palette = Palette.All.FirstOrDefault(p => p.Key == key);
                if (palette == null || !(Value(shell, "3") is string icon) || !icon.EndsWith(",0", StringComparison.Ordinal)) return null;
                string path = icon.Substring(0, icon.Length - 2);
                return path.Length > 3 && path[1] == ':' && path[2] == '\\' && Value(shell, "4") as string == icon &&
                    Path.GetFileName(path) == FileName("", palette.Key) && File.Exists(path) ? palette : null;
            }
        }

        internal static bool Owned(RegistryKey root, string user)
        {
            using (var state = root.OpenSubKey(Backup))
                return Value(state, "Owner") as string == user;
        }

        internal static bool CanRestore
        {
            get
            {
                using (var root = Machine()) return Owned(root, User());
            }
        }

        internal static Palette Active
        {
            get
            {
                using (var root = Machine()) return Owned(root, User()) ? Current(root) : null;
            }
        }

        // All destinations come from the installed program and Windows, never
        // from the command line, a profile path, or a previous registry value.
        internal static void Set(RegistryKey root, string directory, Palette palette, string owner = "test")
        {
            if (palette != null && !Palette.All.Contains(palette)) throw new ArgumentException(nameof(palette));
            if (directory.Contains(",") || !Path.IsPathRooted(directory)) throw new IOException(Strings.SystemIconsUnavailable);
            Cleanup.CheckPath(directory);
            using (var existing = root.OpenSubKey(Backup))
            {
                var previous = Value(existing, "Owner") as string;
                if (previous != null && previous != owner)
                    throw new IOException(Strings.RestoreOtherAccount);
                if (previous == null && palette == null) return;
            }
            Directory.CreateDirectory(directory);
            Cleanup.CheckPath(directory);
            using (var gate = new FileStream(Path.Combine(directory, "folders.lock"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
            using (var shell = root.CreateSubKey(ShellPath))
            using (var state = root.CreateSubKey(Backup))
            {
                string prior = Value(state, "Owner") as string;
                if (prior != null && prior != owner) throw new IOException(Strings.OtherAccount);
                if (prior == null && palette == null) return;
                var before = Slots.Select(n => Read(shell, n)).ToArray();
                var original = prior == null ? before : Slots.Select(n => Read(state, n, true)).ToArray();
                var paths = Catalog.InstalledKeys.Select(key => FileName(directory, key)).ToArray();
                bool Ours(string value) => paths.Any(path => string.Equals(path + ",0", value, StringComparison.OrdinalIgnoreCase));
                if (prior == null && before.Any(v => Ours(v.Text)))
                    throw new IOException(Strings.OriginalIconsMissing);
                string file = palette == null ? null : FileName(directory, palette.Key);
                if (file != null)
                {
                    if (prior != null && before.Where((v, i) => !Ours(v.Text) && v != original[i]).Any())
                        throw new IOException(Strings.IconChangedOutside);
                    Cleanup.CheckPath(file);
                    var bytes = IconArt.FileBytes("folder", palette);
                    string digest = Releases.Digest(bytes);
                    string stored = Value(state, palette.Key) as string;
                    string existingHash = File.Exists(file) ? Releases.Digest(File.ReadAllBytes(file)) : null;
                    if (existingHash != null && existingHash != stored && (prior == null || existingHash != digest))
                        throw new IOException(Strings.IconReplaced);
                    if (prior == null)
                    {
                        for (int i = 0; i < Slots.Length; i++) Write(state, Slots[i], original[i], true);
                        state.SetValue("Owner", owner);
                        state.Flush();
                    }
                    // Track the installed artwork across versions, even if the
                    // drawing engine changes. Never overwrite an unrelated file.
                    if (existingHash != digest) LocalFiles.AtomicWrite(file, bytes, existingHash != null);
                    state.SetValue(palette.Key, digest);
                    state.Flush();
                }
                int written = 0;
                try
                {
                    for (int i = 0; i < Slots.Length; i++)
                    {
                        string slot = Slots[i];
                        if (Read(shell, slot) != before[i]) throw new IOException(Strings.IconChanged);
                        if (file != null) shell.SetValue(slot, file + ",0", RegistryValueKind.String);
                        else if (Ours(before[i].Text)) Write(shell, slot, original[i]);
                        written++;
                    }
                    shell.Flush();
                    if (file != null)
                    {
                        state.SetValue("Palette", palette.Key);
                        state.Flush();
                    }
                }
                catch
                {
                    for (int i = 0; i < written; i++) Write(shell, Slots[i], before[i]);
                    shell.Flush();
                    throw;
                }
                if (file == null)
                {
                    // Preserve externally replaced files and icon assignments.
                    foreach (var key in Catalog.InstalledKeys)
                    {
                        string path = FileName(directory, key);
                        if (!File.Exists(path)) continue;
                        Cleanup.CheckPath(path);
                        if (shell.GetValueNames().Any(name => Value(shell, name) is string s &&
                            s.TrimStart(' ', '"').StartsWith(path, StringComparison.OrdinalIgnoreCase))) continue;
                        if (Value(state, key) as string == Releases.Digest(File.ReadAllBytes(path))) File.Delete(path);
                    }
                    root.DeleteSubKey(Backup, false);
                }
            }
            if (palette == null && !Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
        }

        // The helper has no installer, network access or paths supplied by its caller.
        internal static bool Handle(string[] args, out int result)
        {
            result = 1;
            if (args.Length == 0 || args[0] != Argument) return false;
            if (args.Length != 3 || !UpdateStore.Elevated) return true;
            var palette = Palette.All.FirstOrDefault(p => p.Key == args[1]);
            if (palette == null && args[1] != "restore") return true;
            try
            {
                string owner = new SecurityIdentifier(args[2]).Value;
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (string.IsNullOrEmpty(programs)) throw new IOException(Strings.MissingPrograms);
                using (var root = Machine()) Set(root, Path.Combine(programs, "KittyApp Folder Icons"), palette, owner);
                result = 0;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Strings.FolderDialog); }
            return true;
        }

        internal static void Request(Palette palette)
        {
            if (palette == null && !CanRestore) return;
            try
            {
                using (var process = Process.Start(new ProcessStartInfo(UpdateStore.Executable,
                    Argument + " " + (palette?.Key ?? "restore") + " " + User())
                    { UseShellExecute = true, Verb = "runas", WorkingDirectory = Environment.SystemDirectory }))
                {
                    process.WaitForExit();
                    if (process.ExitCode != 0) throw new IOException(Strings.SetFolderFailed);
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            { throw new IOException(Strings.FolderCanceled); }
            ShellRefresh.Send(ShellChange.Associations, null);
            ShellRefresh.Send(ShellChange.UpdateDirectory, ShellRefresh.QuickAccess);
        }
    }
}
