using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class KittyAppArt : PackArt
    {
        public KittyAppArt() : base("#12131D") { }
        static readonly Brush Stitch = Color("#FB60B9");
        static readonly Brush Shadow = Color("#E3E3E6");
        static Brush Steel => WindowJewelry.Steel;

        // Original paths from KittyExPlayerok's white-cat-regular.svg.
        // The theme uses a pink stitch while the app keeps its original icon.
        public override void Emblem(Ink d, bool detail)
        {
            d.At(-48, -50, 1.0 / 13, 0, () =>
            {
                const string face = "M86 476 C61 351 95 158 143 96 Q163 66 193 71 C256 84 328 149 379 219 Q626 110 863 221 C917 149 992 87 1058 70 Q1094 59 1112 100 C1169 204 1184 361 1152 477 C1269 670 1201 886 1087 1015 C961 1159 806 1227 622 1227 C436 1227 278 1151 158 1011 C29 859 -5 641 86 476Z";
                d.Path(face, White, White, detail ? 96 : 146);
                if (detail)
                    d.Path("M49 752 C104 975 359 1158 622 1158 C892 1158 1144 980 1207 736 Q1176 977 978 1117 Q830 1228 622 1228 Q407 1229 249 1091 Q81 947 49 752Z", Shadow);
                d.Stroke(face, Brushes.Black, detail ? 51 : 84);
                d.Stroke("M308 313 L462 431 M304 443 L467 285", Stitch, detail ? 80 : 108);
                d.Oval(294, 702, 115, 203, Brushes.Black);
                d.Oval(953, 702, 115, 203, Brushes.Black);
                d.Path("M407 855 Q404 845 415 852 L505 929 L550 887 Q553 884 557 888 L624 946 L689 887 Q692 884 697 887 L742 928 L828 851 Q837 846 834 856 Q806 953 754 1036 Q751 1041 748 1037 L694 971 L624 1049 Q622 1051 620 1049 L552 971 L492 1039 Q489 1042 487 1038 Q435 951 407 855Z", Brushes.Black);
            });
        }

        public override void Ornament(Ink d)
        {
            d.Heart(0, 3, 83, 0, Steel, White, 6);
            d.Heart(0, 3, 88, 0, Steel, d.Line, 3.2);
            d.Heart(0, 3, 65, 0, Fade(d.P.Main, d.P.Dark, 80), d.Line, 2.8);
            d.Stroke("M-24 -6 Q-21 -17 -11 -14", White, 6);
            d.Oval(0, 0, 6, 6, d.Line);
            d.Path("M0 -2 L-6 15 H6Z", d.Line);
        }

        public override Brush Enamel(Palette p) => new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(((SolidColorBrush)p.Soft).Color, 0),
            new GradientStop(((SolidColorBrush)p.Main).Color, .34),
            new GradientStop(((SolidColorBrush)p.Dark).Color, .60),
            new GradientStop(((SolidColorBrush)p.Main).Color, .83),
            new GradientStop(((SolidColorBrush)p.Soft).Color, 1) }, 65);

        public override Brush Porcelain(Palette p) => Fade(White, Color("#BFC8DD"), 65);

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Color("#0F1017"), Color("#212330")), null, new Rect(0, 0, 936, 200));
            dc.PushOpacity(.35);
            d.Oval(740, 128, 285, 230, new RadialGradientBrush(((SolidColorBrush)p.Main).Color, Colors.Transparent));
            dc.Pop();
            d.At(308, 0, 1.7, 0, () =>
            {
                WindowJewelry.Strand(dc, "M0 -18 Q91 95 177 -18 Q285 68 374 -13", "M26 -7 Q106 65 177 -18 Q286 53 372 -13", 65);
                d.Oval(90, 42, 3, 4, null, Steel, 1.6);
                Charm(d, 90, 57, 32);
                d.At(145, 15, 1.25, 0, () => dc.DrawDrawing(WindowJewelry.Crystal));
                d.At(279, 24, 1.2, 0, () => dc.DrawDrawing(WindowJewelry.Star));
            });
            d.Sparkle(411, 118, 18, 8, Steel, d.Line);
            d.Sparkle(522, 49, 17, -10, White, null);
            d.Sparkle(596, 116, 35, -6, Steel, White);
            d.Sparkle(570, 146, 12, 9, White, null);
            d.Sparkle(853, 106, 23, 8, White, null);
            d.Sparkle(886, 145, 12, 8, p.Accent, null);
            d.Heart(574, 187, 39, -18, Enamel(p), White);
            d.Path("M627 205 Q656 150 716 154 Q772 154 794 205Z", Enamel(p), d.Line, 5);
            Mark(d, 715, 102, 180, 8, true);
            d.Oval(799, 71, 8, 11, null, Steel, 4.5);
            d.At(800, 82, 1.45, -7, () => dc.DrawDrawing(WindowJewelry.Star));
            void Paw(double x, double y, double angle) => d.At(x, y, 1, angle, () =>
            {
                d.Oval(0, 0, 24, 19, Fade(White, Shadow, 90), d.Line, 4);
                d.Stroke("M-8 9 L-7 16 M4 10 L5 17", d.Line, 2.8);
            });
            Paw(649, 184, 12);
            Paw(769, 190, -9);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L7 49 L18 38 L27 56 L39 51 L30 34 L47 31Z", Enamel(d.P));
            d.Path("M7 10 L10 40 L18 31 L37 29Z", d.Line);
            d.Path("M10 15 L12 33 L16 29 L28 27Z", White);
            d.Stroke("M21 34 L29 50", d.P.Accent, 2.7);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.Oval(32, 32, 24, 24, d.Line, White, 11);
            d.Oval(32, 32, 24, 24, null, d.Line, 8.5);
            d.Oval(32, 32, 24, 24, null, Enamel(d.P), 5.5);
            d.Path("M25 3 L41 8 L25 14Z", d.P.Accent, d.Line, 2);
            d.Path("M39 61 L23 56 L39 50Z", d.P.Accent, d.Line, 2);
            Mark(d, 32, 32, 35, -8);
        }

        public override void Badge(Ink d)
        {
            Mark(d, 30, 27, 52, 4, true);
            Charm(d, 46, 45, 24, -12);
            d.Sparkle(8, 39, 11, 0, Steel, d.Line);
        }

        public override void Rim(Ink d)
        {
            d.Oval(-4.5, 2.7, 4.3, 2.4, null, Steel, 1.6);
            d.Oval(4.5, 2.7, 4.3, 2.4, null, Steel, 1.6);
            d.Stroke("M-2.7 2.7 H2.7", d.P.Main, 2);
        }
    }
}
