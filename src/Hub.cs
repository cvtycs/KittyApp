using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace BowCursor
{
    public partial class MainWindow
    {
        enum Section { Catalog, Cursors, Icons, Themes }
        Section section, listing;
        bool WithIcons => section != Section.Cursors;
        bool WithCursors => section != Section.Icons;
        static string Caption(Section page) => page == Section.Catalog ? Strings.Catalog :
            page == Section.Icons ? Strings.Icons : page == Section.Themes ? Strings.Themes : Strings.Cursors.Text;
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
                catch (Exception e) { Info(Strings.SaveFavoritesFailed, e.Message); }
            }
            ShowPacks();
        }

        void ShowScreen(bool hub, bool refreshLanguage = false)
        {
            inHub = hub;
            if (hub) section = listing;
            Title = "KittyApp — " + (hub && savedOnly ? Strings.Favorites : Caption(section)) +
                (hub ? "" : " · " + selected.Owner.Title);
            Button active = hub && savedOnly ? OnlySaved : section == Section.Catalog ? HomeTab :
                section == Section.Cursors ? CursorTab : section == Section.Icons ? IconTab : ThemeTab;
            foreach (var tab in new[] { HomeTab, CursorTab, IconTab, ThemeTab, OnlySaved })
                Selector.SetIsSelected(tab, tab == active);

            Hub.Visibility = hub ? Visibility.Visible : Visibility.Collapsed;
            CollectionView.Visibility = ApplyButton.Visibility = hub ? Visibility.Collapsed : Visibility.Visible;
            RestoreButton.Margin = new Thickness(0, 0, hub ? 0 : 12, 0);
            HideToast();
            ShowTransition(hub ? Hub : CollectionView);
            if (hub)
            {
                ReleaseCursors();
                HubTitle.Text = savedOnly ? Strings.Favorites : section == Section.Catalog ? Strings.Collections :
                    section == Section.Themes ? Strings.ThemePacks : WithIcons ? Strings.IconPacks : Strings.CursorPacks;
                ShowPacks();
                DisplayStatus();
                return;
            }

            bool theme = section == Section.Themes;
            if (!refreshLanguage) GalleryScroll.ScrollToTop();
            PartsPanel.Visibility = ThemeTools.Visibility = theme ? Visibility.Visible : Visibility.Collapsed;
            GalleryScroll.Visibility = GalleryTools.Visibility = theme ? Visibility.Collapsed : Visibility.Visible;
            HeroTitle.Text = selected.Owner.Title;
            HeroSubtitle.Text = theme ? Strings.PickTheme : Strings.PickPack;
            if (theme && !refreshLanguage) InitializeParts();
            FillSwatches();
            UpdatePalette();
        }

        void ChooseSection(object sender, RoutedEventArgs e)
        {
            if (Overlay.IsVisible || busy) return;
            listing = sender == CursorTab ? Section.Cursors : sender == IconTab ? Section.Icons :
                sender == ThemeTab ? Section.Themes : Section.Catalog;
            var applied = listing == Section.Themes ? themeColor ?? companion.Active :
                listing == Section.Icons ? icons.Active ?? companion.IconColor ?? icons.FolderDefault :
                listing == Section.Cursors ? desktop?.Active : null;
            if (applied != null) selected = applied;
            savedOnly = sender == OnlySaved && !(inHub && savedOnly);
            Search.Clear();
            PackScroll.ScrollToTop();
            ShowScreen(true);
        }

        void OpenPack(Section page, Palette color)
        {
            section = page;
            selected = color;
            ShowScreen(false);
        }

        void BackToHub(object sender, RoutedEventArgs e) => ShowScreen(true);

        void ResetSearch(object sender, RoutedEventArgs e) { Search.Clear(); Search.Focus(); }
        void ClearFilters(object sender, RoutedEventArgs e) => ChooseSection(HomeTab, e);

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
            ClearSearch.Visibility = Search.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyHub.Visibility = results.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyCaption.Text = savedOnly && favorites.Count == 0 ? Strings.SaveFavoriteHint : Strings.NoResults;
            Packs.Children.Clear();
            foreach (var matches in results)
                Packs.Children.Add(PackCard(matches.Contains(selected) ? selected : matches.First()));
        }

        static string ColorCount(int count)
        {
            if (AppLanguage.English) return count + (count == 1 ? " color" : " colors");
            int last = count % 10;
            if (count % 100 >= 11 && count % 100 <= 14) return count + " цветов";
            return count + (last == 1 ? " цвет" : last >= 2 && last <= 4 ? " цвета" : " цветов");
        }

        Grid PackCard(Palette color)
        {
            var pack = color.Owner;
            bool overview = section == Section.Catalog;
            var target = overview ? Section.Themes : section;
            var container = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            container.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            container.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var open = new Button
            {
                Style = (Style)FindResource("Pack"), Tag = pack,
                ContentTemplate = (DataTemplate)FindResource("CoverPreview"),
                Content = new
                {
                    pack.Title,
                    Cover = pack.Banner(color),
                    Colors = pack.Variants.Take(8).Select(p => p.Main),
                    Summary = ColorCount(pack.Variants.Length)
                },
                ToolTip = target == Section.Themes ? Strings.CustomizeTheme : Strings.ChooseColor
            };
            open.SetResourceReference(HeightProperty, "CoverHeight");
            AutomationProperties.SetName(open, pack.Title + " · " + open.ToolTip);
            open.Click += (_, __) => OpenPack(target, color);
            HoverMotion(open);
            container.Children.Add(open);
            bool favorite = favorites.Contains(pack.Id);
            var save = new Button
            {
                Style = (Style)FindResource("Small"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(12),
                Background = BrushFor("Surface"),
                Foreground = BrushFor(favorite ? "Accent" : "Ink"),
                ToolTip = favorite ? Strings.RemoveFavorite : Strings.AddFavorite,
                Content = new ShapePath
                {
                    Style = (Style)FindResource("Glyph"),
                    Data = (Geometry)FindResource("HeartIcon"),
                    Fill = favorite ? BrushFor("Accent") : Brushes.Transparent,
                    Width = 17, Height = 17
                }
            };
            AutomationProperties.SetName(save, save.ToolTip + " · " + pack.Title);
            save.Click += (_, __) => SetFavorite(pack);
            container.Children.Add(save);

            var links = new UniformGrid { Rows = 1, Margin = new Thickness(-6, 12, -6, 0) };
            Grid.SetRow(links, 1);
            container.Children.Add(links);
            foreach (var page in overview ? new[] { Section.Cursors, Section.Icons, Section.Themes } : new[] { target })
            {
                var preview = new Button
                {
                    Style = (Style)FindResource("Pack"),
                    ContentTemplate = (DataTemplate)FindResource("CategoryPreview"),
                    Margin = new Thickness(6, 0, 6, 0),
                    Content = new
                    {
                        Title = page == Section.Themes ? Strings.CustomizeTheme : Caption(page),
                        Count = page == Section.Cursors ? Role.Gallery.Length.ToString() :
                            page == Section.Icons ? IconArt.Roles.Length.ToString() : "",
                        Samples = Samples(page, color, overview).Take(overview ? 4 : 9).ToArray()
                    }
                };
                preview.SetResourceReference(HeightProperty, "SampleHeight");
                AutomationProperties.SetName(preview, Caption(page) + " · " + pack.Title);
                preview.Click += (_, __) => OpenPack(page, color);
                HoverMotion(preview);
                links.Children.Add(preview);
            }
            if (Search.Text.Length == 0) Reveal(links, 0, 8, 290, 50);
            return container;
        }

        static IEnumerable<ImageSource> Samples(Section page, Palette color, bool overview)
        {
            if (page == Section.Cursors)
            {
                foreach (var role in Role.Gallery) yield return role.Draw(color);
            }
            else
            {
                var roles = page == Section.Themes ?
                    (overview ? new[] { "pc", "folder", "settings", "store" } : choices.Select(c => c.role)) :
                    new[] { "explorer", "chrome", "vscode", "edge", "settings", "pc", "recycle", "pictures", "music" };
                foreach (var role in roles)
                    yield return role == "cursor" ? Role.All[0].Draw(color) : IconArt.Preview(role, color, 56);
            }
        }
    }
}
