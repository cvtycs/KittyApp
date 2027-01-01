using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    // One design is shared by the WPF views, Windows files and desktop overlays.
    // The emblems are centred at the origin on a 100-unit square. At small
    // sizes use the simpler ornament instead of shrinking a detailed drawing.
    internal abstract class PackArt
    {
        readonly Brush outline;
        protected PackArt(string ink) { outline = Color(ink); }
        public virtual Brush Outline(bool small) => outline;
        public virtual bool Angular => false;
        public virtual Brush Enamel(Palette p) => Fade(p.Soft, p.Main, 70);
        public virtual Brush Porcelain(Palette p) => Fade(White, p.Tint, 70);

        public abstract void Emblem(Ink d, bool detail);
        public abstract void Ornament(Ink d);
        public virtual void IconMark(Ink d, string role, bool detail) => Emblem(d, detail);
        public virtual bool DrawIcon(Ink d, string role, bool detail) => false;

        public void Mark(Ink d, double x, double y, double width, double tilt = 0, bool detail = false)
            => d.At(x, y, width / 100, tilt, () => Emblem(d, detail));
        public void Charm(Ink d, double x, double y, double width, double tilt = 0)
            => d.At(x, y, width / 100, tilt, () => Ornament(d));

        // Keep the text area clear, including when a short header is right-aligned.
        public virtual ImageSource Cover(Palette p) => Picture(p, 936, 200, d =>
        {
            var mask = new LinearGradientBrush { StartPoint = new Point(), EndPoint = new Point(1, 0) };
            mask.GradientStops.Add(new GradientStop(Colors.Transparent, .04));
            mask.GradientStops.Add(new GradientStop(Colors.White, .61));
            d.Dc.PushOpacityMask(mask);
            d.Dc.DrawRectangle(Fade(d.Line, p.Dark), null, new Rect(0, 0, 936, 200));
            Scene(d);
            d.Dc.Pop();
        });

        protected virtual void Scene(Ink d) => Mark(d, 715, 100, 175, 0, true);
        public virtual void Cursor(Role role, Ink d) => new PointerArt(d).Paint(role.Key);
        public virtual void Arrow(PointerArt pen) => pen.StandardArrow();
        public virtual void Wait(PointerArt pen) => pen.Hourglass();

        // The narrow edge windows only expose a few pixels of each corner.
        public virtual void Corners(Ink d, double w, double h)
        {
            Charm(d, 8, 8, 15, -12);
            Charm(d, w - 10, h - 9, 17, 12);
            d.Sparkle(7, h - 7, 11, 0, d.P.Accent, d.Line);
            d.Sparkle(w - 7, 7, 11, 0, d.P.Accent, d.Line);
        }

        public virtual void Badge(Ink d)
        {
            Mark(d, 31, 29, 53, 0, true);
            d.Sparkle(54, 11, 10, 0, d.P.Accent, d.Line);
            d.Sparkle(7, 44, 8, 0, White, d.Line);
        }

        public virtual void Rim(Ink d)
        {
            d.Path("M-9 0 H9 L0 6Z", d.P.Main, White, .7);
            d.Path("M-5 0 H5 L0 3Z", d.P.Soft);
        }

        public virtual void Trim(Ink d, double x, double y, double width, double span)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int n = 0; n < 4; n++)
                {
                    double offset = width * (.84 + .61 * n);
                    if (offset > span / 2 - 9) break;
                    double cx = x + side * offset;
                    if (n % 2 == 0) Charm(d, cx, y + 1, n == 0 ? 14 : 10, side * 12);
                    else d.Sparkle(cx, y - 4, n == 1 ? 10 : 7, -side * 8, d.P.Soft, d.Line);
                }
            }
            Mark(d, x, y, Math.Min(29, width));
        }
    }

    internal sealed class HelloKittyArt : PackArt
    {
        static readonly Brush SmallOutline = Color("#321B2B");
        public HelloKittyArt() : base("#32202B") { }
        public override Brush Outline(bool small) => small ? SmallOutline : Plum;
        public override ImageSource Cover(Palette p) => Ink.Cover(p);
        public override void Cursor(Role role, Ink d) => role.PaintKitty(d);
        public override void Emblem(Ink d, bool detail) => d.Kitty(0, 0, 100, 0, !detail);
        public override void Ornament(Ink d) => d.Bow(0, 0, 100, 0);

        public override void Corners(Ink d, double w, double h)
        {
            d.Heart(8, 8, 12, -16, d.P.Main, White, 3.8);
            d.Sparkle(23, 5, 6, 9, Gold, White);
            d.Bow(w - 18, h - 9, 24, -8, false, 5);
            d.Heart(7, h - 9, 9, 13, d.P.Main, White);
            d.Heart(19, h - 6, 6, -8, d.P.Soft, White);
        }

        public override void Badge(Ink d)
        {
            var p = d.P;
            d.Oval(31, 31, 25, 24, Fade(p.Mist, p.Tint, 90), White, 4);
            d.Oval(31, 31, 25, 24, null, p.Main, 2);
            d.Kitty(31, 27, 55, -6, true);
            d.Oval(19, 46, 5, 4, White, Plum, 1.7);
            d.Oval(43, 46, 5, 4, White, Plum, 1.7);
            d.Heart(31, 48, 10, 0, p.Main, White, 4);
            d.Heart(10, 9, 11, -18, p.Main, White, 5);
            d.Sparkle(54, 9, 9, -8, Gold, Plum);
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 C-8 9 8 9 9 0", d.P.Soft, White, .85);
            d.Path("M-9 0 Q0 9 9 0Z", d.P.Main);
            d.Oval(0, 3.6, 1.15, 1.15, White);
        }

        public override void Trim(Ink d, double x, double y, double width, double span)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int n = 0; n < 4; n++)
                {
                    double offset = width * (.84 + .61 * n);
                    if (offset > span / 2 - 9) break;
                    double cx = x + side * offset;
                    if (n % 2 == 0) d.Heart(cx, y + width * .04, width * (n == 0 ? .31 : .21), side * 16,
                        n == 0 ? d.P.Main : d.P.Soft, White, 3.8);
                    else d.Sparkle(cx, y - width * .12, width * (n == 1 ? .23 : .16), -side * 8, Gold, White);
                }
            }
            d.Kitty(x, y, width, -5, true, true);
        }
    }
}
