using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;

namespace BowCursor
{
    // Serialise interactive launches only. The companion, daily check and
    // uninstaller have their own lifetimes and must never be treated as hubs.
    internal static class HubInstance
    {
        delegate bool WindowCallback(IntPtr hwnd, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback, IntPtr data);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd, int command);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int capacity);

        internal static bool Launch(UpdateStore store, Func<bool> show)
        {
            string key = Releases.Digest(Encoding.UTF8.GetBytes(store.Root.ToUpperInvariant())).Substring(7, 32);
            var gate = new Mutex(false, @"Local\KittyApp.Hub." + key);
            bool held = false, running = false;
            void Release()
            {
                if (held) gate.ReleaseMutex();
                gate.Dispose();
            }
            try
            {
                held = Enter(gate, 0);
                if (!held)
                {
                    // The running hub can be starting or already closing.
                    // Never open a duplicate even if its HWND isn't visible.
                    if (!MakeRoom(store)) return false;
                    held = Enter(gate, 2000);
                    if (!held) return false;
                }
                // Also handle pre-mutex releases, including 0.5.4.
                if (!MakeRoom(store) || !show()) return false;
                var app = Application.Current;
                if (app != null)
                {
                    // WPF raises Exit on the same thread that ran OnStartup.
                    app.Exit += (_, __) => Release();
                    running = true;
                }
                return true;
            }
            finally { if (!running) Release(); }
        }

        static bool Enter(Mutex gate, int timeout)
        {
            try { return gate.WaitOne(timeout); }
            catch (AbandonedMutexException) { return true; }
        }

        // 0.5.4 and earlier have no activation protocol. The title alone
        // is not proof of identity. Check the managed EXE against this profile,
        // including a renamed download identical to an installed build.
        internal static Version HubVersion(UpdateStore store, string path)
        {
            var id = AssemblyName.GetAssemblyName(path);
            if (id.Name != "KittyApp") return null;
            var version = new Version(id.Version.ToString(3));
            string installed = store.AppPath(version);
            if (string.Equals(path, installed, StringComparison.OrdinalIgnoreCase)) return version;
            if (!File.Exists(installed)) return null;
            long length = new FileInfo(path).Length;
            if (length > 32 * 1024 * 1024 || length != new FileInfo(installed).Length) return null;
            return Releases.Digest(File.ReadAllBytes(path)) == Releases.Digest(File.ReadAllBytes(installed)) ? version : null;
        }

        internal static bool HubTitle(string title) => title.StartsWith("KittyApp — ", StringComparison.Ordinal);

        static bool MakeRoom(UpdateStore store)
        {
            var candidates = new List<IntPtr>();
            var name = new StringBuilder(128);
            EnumWindows((hwnd, _) =>
            {
                if (IsWindowVisible(hwnd) && GetClassName(hwnd, name, name.Capacity) > 0 &&
                    name.ToString().StartsWith("HwndWrapper[", StringComparison.Ordinal) &&
                    GetWindowText(hwnd, name, name.Capacity) > 0 && HubTitle(name.ToString()))
                    candidates.Add(hwnd);
                return true;
            }, IntPtr.Zero);
            using (var self = Process.GetCurrentProcess())
            {
                foreach (var hwnd in candidates)
                {
                    GetWindowThreadProcessId(hwnd, out int pid);
                    if (pid == self.Id || pid == 0) continue;
                    try
                    {
                        using (var process = Process.GetProcessById(pid))
                        {
                            if (process.SessionId != self.SessionId) continue;
                            var version = HubVersion(store, process.MainModule.FileName);
                            if (version == null) continue;
                            GetWindowThreadProcessId(hwnd, out int owner);
                            if (owner != pid) continue;
                            if (version < UpdateStore.Current)
                            {
                                // WM_CLOSE respects the old hub's busy/Closing
                                // veto. Never terminate it or open a second UI.
                                const uint close = 0x0010;
                                if (PostMessage(hwnd, close, IntPtr.Zero, IntPtr.Zero) && process.WaitForExit(3000))
                                    continue;
                                if (process.HasExited) continue;
                            }
                            if (IsIconic(hwnd)) ShowWindowAsync(hwnd, 9); // SW_RESTORE
                            SetForegroundWindow(hwnd);
                            return false;
                        }
                    }
                    catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException ||
                        ex is Win32Exception || ex is IOException || ex is UnauthorizedAccessException ||
                        ex is BadImageFormatException) { /* Window closed or an unrelated WPF executable. */ }
                }
            }
            return true;
        }
    }
}
