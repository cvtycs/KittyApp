using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed partial class VesperArt
    {
        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            double edge = detail ? 2.45 : 3.75;
            void MetalEdge(string path, Brush fill = null, double w = 0)
            {
                if (w == 0) w = edge;
                d.Stroke(path, Void, w + 2.35);
                d.Path(path, fill ?? Gun, RimLight, w);
            }
            void Cut(string path, double weight = 1.6) => d.Stroke(path, Steel, detail ? weight : weight * 1.5);
            void Shine(string path, double w = 2.2) => d.Stroke(path, Pearl, detail ? w : w + 1.6);
            void Round(double x, double y, double r, Brush fill)
            {
                d.Oval(x, y, r, r, fill, Void, edge + 2);
                d.Oval(x, y, r, r, null, RimLight, edge);
            }
            switch (role)
            {
                case "hub": Jewel(d, 50, 50, 81); break;
                case "folder":
                case "explorer":
                    MetalEdge("M6 80 V20 L10 16 H35 L46 25 H85 L90 30 V80Z");
                    if (detail) { d.Path("M10 24 H34 L45 31 H85 V47 H10Z", Smoke); Shine("M10 32 H81"); }
                    MetalEdge("M6 38 H39 L48 31 H91 L95 35 L90 81 L86 85 H9 L5 81Z");
                    d.Path("M8 40 L37 40 L46 34 L91 34 L88 37 L48 37 L40 43 H8Z", Steel);
                    if (role == "explorer") Cut("M17 51 H37", 3);
                    if (detail) d.Path("M9 78 H31 L11 80 V66Z M86 78 L69 80 H87 L88 61Z", Steel);
                    break;
                case "pc":
                case "desktop":
                    MetalEdge("M44 70 H56 L60 83 L73 88 H27 L40 83Z", Blade, 1.8);
                    MetalEdge("M5 18 Q10 18 11 13 H89 Q90 18 95 18 V68 Q90 68 89 73 H11 Q10 68 5 68Z");
                    d.Path("M11 20 H89 V63 H11Z", Void, Smoke, 1.8);
                    if (role == "desktop") { d.Stroke("M17 56 V28 H30 M18 36 H27", Steel, 3); }
                    Jewel(d, 50, 68, 8); break;
                case "recycle":
                case "recycle-full":
                    MetalEdge("M19 30 H81 L74 84 L70 88 H30 L26 84Z");
                    if (role == "recycle-full")
                    {
                        d.Path("M20 31 L17 13 L34 21 L48 5 L58 15 L79 10 L76 32Z", Blade, Void, 2);
                        d.At(3, -11, 1, 7, () => MetalEdge("M13 30 L18 22 H39 L43 14 H57 L61 22 H82 L87 30Z"));
                    }
                    else MetalEdge("M13 30 L18 22 H39 L43 14 H57 L61 22 H82 L87 30Z");
                    Cut("M27 37 L32 80 M73 37 L68 80", 2.5);
                    break;
                case "documents":
                    MetalEdge("M20 9 H61 L80 28 V90 H20Z");
                    d.Path("M60 10 L60 29 H79Z", Blade);
                    Shine("M31 38 H56 M31 51 H69 M31 64 H69 M31 77 H51", 2.5);
                    break;
                case "downloads":
                    MetalEdge("M43 10 H57 L53 43 L68 37 L50 65 L32 37 L47 43Z", Blade);
                    d.Path("M50 12 H55 L52 46 L63 41 L50 61Z", Smoke); Jewel(d, 50, 24, 16, true);
                    MetalEdge("M13 59 L23 68 V76 H77 V68 L87 59 V85 H13Z");
                    break;
                case "pictures":
                    MetalEdge("M9 19 Q14 19 14 14 H86 Q86 19 91 19 V81 Q86 81 86 86 H14 Q14 81 9 81Z");
                    d.Path("M16 21 H84 V77 H16Z", Void, Steel, 1.3);
                    d.Path("M16 71 L38 43 L59 65 L73 53 L84 65 V77 H16Z", Smoke);
                    d.Path("M16 71 L38 43 L30 63 L39 58 L59 65 L73 53 L66 66 L84 65 L72 70 L38 63 L37 69Z", Blade);
                    d.Path("M62 26 C52 40 66 48 76 41 C62 58 42 37 62 26Z", Pearl);
                    Gleam(d, 37, 29, 9);
                    break;
                case "music":
                    MetalEdge("M35 64 V25 L84 10 V67 Q81 83 63 79 C48 72 62 54 78 59 V30 L41 41 V74 Q37 91 20 86 C6 79 16 62 35 64Z");
                    d.Path("M37 27 L82 13 V23 L37 36Z", Blade);
                    d.Path("M16 81 Q24 87 36 73 Q31 88 16 81 M61 75 Q70 79 79 66 Q75 82 61 75", RimLight);
                    Gleam(d, 56, 52, 15); Gleam(d, 20, 45, 11); break;
                case "network":
                    Round(50, 50, 38, Gun);
                    Shine("M50 12 C24 31 24 69 50 88 C76 69 76 31 50 12Z M13 50 H87 M50 13 V87", 2.4);
                    if (detail) Cut("M19 27 Q50 42 81 27 M19 73 Q50 58 81 73");
                    Jewel(d, 50, 50, 17, true); break;
                case "control":
                    MetalEdge("M22 10 H78 L84 16 V84 L78 90 H22 L16 84 V16Z");
                    Shine("M33 26 V74 M50 26 V74 M67 26 V74");
                    Jewel(d, 33, 39, 20); Jewel(d, 50, 65, 20); Jewel(d, 67, 48, 20); break;
                case "user":
                    MetalEdge("M49 8 Q65 7 68 31 Q66 47 57 51 L61 60 Q86 62 90 84 Q50 91 10 84 Q13 62 39 60 L43 51 Q34 47 32 31 Q33 7 49 8Z");
                    Cut("M16 79 Q26 62 41 65 L50 79 L59 65 Q74 62 84 79");
                    Jewel(d, 50, 73, 20); break;
                case "videos":
                    Round(50, 50, 39, Gun); Round(50, 50, 31, Void);
                    d.Path("M40 31 L69 50 L40 69Z", Blade); Jewel(d, 50, 15, 12); Jewel(d, 50, 85, 12);
                    break;
                case "settings":
                    for (int i = 0; i < 8; i++) d.At(50, 50, 1, 45 * i, () => MetalEdge("M-7 -26 L-6 -36 L0 -45 L6 -36 L7 -26Z", Gun, 1.9));
                    Round(50, 50, 31, Gun); Round(50, 50, 22, Void);
                    Gleam(d, 50, 50, 28);
                    break;
                default:
                    double zoom = detail ? 1.16 : 1.26;
                    d.At(50, 50, zoom, 0, () => d.At(-50, -50, 1, 0, () => Glyph(d, role, detail)));
                    break;
            }
            return true;
        }
        internal static readonly Brush Satin = Metal(70, "#C5C6D0", "#A6A7B3", "#C1C1CD");
        // Application marks based on the project's Mono 100-unit glyph grid.
        void Glyph(Ink d, string role, bool detail)
        {
            // A brushed silver line with a narrow ink keyline. No shared backing plate.
            double width = detail ? 3.45 : 4.7;
            Brush ink = detail ? Satin : Pewter;
            void Line(string data, double w = 0)
            {
                if (w == 0) w = width;
                d.Stroke(data, Void, w + (detail ? 2.45 : 3.5)); d.Stroke(data, ink, w);
            }
            void Disc(double x, double y, double r) => d.Oval(x, y, r, r, ink, Void, 1);
            void Ring(double x, double y, double r)
            {
                d.Oval(x, y, r, r, null, Void, width + (detail ? 2.45 : 3.5));
                d.Oval(x, y, r, r, null, ink, width);
            }
            void Fill(string data)
            {
                double w = detail ? 2.65 : 3.65;
                d.Stroke(data, Void, w + 2.3);
                d.Path(data, detail ? Gun : Smoke, ink, w);
            }
            switch (role)
            {
                case "windows":
                    Fill("M23 23 H46.5 V46.5 H23Z M53.5 23 H77 V46.5 H53.5Z M23 53.5 H46.5 V77 H23Z M53.5 53.5 H77 V77 H53.5Z");
                    break;
                case "chrome":
                    d.Oval(50, 50, 28.5, 28.5, Gun);
                    Ring(50, 50, 28.5);
                    d.Oval(50, 50, 12, 12, Soot);
                    Ring(50, 50, 12);
                    for (int i = 0; i < 3; i++) d.At(50, 50, 1, 120 * i, () => d.Stroke("M0 -12 H25", ink, detail ? 2.9 : 4)); break;
                case "edge":
                    Fill("M21 50 C18 12 78 7 80 46 C81 60 59 59 53 53 Q65 44 54 38 Q48 35 40 39 Q28 40 21 50Z M22 55 Q34 36 50 42 C29 59 58 76 77 61 Q72 79 50 80 Q25 79 22 55Z");
                    break;
                case "vscode":
                    Fill("M21 38 L29 32 L41 42 L65 21 L78 27 V73 L65 79 L41 58 L29 68 L21 62 L33 50Z M49 50 L65 62 V38Z");
                    if (detail) d.Stroke("M65 23 V37 M65 63 V77 M34 50 L41 43 M42 58 L49 51", Steel, 1.3);
                    break;
                case "firefox":
                    Fill("M43 37 Q36 30 39 21 Q28 24 24 40 L20 33 C9 93 86 94 80 47 Q78 32 58 18 Q61 28 54 37 C78 40 71 71 48 67 Q35 65 34 53 Q49 58 54 48 L44 44 L51 37Z");
                    break;
                case "telegram":
                    Fill("M21 47 L78 24 Q80 23 79 27 L68 73 Q67 76 64 74 L45 60 L36 55 L21 50 Q17 49 21 47Z");
                    d.Stroke("M36 55 L64 37 L44 59", ink, detail ? 2.7 : 3.75);
                    break;
                case "discord":
                    Fill("M24 37 Q29 31 41 29 L44 34 Q50 33 56 34 L59 29 Q71 31 76 37 Q83 48 80 64 L68 71 L62 65 Q50 68 38 65 L32 71 L20 64 Q17 51 24 37Z");
                    d.Oval(39, 50, 4.35, 5.75, ink);
                    d.Oval(61, 50, 4.35, 5.75, ink);
                    if (detail) d.Stroke("M32 62 Q36 65 40 65 M68 62 Q64 65 60 65", ink, 2.1);
                    break;
                case "steam":
                    Line("M37 54 L48 37 M47 64 L64 52", detail ? 2.8 : 4.2);
                    d.Oval(63, 37, 14.5, 14.5, Soot); Ring(63, 37, 14.5);
                    d.Oval(63, 37, 7.5, 7.5, Gun, ink, width * .78);
                    d.Oval(37, 63, 10, 10, Soot); Ring(37, 63, 10);
                    d.Stroke("M37 53 L48.5 37 M47 63 L63 51.5", ink, detail ? 2.8 : 4.2);
                    Line("M20 55 L37 63", detail ? 4.8 : 6.7);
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
                    Line("M22 33 Q51 23 78 38", detail ? 4.7 : 6);
                    Line("M26 50 Q51 41 74 54", detail ? 4.05 : 5.25);
                    Line("M31 66 Q50 59 69 70", detail ? 3.4 : 4.6);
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
        }
    }
}
