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

        public static async Task<Version> Check(UpdateStore store, bool force)
        {
            if (!force && (!store.Enabled || !store.Due)) return null;
            Directory.CreateDirectory(store.Root);
            using (var gate = store.TryLock())
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(55)))
            {
                if (gate == null) throw new InvalidDataException("Проверка уже запущена в другом окне.");
                if (!force && !store.Due) return null;
                var meta = await Download(Feed, 16384, timeout.Token).ConfigureAwait(false);
                if (meta == null) throw new InvalidDataException("Пока нет опубликованных версий на GitHub.");
                Version latest;
                var asset = Parse(meta, out latest);
                bool newer = latest > UpdateStore.Current && latest > (store.Installed() ?? UpdateStore.Current);
                if (newer)
                {
                    // Version is numeric and the origin and filename are fixed in the client.
                    string url = Repo + "/releases/download/" + asset.tag + "/KittyApp.exe";
                    var bytes = await Download(url, asset.size, timeout.Token).ConfigureAwait(false);
                    if (!force && !store.Enabled) return null;
                    store.Install(latest, asset, bytes);
                }
                store.MarkChecked();
                return newer ? latest : null;
            }
        }
    }
}
