using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace BowCursor
{
    public partial class MainWindow
    {
        bool inHub = true, savedOnly;
        readonly HashSet<string> favorites = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<Palette, ImageSource> samples = new Dictionary<Palette, ImageSource>();
        string FavoritesPath => Path.Combine(Path.GetDirectoryName(preferences), "favorites.txt");

        void LoadFavorites()
        {
            try
            {
                if (preferences != null && File.Exists(FavoritesPath))
                    foreach (var line in File.ReadAllLines(FavoritesPath)) favorites.Add(line);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void SetFavorite(Palette p)
        {
            if (!favorites.Remove(p.Key)) favorites.Add(p.Key);
            if (preferences != null)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FavoritesPath));
                    LocalFiles.AtomicWrite(FavoritesPath, System.Text.Encoding.UTF8.GetBytes(string.Join("\n", favorites)), true);
                }
                catch (Exception e) { Info("Не удалось записать избранное", e.Message); }
            }
            ShowPacks();
        }

        void ShowScreen(bool hub)
        {
            inHub = hub;
            Title = hub ? "BowCursor — Каталог курсоров" : "BowCursor — " + selected.Owner.Title;
            Hub.Visibility = CollectionButton.Visibility = hub ? Visibility.Visible : Visibility.Collapsed;
            Gallery.Visibility = GalleryBar.Visibility = ColorPicker.Visibility = ApplyButton.Visibility =
                hub ? Visibility.Collapsed : Visibility.Visible;
            CatalogGlyph.Data = (Geometry)FindResource(hub ? "GridIcon" : "BackIcon");
            RestoreButton.Margin = new Thickness(0, 0, hub ? 0 : 12, 0);
            HeroTitle.Text = selected.Owner.Title;
            HeroSubtitle.Text = hub ? "17 курсоров  ·  " + selected.Owner.Variants.Length + " расцветок" : "Набор из 17 курсоров для Windows";
            HideToast();
            if (hub) ShowPacks();
        }

        void OpenPack(Palette pack)
        {
            selected = pack;
            FillSwatches();
            UpdatePalette();
            ShowScreen(false);
        }

        void OpenFeatured(object sender, RoutedEventArgs e) => OpenPack(selected);
        void BackToHub(object sender, RoutedEventArgs e)
        {
            if (inHub) ClearFilters(sender, e);
            ShowScreen(true);
        }

        void ToggleSaved(object sender, RoutedEventArgs e)
        {
            savedOnly = !savedOnly;
            PackScroll.ScrollToTop();
            ShowPacks();
        }
        void ResetSearch(object sender, RoutedEventArgs e) { Search.Clear(); Search.Focus(); }
        void ClearFilters(object sender, RoutedEventArgs e)
        {
            savedOnly = false;
            Search.Clear();
            PackScroll.ScrollToTop();
            ShowPacks();
        }
        void SearchEdited(object sender, TextChangedEventArgs e)
        {
            if (Packs == null) return;
            PackScroll.ScrollToTop();
            ShowPacks();
        }
        void ShowPacks()
        {
            var results = Catalog.Search(Search.Text, p => !savedOnly || favorites.Contains(p.Key));
            PackCount.Text = results.Length.ToString();
            OnlySaved.Background = savedOnly ? Ink.Color("#FFE4EF") : Brushes.Transparent;
            OnlySaved.Foreground = Ink.Color(savedOnly ? "#C42460" : "#685367");
            SavedHeart.Fill = savedOnly ? OnlySaved.Foreground : Brushes.Transparent;
            ClearSearch.Visibility = Search.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyHub.Visibility = results.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyCaption.Text = savedOnly && favorites.Count == 0 ? "Добавляйте наборы сердечком" : "Такого набора пока нет";
            Packs.Children.Clear();
            foreach (var p in results) Packs.Children.Add(PackCard(p));
        }

        ImageSource Sample(Palette color)
        {
            if (samples.TryGetValue(color, out var art)) return art;
            var group = new DrawingGroup();
            using (var dc = group.Open())
            {
                var d = new Ink(dc, color);
                dc.DrawRectangle(Ink.Fade(color.Mist, color.Tint, 15), null, new Rect(0, 0, 300, 91));
                d.Sparkle(32, 57, 14, -6, Ink.White, color.Main);
                d.Sparkle(103, 21, 10, 8, Ink.White, color.Main);
                d.Sparkle(243, 62, 12, 11, Ink.White, color.Main);
                dc.DrawImage(Role.Gallery[0].Draw(color), new Rect(54, 22, 48, 48));
                dc.DrawImage(Role.Gallery[1].Draw(color), new Rect(123, 18, 55, 55));
                dc.DrawImage(Role.Gallery[3].Draw(color), new Rect(197, 23, 45, 45));
            }
            art = new DrawingImage(group);
            art.Freeze();
            samples[color] = art;
            return art;
        }

        Grid PackCard(Palette color)
        {
            var container = new Grid { Height = 137, Margin = new Thickness(6) };
            var body = new DockPanel();
            var preview = new Border { CornerRadius = new CornerRadius(15, 15, 0, 0), Height = 90, Background = new ImageBrush(Sample(color)) };
            DockPanel.SetDock(preview, Dock.Top);
            body.Children.Add(preview);
            var row = new DockPanel { Margin = new Thickness(16, 0, 16, 0) };
            bool active = desktop?.Active == color;
            var arrow = new ShapePath
            {
                Data = active ? (Geometry)FindResource("CheckIcon") : Geometry.Parse("M2 1 L9 8 L2 15"),
                Stroke = Ink.Color(active ? "#E22D66" : "#795E70"),
                Style = (Style)FindResource("Glyph"),
                Width = active ? 17 : 11,
                Height = 13
            };
            DockPanel.SetDock(arrow, Dock.Right);
            row.Children.Add(arrow);
            row.Children.Add(new TextBlock
            {
                Text = color.Label,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            body.Children.Add(row);
            var open = new Button { Content = body, Style = (Style)FindResource("Pack"), Tag = color };
            AutomationProperties.SetName(open, color.Label);
            open.Click += (_, __) => OpenPack(color);
            container.Children.Add(open);
            bool favorite = favorites.Contains(color.Key);
            var save = new Button
            {
                Style = (Style)FindResource("Small"),
                Width = 30,
                Height = 30,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10),
                Background = Ink.Color("#DBFFFFFF"),
                Foreground = Ink.Color(favorite ? "#E82D6C" : "#715565"),
                ToolTip = favorite ? "Убрать из избранного" : "В избранное",
                Content = new ShapePath
                {
                    Style = (Style)FindResource("Glyph"),
                    Data = (Geometry)FindResource("HeartIcon"),
                    Fill = favorite ? Ink.Color("#E82D6C") : Brushes.Transparent,
                    Width = 16,
                    Height = 16
                }
            };
            AutomationProperties.SetName(save, save.ToolTip + " · " + color.Label);
            save.Click += (_, __) => SetFavorite(color);
            container.Children.Add(save);
            return container;
        }
    }
}
