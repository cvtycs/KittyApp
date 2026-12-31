using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BowCursor
{
    // The wallpaper is blurred once for the frame. Each border exposes a window
    // into the same bitmap, then Border paints its usual tint, outline and child.
    public class GlassBorder : Border
    {
        static readonly DependencyProperty BackdropProperty = DependencyProperty.RegisterAttached(
            "Backdrop", typeof(Backdrop), typeof(GlassBorder),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, BackdropChanged));

        ImageBrush wallpaper;

        internal static void SetBackdrop(FrameworkElement frame, BitmapSource source, double visibility, double blurRadius)
        {
            var old = frame.ReadLocalValue(BackdropProperty) as Backdrop;
            old?.Detach();
            if (source == null || !(visibility > 0) || !(blurRadius > 0))
            {
                frame.ClearValue(BackdropProperty);
                return;
            }
            frame.SetValue(BackdropProperty, new Backdrop(frame, source, Math.Min(1, visibility),
                Math.Min(40, blurRadius), old));
        }

        static void BackdropChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            if (!(target is GlassBorder panel)) return;
            panel.LayoutUpdated -= panel.Align;
            panel.wallpaper = null;
            if (args.NewValue != null) panel.LayoutUpdated += panel.Align;
            panel.InvalidateVisual();
        }

        void Align(object sender, EventArgs args)
        {
            if (wallpaper != null && IsVisible) Align((Backdrop)GetValue(BackdropProperty));
        }

        void Align(Backdrop backdrop)
        {
            var frame = backdrop.Frame;
            if (!frame.IsAncestorOf(this)) return;
            var transform = frame.TransformToDescendant(this);
            if (transform == null) return;
            // Same crop as the centered UniformToFill on the frame. Moving the
            // retained brush during scroll avoids rebuilding the panel drawing.
            Rect viewport = transform.TransformBounds(backdrop.Viewport);
            if (viewport != wallpaper.Viewport) wallpaper.Viewport = viewport;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var backdrop = (Backdrop)GetValue(BackdropProperty);
            if (backdrop != null && ActualWidth > 0 && ActualHeight > 0 && backdrop.Zoom > 0)
            {
                if (wallpaper == null)
                    wallpaper = new ImageBrush(backdrop.Blurred)
                    {
                        ViewportUnits = BrushMappingMode.Absolute,
                        Opacity = backdrop.Visibility,
                        Stretch = Stretch.Fill
                    };
                Align(backdrop);
                var frame = backdrop.Frame;
                var canvas = (frame as Panel)?.Background ?? (frame as Control)?.Background ?? (frame as Border)?.Background;
                if (canvas == null || canvas is ImageBrush || canvas.Opacity < 1 ||
                    canvas is SolidColorBrush solid && solid.Color.A < 255)
                    canvas = frame.TryFindResource("CanvasBrush") as Brush ?? Brushes.Black;
                var outline = Outline();
                dc.DrawGeometry(canvas, null, outline);
                dc.DrawGeometry(wallpaper, null, outline);
            }
            base.OnRender(dc);
        }

        Geometry Outline()
        {
            var r = CornerRadius;
            var t = BorderThickness;
            double w = ActualWidth, h = ActualHeight;
            // Border measures radii at the center line of its stroke.
            Size Corner(double radius, double x, double y) => radius == 0 ? new Size() :
                new Size(Math.Min(w / 2, radius + x / 2), Math.Min(h / 2, radius + y / 2));
            Size tl = Corner(r.TopLeft, t.Left, t.Top), tr = Corner(r.TopRight, t.Right, t.Top),
                 br = Corner(r.BottomRight, t.Right, t.Bottom), bl = Corner(r.BottomLeft, t.Left, t.Bottom);
            if (tl == tr && tl == br && tl == bl)
                return new RectangleGeometry(new Rect(RenderSize), tl.Width, tl.Height);
            var path = new StreamGeometry();
            using (var ctx = path.Open())
            {
                void Arc(double x, double y, Size size)
                {
                    if (size.Width > 0) ctx.ArcTo(new Point(x, y), size, 0, false, SweepDirection.Clockwise, false, false);
                }
                ctx.BeginFigure(new Point(tl.Width, 0), true, true);
                ctx.LineTo(new Point(w - tr.Width, 0), false, false);
                Arc(w, tr.Height, tr);
                ctx.LineTo(new Point(w, h - br.Height), false, false);
                Arc(w - br.Width, h, br);
                ctx.LineTo(new Point(bl.Width, h), false, false);
                Arc(0, h - bl.Height, bl);
                ctx.LineTo(new Point(0, tl.Height), false, false);
                Arc(tl.Width, 0, tl);
            }
            path.Freeze();
            return path;
        }

        sealed class Backdrop
        {
            public readonly FrameworkElement Frame;
            public readonly double Visibility;
            readonly BitmapSource source;
            readonly double radius;
            readonly DispatcherTimer resize = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            double cachedZoom;
            BitmapSource cached;

            public Backdrop(FrameworkElement frame, BitmapSource source, double visibility, double radius, Backdrop old)
            {
                Frame = frame;
                this.source = source;
                this.radius = radius;
                Visibility = visibility;
                if (old?.source == source && old.radius == radius && old.IsCurrent)
                {
                    cached = old.cached;
                    cachedZoom = old.cachedZoom;
                }
                frame.SizeChanged += SizeChanged;
                resize.Tick += Refresh;
            }

            public void Detach()
            {
                resize.Stop();
                Frame.SizeChanged -= SizeChanged;
            }

            public double Zoom => Math.Max(Frame.ActualWidth / source.Width, Frame.ActualHeight / source.Height);

            public Rect Viewport
            {
                get
                {
                    double w = source.Width * Zoom, h = source.Height * Zoom;
                    return new Rect((Frame.ActualWidth - w) / 2, (Frame.ActualHeight - h) / 2, w, h);
                }
            }

            // Keep the crop exact while resizing. Recompute the kernel after
            // the drag settles only if its apparent size changed appreciably.
            bool IsCurrent => cached != null && Math.Abs(Zoom - cachedZoom) <= cachedZoom * .05;

            void SizeChanged(object sender, SizeChangedEventArgs args)
            {
                resize.Stop();
                if (!IsCurrent && Zoom > 0) resize.Start();
            }

            void Refresh(object sender, EventArgs args)
            {
                resize.Stop();
                if (!IsCurrent) SetBackdrop(Frame, source, Visibility, radius);
            }

            public BitmapSource Blurred
            {
                get
                {
                    if (cached == null)
                    {
                        cachedZoom = Zoom;
                        cached = Blur(source, Viewport.Size, radius);
                    }
                    return cached;
                }
            }

            static BitmapSource Blur(BitmapSource source, Size size, double radius)
            {
                // Bound both the offscreen surface and the Gaussian kernel,
                // even for full-resolution photos and maximized windows.
                double scale = Math.Min(1, Math.Min(6 / radius, 960 / Math.Max(size.Width, size.Height)));
                int w = Math.Max(1, (int)Math.Round(size.Width * scale));
                int h = Math.Max(1, (int)Math.Round(size.Height * scale));
                double blur = radius * scale, pad = Math.Ceiling(blur) + 2;
                var visual = new DrawingVisual
                {
                    Effect = new BlurEffect { Radius = blur, KernelType = KernelType.Gaussian }
                };
                // Mirror pixels beyond the edges so the blur stays opaque.
                var brush = new ImageBrush(source)
                {
                    ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, w, h),
                    TileMode = TileMode.FlipXY, Stretch = Stretch.Fill
                };
                using (var dc = visual.RenderOpen())
                    dc.DrawRectangle(brush, null, new Rect(-pad, -pad, w + 2 * pad, h + 2 * pad));
                var result = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                result.Render(visual);
                result.Freeze();
                return result;
            }
        }
    }
}
