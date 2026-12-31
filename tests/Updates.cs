using System;
using System.IO;
using System.Text;
using BowCursor;

static partial class Checks
{
    static void Updates(bool live)
    {
        string path = Path.GetFullPath("artifacts/updates-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new UpdateStore(path);
            Check(store.Enabled && store.Due, "Automatic updates should default to daily");
            store.Enabled = false;
            Check(!new UpdateStore(path).Enabled, "Manual-only preference not saved");
            Check(Releases.Check(store, false).GetAwaiter().GetResult() == null && store.Due, "Manual-only update attempted");
            store.Enabled = true;
            var v = UpdateStore.Current;
            var binary = File.ReadAllBytes(UpdateStore.Executable);
            var json = "{\"tag_name\":\"v" + v + "\",\"author\":{\"login\":\"github-actions[bot]\"}," +
                "\"assets\":[{\"name\":\"BowCursor.exe\",\"state\":\"uploaded\",\"size\":" + binary.Length +
                ",\"digest\":\"" + Releases.Digest(binary) + "\",\"browser_download_url\":\"" +
                Releases.Repo + "/releases/download/v" + v + "/BowCursor.exe\"}]}";
            var asset = Releases.Parse(Encoding.UTF8.GetBytes(json), out var version);
            Check(version == v, "Release version");
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("github-actions[bot]", "unknown")), out _));
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace(Releases.Repo, "https://example.com")), out _));
            ExpectFailure(() => Releases.Parse(Encoding.UTF8.GetBytes(json.Replace("tag_name", "prerelease\":true,\"tag_name")), out _));
            Check(!Releases.ValidDestination(new Uri("http://github.com/x")) &&
                !Releases.ValidDestination(new Uri("https://github.com.example.com/x")) &&
                Releases.ValidDestination(new Uri("https://release-assets.githubusercontent.com/someasset")), "Redirect restrictions");
            store.Install(v, asset, binary);
            Check(new UpdateStore(path).Installed() == v, "Stored release not usable on restart");
            var broken = (byte[])binary.Clone();
            broken[200] ^= 1;
            ExpectFailure(() => store.Install(v, asset, broken));
            ExpectFailure(() => store.Install(new Version(9, 8, 7), asset, binary));
            Check(store.Installed() == v, "Invalid version replaced working installation");
            File.WriteAllBytes(store.AppPath(v), broken);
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
