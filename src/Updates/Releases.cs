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
        public const string Repo = "https://github.com/cvtycs/cursor_win";
        const string Feed = "https://api.github.com/repositories/1519029461/releases/latest";
        const int MaxSize = 32 * 1024 * 1024;
        static readonly HttpClient http = new HttpClient(new HttpClientHandler
        { AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false });

        [DataContract]
        internal sealed class Release
        {
            [DataMember] public string tag_name { get; set; }
            [DataMember] public bool draft { get; set; }
            [DataMember] public bool prerelease { get; set; }
            [DataMember] public Asset[] assets { get; set; }
            [DataMember] public Author author { get; set; }
        }

        [DataContract]
        internal sealed class Author
        {
            [DataMember] public string login { get; set; }
        }

        [DataContract]
        internal sealed class Asset
        {
            [DataMember] public string name { get; set; }
            [DataMember] public string browser_download_url { get; set; }
            [DataMember] public string digest { get; set; }
            [DataMember] public int size { get; set; }
            [DataMember] public string state { get; set; }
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

        internal static Asset Parse(byte[] data, out Version version)
        {
            Release release;
            using (var input = new MemoryStream(data))
                release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(input);
            if (release == null || release.draft || release.prerelease || release.author?.login != "github-actions[bot]"
                || release.tag_name == null || !release.tag_name.StartsWith("v", StringComparison.Ordinal)
                || !ValidVersion(release.tag_name.Substring(1), out version))
                throw new InvalidDataException("Не удалось подтвердить источник и версию релиза.");
            string expected = Repo + "/releases/download/" + release.tag_name + "/BowCursor.exe";
            var asset = release.assets?.SingleOrDefault(a => a.name == "BowCursor.exe");
            if (asset == null || asset.state != "uploaded" || asset.browser_download_url != expected ||
                asset.size < 1024 || asset.size > MaxSize || asset.digest?.Length != 71 ||
                !asset.digest.StartsWith("sha256:", StringComparison.Ordinal))
                throw new InvalidDataException("В релизе нет проверяемого файла BowCursor.exe.");
            return asset;
        }

        internal static bool ValidDestination(Uri uri)
        {
            return uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort &&
                uri.UserInfo.Length == 0 && (uri.Host == "github.com" || uri.Host == "api.github.com"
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
                    request.Headers.UserAgent.ParseAdd("BowCursor/" + UpdateStore.Current);
                    request.Headers.Accept.ParseAdd(url == Feed ? "application/vnd.github+json" : "application/octet-stream");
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

        public static async Task<Version> Check(UpdateStore store, bool force)
        {
            if (!force && (!store.Enabled || !store.Due)) return null;
            Directory.CreateDirectory(store.Root);
            using (var gate = store.TryLock())
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(55)))
            {
                if (gate == null || (!force && !store.Due)) return null;
                var meta = await Download(Feed, 1024 * 1024, timeout.Token).ConfigureAwait(false);
                if (meta == null) throw new InvalidDataException("Пока нет опубликованных версий на GitHub.");
                Version latest;
                var asset = Parse(meta, out latest);
                bool newer = latest > UpdateStore.Current && latest > (store.Installed() ?? UpdateStore.Current);
                if (newer)
                {
                    var bytes = await Download(asset.browser_download_url, asset.size, timeout.Token).ConfigureAwait(false);
                    if (!force && !store.Enabled) return null;
                    store.Install(latest, asset, bytes);
                }
                store.MarkChecked();
                return newer ? latest : null;
            }
        }
    }
}
