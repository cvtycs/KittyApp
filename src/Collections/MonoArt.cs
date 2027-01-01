using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    // One ink, one paper. The white keyline keeps the silhouettes visible
    // on a black desktop without adding shadows to the tiny 16 px versions.
    internal sealed class MonoArt : PackArt
    {
        public MonoArt() : base("#090909") { }

        public override void Emblem(Ink d, bool detail)
        {
            d.Oval(0, 0, 43, 43, d.Line, White, 5);
            d.Path("M0 -43 A43 43 0 0 0 0 43Z", White);
            d.Oval(0, 0, 22, 22, White);
            d.Path("M0 -22 A22 22 0 0 0 0 22Z", d.Line);
        }

        public override void Ornament(Ink d) => d.Oval(0, 0, 34, 34, d.Line, White, 9);
        public override void Badge(Ink d) => Mark(d, 31, 29, 57, -45);

        protected override void Scene(Ink d)
        {
            d.Dc.DrawRectangle(d.Line, null, new Rect(0, 0, 936, 200));
            d.At(711, 100, 1, -45, () =>
            {
                d.Path("M0 -390 H400 V390 H0Z", White);
                d.Oval(0, 0, 81, 81, White);
                d.Path("M0 -81 A81 81 0 0 1 0 81Z", d.Line);
                d.Oval(0, 0, 40, 40, d.Line);
                d.Path("M0 -40 A40 40 0 0 1 0 40Z", White);
            });
        }

        // All pointer coordinates are independent of the decoration layer.
        public override void Cursor(Role role, Ink d)
        {
            var black = d.Line;
            void Solid(string path) => d.Path(path, black, White, 2.8);
            void Trace(string path, double width = 5)
            {
                d.Stroke(path, White, width + 5);
                d.Stroke(path, black, width);
            }
            void Circle(double x, double y, double r) => d.Oval(x, y, r, r, black, White, 2.7);
            switch (role.Key)
            {
                case "Arrow":
                case "AppStarting":
                case "Help":
                    Solid("M3 3 L45 31 Q47 33 44 34 L27 36 L14 49 Q12 51 11 48Z");
                    if (role.Key == "Arrow") break;
                    Circle(46, 46, 14.5);
                    if (role.Key == "AppStarting")
                        d.Stroke("M46 37 A9 9 0 1 0 55 46", White, 4);
                    else
                    {
                        d.Stroke("M41 42 C41 35 52 35 51 42 C51 46 46 45 46 48", White, 3.8);
                        d.Oval(46, 54, 2, 2, White);
                    }
                    break;
                case "Hand":
                    Solid("M14 30 V10 C14 2 26 2 26 10 V21 C28 16 36 16 37 23 C39 19 47 20 47 27 C52 23 57 26 57 32 V39 C57 46 51 50 50 57 H22 C21 51 13 45 7 37 C2 31 8 25 14 30Z");
                    d.Stroke("M14 30 L19 35 M26 19 V27 M37 21 V28 M47 25 V30", White, 2.7);
                    break;
                case "IBeam": Trace("M20 8 H44 M32 8 V56 M20 56 H44", 4.5); break;
                case "Wait":
                    const string arc = "M32 11 A21 21 0 1 0 53 32";
                    Trace(arc, 7);
                    Circle(47, 17, 4.6);
                    break;
                case "Crosshair":
                    Trace("M32 8 V23 M32 41 V56 M8 32 H23 M41 32 H56", 3.7);
                    Circle(32, 32, 2.6);
                    break;
                case "NWPen":
                    Solid("M4 59 L8 43 L44 7 Q48 3 52 7 L57 12 Q61 16 57 20 L21 55Z");
                    d.Stroke("M10 42 L22 54 M41 10 L54 23", White, 3.4);
                    break;
                case "No":
                    d.Oval(32, 32, 21, 21, null, White, 10.5);
                    d.Oval(32, 32, 21, 21, null, black, 5.5);
                    d.Stroke("M18 46 L46 18", White, 10);
                    d.Stroke("M17 47 L47 17", black, 5.5);
                    break;
                case "SizeNS":
                case "SizeWE":
                case "SizeNWSE":
                case "SizeNESW":
                    double angle = role.Key == "SizeNS" ? 0 : role.Key == "SizeWE" ? 90 : role.Key == "SizeNWSE" ? -45 : 45;
                    d.At(32, 32, angle % 90 == 0 ? 1 : 1.14, angle,
                        () => Trace("M-10 -14 L0 -24 L10 -14 M0 -24 V24 M-10 14 L0 24 L10 14"));
                    break;
                case "SizeAll":
                    Trace("M7 32 H57 M32 7 V57 M15 24 L7 32 L15 40 M49 24 L57 32 L49 40 M24 15 L32 7 L40 15 M24 49 L32 57 L40 49", 4.6);
                    break;
                case "UpArrow": Solid("M32 3 L54 34 H40 V56 H24 V34 H10Z"); break;
                case "Pin":
                    Solid("M32 60 C28 56 11 38 11 25 A21 21 0 1 1 53 25 C53 38 36 56 32 60Z");
                    d.Oval(32, 25, 8, 8, White);
                    break;
                case "Person":
                    Circle(32, 18, 13);
                    Solid("M10 54 C10 28 54 28 54 54 Q54 56 52 56 H12 Q10 56 10 54Z");
                    break;
                default: throw new InvalidOperationException(role.Key);
            }
        }

        // A common optical grid for the system and application glyphs.
        // No font or installed program is needed to render a shortcut.
        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            double width = detail ? 5 : 6.7;
            d.Dc.DrawRoundedRectangle(d.Line, new Pen(White, detail ? 2.5 : 3.8), new Rect(5, 5, 90, 90), 22, 22);
            void Line(string data) => d.Stroke(data, White, width);
            void Disc(double x, double y, double radius) => d.Oval(x, y, radius, radius, White);
            void Ring(double x, double y, double radius) => d.Oval(x, y, radius, radius, null, White, width);
            void Fill(string data) => d.Path(data, White);
            switch (role)
            {
                case "hub": Mark(d, 50, 50, 65, -45); break;
                case "pc":
                    Line("M27 25 H73 Q79 25 79 31 V58 Q79 64 73 64 H27 Q21 64 21 58 V31 Q21 25 27 25Z M50 64 V76 M36 76 H64");
                    break;
                case "desktop":
                    Line("M27 25 H73 Q79 25 79 31 V69 Q79 75 73 75 H27 Q21 75 21 69 V31 Q21 25 27 25Z M22 61 H78");
                    Fill("M31 34 H42 V45 H31Z M31 61 H69 V75 H31Z");
                    if (detail) d.Stroke("M44 68 H56", d.Line, 4);
                    break;
                case "recycle":
                case "recycle-full":
                    Line("M24 33 H76 M41 32 V24 H59 V32");
                    const string bin = "M29 33 L33 72 Q33 77 39 77 H61 Q67 77 67 72 L71 33";
                    if (role == "recycle-full") { Fill(bin); Line(bin); }
                    else Line(bin + " M43 46 L44 64 M57 46 L56 64");
                    break;
                case "user":
                    Ring(50, 36, 14);
                    Line("M25 76 C26 51 74 51 75 76");
                    break;
                case "network":
                    Ring(50, 50, 28);
                    Line("M22 50 H78 M50 22 C34 32 34 68 50 78 C66 68 66 32 50 22");
                    break;
                case "control":
                    Line("M23 33 H36 M53 33 H77 M23 67 H50 M67 67 H77");
                    Ring(44, 33, 8); Ring(58, 67, 8);
                    break;
                case "folder":
                case "explorer":
                    Line("M27 27 H42 L50 35 H73 Q79 35 79 41 V68 Q79 74 73 74 H27 Q21 74 21 68 V33 Q21 27 27 27Z");
                    if (role == "explorer")
                    {
                        Fill("M21 45 H79 V68 Q79 74 73 74 H27 Q21 74 21 68Z");
                        d.Stroke("M34 59 H48", d.Line, width);
                    }
                    break;
                case "documents":
                    Line("M30 22 H56 L71 37 V78 H30Z M55 23 V38 H69 M41 52 H59 M41 64 H53");
                    break;
                case "downloads":
                    Line("M50 22 V59 M34 44 L50 60 L66 44 M24 62 V75 H76 V62");
                    break;
                case "pictures":
                    Line("M23 23 H77 V77 H23Z M24 62 L40 46 L57 63 L66 54 L76 64");
                    Disc(60, 38, 6);
                    break;
                case "music":
                    Line("M39 66 V32 L74 23 V57");
                    d.Oval(30, 68, 12, 10, White);
                    d.Oval(65, 59, 12, 10, White);
                    break;
                case "videos":
                    Ring(50, 50, 29);
                    Fill("M43 35 L65 50 L43 65Z");
                    break;
                case "settings":
                    Ring(50, 50, 21); Ring(50, 50, 7);
                    for (int i = 0; i < 8; i++) d.At(50, 50, 1, i * 45, () => Line("M0 -21 V-28"));
                    break;
                case "windows":
                    Fill("M24 24 H47 V47 H24Z M53 24 H76 V47 H53Z M24 53 H47 V76 H24Z M53 53 H76 V76 H53Z");
                    break;
                case "chrome":
                    Ring(50, 50, 28); Ring(50, 50, 12);
                    Line("M50 38 H74 M40 56 L27 34 M61 56 L48 78");
                    break;
                case "edge":
                    Fill("M21 50 C18 12 78 7 80 46 C81 60 59 59 53 53 Q65 44 54 38 Q48 35 40 39 Q28 40 21 50 M22 55 Q34 36 50 42 C29 59 58 76 77 61 Q72 79 50 80 Q25 79 22 55");
                    break;
                case "vscode":
                    Fill("M20 38 L29 31 L41 42 L65 20 L80 27 V73 L65 80 L41 58 L29 69 L20 62 L33 50Z M50 50 L65 62 V38Z");
                    break;
                case "firefox":
                    Fill("M43 37 Q36 30 39 21 Q28 24 24 40 L20 33 C9 93 86 94 80 47 Q78 32 58 18 Q61 28 54 37 C78 40 71 71 48 67 Q35 65 34 53 Q49 58 54 48 L44 44 L51 37Z");
                    break;
                case "telegram":
                    Line("M21 47 L79 24 L67 76 L44 59 L62 40 L38 55Z");
                    break;
                case "discord":
                    Fill("M23 38 Q28 30 41 29 L44 35 Q50 33 56 35 L59 29 Q72 30 77 38 Q83 48 81 65 L67 72 L60 65 Q50 68 40 65 L33 72 L19 65 Q17 51 23 38");
                    d.Oval(39, 50, 5.5, 7, d.Line);
                    d.Oval(61, 50, 5.5, 7, d.Line);
                    break;
                case "steam":
                    Ring(63, 37, 14); Disc(63, 37, 5); Ring(37, 63, 10);
                    Line("M20 53 L37 63 M37 53 L49 35 M47 64 L65 51");
                    break;
                case "terminal": Line("M26 30 L45 49 L26 68 M49 68 H75"); break;
                case "notepad":
                    Line("M28 27 H72 V77 H28Z M40 21 V34 M60 21 V34 M40 48 H60 M40 61 H53");
                    break;
                case "paint":
                    Line("M49 78 C17 78 7 27 48 22 C80 18 91 56 65 56 Q52 55 56 67 Q61 78 49 78Z");
                    Disc(34, 49, 4.5); Disc(45, 37, 4.5); Disc(61, 40, 4.5);
                    break;
                case "calculator":
                    Line("M29 22 H71 V78 H29Z M29 42 H71");
                    foreach (var x in new[] { 42, 58 })
                        foreach (var y in new[] { 54, 66 }) Disc(x, y, 4);
                    break;
                case "mail":
                    Line("M22 30 H78 V70 H22Z M23 32 L50 53 L77 32");
                    break;
                case "word": Line("M24 30 L36 71 L50 40 L64 71 L76 30"); break;
                case "excel": Line("M31 27 L69 73 M31 73 L69 27"); break;
                case "powerpoint": Line("M36 73 V27 H54 C75 27 75 55 54 55 H36"); break;
                case "store":
                    Line("M28 37 H72 L77 76 H23Z M39 44 V34 C39 16 61 16 61 34 V44");
                    break;
                case "clock":
                    Ring(50, 50, 28);
                    Line("M50 33 V50 L62 57");
                    break;
                case "spotify":
                    Line("M23 34 Q50 24 77 38 M26 50 Q50 41 73 54 M31 66 Q50 59 68 69");
                    break;
                case "notion":
                    Line("M32 71 V29 L67 71 V29 M25 29 H32 M67 29 H74 M25 71 H39");
                    break;
                case "happ": Fill("M34 26 H46 L41 45 H60 L65 26 H77 L65 74 H53 L58 55 H39 L34 74 H22Z"); break;
                case "xampp":
                    Line("M39 39 L61 61 M39 61 L61 39");
                    foreach (int x in new[] { 33, 67 }) foreach (int y in new[] { 33, 67 }) Ring(x, y, 9);
                    break;
                case "codex":
                    Line("M30 71 C13 69 14 46 28 43 C33 19 67 19 70 43 C86 44 87 69 70 71Z M39 44 L47 52 L39 60 M55 60 H63");
                    break;
                case "obs":
                    for (int i = 0; i < 3; i++)
                        d.At(50, 50, 1, i * 120, () => Fill("M0 0 C-30 -6 -16 -37 6 -29 C-9 -26 -7 -8 12 -12 Q10 -2 0 0Z"));
                    break;
                case "chatgpt":
                    for (int i = 0; i < 6; i++)
                        d.At(50, 50, .83, i * 60, () => Line("M-12 0 V-16 C-12 -37 18 -38 21 -18 L11 -12"));
                    break;
                case "app":
                    Line("M23 26 H77 V74 H23Z M23 42 H77");
                    Disc(34, 34, 3.5);
                    break;
                default: throw new InvalidOperationException(role);
            }
            return true;
        }
    }
}
