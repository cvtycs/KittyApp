using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BowCursor
{
    // The extension's Gothic ornament. Each pendant has its own pivot, independent
    // of the static strands, so a swing only animates one retained visual.
    internal sealed class WindowJewelry : FrameworkElement
    {
        internal static readonly Brush Steel = Metal();
        static readonly DrawingGroup Necklace = Draw(NecklaceArt);
        static readonly DrawingGroup Edge = Draw(EdgeArt);
        internal static readonly DrawingGroup Crystal = Draw(CrystalArt);
        static readonly DrawingGroup Heart = Draw(HeartArt);
        internal static readonly DrawingGroup Star = Draw(StarArt);
        readonly VisualCollection children;
        readonly DrawingVisual strands = new DrawingVisual();
        readonly Charm[] charms =
        {
            new Charm(Crystal), new Charm(Heart), new Charm(Star), new Charm(Heart), new Charm(Crystal),
            new Charm(Crystal, true), new Charm(Crystal, true)
        };
        bool motionEnabled = true, showEdges = true;
        double lastX = double.NaN;

        public WindowJewelry()
        {
            children = new VisualCollection(this) { strands };
            IsHitTestVisible = false;
            ClipToBounds = true;
            foreach (var charm in charms) children.Add(charm);
            IsVisibleChanged += (_, __) => { if (!IsVisible) Stop(); };
        }

        protected override int VisualChildrenCount => children.Count;
        protected override Visual GetVisualChild(int index) => children[index];

        public bool MotionEnabled
        {
            get => motionEnabled;
            set { motionEnabled = value; if (!value) Stop(); }
        }

        public bool ShowEdges
        {
            get => showEdges;
            set
            {
                if (showEdges == value) return;
                showEdges = value;
                Place(RenderSize);
            }
        }

        public void React(Point point)
        {
            if (!IsVisible || !motionEnabled || !SystemParameters.ClientAreaAnimation) return;
            int direction = point.X < lastX ? -1 : 1;
            lastX = point.X;
            if (point.Y > 56 && (point.Y > 154 || (point.X > 26 && point.X < ActualWidth - 26))) return;
            foreach (var charm in charms) charm.BrushPast(point, direction);
        }

        void Stop()
        {
            foreach (var charm in charms) charm.Stop();
            lastX = double.NaN;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            Place(info.NewSize);
        }

        void Place(Size bounds)
        {
            // Narrow windows leave room for the wordmark and caption buttons.
            double width = Math.Min(420, Math.Max(0, bounds.Width - 442));
            double sx = width / 480, sy = Math.Min(1.13, sx * 1.36);
            double left = (bounds.Width - width) / 2;
            double side = showEdges ? Math.Min(1, bounds.Height / 155) : 0;
            using (var dc = strands.RenderOpen())
            {
                if (width > 0) Stamp(dc, Necklace, left, 1, sx, sy);
                if (side > 0)
                {
                    Stamp(dc, Edge, 0, 0, 1, side);
                    Stamp(dc, Edge, bounds.Width, 0, -1, side);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                int sign = i == 0 ? 1 : -1;
                double start = i == 0 ? left : bounds.Width - left;
                charms[i * 4].Place(start + sign * sx * 108, 1 + sy * 7, sy * .96);
                charms[1 + i * 2].Place(start + sign * sx * 175, 1 + sy * 23, sy * .49);
                charms[5 + i].Place(i == 0 ? 6 : bounds.Width - 6, 129 * side, side * .65);
            }
            charms[2].Place(bounds.Width / 2, 1 + sy * 14, sy * 1.12);
        }

        sealed class Charm : DrawingVisual
        {
            static readonly DoubleAnimationUsingKeyFrames[] Swings = { Swing(-30), Swing(30), Swing(-45), Swing(45) };
            readonly ScaleTransform scale = new ScaleTransform();
            readonly RotateTransform pivot = new RotateTransform();
            readonly bool edge;
            AnimationClock clock;
            int direction;

            public Charm(DrawingGroup shape, bool edge = false)
            {
                this.edge = edge;
                Transform = new TransformGroup { Children = { scale, pivot } };
                using (var dc = RenderOpen()) dc.DrawDrawing(shape);
            }

            public void Place(double x, double y, double size)
            {
                Offset = new Vector(x, y);
                scale.ScaleX = scale.ScaleY = size;
                Opacity = size == 0 ? 0 : edge ? .85 : 1;
                if (size == 0) Stop();
            }

            public void BrushPast(Point p, int sign)
            {
                if (Opacity == 0 || Math.Abs(p.X - Offset.X) > 17 ||
                    p.Y < Offset.Y - 8 || p.Y > Offset.Y + 26 * scale.ScaleY + 9) return;
                if (direction == sign && clock?.CurrentState == ClockState.Active) return;
                direction = sign;
                clock = Swings[(edge ? 2 : 0) + (sign > 0 ? 1 : 0)].CreateClock();
                pivot.ApplyAnimationClock(RotateTransform.AngleProperty, clock, HandoffBehavior.SnapshotAndReplace);
            }

            public void Stop()
            {
                if (clock == null) return;
                pivot.BeginAnimation(RotateTransform.AngleProperty, null);
                clock = null;
            }

            static DoubleAnimationUsingKeyFrames Swing(double angle)
            {
                var motion = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                int i = 0;
                foreach (double step in new[] { 1, -.65, .4, -.23, .1, 0 })
                    motion.KeyFrames.Add(new SplineDoubleKeyFrame(angle * step,
                        KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(++i * 1060.0 / 6)), new KeySpline(.42, 0, .58, 1)));
                motion.Freeze();
                return motion;
            }
        }

        static DrawingGroup Draw(Action<DrawingContext> render)
        {
            var group = new DrawingGroup();
            using (var dc = group.Open()) render(dc);
            group.Freeze();
            return group;
        }

        static void Stamp(DrawingContext dc, Drawing drawing, double x, double y, double sx, double sy)
        {
            dc.PushTransform(new MatrixTransform(sx, 0, 0, sy, x, y));
            dc.DrawDrawing(drawing);
            dc.Pop();
        }

        static Brush Metal()
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(), EndPoint = new Point(.28, 1) };
            void Stop(string hex, double at) =>
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(hex), at));
            Stop("#E5E8EE", 0); Stop("#9399A8", .25); Stop("#FFFFFF", .43);
            Stop("#737B8C", .67); Stop("#CDD3DC", .90); Stop("#424755", 1);
            brush.Freeze();
            return brush;
        }

        internal static void Strand(DrawingContext dc, string curve, string thread, int links)
        {
            var path = PathGeometry.CreateFromGeometry(Geometry.Parse(curve));
            dc.DrawGeometry(null, new Pen(Ink.Color("#AE929DAF"), .95)
            {
                DashCap = PenLineCap.Round, DashStyle = new DashStyle(new[] { .7, 3.5 }, 0)
            }, Geometry.Parse(thread));
            dc.DrawGeometry(null, new Pen(Ink.Color("#788091"), 1.1), path);
            var ring = new Pen(Steel, 1.02);
            var hole = Ink.Color("#AF171B23");
            // Alternate open and edge-on links along the tangent of each arc.
            for (int i = 0; i < links; i++)
            {
                path.GetPointAtFractionLength((i + .5) / links, out Point p, out Point tangent);
                dc.PushTransform(new RotateTransform(Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI, p.X, p.Y));
                dc.DrawEllipse(hole, ring, p, 2.45, 1.23);
                dc.DrawLine(ring, new Point(p.X + 1.7, p.Y), new Point(p.X + 4.7, p.Y));
                dc.Pop();
            }
        }

        static void Glint(DrawingContext dc, double x, double y, double size)
        {
            dc.PushTransform(new MatrixTransform(size, 0, 0, size, x, y));
            dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(95, 217, 229, 255), Colors.Transparent), null,
                new Point(), 11, 11);
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M0 -8 Q.7 -.7 5 0 Q.7 .7 0 8 Q-.7 .7 -5 0 Q-.7 -.7 0 -8Z"));
            dc.Pop();
        }

        static void NecklaceArt(DrawingContext dc)
        {
            var half = Draw(part =>
            {
                Strand(part, "M0 3 Q44 35 108 7 Q158 35 240 14", "M24 7 Q70 19 108 7 Q165 20 215 5", 36);
                Glint(part, 52, 18, .8);
                Glint(part, 201, 21, .56);
            });
            dc.DrawDrawing(half);
            Stamp(dc, half, 480, 0, -1, 1);
        }

        static void EdgeArt(DrawingContext dc)
        {
            Strand(dc, "M6 -3 Q12 34 5 64 Q-1 102 6 129", "M2 0 Q17 82 4 90", 19);
            Glint(dc, 8, 48, .71);
            Glint(dc, 4, 90, .54);
        }

        static void CrystalArt(DrawingContext dc)
        {
            dc.DrawEllipse(null, new Pen(Steel, 1.2), new Point(0, 1), 2, 2);
            dc.DrawLine(new Pen(Steel, 1.3), new Point(0, 3), new Point(0, 7));
            dc.PushTransform(new TranslateTransform(0, 6));
            dc.DrawGeometry(Steel, new Pen(Ink.Color("#DFE3EC"), .7), Geometry.Parse("M0 0 L6 9 0 20 -6 9Z"));
            dc.DrawGeometry(Ink.Color("#3C4051"), null, Geometry.Parse("M0 1 L2 9 0 19 -2 9Z"));
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M0 1 L-5 9 -2 8Z"));
            dc.DrawGeometry(Ink.Color("#777F95"), null, Geometry.Parse("M2 9 L5 9 0 19Z"));
            dc.Pop();
        }

        static void HeartArt(DrawingContext dc)
        {
            dc.DrawEllipse(null, new Pen(Steel, 1.5), new Point(0, 2.8), 2.3, 2.3);
            dc.DrawGeometry(Steel, new Pen(Ink.Color("#E4E9F2"), .6),
                Geometry.Parse("M0 24 C-3 20 -11 16 -11 10.5 A6.2 6.2 0 0 1 0 7 A6.2 6.2 0 0 1 11 10.5 C11 16 3 20 0 24Z"));
            var gem = new RadialGradientBrush(Color.FromRgb(221, 130, 149), Color.FromRgb(81, 19, 40))
                { GradientOrigin = new Point(.24, .26), RadiusX = .74, RadiusY = .72 };
            dc.DrawGeometry(gem, new Pen(Ink.Color("#53273D"), .8),
                Geometry.Parse("M0 21 C-3 18 -9 14 -9 10.5 C-9 6 -4 5 0 9 C4 5 9 6 9 10.5 C9 14 3 18 0 21Z"));
            dc.DrawGeometry(null, new Pen(Brushes.White, 1.1), Geometry.Parse("M-7 11 Q-6 7 -3 9"));
            dc.DrawGeometry(Ink.Color("#230F20"), new Pen(Ink.Color("#FFDCEB"), .42),
                Geometry.Parse("M-1 14 A2 2 0 1 1 1 14 L1.6 17.2 -1.6 17.2Z"));
        }

        static void StarArt(DrawingContext dc)
        {
            dc.DrawEllipse(null, new Pen(Steel, 1.2), new Point(0, 2), 1.8, 1.8);
            dc.DrawGeometry(Steel, new Pen(Ink.Color("#E9ECF2"), .8),
                Geometry.Parse("M0 3 Q1 11 8 12 Q1 13 0 22 Q-1 13 -8 12 Q-1 11 0 3Z"));
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M0 8 L2 12 0 16 -2 12Z"));
        }
    }
}
