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
        enum Section { Cursors, Icons, Themes }
        Section section;
        bool WithIcons => section != Section.Cursors;
        bool WithCursors => section != Section.Icons;
        string SectionTitle => section == Section.Icons ? "Иконки" : section == Section.Themes ? "Темы" : "Курсоры";
        bool inHub = true, savedOnly;
        readonly HashSet<string> favorites = new HashSet<string>(StringComparer.Ordinal);

        string FavoritesPath => Path.Combine(Path.GetDirectoryName(preferences), "favorites.txt");

        void LoadFavorites()
        {
            try
            {
                if (preferences != null && File.Exists(FavoritesPath))
                    foreach (var line in File.ReadAllLines(FavoritesPath))
                    {
                        // Versions through 1.0.2 saved a key for each color.
                        var old = Catalog.Palettes.FirstOrDefault(p => p.Key == line);
                        favorites.Add(old?.Owner.Id ?? line);
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void SetFavorite(Collection pack)
        {
            if (!favorites.Remove(pack.Id)) favorites.Add(pack.Id);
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
            Title = "KittyApp — " + SectionTitle + (hub ? "" : " · " + selected.Owner.Title);
            HubTitle.Text = section == Section.Themes ? "Темы оформления" : WithIcons ? "Наборы иконок" : "Наборы курсоров";
            foreach (var tab in new[] { CursorTab, IconTab, ThemeTab })
            {
                bool on = tab == (section == Section.Themes ? ThemeTab : WithIcons ? IconTab : CursorTab);
                tab.Background = on ? Ink.Color("#FCE4EE") : Brushes.Transparent;
                tab.Foreground = Ink.Color(on ? "#C62962" : "#685367");
            }
            Hub.Visibility = hub ? Visibility.Visible : Visibility.Collapsed;
            GalleryScroll.Visibility = GalleryBar.Visibility = GalleryHeader.Visibility = ApplyButton.Visibility =
                hub ? Visibility.Collapsed : Visibility.Visible;
            GalleryScroll.ScrollToTop();
            RestoreButton.Margin = new Thickness(0, 0, hub ? 0 : 12, 0);
            HeroTitle.Text = selected.Owner.Title;
            bool theme = section == Section.Themes;
            PartsPanel.Visibility = theme && !hub ? Visibility.Visible : Visibility.Collapsed;
            if (theme) GalleryScroll.Visibility = Visibility.Collapsed;
            GalleryTools.Visibility = theme ? Visibility.Collapsed : Visibility.Visible;
            ThemeTools.Visibility = theme ? Visibility.Visible : Visibility.Collapsed;
            HeroSubtitle.Text = theme ? "Выберите цвет и части оформления" : "Выберите цвет набора";
            HideToast();
            if (hub) ShowPacks();
        }

        void ChooseSection(object sender, RoutedEventArgs e)
        {
            if (Overlay.IsVisible || busy) return;
            section = sender == CursorTab ? Section.Cursors : sender == IconTab ? Section.Icons : Section.Themes;
            var applied = section == Section.Themes ? themeColor ?? companion.Active :
                section == Section.Icons ? icons.Active ?? companion.IconColor ?? icons.FolderDefault : desktop?.Active;
            if (applied != null) selected = applied;
            savedOnly = false;
            Search.Clear();
            PackScroll.ScrollToTop();
            ShowScreen(true);
            DisplayStatus();
        }

        void OpenPack(Palette color)
        {
            selected = color;
            if (section == Section.Themes) InitializeParts();
            ShowScreen(false);
            FillSwatches();
            UpdatePalette();
        }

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
            var results = Catalog.Search(Search.Text, pack => !savedOnly || favorites.Contains(pack.Id));
            PackCount.Text = results.Length.ToString();
            OnlySaved.Background = savedOnly ? Ink.Color("#FFE4EF") : Brushes.Transparent;
            OnlySaved.Foreground = Ink.Color(savedOnly ? "#C42460" : "#685367");
            SavedHeart.Fill = savedOnly ? OnlySaved.Foreground : Brushes.Transparent;
            ClearSearch.Visibility = Search.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyHub.Visibility = results.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyCaption.Text = savedOnly && favorites.Count == 0 ? "Добавляйте наборы сердечком" : "Такого набора пока нет";
            Packs.Children.Clear();
            foreach (var matches in results)
                Packs.Children.Add(PackCard(matches.Contains(selected) ? selected : matches.First()));
        }

        Grid PackCard(Palette color)
        {
            var pack = color.Owner;
            var pointers = Role.Gallery.Select(r => new { r.Caption, Icon = r.Draw(color) });
            string[] featured = { "explorer", "chrome", "vscode", "edge", "settings", "pc", "recycle", "pictures", "music",
                "downloads", "windows", "telegram", "paint", "terminal", "mail", "calculator", "documents", "user" };
            var icons = featured.Select(key => new { Caption = IconArt.Label(key), Icon = IconArt.Preview(key, color, 56) });
            var examples = (section == Section.Icons ? icons : section == Section.Themes
                ? icons.Take(9).Concat(pointers.Take(9)) : pointers).ToArray();
            int split = (examples.Length + 1) / 2;
            var preview = new
            {
                pack.Title,
                Cover = pack.Banner(color),
                Summary = (WithCursors ? Role.All.Length + " курсоров  ·  " : "") +
                    (WithIcons ? IconArt.Roles.Length + " иконка  ·  " : "") + pack.Variants.Length + " расцветок",
                Rows = new[] { examples.Take(split), examples.Skip(split) }
            };
            var container = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            var open = new Button { Content = preview, Style = (Style)FindResource("Pack"), Tag = pack };
            AutomationProperties.SetName(open, pack.Title + " · Выбрать цвет");
            open.Click += (_, __) => OpenPack(color);
            container.Children.Add(open);
            bool favorite = favorites.Contains(pack.Id);
            var save = new Button
            {
                Style = (Style)FindResource("Small"),
                Width = 36,
                Height = 36,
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
            AutomationProperties.SetName(save, save.ToolTip + " · " + pack.Title);
            save.Click += (_, __) => SetFavorite(pack);
            container.Children.Add(save);
            return container;
        }
    }
}
