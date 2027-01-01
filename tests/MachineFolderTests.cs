using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void MachineFolderTests()
    {
        string id = Guid.NewGuid().ToString("N");
        string sandbox = @"Software\KittyApp-Test-MachineFolders-" + id;
        string directory = Path.GetFullPath(Path.Combine("artifacts", "Machine folders " + id));
        const RegistryValueOptions raw = RegistryValueOptions.DoNotExpandEnvironmentNames;
        const string closed = @"C:\Original icons\closed.ico,0";
        const string open = @"%SystemRoot%\System32\shell32.dll,-5";
        const string unrelated = @"C:\Original icons\shortcut.ico,0";
        const string edited = @"C:\My icons\custom.ico,0";

        // Every operation reopens the isolated key to exercise persisted state.
        void Set(Palette color)
        {
            using (var root = Registry.CurrentUser.CreateSubKey(sandbox))
                MachineFolders.Set(root, directory, color);
        }
        Palette Current()
        {
            using (var root = Registry.CurrentUser.OpenSubKey(sandbox))
                return MachineFolders.Current(root);
        }
        string Icon(string slot)
        {
            using (var root = Registry.CurrentUser.OpenSubKey(sandbox))
            using (var key = root.OpenSubKey(MachineFolders.ShellPath))
            {
                string value = key?.GetValue(slot, null, raw) as string;
                Check(value != null && value.EndsWith(",0", StringComparison.Ordinal) &&
                    key.GetValueKind(slot) == RegistryValueKind.String, "Missing folder icon reference " + slot);
                string path = value.Substring(0, value.Length - 2).Trim('"');
                Check(Path.IsPathRooted(path) && Path.GetFullPath(path).StartsWith(
                    directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase),
                    "Folder icon must stay inside the test directory");
                var bytes = File.ReadAllBytes(path);
                Check(bytes.Length > 22 && BitConverter.ToUInt32(bytes, 0) == 0x10000 &&
                    BitConverter.ToUInt16(bytes, 4) > 0, "Invalid folder ICO " + slot);
                return path;
            }
        }
        void Restored(string expectedClosed, string expectedOpen)
        {
            Check(Current() == null, "Folder theme should be inactive after restore");
            using (var root = Registry.CurrentUser.OpenSubKey(sandbox))
            using (var key = root.OpenSubKey(MachineFolders.ShellPath))
            {
                Check((string)key?.GetValue("3", null, raw) == expectedClosed &&
                    (string)key?.GetValue("4", null, raw) == expectedOpen,
                    "Restore only owned folder values and preserve external edits");
                if (expectedClosed != null)
                    Check(key.GetValueKind("3") == RegistryValueKind.String &&
                        key.GetValueKind("4") == RegistryValueKind.ExpandString &&
                        (string)key.GetValue("29", null, raw) == unrelated,
                        "Restore exact folder value kinds without changing shortcut arrows");
            }
            Check(!Directory.Exists(directory) || !Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any(),
                "Folder icon files left behind after restore");
        }

        try
        {
            var first = Palette.All[0];
            var second = Palette.All[1];
            Set(first);
            Check(Current() == first, "Read folder theme after reopening the registry");
            string missing = Icon("3");
            Icon("4");
            File.Delete(missing);
            Check(Current() == null, "A missing icon must invalidate the folder theme");
            Set(first);
            Check(Current() == first, "Reapplying repairs a missing folder icon");
            Icon("3");
            Icon("4");
            Set(null);
            Restored(null, null);

            using (var root = Registry.CurrentUser.OpenSubKey(sandbox, true))
            using (var key = root.CreateSubKey(MachineFolders.ShellPath))
            {
                key.SetValue("3", closed, RegistryValueKind.String);
                key.SetValue("4", open, RegistryValueKind.ExpandString);
                key.SetValue("29", unrelated, RegistryValueKind.String);
            }
            Set(first);
            var originalArt = File.ReadAllBytes(Icon("3"));
            Set(first);
            Set(second);
            Check(Current() == second && !File.ReadAllBytes(Icon("3")).SequenceEqual(originalArt),
                "Recolor the actual folder artwork");
            Icon("4");
            Set(null);
            Restored(closed, open);

            // Recreate the folder icon record from a release with a retired theme.
            foreach (var key in Catalog.RetiredKeys)
            {
                Set(first);
                var previous = Path.Combine(directory, "folder-" + key + ".ico");
                File.Copy(Icon("3"), previous);
                using (var root = Registry.CurrentUser.OpenSubKey(sandbox, true))
                using (var state = root.OpenSubKey(@"SOFTWARE\KittyApp\FolderIcons", true))
                using (var shell = root.OpenSubKey(MachineFolders.ShellPath, true))
                {
                    state.SetValue("Palette", key);
                    state.SetValue(key, Releases.Digest(File.ReadAllBytes(previous)));
                    shell.SetValue("3", previous + ",0");
                    shell.SetValue("4", previous + ",0");
                }
                Check(Current() == null, "Retired folder art cannot be selected");
                Set(null);
                Restored(closed, open);
            }

            Set(second);
            using (var root = Registry.CurrentUser.OpenSubKey(sandbox, true))
            using (var key = root.OpenSubKey(MachineFolders.ShellPath, true))
            {
                Check((string)key.GetValue("29", null, raw) == unrelated, "Unrelated value changed on apply");
                key.SetValue("3", edited, RegistryValueKind.String);
            }
            bool stopped = false;
            try { Set(first); }
            catch (IOException) { stopped = true; }
            Check(stopped, "A recolor cannot silently replace a new third-party icon");
            Set(null);
            Restored(edited, open);

            Set(first);
            var file = Icon("3");
            var otherBytes = new byte[] { 1, 5, 6, 8 };
            File.WriteAllBytes(file, otherBytes);
            stopped = false;
            try { Set(first); } catch (IOException) { stopped = true; }
            Check(stopped, "Protect unrelated file contents on reapply");
            Set(null);
            Check(otherBytes.SequenceEqual(File.ReadAllBytes(file)), "Restore must not delete an externally replaced file");
            File.Delete(file);
            Restored(edited, open);
            Console.WriteLine("OK    Folder defaults: isolated install, repair, recolor, restore and user edits.");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(sandbox, false);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
