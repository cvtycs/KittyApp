using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class MainWindow
    {
        readonly DispatcherTimer particleResize = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        bool Moving => look.Motion && SystemParameters.ClientAreaAnimation && IsVisible &&
            Opacity > 0 && WindowState != WindowState.Minimized;

        void InitializeMotion()
        {
            particleResize.Tick += (_, __) => DrawParticles();
            Closed += (_, __) => particleResize.Stop();
            Frame.PreviewMouseMove += (_, e) => Jewelry.React(e.GetPosition(Jewelry));
            SourceInitialized += (_, __) =>
            {
                if (PresentationSource.FromVisual(this) is HwndSource source) source.AddHook(WatchCaption);
            };
            Loaded += (_, __) => { ApplyMotion(); Reveal(Workspace, 0, 9, 320); };
            StateChanged += (_, __) =>
            {
                if (WindowState != WindowState.Minimized) FitNavigation(false);
                ApplyMotion();
            };
            Activated += (_, __) => DrawParticles();
            Deactivated += (_, __) => DrawParticles();
            foreach (var button in new[] { PaletteButton, AppearanceButton, HomeTab, CursorTab, IconTab,
                ThemeTab, OnlySaved, CollapseMenu, UpdatesButton, SettingsButton, HelpButton })
                HoverMotion(button, button == PaletteButton ? 0 : 2);
        }

        // The draggable part of WindowChrome receives non-client mouse movement.
        IntPtr WatchCaption(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == 0xA0 && Moving) Jewelry.React(Mouse.GetPosition(Jewelry));
            return IntPtr.Zero;
        }

        static DoubleAnimation Tween(double from, double to, int ms) => new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop
        };

        void Reveal(FrameworkElement element, double x, double y, int duration, int delay = 0)
        {
            if (!Moving) return;
            var move = new TranslateTransform();
            element.RenderTransform = move;
            DoubleAnimation Enter(double from, double to, int ms)
            {
                var animation = Tween(from, to, ms + delay);
                if (delay != 0) animation.EasingFunction = new DelayedEase(delay / (double)(ms + delay));
                return animation;
            }
            if (x != 0) move.BeginAnimation(TranslateTransform.XProperty, Enter(x, 0, duration));
            if (y != 0) move.BeginAnimation(TranslateTransform.YProperty, Enter(y, 0, duration));
            element.BeginAnimation(OpacityProperty, Enter(0, (double)element.GetAnimationBaseValue(OpacityProperty), duration));
        }

        sealed class DelayedEase : IEasingFunction
        {
            readonly double delay;
            public DelayedEase(double delay) => this.delay = delay;
            public double Ease(double t) => t < delay ? 0 : 1 - Math.Pow((1 - t) / (1 - delay), 3);
        }

        void ShowTransition(FrameworkElement page)
        {
            if (look.Transition == 0) Reveal(page, 0, 0, 380);
            else if (look.Transition == 1) Reveal(page, page == Hub ? -9 : 9, 0, 255);
            else Reveal(page, 0, 17, 460);
        }

        void HoverMotion(Button button, double shift = 0)
        {
            var move = new TranslateTransform();
            button.RenderTransform = move;
            void Move(bool over)
            {
                var property = shift == 0 ? TranslateTransform.YProperty : TranslateTransform.XProperty;
                double from = (double)move.GetValue(property);
                double target = over && Moving ? (shift == 0 ? -2 : shift) : 0;
                move.SetValue(property, target);
                move.BeginAnimation(property, Moving ? Tween(from, target, over ? 220 : 160) : null);
            }
            button.MouseEnter += (_, __) => Move(true);
            button.MouseLeave += (_, __) => Move(false);
        }

        void ToggleNavigation(object sender, RoutedEventArgs e)
        {
            if (ActualWidth < 942) return;
            look.Compact = !look.Compact;
            FitNavigation(true);
            SaveLookSoon();
        }

        void FitNavigation(bool animate, double? width = null, double? height = null)
        {
            bool narrow = (width ?? ActualWidth) < 942, compact = narrow || look.Compact;
            Workspace.MaxWidth = Math.Min(1280, Math.Max(720, (height ?? ActualHeight) * 1.47));
            CollapseMenu.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
            CollapseMenu.ToolTip = CollapseMenu.Content = compact ? Strings.ExpandMenu : Strings.CollapseMenu;
            double from = Navigation.Width;
            double to = compact ? 46 : 164;
            if (from == to && !Navigation.HasAnimatedProperties) return;
            Navigation.Width = to;
            Navigation.Tag = compact ? "Compact" : null;
            CollapseMenu.Tag = FindResource(compact ? "ExpandIcon" : "CollapseIcon");
            Navigation.BeginAnimation(WidthProperty, animate && Moving ? Tween(from, to, 215) : null);
            Workspace.Margin = new Thickness(compact ? 17 : 26, 0, compact ? 17 : 26, 0);
        }

        void ApplyMotion()
        {
            Jewelry.Visibility = look.Jewelry ? Visibility.Visible : Visibility.Collapsed;
            Jewelry.MotionEnabled = Moving;
            DrawParticles();
        }

        void ResizeParticles(object sender, SizeChangedEventArgs e)
        {
            if (look == null || look.Particles == 0 || WindowState == WindowState.Minimized) return;
            // Reuse the same stars and snow during a drag. Rebuild the snow
            // trajectories only after the new bounds settle.
            if (Sparks.Children.Count == 0) { DrawParticles(); return; }
            if (e.PreviousSize.Width > 0 && e.PreviousSize.Height > 0)
                foreach (UIElement particle in Sparks.Children)
                {
                    Canvas.SetLeft(particle, Canvas.GetLeft(particle) * e.NewSize.Width / e.PreviousSize.Width);
                    Canvas.SetTop(particle, Canvas.GetTop(particle) * e.NewSize.Height / e.PreviousSize.Height);
                }
            if (look.Particles != 2 || !Moving) return;
            particleResize.Stop();
            particleResize.Start();
        }
        void DrawParticles()
        {
            particleResize.Stop();
            Sparks.Children.Clear();
            if (look.Particles == 0 || WindowState == WindowState.Minimized || Sparks.ActualWidth <= 0 || Sparks.ActualHeight <= 0) return;
            bool snow = look.Particles == 2, animate = Moving && IsActive;
            var random = new Random(173);
            double width = Sparks.ActualWidth, height = Sparks.ActualHeight;
            for (int i = 0; i < (snow ? 46 : 26); i++)
            {
                bool star = !snow && i % 4 == 0;
                double size = star ? 6 + random.NextDouble() * 6 : 1 + random.NextDouble() * 2;
                Shape speck = star ? (Shape)new Path { Data = (Geometry)FindResource("StarIcon"), Stretch = Stretch.Fill } : new Ellipse();
                speck.Width = speck.Height = size;
                speck.Fill = BrushFor("Accent");
                speck.Opacity = random.NextDouble() * .34 + .14;
                Canvas.SetLeft(speck, random.NextDouble() * width);
                double y = random.NextDouble() * height;
                Canvas.SetTop(speck, y);
                Sparks.Children.Add(speck);
                if (!animate) continue;
                if (snow)
                {
                    var drift = new TranslateTransform();
                    speck.RenderTransform = drift;
                    double seconds = 16 + random.NextDouble() * 17;
                    var fall = new DoubleAnimation(-y - 4, height - y, TimeSpan.FromSeconds(seconds))
                    {
                        BeginTime = TimeSpan.FromSeconds(-seconds * y / height), RepeatBehavior = RepeatBehavior.Forever
                    };
                    // Bound only continuous background effects. Input, navigation
                    // and window transitions keep the display's normal cadence.
                    Timeline.SetDesiredFrameRate(fall, 60);
                    drift.BeginAnimation(TranslateTransform.YProperty, fall);
                }
                else
                {
                    var glow = new DoubleAnimation(.07, speck.Opacity + .16,
                        TimeSpan.FromSeconds(1.7 + random.NextDouble() * 3.2))
                    {
                        BeginTime = TimeSpan.FromSeconds(-i), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                        EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                    };
                    Timeline.SetDesiredFrameRate(glow, 30);
                    speck.BeginAnimation(OpacityProperty, glow);
                }
            }
        }
    }
}
