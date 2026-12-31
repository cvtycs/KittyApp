using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static string ProfileKey(Guid id) => @"Software\BowCursor-Test-" + id.ToString("N");
    static string ProfilePath(Guid id) => Path.GetFullPath("artifacts/test-" + id.ToString("N"));

    static void ChildStage(Guid id, bool install)
    {
        using (var sandbox = Registry.CurrentUser.OpenSubKey(ProfileKey(id), true))
        {
            Check(sandbox != null, "Missing test profile");
            var manager = new SchemeManager(sandbox, ProfilePath(id), () => { });
            var p = Palette.All.First();
            if (install)
            {
                manager.Apply(p, 64, CursorFiles.Pack(p));
                return;
            }

            // Simulate a later login using only persisted data. There is no
            // in-memory scheme manager or cursor handle from the first process.
            var state = manager.ReadState();
            Check(state.Active == p && state.CanRestore && state.Size == 64 && state.SavedForLogin, "Lost theme after process exit");
            using (var key = sandbox.OpenSubKey(RegistrySnapshot.Cursors))
            {
                foreach (var role in Role.All)
                {
                    string path = (string)key.GetValue(role.Key);
                    Check(Path.IsPathRooted(path) && path == manager.PathFor(p, role), "Unexpected cursor path");
                    using (var handle = CursorFiles.Load(path, state.Size))
                        Check(!handle.IsInvalid, "Failed loading persisted cursor");
                }
            }
            manager.Restore();
        }
    }

    static void SeparateProcesses()
    {
        Guid id = Guid.NewGuid();
        // This is the only access to the actual cursor settings. Capture reads
        // just the allow-listed values and never opens a key for writing.
        var original = RegistrySnapshot.Capture(Registry.CurrentUser);
        try
        {
            using (var sandbox = Registry.CurrentUser.CreateSubKey(ProfileKey(id))) original.Write(sandbox);
            foreach (string stage in new[] { "--install-test", "--restore-test" })
            {
                var info = new ProcessStartInfo
                {
                    FileName = typeof(Checks).Assembly.Location,
                    Arguments = stage + " " + id.ToString("N"),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (var child = Process.Start(info))
                {
                    string output = child.StandardOutput.ReadToEnd();
                    child.WaitForExit();
                    Check(child.ExitCode == 0, stage + " " + output);
                }
            }
            using (var test = Registry.CurrentUser.OpenSubKey(ProfileKey(id)))
                Check(original.Encode().SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Mismatch after independent restore");
            Check(original.Encode().SequenceEqual(RegistrySnapshot.Capture(Registry.CurrentUser).Encode()), "Live settings changed during test");
            Console.WriteLine("OK    Two separate processes, isolated copy of current Windows settings restored byte for byte. Real settings untouched.");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(ProfileKey(id), false);
            if (Directory.Exists(ProfilePath(id))) Directory.Delete(ProfilePath(id), true);
        }
    }
}
