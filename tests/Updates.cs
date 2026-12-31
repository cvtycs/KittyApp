using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BowCursor;

static partial class Checks
{
    static void HubStartupRace(UpdateStore emptyProfile)
    {
        // Simulate slow first launch before a HWND is available. The second
        // launcher must not pass through even when it has no window to focus.
        using (var entered = new ManualResetEventSlim())
        using (var finish = new ManualResetEventSlim())
        {
            var first = Task.Run(() => HubInstance.Launch(emptyProfile, () =>
            {
                entered.Set();
                return finish.Wait(10000);
            }));
            try
            {
                Check(entered.Wait(5000), "First hub did not acquire the launch gate");
                Check(!HubInstance.Launch(emptyProfile, () => true), "Two launchers passed through the gate");
            }
            finally { finish.Set(); }
            Check(first.GetAwaiter().GetResult() && HubInstance.Launch(emptyProfile, () => true),
                "The gate must be reusable after exit");
        }
        Console.WriteLine("OK    Hub: simultaneous launches, hidden startup and relaunch after exit.");
    }

    static void Updates(bool live)
    {
        string path = Path.GetFullPath("artifacts/updates-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new UpdateStore(path);
            HubStartupRace(store);
            Check(store.Enabled && store.Due, "Automatic updates should default to daily");
            store.Enabled = false;
            Check(!new UpdateStore(path).Enabled, "Manual-only preference not saved");
            Check(Releases.Check(store, false).GetAwaiter().GetResult() == null && store.Due, "Manual-only update attempted");
            store.Enabled = true;
            var v = UpdateStore.Current;
            var binary = File.ReadAllBytes(UpdateStore.Executable);
            var json = "{\"tag\":\"v" + v + "\",\"repository\":\"cvtycs/KittyApp\"," +
                "\"name\":\"KittyApp.exe\",\"size\":" + binary.Length +
                ",\"digest\":\"" + Releases.Digest(binary) + "\"}";
            var asset = Releases.Parse(Encoding.UTF8.GetBytes(json), out var version);
            Check(version == v, "Release version");
            Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("v" + v, "v0.5")), out var first);
            Check(first == new Version(0, 5, 0) && Releases.Display(first) == "0.5", "First KittyApp release");
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("KittyApp.exe", "unknown.exe")), out _));
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("cvtycs/KittyApp", "other/repo")), out _));
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("v"+v, "v"+v+"-beta")), out _));
            Check(!Releases.ValidDestination(new Uri("http://github.com/x")) &&
                !Releases.ValidDestination(new Uri("https://github.com.example.com/x")) &&
                Releases.ValidDestination(new Uri("https://release-assets.githubusercontent.com/someasset")), "Redirect restrictions");
            store.Install(v, asset, binary);
            Check(new UpdateStore(path).Installed() == v, "Stored release not usable on restart");
            Check(HubInstance.HubTitle("KittyApp — Темы · Hello Kitty") &&
                !HubInstance.HubTitle("KittyApp") && !HubInstance.HubTitle("Обновление KittyApp") &&
                !HubInstance.HubTitle("Установка KittyApp"), "Only the interactive hub participates in replacement");
            string download = Path.Combine(path, "KittyApp (1).exe");
            File.Copy(store.AppPath(v), download);
            Check(HubInstance.HubVersion(store, store.AppPath(v)) == v &&
                HubInstance.HubVersion(store, download) == v &&
                HubInstance.HubVersion(store, typeof(Checks).Assembly.Location) == null,
                "Identify the installed hub and its renamed download, never a different assembly");
            var broken = (byte[])binary.Clone();
            broken[200] ^= 1;
            ExpectFailure(() => store.Install(v, asset, broken));
            ExpectFailure(() => store.Install(new Version(9, 8, 7), asset, binary));
            Check(store.Installed() == v, "Invalid version replaced working installation");
            File.WriteAllBytes(store.AppPath(v), broken);
            Check(HubInstance.HubVersion(store, download) == null,
                "An external copy with a different digest cannot be asked to close");
            Check(store.Installed() == null, "Tampered file accepted");
            store.MarkChecked();
            Check(!new UpdateStore(path).Due && Releases.Check(store, false).GetAwaiter().GetResult() == null, "Duplicate daily check");
            Console.WriteLine("OK    Updates: daily gate, opt-out, version, GitHub origin, SHA-256, corruption and invalid metadata.");
            if (live)
            {
                var next = Releases.Check(store, true).GetAwaiter().GetResult();
                Check(next != null && next == store.Installed(), "Expected newer live release");
                Console.WriteLine("OK    Downloaded and verified GitHub release v" + next + " in an isolated directory.");
            }
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }
}
