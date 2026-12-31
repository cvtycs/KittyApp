using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace BowCursor
{
    // App appearance is independent of the selected Windows collection and its backups.
    [DataContract]
    internal sealed class AppearanceOptions
    {
        public const string FileName = "appearance.json", PictureName = "appearance-wallpaper";
        public const int Limit = 16 * 1024 * 1024;
        public static readonly (string Name, string Base, string Light, string Accent)[] Themes =
        {
            ("Графит", "#11131B", "#788297", "#D1D8E9"),
            ("Чёрный", "#08080B", "#464752", "#FAFAFF"),
            ("Полночь", "#080F28", "#456BBE", "#81BFFF"),
            ("Закат", "#2C183D", "#C46C84", "#FFAE85"),
            ("Тайга", "#061D29", "#238084", "#77DBBA"),
            ("Сирень", "#241738", "#865ABE", "#CDA4FF"),
            ("Вишня", "#2E1024", "#B43C67", "#FF92B5"),
            ("Коралл", "#110F14", "#873542", "#FF737B")
        };
        [DataMember] public int Theme;
        [DataMember] public string Accent;
        [DataMember] public bool Glass = true;
        [DataMember] public int Transparency = 36;
        [DataMember] public int Frost = 16;
        [DataMember] public int Visibility = 55;
        [DataMember] public int Blur;
        [DataMember] public bool Compact;
        [DataMember] public bool Jewelry = true;
        [DataMember] public bool Motion = true;
        [DataMember] public int Transition = 1;
        [DataMember] public int Particles = 1;
        [DataMember] public bool Glow = true;

        public static bool ValidAccent(string text) => text != null && Regex.IsMatch(text, @"\A#[0-9a-fA-F]{6}\z");

        public static AppearanceOptions Read(string folder)
        {
            if (folder == null) return new AppearanceOptions();
            try
            {
                var file = new FileInfo(Path.Combine(folder, FileName));
                if (!file.Exists || file.Length > 8192) return new AppearanceOptions();
                using (var stream = file.OpenRead())
                {
                    var options = (AppearanceOptions)new DataContractJsonSerializer(typeof(AppearanceOptions)).ReadObject(stream);
                    if (options == null) return new AppearanceOptions();
                    if (options.Theme < 0 || options.Theme >= Themes.Length) options.Theme = 0;
                    if (!ValidAccent(options.Accent)) options.Accent = null;
                    options.Transparency = Clamp(options.Transparency, 0, 75);
                    options.Frost = Clamp(options.Frost, 0, 40);
                    options.Visibility = Clamp(options.Visibility, 0, 100);
                    options.Blur = Clamp(options.Blur, 0, 40);
                    options.Transition = Clamp(options.Transition, 0, 2);
                    options.Particles = Clamp(options.Particles, 0, 2);
                    return options;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is SerializationException || ex is System.Xml.XmlException || ex is FormatException)
            {
                return new AppearanceOptions();
            }
        }

        static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        public void Write(string folder)
        {
            if (folder == null) return;
            Directory.CreateDirectory(folder);
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(AppearanceOptions)).WriteObject(stream, this);
                LocalFiles.AtomicWrite(Path.Combine(folder, FileName), stream.ToArray(), true);
            }
        }

        // Decode into memory so selecting a picture never locks the source file.
        public static byte[] ReadPicture(string path)
        {
            using (var file = File.OpenRead(path))
            {
                if (file.Length == 0 || file.Length > Limit) throw new InvalidDataException("Выберите изображение до 16 МБ.");
                var bytes = new byte[(int)file.Length];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = file.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0) throw new EndOfStreamException();
                    offset += read;
                }
                return bytes;
            }
        }

        public static void CheckDimensions(BitmapSource source)
        {
            if (source.PixelWidth < 1 || source.PixelHeight < 1 || (long)source.PixelWidth * source.PixelHeight > 32000000)
                throw new InvalidDataException("Выберите изображение до 32 мегапикселей.");
        }

        public static BitmapSource Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > Limit)
                throw new InvalidDataException("Выберите изображение до 16 МБ.");
            using (var stream = new MemoryStream(bytes, false))
            {
                var info = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                if (!(info is JpegBitmapDecoder || info is PngBitmapDecoder || info is BmpBitmapDecoder))
                    throw new InvalidDataException("Выберите изображение PNG, JPG или BMP.");
                var source = info.Frames[0];
                CheckDimensions(source);
                int width = source.PixelWidth, height = source.PixelHeight;
                stream.Position = 0;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                if (width > 2560 && width >= height) image.DecodePixelWidth = 2560;
                else if (height > 2560) image.DecodePixelHeight = 2560;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }
    }
}
