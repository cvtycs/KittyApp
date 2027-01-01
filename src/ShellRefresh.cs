using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace BowCursor
{
    // SHCNE_* values from ShlObj_core.h. Each operation queues its individual
    // changes first, then invalidates the Shell icon cache once for the batch.
    internal enum ShellChange : uint
    {
        Create = 2, Delete = 4, MakeDirectory = 8, RemoveDirectory = 16,
        UpdateDirectory = 0x1000, UpdateItem = 0x2000, Associations = 0x08000000
    }

    internal static class ShellRefresh
    {
        const uint IdList = 0, PathW = 5, FlushNoWait = 0x3000;
        internal const string QuickAccess = "::{679f85cb-0220-4080-b29b-5540cc05aab6}";

        [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(ShellChange change, uint flags, string path, IntPtr second);
        [DllImport("shell32.dll", ExactSpelling = true)]
        static extern void SHChangeNotify(ShellChange change, uint flags, IntPtr first, IntPtr second);
        [DllImport("shell32.dll", ExactSpelling = true)]
        static extern int SHGetKnownFolderIDList(ref Guid folder, uint flags, IntPtr token, out IntPtr pidl);
        [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern int SHParseDisplayName(string name, IntPtr context, out IntPtr pidl, uint flags, IntPtr attributes);

        internal static void Send(ShellChange change, string path)
        {
            if (path != null && !path.StartsWith("::{", StringComparison.Ordinal))
            {
                // SHCNF_PATHW only accepts paths shorter than MAX_PATH.
                if (path.Length < 260) SHChangeNotify(change, PathW, path, IntPtr.Zero);
                return;
            }
            if (change == ShellChange.Associations)
            {
                SHChangeNotify(change, IdList | FlushNoWait, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            // Notify the namespace object as well as the actual directory.
            // Home and the navigation pane can cache their own image lists.
            var apps = new Guid("1e87508d-89c2-42f0-8a7e-645a0f50ca58");
            IntPtr pidl;
            int hr = path != null
                ? SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, IntPtr.Zero)
                : SHGetKnownFolderIDList(ref apps, 0, IntPtr.Zero, out pidl);
            try
            {
                if (hr >= 0 && pidl != IntPtr.Zero)
                    SHChangeNotify(change, IdList | FlushNoWait, pidl, IntPtr.Zero);
            }
            finally { if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl); }
        }
    }

    internal sealed partial class IconManager
    {
        // Isolated profiles never send notifications to the user's shell.
        internal Action<ShellChange, string> TestNotification { get; set; }

        // A previous release may have removed the journal and extra shortcuts
        // without notifying Start. Re-read existing entries without writing them.
        public void RefreshIcons() =>
            RefreshIcons(Inventory(checkReferences: true).Select(t => (t, true)), Directory.Exists(Extra), true);

        void RefreshIcons(IEnumerable<(Target item, bool existed)> changes, bool extraExisted, bool full = false)
        {
            Action<ShellChange, string> send = testRoot == null ? ShellRefresh.Send : TestNotification;
            if (send == null) return;
            bool hasExtra = Directory.Exists(Extra), refreshFolders = full;
            var common = Folder("CommonPrograms", Environment.SpecialFolder.CommonPrograms);
            var restoredRoles = new HashSet<string>();
            var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Programs, common,
                Folder("StartMenu", Environment.SpecialFolder.StartMenu),
                Folder("Desktop", Environment.SpecialFolder.DesktopDirectory)
            };
            if (hasExtra && !extraExisted) send(ShellChange.MakeDirectory, Extra);
            foreach (var (item, existed) in changes)
            {
                if (item.RegistryIcon)
                {
                    if (item.Type == Kind.FolderIcon)
                    {
                        send(ShellChange.UpdateItem, item.ShellItem);
                        refreshFolders = true;
                    }
                    continue;
                }
                bool exists = File.Exists(item.Path);
                if (!exists && !existed) continue;
                send(!exists ? ShellChange.Delete : !existed ? ShellChange.Create : ShellChange.UpdateItem, item.Path);
                var folder = Path.GetDirectoryName(item.Path);
                dirs.Add(folder);
                if (!exists && item.Type == Kind.Extra) restoredRoles.Add(item.Role);
                if (item.Type == Kind.Folder)
                {
                    send(ShellChange.UpdateItem, folder);
                    refreshFolders = true;
                }
            }
            if (!hasExtra && extraExisted) send(ShellChange.RemoveDirectory, Extra);
            // Start merges personal and all-users entries. When a personal copy
            // disappears, ask it to re-read the corresponding shared originals.
            if (full || restoredRoles.Count != 0)
                foreach (var path in Links(common, 6, true))
                {
                    var role = ShortcutRole(path, Path.GetFileNameWithoutExtension(path));
                    if (role == "app" || (!full && !restoredRoles.Contains(role))) continue;
                    send(ShellChange.UpdateItem, path);
                    dirs.Add(Path.GetDirectoryName(path));
                }
            foreach (var dir in dirs)
                if (Local(dir)) send(ShellChange.UpdateDirectory, dir);
            send(ShellChange.Associations, null);
            if (refreshFolders) send(ShellChange.UpdateDirectory, ShellRefresh.QuickAccess);
            send(ShellChange.UpdateDirectory, null); // virtual AppsFolder
        }
    }
}
