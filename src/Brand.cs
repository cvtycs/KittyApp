using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BowCursor
{
    internal static class Brand
    {
        public static readonly BitmapFrame Logo = LoadLogo();

        public static ResourceDictionary Styles() => new ResourceDictionary
        {
            Source = new Uri("/" + typeof(Brand).Assembly.GetName().Name + ";component/Controls.xaml", UriKind.Relative)
        };

        public static TextBlock Wordmark(ResourceDictionary styles, double size)
        {
            var title = new TextBlock
            {
                FontSize = size, FontWeight = FontWeights.Bold, Foreground = (Brush)styles["Ink"],
                VerticalAlignment = VerticalAlignment.Center
            };
            title.Inlines.Add(new Run("Kitty"));
            title.Inlines.Add(new Run("App")
            {
                FontFamily = new FontFamily("Georgia"), FontStyle = FontStyles.Italic, Foreground = (Brush)styles["Accent"]
            });
            return title;
        }

        static BitmapFrame LoadLogo()
        {
            using (var stream = typeof(Brand).Assembly.GetManifestResourceStream("KittyApp.ico"))
            {
                var icon = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                return icon.Frames.Single(frame => frame.PixelWidth == 128);
            }
        }
    }
}
