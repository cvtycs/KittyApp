using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class ValorantArt : PackArt
    {
        public ValorantArt() : base("#0F1925") { }
        public override bool Angular => true;
        static readonly Brush Alloy = Color("#354958");
        static readonly Brush Haze = Color("#BDCFD5");
        public override Brush Enamel(Palette p) => Fade(p.Main, p.Dark, 82);
        public override Brush Porcelain(Palette p) => Fade(White, Haze, 60);

        public override void Emblem(Ink d, bool detail)
        {
            const string split = "M-45 -36 L12 36 H-16 L-45 0Z M45 -36 V0 L33 15 H5Z";
            d.Stroke(split, White, detail ? 10 : 14);
            d.Path(split, d.P.Main, d.Line, detail ? 6 : 8);
            if (!detail) return;
            d.Path("M-42 -26 L-37 -20 V-1 L-17 32 L-42 -1Z M41 -22 L41 0 L31 11 H18Z", d.P.Dark);
            d.Stroke("M-32 -11 L-24 -1 M-22 2 L-20 5 M26 -6 L33 -15", d.P.Soft, 2.2);
        }

        public override void Ornament(Ink d)
        {
            var p = d.P;
            const string diamond = "M0 -46 L46 0 L0 46 L-46 0Z";
            d.Path(diamond, d.Line, White, 8);
            d.Path("M0 -39 L39 0 L0 39 L-39 0Z", p.Main);
            d.Path("M0 -18 L18 0 L0 18 L-18 0Z", d.Line);
            d.Path("M-28 -8 L-7 -29 V-13 L-12 -8Z M28 8 L7 29 V13 L12 8Z", White);
        }

        static void Spike(Ink d)
        {
            var p = d.P;
            const string casework = "M-32 -28 L0 -47 L32 -28 V28 L0 47 L-32 28Z";
            d.Path(casework, d.Line, White, 9);
            d.Path("M-28 -25 L0 -42 L28 -25 L0 -9Z", Alloy);
            d.Path("M-27 -17 L-7 -6 V31 L-27 21Z", Haze);
            d.Path("M27 -17 L7 -6 V31 L27 21Z", Alloy);
            d.Path("M0 -35 L15 -26 L0 -17 L-15 -26Z M-17 0 L-11 3 V22 L-17 19Z M18 0 L12 3 V22 L18 19Z", p.Accent);
            d.Path("M0 37 L-25 23 L-26 27 L0 42 L26 27 L25 23Z", p.Main);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "user":
                    const string mask = "M-41 -25 L0 -45 L41 -25 L34 20 L0 46 L-34 20Z";
                    d.Path(mask, d.Line, White, 8);
                    d.Path("M-35 -20 L-17 -30 L0 -18 L17 -30 L35 -20 L24 0 H10 L0 13 L-10 0 H-24Z", Alloy);
                    d.Path("M-30 -15 L-7 -8 L-12 -4 L-24 -6Z M30 -15 L7 -8 L12 -4 L24 -6Z", d.P.Accent);
                    d.Path("M-28 4 L-9 13 L0 28 L9 13 L28 4 L24 18 L0 38 L-24 18Z", d.P.Main);
                    break;
                case "recycle": case "recycle-full": case "network": case "store":
                    Spike(d);
                    break;
                case "chrome": case "pictures": case "vscode": case "steam": case "paint": case "notepad":
                    Charm(d, 0, 0, 70);
                    break;
                default:
                    Emblem(d, detail);
                    break;
            }
        }

        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            if (role != "folder" && role != "explorer") return false;
            var p = d.P;
            const string shell = "M6 80 V23 L15 14 H38 L47 23 H85 L94 32 V75 L83 86 H13Z";
            d.Path(shell, d.Line, White, 7);
            d.Stroke(shell, d.Line, 4);
            d.Path("M11 25 L18 18 H36 L44 27 H84 L89 33 V46 H11Z", p.Main);
            d.Path("M16 33 H81 V59 H16Z", Haze, d.Line, 4);
            d.Path("M6 44 L15 37 H44 L51 43 H94 V74 L83 86 H13 L6 79Z",
                role == "explorer" ? p.Main : Alloy, d.Line, 4);
            d.Path("M8 62 L31 84 H15 L8 78Z M90 57 L66 84 H81 L90 74Z", d.Line);
            d.Stroke("M16 48 H28 M75 50 H84", p.Accent, 4);
            if (role == "explorer") d.At(51, 60, .46, 0, () => Spike(d));
            else Mark(d, 50, 62, 46, 0, detail);
            return true;
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(d.Line, null, new Rect(0, 0, 936, 200));
            d.Path("M302 200 L474 0 H702 L568 200Z M755 200 L901 0 H936 V200Z", Fade(p.Dark, p.Main, 54));
            d.Path("M333 190 L493 0 H505 L345 190Z M399 200 L450 139 H472 L424 200Z M545 0 H565 L483 87Z", p.Soft);
            d.Path("M514 200 L675 0 H794 L632 200Z M806 0 H864 L704 200 H646Z", Alloy);
            // A floating island of rooftops, cables and antennae.
            d.Path("M366 94 H416 V77 H451 V48 H476 V86 H489 V60 H516 V104 H527 V68 H539 V114 H581 V157 H553 L532 185 L498 146 L478 151 L428 118Z", d.Line);
            d.Path("M418 86 L435 72 H452 V101 H418Z M457 49 L466 40 L476 49Z M483 69 L499 50 L522 66Z M531 91 L570 91 L563 80 H539Z", Alloy);
            d.Stroke("M464 43 V17 M487 66 V35 M514 78 Q542 101 572 72 M440 55 L447 17 M484 41 L473 46", d.Line, 2.7);
            d.Path("M417 104 H500 L521 129 H477Z M515 133 L524 142 L509 140Z M542 125 H569 L555 144Z", Alloy);
            d.Path("M450 64 H457 V71 H450Z M489 85 H495 V96 H489Z M500 85 H506 V96 H500Z M540 99 H551 V103 H540Z M558 150 L566 169 L555 162Z", p.Accent);
            d.Path("M559 200 L637 109 H665 L589 200Z M754 200 L922 0 H936 L771 200Z", d.Line);
            d.Path("M817 176 L886 94 H936 V139 L884 200 H817Z", Alloy);
            d.Stroke("M582 200 L638 133 M856 129 L912 62 M887 135 H936 M602 15 H648 L701 81", p.Accent, 2);
            d.At(708, 98, 1, 0, () =>
            {
                d.Path("M-128 100 L-156 70 L-89 -90 L125 -98 L46 100Z", d.Line);
                d.Stroke("M-101 -51 V-76 H-76 M101 47 V72 H76 M-101 47 V72 H-76 M101 -51 V-76 H76", Haze, 2);
                for (int i = 0; i < 7; ++i)
                    d.At(-92 + i * 7, 85, 1, 0, () => d.Path("M0 0 L6 -8 H9 L3 0Z", p.Accent));
                d.Path("M-85 -65 L22 70 H-30 L-85 0Z M85 -65 V0 L63 29 H9Z", p.Main);
                d.Path("M-85 0 L-42 33 L-14 70 H-30Z M85 0 L63 29 H46Z", p.Dark);
                d.Path("M-87 -31 L-41 24 L-52 24 L-86 -16Z M36 -4 H80 L72 3 H31Z", d.Line);
                d.Path("M-94 -24 H-63 L-55 -15 H-94Z M52 -3 H91 V2 H48Z", p.Accent);
            });
            d.At(849, 136, .75, 12, () => Spike(d));
            d.Stroke("M397 35 H412 M405 27 V43 M584 86 H596 M590 80 V92 M892 157 H908 M900 149 V165", White, 2.6);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            switch (role.Key)
            {
                case "Crosshair":
                    const string sights = "M18 10 H10 V18 M46 10 H54 V18 M10 46 V54 H18 M54 46 V54 H46";
                    const string target = "M32 6 V23 M32 41 V58 M6 32 H23 M41 32 H58";
                    d.Stroke(sights, White, 5);
                    d.Stroke(sights, d.Line, 3);
                    d.Stroke(target, White, 9);
                    d.Stroke(target, d.Line, 7);
                    d.Stroke(target, p.Main, 3.5);
                    d.Path("M32 28 L36 32 L32 36 L28 32Z", p.Accent, d.Line, 2);
                    break;
                case "IBeam":
                    const string caret = "M13 6 H26 L32 12 L38 6 H51 M32 12 V52 L26 58 H13 M32 52 L38 58 H51";
                    d.Stroke(caret, White, 9);
                    d.Stroke(caret, d.Line, 7);
                    d.Stroke(caret, p.Main, 3.2);
                    d.Path("M10 11 H22 L27 16 H15Z M37 48 H49 L54 53 H42Z", p.Accent, d.Line, 2);
                    break;
                case "Pin":
                    var pen = new PointerArt(d);
                    pen.Shape("M10 15 L22 4 H42 L54 15 V35 L32 60 L10 35Z", p.Main);
                    d.At(32, 25, .38, 0, () => Spike(d));
                    break;
                default: base.Cursor(role, d); break;
            }
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L47 27 L36 32 H25 L13 48 L9 42Z", d.Line, 2.8);
            d.Path("M6 8 L42 27 L32 28 L18 21 L13 41Z", d.P.Main);
            d.Path("M7 10 L14 39 L16 20Z M19 24 L29 29 H22 L14 39Z", White);
            d.Path("M20 33 L30 33 L25 43 L16 43Z", d.P.Accent, d.Line, 2);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.Oval(32, 32, 25, 25, d.Line, White, 6);
            d.Oval(32, 32, 25, 25, null, d.Line, 4);
            d.Stroke("M32 7 A25 25 0 1 1 7 32", d.P.Main, 4);
            d.Stroke("M8 24 L14 14 L23 9", d.P.Accent, 3.2);
            d.At(32, 32, .39, 0, () => Spike(d));
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 H8 L3 5 H-5Z", d.Line, White, .7);
            d.Path("M-8 0 H5 L1 4 H-5Z", d.P.Main);
            d.Path("M5 0 H9 L5 4 H1Z", d.P.Accent);
        }
    }
}
