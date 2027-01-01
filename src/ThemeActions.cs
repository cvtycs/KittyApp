using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BowCursor
{
    public partial class MainWindow
    {
        static readonly (string role, Phrase name, Phrase detail, Decorations option)[] choices = {
            ("cursor", Strings.Cursors, Strings.AllPointers, 0),
            ("pc", Strings.Desktop, Strings.SystemIcons, 0),
            ("folder", Strings.Folders, Strings.FolderTypes, 0),
            ("chrome", Strings.Shortcuts, Strings.PickApps, 0),
            ("explorer", Strings.Explorer, Strings.WindowDecor, Decorations.Explorer),
            ("settings", Strings.WindowsSettings, Strings.WindowDecor, Decorations.Settings),
            ("store", "Microsoft Store", Strings.WindowDecor, Decorations.Store),
            ("hub", Strings.Taskbar, Strings.ShortcutsTrim, Decorations.Taskbar)
        };
        readonly bool[] picked = new bool[choices.Length];
        Decorations WindowOptions => choices.Where((c,i) => picked[i]).Aggregate(Decorations.None, (all, c) => all | c.option);
        IconManager.Group Groups => section == Section.Icons ? IconManager.Group.All :
            (picked[1] ? IconManager.Group.Desktop : 0) | (picked[2] ? IconManager.Group.Folders : 0) |
            (picked[3] ? IconManager.Group.Shortcuts : 0);

        // Remember the last confirmed choices, including exclusions. This file
        // controls the preview only. Startup consent always comes from Windows.
        string SelectionPath => Path.Combine(Path.GetDirectoryName(preferences), "theme-selection.txt");
        string savedParts;
        Palette themeColor;
        Decorations surfaceChoice;
        Decorations AvailableSurfaces =>
            ((Groups & IconManager.Group.Shortcuts) != 0 ? Decorations.StartIcons | Decorations.TaskIcons : 0) |
            (WithCursors && picked[7] ? Decorations.TaskIcons : 0);
        Decorations CheckedSurfaces => AvailableSurfaces & (
            (StartTiles.IsChecked == true ? Decorations.StartIcons : 0) |
            (BarTiles.IsChecked == true ? Decorations.TaskIcons : 0));
        readonly HashSet<string> skippedIcons = new HashSet<string>();
        static string IconId(string label) => Releases.Digest(Encoding.UTF8.GetBytes(label));

        void ReadSelection()
        {
            try
            {
                if (preferences == null || !File.Exists(SelectionPath) || new FileInfo(SelectionPath).Length > 1024 * 1024) return;
                var lines = File.ReadAllLines(SelectionPath);
                if (lines.Length < 2) return;
                var color = Palette.All.FirstOrDefault(p => p.Key == lines[0]);
                if (color != null && lines[1].Length == 4 && lines[1].All(c => c == '0' || c == '1'))
                {
                    themeColor = color;
                    savedParts = lines[1];
                }
                if (lines.Length >= 3)
                {
                    // The 0.5.2 taskbar and Explorer plates were enabled by
                    // default. Only restore an explicit new taskbar choice.
                    const string key = "overlays=";
                    string entry = lines[2];
                    if (entry.StartsWith(key, StringComparison.Ordinal) && int.TryParse(entry.Substring(key.Length), out int bits)
                        && (bits & ~(int)Decorations.Icons) == 0) surfaceChoice = (Decorations)bits;
                    else if (entry.StartsWith("shell=", StringComparison.Ordinal) && int.TryParse(entry.Substring(6), out bits)
                        && (bits & ~((int)Decorations.Icons | CompanionStartup.LegacyHome)) == 0)
                        surfaceChoice = (Decorations)bits & Decorations.StartIcons;
                }
                foreach (var id in lines.Skip(2).Where(id => id.Length == 71 && id.StartsWith("sha256:", StringComparison.Ordinal)))
                    skippedIcons.Add(id);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        bool SaveSelection()
        {
            if (preferences == null) return true;
            try
            {
                if (savedParts == null && skippedIcons.Count == 0 && surfaceChoice == Decorations.None)
                {
                    if (File.Exists(SelectionPath)) File.Delete(SelectionPath);
                    return true;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                string data = string.Join("\n", new[] { themeColor?.Key ?? "", savedParts ?? "", "overlays=" + (int)surfaceChoice }.Concat(skippedIcons));
                LocalFiles.AtomicWrite(SelectionPath, Encoding.UTF8.GetBytes(data), true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Info(Strings.SaveSelectionFailed, Strings.SelectionFailedHint + ex.Message);
                return false;
            }
        }

        void InitializeParts()
        {
            var options = companion.Options;
            if (savedParts != null)
            {
                for (int i = 0; i < savedParts.Length; i++) picked[i] = savedParts[i] == '1';
            }
            else
            {
                // Older versions saved the cursor scheme and icon journal separately.
                var groups = icons.AppliedGroups;
                bool first = desktop?.Active == null && groups == 0 && options == 0;
                picked[0] = first || desktop?.Active != null;
                picked[1] = first || groups.HasFlag(IconManager.Group.Desktop);
                picked[2] = first || groups.HasFlag(IconManager.Group.Folders);
                picked[3] = first || groups.HasFlag(IconManager.Group.Shortcuts);
            }
            for (int i = 4; i < choices.Length; i++)
                picked[i] = options.HasFlag(choices[i].option);
        }

        void SelectAllParts(object sender, RoutedEventArgs e) => ChooseAll(true);
        void ClearParts(object sender, RoutedEventArgs e) => ChooseAll(false);
        void ChooseAll(bool value)
        {
            for (int i = 0; i < picked.Length; i++)
            {
                if (picked[i] == value) continue;
                picked[i] = value;
                paintPart[i]();
            }
            RefreshPartCount();
        }

        readonly Action[] paintPart = new Action[choices.Length];
        bool CanApplyParts => !WithCursors || (picked.Any(x => x) && (!picked[0] || desktop != null));
        void RefreshPartCount()
        {
            GalleryCount.Text = picked.Count(b => b) + Strings.Of + picked.Length;
            ApplyButton.IsEnabled = CanApplyParts;
        }

        Palette samplePalette;
        void DrawParts()
        {
            GalleryTitle.Text = Strings.ChooseParts;
            RefreshPartCount();
            Parts.Children.Clear();
            var uncheckedBorder = Ink.Color("#65636B");
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var entry = choices[i];
                var symbol = new Image { HorizontalAlignment = HorizontalAlignment.Left,
                    Source = i == 0 ? Role.All[0].Draw(selected) : IconArt.Preview(entry.role, selected, 48) };
                symbol.SetResourceReference(WidthProperty, "PartIcon");
                symbol.SetResourceReference(HeightProperty, "PartIcon");
                var tick = new Border
                {
                    Width = 18, Height = 18, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Right,
                    BorderThickness = new Thickness(1)
                };
                tick.Child = new System.Windows.Shapes.Path { Style = (Style)FindResource("Glyph"),
                    Data = (Geometry)FindResource("CheckIcon"), Stroke = BrushFor("CanvasBrush"), Width = 11, Height = 9, StrokeThickness = 2,
                    HorizontalAlignment = HorizontalAlignment.Center };
                var header = new Grid();
                header.Children.Add(symbol);
                header.Children.Add(tick);
                var content = new StackPanel();
                content.Children.Add(header);
                content.Children.Add(new TextBlock { Text = entry.name.Text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,4,0,1) });
                var description = new TextBlock { Text = entry.detail.Text, FontSize = 12,
                    FontWeight = FontWeights.Normal, Foreground = BrushFor("Muted") };
                description.SetResourceReference(VisibilityProperty, "PartDetail");
                content.Children.Add(description);
                var item = new Button
                {
                    Style = (Style)FindResource("Part"), Content = content, ToolTip = entry.detail.Text,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(4), Padding = new Thickness(13,0,13,0),
                    BorderThickness = new Thickness(1)
                };
                HoverMotion(item);
                // Keep keyboard focus, layout and the other seven drawings intact.
                paintPart[i] = () =>
                {
                    bool on = picked[index];
                    tick.BorderBrush = on ? BrushFor("Accent") : uncheckedBorder;
                    tick.Background = on ? tick.BorderBrush : Brushes.Transparent;
                    tick.Child.Visibility = on ? Visibility.Visible : Visibility.Hidden;
                    item.Background = BrushFor(on ? "AccentWash" : "Surface");
                    item.BorderBrush = BrushFor(on ? "Accent" : "Hairline");
                    AutomationProperties.SetName(item, entry.name.Text + (on ? Strings.Selected : Strings.NotSelected));
                };
                paintPart[i]();
                item.Click += (_, __) => {
                    picked[index] = !picked[index];
                    paintPart[index]();
                    RefreshPartCount();
                };
                Parts.Children.Add(item);
            }
            if (samplePalette != selected)
            {
                TrimSample.Source = TaskbarTrim.Preview(selected, 934, 60, replaceIcons: true);
                samplePalette = selected;
            }
            DisplayIconStatus();
        }

        void DisplayIconStatus()
        {
            var decor = companion.DisplayChoice;
            var active = icons.Active ?? decor.Icons ?? icons.FolderDefault;
            string current = active?.Label ?? (icons.CanRestore ? Strings.RestoreAvailable : Strings.YourIcons);
            if (WithCursors)
            {
                var pointer = desktop?.Active;
                current = pointer == null && active == null ? Strings.OriginalWindows :
                    active != null && active == pointer
                    ? active.Label + "  ·  " + desktop.Size + " px"
                    : (pointer?.Label ?? Strings.YourCursors) + "  +  " + (active?.Label ?? Strings.YourIconsLower);
                if (decor.Color != null) current += companion.Running ? Strings.DecorSuffix : Strings.DecorPausedSuffix;
            }
            CurrentTheme.Text = current;
            CurrentTheme.ToolTip = current;
            RestoreButton.IsEnabled = icons.CanRestore || icons.HasFolderDefault || decor.Icons != null ||
                (WithCursors && (desktop?.CanRestore == true || decor.Color != null));
            RestoreButton.ToolTip = WithCursors ? Strings.RestoreAll : Strings.RestoreIcons;
            ApplyButton.IsEnabled = CanApplyParts;
            ApplyLabel.Text = WithCursors ? Strings.ApplyTheme : Strings.ApplyIcons;
            ApplyButton.ToolTip = Strings.ConfirmHint;
        }

        bool hadFolderDefault;

        async Task ConfirmIcons()
        {
            if (busy) return;
            busy = true;
            Frame.IsEnabled = false;
            ApplyLabel.Text = Strings.Checking;
            try
            {
                var groups = Groups;
                var targets = Array.Empty<string>();
                bool taskbar = WithCursors && picked[7];
                if (groups != 0 || taskbar) await RunSta(() => targets = icons.DescribeTargets(groups, taskbar));
                bool folders = groups.HasFlag(IconManager.Group.Folders);
                FolderDefaultBox.Visibility = folders ? Visibility.Visible : Visibility.Collapsed;
                FolderDefaultSample.Source = folders ? IconArt.Preview("folder", selected, 40) : null;
                hadFolderDefault = folders && icons.HasFolderDefault;
                FolderDefaultCheck.IsChecked = hadFolderDefault;
                FolderDefaultNote.Text = hadFolderDefault
                    ? Strings.UncheckFolders
                    : Strings.CheckFolders;
                TargetScroll.MaxHeight = folders ? 135 : 176;
                Locations.Children.Clear();
                foreach (string text in targets)
                {
                    var item = new CheckBox { Content = new TextBlock { Text = IconManager.DisplayLabel(text), TextWrapping = TextWrapping.Wrap, MaxWidth = 337 },
                        Tag = text, FontSize = 13, IsChecked = !icons.NeedsOptIn(text) && !skippedIcons.Contains(IconId(text)), Margin = new Thickness(0,4,0,4) };
                    Locations.Children.Add(item);
                }
                TargetScroll.ScrollToTop();
                TargetBox.Visibility = targets.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                IconNote.Visibility = targets.Length > 0 && groups.HasFlag(IconManager.Group.Shortcuts)
                    ? Visibility.Visible : Visibility.Collapsed;
                ConfirmSummary.Text = selected.Label + (WithCursors && picked[0] ? Strings.CursorSummary + baseSize + " px" : "") +
                    (targets.Length == 0 ? "" : Strings.IconSummary);
                var available = AvailableSurfaces;
                SurfaceBox.Visibility = available == 0 ? Visibility.Collapsed : Visibility.Visible;
                void Offer(CheckBox box, Decorations flag)
                {
                    box.Visibility = (available & flag) == 0 ? Visibility.Collapsed : Visibility.Visible;
                    box.IsChecked = (surfaceChoice & flag) != 0;
                    box.Click -= SurfaceChanged;
                    box.Click += SurfaceChanged;
                }
                Offer(StartTiles, Decorations.StartIcons);
                Offer(BarTiles, Decorations.TaskIcons);
                SurfaceChanged(null, null);
                ShowPanel(ConfirmPanel, Strings.ConfirmTitle);
            }
            catch (Exception ex) { Info(Strings.CheckIconsFailed, ex.Message); }
            finally
            {
                Frame.IsEnabled = true;
                busy = false;
                DisplayStatus();
                DialogClose.Focus();
            }
        }

        void SurfaceChanged(object sender, RoutedEventArgs e)
        {
            var windows = WithCursors ? WindowOptions : Decorations.None;
            var surfaces = CheckedSurfaces;
            var enable = (windows | surfaces) != 0;
            bool updating = WithCursors ? companion.Active != null : companion.IconColor != null;
            CompanionNote.Visibility = enable || updating ? Visibility.Visible : Visibility.Collapsed;
            var parts = string.Join(", ", choices.Where(c => c.option != 0 && windows.HasFlag(c.option)).Select(c => c.name.Text));
            CompanionNote.Text = !enable ? (WithCursors ? Strings.CompanionOff : Strings.HideCompanionIcons) :
                (parts.Length > 0 ? parts + ". " : "") + (LoginWarning() ?? Strings.CompanionStart) +
                (surfaces == 0 ? "" : Strings.CompanionOverlay);
            ConfirmApply.Content = enable ? Strings.ApplyWithCompanion : Strings.ApplySelected;
        }

        void SetTargets(object sender, RoutedEventArgs e)
        {
            foreach (CheckBox item in Locations.Children) item.IsChecked = sender == AllTargets;
        }

        async void ApplyConfirmed(object sender, RoutedEventArgs e)
        {
            if (busy || !WithIcons) return;
            var include = new HashSet<string>(Locations.Children.OfType<CheckBox>().Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag));
            var palette = selected;
            int size = baseSize, count = 0;
            bool theme = WithCursors, pointers = theme && picked[0];
            var surfaces = CheckedSurfaces;
            var available = AvailableSurfaces;
            var windows = (theme ? WindowOptions : Decorations.None) | surfaces;
            bool applyDefault = Groups.HasFlag(IconManager.Group.Folders) && FolderDefaultCheck.IsChecked == true;
            bool changeDefault = applyDefault ? icons.FolderDefault != palette : hadFolderDefault;
            if (!pointers && windows == 0 && include.Count == 0 && !changeDefault)
            {
                ConfirmSummary.Text = applyDefault
                    ? Strings.SameFolderColor
                    : Strings.SelectTarget;
                return;
            }
            Dismiss(sender, e);
            bool success = await Perform(Strings.Applying, () =>
            {
                // Save the explicit sign-in choice before slow shortcut writes.
                // The all-users prompt is a separate, final step below.
                void UpdateDecorations()
                {
                    if (!theme) companion.SetIcons(palette, surfaces);
                    else if (windows != 0) companion.Enable(palette, windows);
                    else if (companion.Selection().Color != null) companion.Disable();
                }
                if (windows != 0) UpdateDecorations();
                void ApplyIcons() { if (include.Count > 0) count = icons.ApplySelected(palette, include); }
                try
                {
                    if (pointers) manager.Apply(palette, size, CursorFiles.Pack(palette), ApplyIcons);
                    else ApplyIcons();
                }
                catch (Exception ex) when (windows != 0)
                {
                    throw new InvalidOperationException(ex.Message + Strings.DecorSaved, ex);
                }
                try
                {
                    if (windows == 0) UpdateDecorations();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(Strings.DecorFailed + ex.Message +
                        (pointers || count > 0 ? Strings.OtherChanges : ""), ex);
                }
            }, null);
            if (!success) return;
            surfaceChoice = (surfaceChoice & ~available) | surfaces;
            if (theme)
            {
                themeColor = palette;
                savedParts = string.Concat(picked.Take(4).Select(value => value ? "1" : "0"));
            }
            foreach (CheckBox item in Locations.Children)
            {
                string key = IconId((string)item.Tag);
                if (item.IsChecked == true) skippedIcons.Remove(key);
                else skippedIcons.Add(key);
            }
            bool saved = SavePreferences();
            if (!SaveSelection() || !saved || Overlay.IsVisible) return;
            if (changeDefault)
            {
                // People often restart at the UAC prompt. No per-user commit
                // (including the color and exclusions) may depend on its return.
                if (!await Perform(Strings.UpdatingFolders, () =>
                {
                    try { icons.SetFolderDefault(applyDefault ? palette : null); }
                    catch (Exception ex) when (pointers || count > 0 || windows != 0)
                    {
                        throw new InvalidOperationException(ex.Message + Strings.OtherChanges, ex);
                    }
                }, Strings.FolderSuccess)) return;
            }
            else Notify(Strings.Applied + palette.Label + (count > 0 ? Strings.IconCount + count : "") +
                (include.Count > count ? Strings.Skipped + (include.Count - count) : ""));
            if (windows != 0 && LoginWarning() is string warning) Info(Strings.Taskbar.Text, warning);
        }

        async void StopDecorations(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            await Perform(Strings.Disabling, companion.Disable, Strings.CompanionStopped);
            if (section == Section.Themes && !inHub) { InitializeParts(); DrawParts(); }
        }
    }
}
