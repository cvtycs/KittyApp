using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class OrbitArt : PackArt
    {
        public OrbitArt() : base("#191731") { }
        static readonly Brush Night = Color("#171733");
        static readonly Brush DeepSpace = Color("#29294C");
        static readonly Brush Ice = Color("#CAE5FE");

        public override void Emblem(Ink d, bool detail)
        {
            var p = d.P;
            double w = detail ? 3.2 : 5;
            if (detail)
            {
                d.Stroke("M26 -22 L36 -40", d.Line, 6);
                d.Stroke("M26 -22 L36 -40", Ice, 3);
                d.Oval(36, -40, 6, 6, p.Accent, d.Line, 2.8);
            }
            d.Oval(0, 0, 42, 42, Porcelain(p), White, w + 4);
            d.Oval(0, 0, 42, 42, Porcelain(p), d.Line, w);
            foreach (int side in new[] { -1, 1 })
            {
                d.Oval(side * 40, 5, 8, 15, p.Main, d.Line, w);
                if (detail) d.Stroke(side == 1 ? "M43 0 V9" : "M-43 0 V9", p.Accent, 2);
            }
            const string visor = "M-34 2 C-34 -29 34 -29 34 2 Q34 29 0 29 Q-34 29 -34 2Z";
            d.Path(visor, Fade(p.Dark, Night, 82), d.Line, w);
            d.Path("M-30 6 Q-25 26 0 25 Q23 25 30 8 Q21 19 -4 19 Q-23 18 -30 6Z", p.Main);
            d.Stroke("M-12 -1 V8 M12 -1 V8", p.Accent, detail ? 5 : 6);
            if (!detail) return;
            d.Stroke("M-26 -6 Q-22 -13 -10 -15", White, 3.8);
            d.Sparkle(21, -9, 10, 0, White, null);
            d.Stroke("M-8 35 H8", p.Dark, 3.5);
            d.Path("M-16 -34 Q0 -42 16 -34 L11 -29 H-11Z", p.Main);
        }

        public override void Ornament(Ink d)
        {
            const string star = "M0 -46 L14 -16 L46 -11 L23 12 L28 43 L0 28 L-28 43 L-23 12 L-46 -11 L-14 -16Z";
            d.Path(star, d.P.Main, White, 10);
            d.Path(star, Fade(d.P.Soft, d.P.Main, 80), d.Line, 6);
            d.Path("M0 -33 L6 -5 L32 -8 L0 2 L-17 30 L-10 2 L-32 -8 L-8 -7Z", White);
        }

        static void Planet(Ink d, bool detail)
        {
            var p = d.P;
            d.Oval(0, 0, 34, 34, Fade(p.Soft, p.Dark, 90), White, 10);
            d.Oval(0, 0, 34, 34, Fade(p.Soft, p.Dark, 90), d.Line, 5.5);
            if (detail)
            {
                d.Path("M-31 -5 Q-17 -10 0 -18 L16 -26 Q18 -28 24 -19 Q1 -6 -31 2Z", p.Main);
                d.Stroke("M-25 -14 Q-20 -19 -15 -21 M5 22 L24 14", p.Tint, 2.4);
            }
            const string ring = "M-34 -1 C-56 12 -51 24 -31 23 C-5 23 48 6 49 -11 Q48 -22 32 -20 L34 -12 C54 -6 -50 28 -33 8Z";
            d.Path(ring, p.Accent, d.Line, 4);
            if (detail) d.Stroke("M-41 16 Q-23 19 6 9", White, 2.6);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "pc": case "user": case "app": case "hub": case "explorer": case "store":
                    Emblem(d, detail);
                    break;
                case "folder": case "network": case "recycle-full": case "chrome": case "mail": case "settings":
                case "steam": case "pictures": case "paint":
                    Planet(d, detail);
                    break;
                default:
                    Charm(d, 1, 0, 83, -8);
                    break;
            }
        }

        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            if (role != "downloads" && role != "network") return false;
            if (role == "network")
            {
                d.At(50, 50, .92, -7, () => Planet(d, detail));
                d.Sparkle(17, 18, 19, 2, d.P.Accent, d.Line);
                d.Sparkle(82, 77, 14, -8, d.P.Soft, d.Line);
                return true;
            }
            const string dock = "M8 65 H24 V76 H76 V65 H92 V84 Q92 92 84 92 H16 Q8 92 8 84Z";
            d.Path(dock, White, White, 8);
            d.Path(dock, Enamel(d.P), d.Line, 4);
            const string wings = "M31 38 L18 51 L24 23 L40 17 H60 L76 23 L82 51 L69 38Z";
            const string ship = "M35 9 H65 Q79 46 50 68 Q21 46 35 9Z";
            d.Stroke(wings, White, 8);
            d.Stroke(ship, White, 8);
            d.Path(wings, d.P.Main, d.Line, 4);
            d.Path(ship, Porcelain(d.P), d.Line, 4);
            d.Path("M35 49 H65 Q60 62 50 68 Q40 62 35 49Z", d.P.Main, d.Line, 4);
            d.Oval(50, 30, 11, 11, d.P.Dark, d.Line, 4);
            d.Oval(47, 27, 4, 4, d.P.Accent);
            return true;
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Night, DeepSpace), null, new Rect(0, 0, 936, 200));
            d.Oval(734, 122, 287, 224, new RadialGradientBrush(((SolidColorBrush)p.Dark).Color, Colors.Transparent));
            for (int i = 0; i < 53; ++i)
            {
                double x = 342 + i * 311 % 591, y = 8 + i * 103 % 188;
                if (i % 7 == 0) d.Sparkle(x, y, 12 + i % 4, 0, p.Accent, null);
                else d.Oval(x, y, 1 + i % 3, 1 + i % 3, i % 3 == 2 ? p.Soft : White);
            }
            d.At(664, 92, 1, -12, () =>
            {
                dc.PushOpacity(.35);
                d.Oval(0, 0, 253, 65, null, Ice, 1.4);
                d.Oval(0, 0, 267, 72, null, Ice, 1.4);
                dc.Pop();
            });
            d.At(505, 82, 1.31, -15, () => Planet(d, true));
            d.Stroke("M707 140 C633 228 528 181 589 147 C606 139 610 160 574 169 Q465 189 458 226", d.Line, 9);
            d.Stroke("M707 140 C633 228 528 181 589 147 C606 139 610 160 574 169 Q465 189 458 226", Ice, 5);
            // The body and tether sit behind the helmet and gloved hands.
            d.At(718, 89, 1, 13, () =>
            {
                d.Path("M-39 47 L-14 40 L-6 69 L-35 95 L-57 96 L-61 84Z M-11 60 L15 56 L23 94 L14 105 L-4 101Z",
                    Porcelain(p), d.Line, 4);
                d.Path("M-52 75 L-36 93 L-55 99 L-66 86Z M-4 92 L22 86 L25 99 L15 105 L-4 103Z", p.Main, d.Line, 4);
                d.Path("M-39 29 H36 L30 75 L-36 78Z", Enamel(p), d.Line, 4);
                d.Path("M-38 27 L-67 51 L-60 65 L-27 47Z M36 32 L55 49 L72 23 L59 13 L48 24Z", White, d.Line, 4);
                d.Oval(67, 16, 13, 14, p.Main, d.Line, 4);
                d.Oval(-65, 60, 14, 12, p.Main, d.Line, 4);
                d.Path("M-22 52 H20 V73 H-22Z", d.Line);
                d.Oval(-13, 62, 3.8, 3.8, p.Accent);
                d.Stroke("M0 62 H10", White, 4);
            });
            Mark(d, 715, 78, 136, 12, true);
            Charm(d, 803, 57, 48, 12);
            Charm(d, 605, 58, 29, -9);
            d.Oval(940, 273, 187, 157, Fade(p.Main, p.Dark, 90), d.Line, 6);
            d.Stroke("M824 169 Q860 140 911 132", p.Soft, 4);
            d.Oval(898, 168, 22, 13, p.Dark, d.Line, 3);
            d.Oval(859, 192, 12, 8, p.Dark, d.Line, 3);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 Q23 6 34 21 L47 25 L41 33 L31 33 L25 44 L14 49 L14 35 Q5 24 3 3Z", Porcelain(d.P));
            d.Path("M4 5 L20 11 L9 21Z M29 24 L42 27 L38 31 H29Z M16 32 L24 35 L17 44Z", d.P.Main, d.Line, 2);
            d.Oval(20, 22, 6, 6, d.P.Dark, d.Line, 2.5);
            d.Oval(18, 20, 2.4, 2.4, d.P.Accent);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.Oval(32, 32, 26, 26, Night, White, 6);
            d.Oval(32, 32, 26, 26, null, d.Line, 3.2);
            d.Stroke("M8 32 A24 24 0 1 1 32 56", d.P.Accent, 3);
            d.At(32, 32, .39, -5, () => Planet(d, false));
            Charm(d, 13, 49, 22, -9);
        }

        public override void Cursor(Role role, Ink d)
        {
            if (role.Key != "Crosshair") { base.Cursor(role, d); return; }
            d.Oval(32, 32, 20, 20, null, White, 7);
            d.Oval(32, 32, 20, 20, null, d.Line, 5);
            d.Oval(32, 32, 20, 20, null, d.P.Main, 2);
            const string hair = "M32 4 V23 M32 41 V60 M4 32 H23 M41 32 H60";
            d.Stroke(hair, White, 6);
            d.Stroke(hair, d.Line, 3.5);
            d.Sparkle(32, 32, 12, 0, d.P.Accent, d.Line);
            d.Oval(46, 18, 5, 5, d.P.Main, d.Line, 2.8);
        }

        public override void Rim(Ink d)
        {
            d.Stroke("M-9 0 Q0 6 9 0", d.P.Soft, 1.3);
            d.Sparkle(0, 3, 5.2, 0, d.P.Accent, d.Line);
        }
    }
}
