using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace BowCursor
{
    internal static class Releases
    {
        const string Repository = "cvtycs/KittyApp";
        public const string Repo = "https://github.com/" + Repository;
        // A public release asset scales independently of GitHub's shared REST rate limit.
        const string Feed = Repo + "/releases/latest/download/update.json";
        internal const string CloseInstalled = "Эта сборка отличается от релиза на GitHub. Отключите помощника, закройте KittyApp и запустите скачанный с GitHub файл KittyApp.exe. В нём повторите проверку обновлений.";
        const int MaxSize = 32 * 1024 * 1024;
        static readonly HttpClient http = new HttpClient(new HttpClientHandler
        { AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false });

        [DataContract]
        internal sealed class Asset
        {
            [DataMember] public string repository { get; set; }
            [DataMember] public string tag { get; set; }
            [DataMember] public string name { get; set; }
            [DataMember] public string digest { get; set; }
            [DataMember] public int size { get; set; }
        }

        public static string Digest(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return "sha256:" + BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        public static bool ValidVersion(string text, out Version v)
        {
            return Version.TryParse(text, out v) && v.Build >= 0 && v.Revision < 0 && v.ToString(3) == text;
        }

        public static string Display(Version v) => v.Build == 0 ? v.ToString(2) : v.ToString(3);

        // Versions 0.5.x require a three-part download tag, except for the
        // original v0.5 release. The name shown to users omits a zero patch.
        internal static string Tag(Version v) => v == new Version(0, 5, 0) ? "v0.5" : "v" + v.ToString(3);

        internal static Asset Parse(byte[] data, out Version version)
        {
            Asset asset;
            using (var input = new MemoryStream(data))
                asset = (Asset)new DataContractJsonSerializer(typeof(Asset)).ReadObject(input);
            if (asset == null || asset.repository != Repository || asset.tag == null ||
                !asset.tag.StartsWith("v", StringComparison.Ordinal) ||
                !ValidVersion(asset.tag == "v0.5" ? "0.5.0" : asset.tag.Substring(1), out version))
                throw new InvalidDataException("Не удалось подтвердить источник и версию релиза.");
            if (asset.name != "KittyApp.exe" || asset.size < 1024 || asset.size > MaxSize ||
                asset.digest?.Length != 71 || !asset.digest.StartsWith("sha256:", StringComparison.Ordinal) ||
                !asset.digest.Skip(7).All(Uri.IsHexDigit))
                throw new InvalidDataException("В релизе нет проверяемого файла KittyApp.exe.");
            return asset;
        }

        internal static bool ValidDestination(Uri uri)
        {
            return uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort &&
                uri.UserInfo.Length == 0 && ((uri.Host == "github.com" && uri.AbsolutePath.StartsWith("/"+Repository+"/releases/",StringComparison.Ordinal))
                || uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com");
        }

        static async Task<byte[]> Download(string url, int limit, CancellationToken cancel)
        {
            var uri = new Uri(url);
            for (int redirects = 0; redirects < 5; redirects++)
            {
                if (!ValidDestination(uri)) throw new InvalidDataException("Неизвестный адрес обновления.");
                using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
                {
                    request.Headers.UserAgent.ParseAdd("KittyApp/" + UpdateStore.Current);
                    request.Headers.Accept.ParseAdd("application/octet-stream");
                    using (var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false))
                    {
                        if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400 && response.Headers.Location != null)
                        {
                            uri = new Uri(uri, response.Headers.Location);
                            continue;
                        }
                        if (response.StatusCode == HttpStatusCode.NotFound && url == Feed) return null;
                        response.EnsureSuccessStatusCode();
                        if (response.Content.Headers.ContentLength > limit) throw new InvalidDataException("Слишком большой файл обновления.");
                        using (var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var output = new MemoryStream())
                        {
                            var chunk = new byte[32768];
                            int count;
                            while ((count = await source.ReadAsync(chunk, 0, chunk.Length, cancel).ConfigureAwait(false)) > 0)
                            {
                                if (output.Length + count > limit) throw new InvalidDataException("Превышен размер файла обновления.");
                                output.Write(chunk, 0, count);
                            }
                            return output.ToArray();
                        }
                    }
                }
            }
            throw new InvalidDataException("Слишком много перенаправлений.");
        }

        public static async Task<Version> Check(UpdateStore store, bool force) =>
            (await CheckBuild(store, force, null).ConfigureAwait(false)).Version;

        internal enum BuildAction { None, Upgrade, OfferRepair, Repair, Restart }

        internal static BuildAction Decide(UpdateStore store, Version latest, Asset asset, bool manual, string approved)
        {
            if (latest < UpdateStore.Current || (!manual && latest == UpdateStore.Current)) return BuildAction.None;
            var installed = store.Installed(out var digest);
            if (latest > UpdateStore.Current) return installed == null || latest > installed ? BuildAction.Upgrade : BuildAction.None;
            if (installed > latest) return BuildAction.None;
            if (installed == null) throw new InvalidDataException("Не удалось проверить установленную копию KittyApp. Откройте установщик заново.");
            if (digest == asset.digest)
                return Digest(File.ReadAllBytes(UpdateStore.Executable)) == digest ? BuildAction.None : BuildAction.Restart;
            if (string.Equals(UpdateStore.Executable, store.AppPath(latest), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(CloseInstalled);
            return approved == asset.digest ? BuildAction.Repair : BuildAction.OfferRepair;
        }

        // An equal version number can refer to an earlier local build. Compare
        // verified digests only on a manual check and bind consent to that asset.
        internal static async Task<(Version Version, string Digest)> CheckBuild(UpdateStore store, bool force, string approved)
        {
            if (!force && (!store.Enabled || !store.Due)) return default;
            Directory.CreateDirectory(store.Root);
            using (var gate = store.TryLock())
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(55)))
            {
                if (gate == null) throw new InvalidDataException("Проверка уже запущена в другом окне.");
                if (!force && !store.Due) return default;
                var meta = await Download(Feed, 16384, timeout.Token).ConfigureAwait(false);
                if (meta == null) throw new InvalidDataException("Пока нет опубликованных версий на GitHub.");
                Version latest;
                var asset = Parse(meta, out latest);
                var action = Decide(store, latest, asset, force, approved);
                if (action == BuildAction.OfferRepair) return (null, asset.digest);
                if (action == BuildAction.Upgrade || action == BuildAction.Repair)
                {
                    // Version is numeric and the origin and filename are fixed in the client.
                    string url = Repo + "/releases/download/" + asset.tag + "/KittyApp.exe";
                    var bytes = await Download(url, asset.size, timeout.Token).ConfigureAwait(false);
                    if (!force && !store.Enabled) return default;
                    store.Install(latest, asset, bytes, action == BuildAction.Repair);
                }
                store.MarkChecked();
                if (action == BuildAction.None) return default;
                return (latest, latest == UpdateStore.Current ? asset.digest : null);
            }
        }
    }
}
