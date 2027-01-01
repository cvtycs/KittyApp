using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class PixelArt : PackArt
    {
        public PixelArt() : base("#191737") { }
        static readonly Brush PlumSky = Color("#59499E");
        static readonly Brush Periwinkle = Color("#9385FF");
        static readonly Brush Shade = Color("#258E7F");
        static readonly Brush Berry = Color("#C33599");

        public override Brush Enamel(Palette p) => p.Main;
        public override Brush Porcelain(Palette p) => p.Mist;

        static void Block(Ink d, string path, Brush fill, double width = 4)
        {
            var g = Geometry.Parse(path);
            d.Dc.DrawGeometry(null, new Pen(White, width * 1.65), g);
            d.Dc.DrawGeometry(fill, new Pen(d.Line, width), g);
        }

        // All the sprite silhouettes stay on an orthogonal grid.
        public override void Emblem(Ink d, bool detail)
        {
            const string blob = "M-45 26 V0 H-39 V-14 H-31 V-25 H-21 V-33 H21 V-25 H31 V-14 H39 V0 H45 V26 H36 V33 H-36 V26Z";
            Block(d, blob, d.P.Main, 6);
            d.Path("M-42 14 H-32 V21 H28 V12 H36 V5 H42 V23 H33 V30 H-33 V23 H-42Z", Shade);
            d.Path("M-24 -20 H-9 V-13 H-18 V-7 H-30 V-13 H-24Z", White);
            d.Path("M-24 -3 H-14 V11 H-24Z M14 -3 H24 V11 H14Z M-8 9 H8 V15 H-8Z", d.Line);
            if (detail) d.Path("M-33 10 H-23 V15 H-33Z M23 10 H33 V15 H23Z", d.P.Accent);
        }

        public override void Ornament(Ink d)
        {
            const string heart = "M-42 -24 H-32 V-35 H-10 V-24 H10 V-35 H32 V-24 H42 V3 H32 V13 H22 V23 H11 V34 H-11 V23 H-22 V13 H-32 V3 H-42Z";
            Block(d, heart, d.P.Accent, 7);
            d.Path("M-29 -27 H-18 V-17 H-29Z", White);
            d.Path("M26 -7 H38 V0 H28 V10 H18 V20 H7 V30 H-7 V20 H-18 V10 H6 V2 H26Z", Berry);
        }

        protected override void Scene(Ink d)
        {
            var dc = d.Dc;
            var p = d.P;
            dc.DrawRectangle(Fade(d.Line, PlumSky, 90), null, new Rect(0, 0, 936, 200));
            d.Path("M386 183 V122 H408 V103 H429 V82 H496 V102 H518 V123 H579 V144 H638 V98 H660 V78 H692 V59 H730 V77 H787 V99 H812 V121 H858 V96 H882 V73 H936 V200 H386Z", PlumSky);
            d.Path("M444 165 V125 H463 V106 H510 V122 H522 V137 H534 V150 H603 V125 H622 V114 H668 V131 H706 V147 H790 V127 H834 V141 H936 V184Z", d.Line);
            for (int i = 0; i < 13; i++)
            {
                double x = 420 + 39 * i, y = 16 + 73 * i % 95;
                if (x > 615 && x < 798) continue;
                d.At(x, y, i % 2 == 0 ? .8 : .45, 0, () => d.Path("M-3 -11 H3 V-3 H11 V3 H3 V11 H-3 V3 H-11 V-3 H-3Z", White));
            }
            d.Path("M314 164 H936 V200 H314Z", d.Line);
            for (int i = 0; i < 14; i++)
                d.At(393 + i * 40, 167, 1, 0, () =>
                {
                    d.Path("M0 0 H40 V10 H28 V15 H10 V10 H0Z", p.Main);
                    d.Path("M4 13 H9 V18 H29 V13 H37 V28 H4Z", Shade);
                    d.Path("M7 25 H26 V28 H7Z", PlumSky);
                });
            Mark(d, 715, 108, 158, 0, true);
            Charm(d, 715, 30, 48);
            Charm(d, 565, 85, 52);
            for (int i = 0; i < 3; ++i)
                d.At(808 + i * 41, 126 - i * 11, .38, 0, () =>
                {
                    Block(d, "M-30 -30 H-18 V-42 H18 V-30 H30 V30 H18 V42 H-18 V30 H-30Z", Gold, 7);
                    d.Path("M-10 -25 H3 V23 H-10Z", White);
                });
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            Block(d, "M3 3 H10 V9 H16 V15 H22 V21 H28 V27 H34 V33 H40 V39 H26 V46 H32 V54 H22 V48 H16 V42 H10 V48 H3Z", d.P.Main, 3.2);
            d.Path("M6 8 H9 V14 H13 V20 H17 V24 H10 V37 H6Z", White);
            d.Path("M14 31 H25 V34 H18 V38 H14Z M21 41 H25 V47 H28 V51 H24 V47 H21Z", Shade);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            Block(d, "M14 8 H50 V19 H44 V25 H38 V39 H44 V45 H50 V56 H14 V45 H20 V39 H26 V25 H20 V19 H14Z", White, 3);
            d.Path("M18 12 H46 V17 H40 V22 H35 V27 H29 V22 H24 V17 H18Z M30 30 H34 V35 H30Z M30 40 H34 V44 H40 V48 H45 V53 H19 V48 H24 V44 H30Z", d.P.Accent);
            Block(d, "M10 4 H54 V11 H10Z M10 53 H54 V60 H10Z", d.P.Main, 3);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            var pen = new PointerArt(d);
            void Sprite(string path, Brush fill) => Block(d, path, fill, 3.2);
            switch (role.Key)
            {
                case "Arrow": Arrow(pen); Mark(d, 46, 44, 32); break;
                case "Help":
                case "AppStarting":
                    Arrow(pen);
                    Sprite("M28 34 H34 V28 H54 V34 H60 V54 H54 V60 H34 V54 H28Z", role.Key == "Help" ? p.Accent : Periwinkle);
                    if (role.Key == "Help")
                        d.Path("M36 35 H52 V44 H47 V49 H41 V42 H46 V39 H36Z M41 51 H47 V56 H41Z", d.Line);
                    else
                    {
                        d.Path("M35 34 H42 V41 H35Z M46 34 H53 V41 H46Z M46 46 H53 V53 H46Z", White);
                        d.Path("M35 46 H42 V53 H35Z", p.Main);
                    }
                    break;
                case "Hand":
                    Sprite("M14 30 V5 H26 V20 H37 V24 H47 V29 H56 V48 H51 V54 H46 V59 H21 V53 H16 V47 H11 V41 H6 V30Z", p.Mist);
                    d.Path("M24 20 H28 V31 H24Z M35 24 H39 V31 H35Z M45 29 H49 V34 H45Z M13 30 H17 V35 H21 V39 H17 V35 H13Z", d.Line);
                    d.Path("M48 40 H54 V46 H49 V52 H44 V57 H23 V53 H41 V48 H48Z", p.Main);
                    Charm(d, 34, 43, 26);
                    break;
                case "IBeam":
                    Sprite("M16 5 H28 V9 H36 V5 H48 V12 H40 V16 H35 V48 H40 V52 H48 V59 H36 V55 H28 V59 H16 V52 H24 V48 H29 V16 H24 V12 H16Z", p.Main);
                    Charm(d, 48, 15, 23);
                    break;
                case "NWPen":
                    // A tiny sword, with the point at the handwriting hot spot.
                    Sprite("M4 59 V43 H10 V37 H16 V31 H22 V25 H28 V19 H35 V27 H44 V35 H38 V41 H32 V47 H26 V53 H20 V59Z", p.Tint);
                    d.Path("M7 56 H14 V50 H20 V44 H26 V38 H32 V32 H39 V35 H36 V39 H30 V45 H24 V51 H18 V57 H7Z", Shade);
                    Sprite("M38 17 H44 V11 H50 V5 H59 V14 H53 V20 H47 V26 H38Z", Periwinkle);
                    Sprite("M24 10 H33 V16 H39 V22 H45 V28 H51 V37 H42 V31 H36 V25 H30 V19 H24Z", Gold);
                    Charm(d, 37, 23, 18);
                    break;
                case "Crosshair":
                    Sprite("M29 5 H35 V22 H29Z M29 42 H35 V59 H29Z M5 29 H22 V35 H5Z M42 29 H59 V35 H42Z M30 30 H34 V34 H30Z", p.Main);
                    Charm(d, 50, 14, 21);
                    break;
                case "Pin":
                    Sprite("M10 14 H16 V8 H22 V4 H42 V8 H48 V14 H54 V36 H48 V42 H42 V48 H36 V60 H28 V48 H22 V42 H16 V36 H10Z", Periwinkle);
                    Mark(d, 32, 24, 35);
                    break;
                case "Person":
                    Sprite("M8 57 V46 H14 V40 H20 V35 H44 V40 H50 V46 H56 V57Z", Periwinkle);
                    Mark(d, 32, 22, 46);
                    Charm(d, 32, 49, 18);
                    break;
                case "UpArrow":
                    Sprite("M27 3 H37 V10 H44 V17 H51 V24 H58 V31 H43 V57 H21 V31 H6 V24 H13 V17 H20 V10 H27Z", p.Main);
                    Mark(d, 32, 43, 35);
                    break;
                case "No":
                    Sprite("M16 5 H48 V10 H54 V16 H59 V48 H54 V54 H48 V59 H16 V54 H10 V48 H5 V16 H10 V10 H16Z", p.Accent);
                    d.Path("M15 14 H24 V20 H30 V26 H34 V20 H40 V14 H49 V24 H43 V30 H37 V34 H43 V40 H49 V50 H40 V44 H34 V38 H30 V44 H24 V50 H15 V40 H21 V34 H27 V30 H21 V24 H15Z", d.Line);
                    break;
                case "SizeNS":
                case "SizeWE":
                    d.At(32, 32, 1, role.Key == "SizeNS" ? 0 : 90, () =>
                        Sprite("M-4 -28 H4 V-22 H10 V-16 H16 V-10 H4 V10 H16 V16 H10 V22 H4 V28 H-4 V22 H-10 V16 H-16 V10 H-4 V-10 H-16 V-16 H-10 V-22 H-4Z", p.Main));
                    Charm(d, 32, 32, 25);
                    break;
                case "SizeNWSE":
                case "SizeNESW":
                    d.At(32, 32, 1, role.Key == "SizeNWSE" ? 0 : 90, () =>
                        Sprite("M-24 -24 H-4 V-17 H-10 V-12 H-5 V-7 H0 V-2 H5 V3 H10 V8 H15 V13 H17 V4 H24 V24 H4 V17 H10 V12 H5 V7 H0 V2 H-5 V-3 H-10 V-8 H-15 V-13 H-17 V-4 H-24Z", p.Main));
                    Charm(d, 32, 32, 20);
                    break;
                case "SizeAll":
                    Sprite("M29 4 H35 V9 H39 V13 H43 V17 H35 V29 H47 V21 H51 V25 H55 V29 H60 V35 H55 V39 H51 V43 H47 V35 H35 V47 H43 V51 H39 V55 H35 V60 H29 V55 H25 V51 H21 V47 H29 V35 H17 V43 H13 V39 H9 V35 H4 V29 H9 V25 H13 V21 H17 V29 H29 V17 H21 V13 H25 V9 H29Z", p.Main);
                    Charm(d, 32, 32, 19);
                    break;
                default: pen.Paint(role.Key); break;
            }
        }

        public override bool Angular => true;
        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            var p = d.P;
            switch (role)
            {
                case "pc":
                case "desktop":
                    Block(d, "M31 70 H69 V82 H80 V90 H20 V82 H31Z", Periwinkle);
                    Block(d, "M6 17 H13 V10 H87 V17 H94 V66 H87 V73 H13 V66 H6Z", p.Tint);
                    d.Path("M15 19 H85 V63 H15Z", d.Line);
                    if (role == "pc") Mark(d, 50, 41, 52, 0, detail);
                    else
                    {
                        d.Path("M15 63 V53 H23 V46 H32 V38 H43 V46 H52 V53 H60 V46 H73 V53 H85 V63Z", Shade);
                        d.Path("M15 53 H23 V46 H32 V38 H43 V46 H52 V53 H60 V46 H73 V53 H85 V58 H73 V51 H60 V58 H52 V51 H43 V43 H32 V51 H23 V58 H15Z", p.Main);
                        Charm(d, 63, 32, 23);
                    }
                    break;
                case "folder":
                case "explorer":
                    Block(d, "M6 78 V17 H12 V11 H40 V17 H48 V23 H87 V29 H94 V78Z", Shade);
                    Block(d, "M14 30 H86 V64 H14Z", p.Mist);
                    Block(d, "M6 47 H14 V40 H42 V35 H87 V42 H94 V81 H87 V88 H13 V81 H6Z", role == "folder" ? p.Main : Periwinkle);
                    d.Path("M9 74 H15 V80 H85 V74 H91 V79 H85 V86 H15 V79 H9Z", role == "folder" ? Shade : PlumSky);
                    if (role == "folder") Charm(d, 50, 60, 39);
                    else Mark(d, 50, 58, 52, 0, detail);
                    break;
                case "downloads":
                    Block(d, "M8 62 H92 V84 H85 V91 H15 V84 H8Z", Periwinkle);
                    Block(d, "M38 7 H62 V39 H81 V47 H73 V55 H65 V63 H57 V71 H43 V63 H35 V55 H27 V47 H19 V39 H38Z", p.Main);
                    d.Path("M43 14 H49 V34 H43Z M73 73 H82 V80 H73Z", White);
                    Charm(d, 62, 24, 31);
                    break;
                case "documents":
                case "notepad":
                    Block(d, "M18 7 H67 V15 H75 V23 H83 V93 H18Z", p.Mist);
                    d.Path("M62 9 H66 V17 H73 V25 H81 V30 H62Z", Periwinkle);
                    d.Path("M28 22 H51 V28 H28Z M28 35 H70 V41 H28Z", Shade);
                    if (role == "notepad")
                    {
                        d.Path("M28 48 H58 V54 H28Z M28 61 H70 V67 H28Z", Shade);
                        Charm(d, 66, 75, 38);
                    }
                    else Mark(d, 50, 65, 51, 0, detail);
                    break;
                case "recycle":
                case "recycle-full":
                    Block(d, "M15 27 H85 V55 H79 V82 H72 V91 H28 V82 H21 V55 H15Z", p.Tint);
                    Block(d, "M11 17 H38 V9 H62 V17 H89 V31 H11Z", Periwinkle);
                    if (role == "recycle-full")
                    {
                        d.Path("M12 32 H88 V39 H12Z", d.Line);
                        Mark(d, 50, 57, 55, 0, detail);
                    }
                    else d.Path("M34 42 H41 V75 H34Z M47 42 H54 V75 H47Z M60 42 H67 V75 H60Z", Shade);
                    break;
                case "user":
                    Block(d, "M13 90 V72 H21 V64 H29 V56 H71 V64 H79 V72 H87 V90Z", Periwinkle);
                    Mark(d, 50, 35, 75, 0, detail);
                    Charm(d, 50, 76, 24);
                    break;
                case "pictures":
                    Block(d, "M8 16 H15 V9 H85 V16 H92 V84 H85 V91 H15 V84 H8Z", p.Mist);
                    d.Path("M16 17 H84 V73 H16Z", PlumSky);
                    d.Path("M16 73 V58 H24 V50 H32 V42 H40 V50 H48 V58 H56 V50 H64 V42 H72 V50 H80 V58 H84 V73Z", p.Main);
                    d.Path("M58 25 H72 V37 H58Z", Gold);
                    Mark(d, 68, 68, 47, 0, detail);
                    break;
                case "word":
                case "excel":
                case "powerpoint":
                    Block(d, "M24 7 H78 V14 H85 V86 H78 V93 H24Z", p.Mist);
                    d.Path("M39 18 H73 V24 H39Z M39 34 H73 V40 H39Z M39 50 H73 V56 H39Z", Shade);
                    Block(d, "M7 36 H14 V29 H57 V36 H64 V80 H57 V87 H14 V80 H7Z", PlumSky);
                    d.Path(role == "word"
                        ? "M17 40 H24 V64 H30 V51 H40 V64 H46 V40 H53 V69 H47 V76 H37 V63 H33 V76 H23 V69 H17Z"
                        : role == "excel"
                        ? "M18 41 H25 V48 H32 V54 H38 V48 H45 V41 H52 V52 H45 V63 H52 V75 H45 V68 H38 V62 H32 V68 H25 V75 H18 V63 H25 V52 H18Z"
                        : "M22 40 H44 V46 H51 V58 H44 V64 H31 V76 H22Z M31 48 H42 V56 H31Z", White);
                    Mark(d, 75, 76, 41);
                    break;
                case "videos":
                    Block(d, "M8 23 H15 V16 H85 V23 H92 V77 H85 V84 H15 V77 H8Z", Periwinkle);
                    d.Path("M14 24 H24 V31 H14Z M14 41 H24 V48 H14Z M14 58 H24 V65 H14Z M14 71 H24 V77 H14Z M76 24 H86 V31 H76Z M76 41 H86 V48 H76Z M76 58 H86 V65 H76Z M76 71 H86 V77 H76Z", White);
                    Block(d, "M38 31 H46 V37 H54 V43 H62 V55 H54 V61 H46 V67 H38Z", p.Main, 3);
                    Charm(d, 72, 22, 36);
                    break;
                case "windows":
                    Block(d, "M9 9 H45 V45 H9Z M55 55 H91 V91 H55Z", p.Main);
                    Block(d, "M55 9 H91 V45 H55Z M9 55 H45 V91 H9Z", Periwinkle);
                    Mark(d, 50, 50, 54, 0, detail);
                    break;
                case "mail":
                    Block(d, "M7 17 H93 V83 H7Z", p.Tint);
                    d.Path("M9 20 H91 V30 H81 V40 H71 V50 H61 V60 H39 V50 H29 V40 H19 V30 H9Z", p.Main);
                    d.Path("M9 28 H20 V38 H30 V48 H42 V54 H28 V44 H18 V34 H9Z M91 28 H80 V38 H70 V48 H58 V54 H72 V44 H82 V34 H91Z", d.Line);
                    Charm(d, 50, 55, 39);
                    break;
                case "music":
                    Block(d, "M31 64 V23 H50 V17 H69 V11 H86 V73 H80 V80 H58 V73 H52 V63 H58 V57 H73 V36 H59 V41 H44 V80 H38 V87 H17 V81 H10 V71 H17 V64Z", p.Main);
                    Charm(d, 25, 27, 38);
                    break;
                case "terminal":
                case "app":
                    Block(d, "M7 20 H14 V13 H86 V20 H93 V80 H86 V87 H14 V80 H7Z", d.Line);
                    d.Path("M10 22 H16 V16 H84 V22 H90 V32 H10Z", Periwinkle);
                    d.Path("M16 21 H22 V27 H16Z M28 21 H34 V27 H28Z", White);
                    if (role == "terminal")
                    {
                        d.Path("M19 42 H28 V50 H36 V58 H44 V66 H36 V74 H27 V81 H19 V71 H27 V65 H34 V59 H27 V52 H19Z M47 73 H68 V80 H47Z", p.Main);
                        Charm(d, 71, 44, 32);
                    }
                    else Mark(d, 50, 59, 52, 0, detail);
                    break;
                default: return false;
            }
            return true;
        }

        public override void Rim(Ink d) => d.Path("M-9 0 H9 V3 H4 V6 H-4 V3 H-9Z", d.P.Main);

        public override void Trim(Ink d, double x, double y, double width, double span)
        {
            for (int i = 1; i < 4 && i * width * .7 + 7 < span / 2; i++)
            {
                Charm(d, x + width * i * .7, y, 14);
                Charm(d, x - width * i * .7, y, 14);
            }
            Mark(d, x, y, 32);
        }
    }
}
