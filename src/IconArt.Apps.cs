using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal static partial class IconArt
    {
        sealed partial class Painter
        {
            void DrawApp(string role)
            {
                switch (role)
                {
                    case "clock":
                        Disc(candy);
                        d.Oval(50, 50, 35, 35, White, line, pen);
                        d.Stroke("M50 25 V51 L68 62", line, 7);
                        d.Oval(50, 51, 5, 5, p.Main, line, 2);
                        Charm(74, 19, 39, 18);
                        break;
                    case "spotify":
                        Disc(classic ? Fade(Ink.Color("#94F3B1"), Lagoon, 80) : candy);
                        d.Stroke("M20 33 Q48 22 80 37 M23 49 Q50 39 76 52 M27 64 Q50 56 70 67", line, 7);
                        Charm(73, 74, 42, -18);
                        break;
                    case "notion":
                        Shape("M8 16 L72 9 L91 22 V84 L25 91 L8 76Z", milk);
                        d.Path("M25 29 L91 22 V84 L25 91Z", White, line, pen);
                        d.Stroke("M40 77 V41 L76 73 V37 M34 42 L42 41 M72 37 L81 36", line, 7);
                        Charm(25, 23, 42, -16);
                        break;
                    case "happ":
                        Card(7, 7, 86, 86, 23, Fade(Ink.Color("#473747"), line, 80));
                        d.Path("M38 18 H51 L43 42 H60 L67 18 H80 L61 82 H48 L56 55 H39 L31 82 H18Z", White);
                        Charm(73, 68, 40, -19);
                        break;
                    case "xampp":
                        Card(7, 7, 86, 86, 22, Fade(Apricot, Coral, 85));
                        d.Stroke("M34 34 L66 66 M66 34 L34 66", White, 10);
                        foreach (var x in new[] { 31, 69 }) foreach (var y in new[] { 31, 69 })
                            d.Oval(x, y, 10, 10, null, White, 7);
                        Charm(71, 23, 38, 17);
                        break;
                    case "codex":
                        Shape("M23 79 C-1 75 4 41 22 38 C27 5 76 3 81 39 C102 44 97 80 76 80Z", Fade(Sky, Violet, 65));
                        d.Stroke("M28 42 L42 54 L28 66 M51 65 H68", White, 6);
                        Charm(69, 25, 40, 20);
                        break;
                    case "chatgpt":
                        Disc(Fade(Lagoon, Sea, 75));
                        for (int i = 0; i < 6; i++)
                            d.At(50, 50, 1, i * 60, () => d.Stroke("M-12 0 V-16 C-12 -37 18 -38 21 -18 L11 -12", White, 5));
                        Charm(76, 76, 38, -18);
                        break;
                    case "obs":
                        Disc(Fade(Ink.Color("#514652"), line, 90));
                        for (int i = 0; i < 3; i++)
                            d.At(50, 50, 1, i * 120, () => d.Path("M0 0 C-35 -7 -16 -46 6 -33 C-12 -31 -7 -10 14 -14 Q11 -2 0 0Z", White));
                        Charm(74, 72, 39, -15);
                        break;
                    case "chrome":
                        Disc(candy);
                        // The three arms meet tangentially under the centre portrait.
                        d.Path("M50 28 H87 A43 43 0 0 1 50.5 93 L69 61 L50 50Z", Fade(Lemon, Highlight, 80));
                        d.Path("M69 61 L50.5 93 A43 43 0 0 1 12.5 29 L31 61 L50 50Z", Fade(Lagoon, Sky, 80));
                        d.Stroke("M12.5 29 L31 61 M50 28 H87 M69 61 L50.5 93", line, pen);
                        d.Oval(50, 50, 43, 43, null, line, pen);
                        d.Oval(50, 50, 22, 22, White, line, pen);
                        Mark(50, 50, 45, 0);
                        Gloss("M31 19 Q42 12 57 15");
                        break;
                    case "vscode":
                        Shape("M8 32 L20 23 L38 35 L69 8 L91 17 V83 L69 92 L38 65 L20 77 L8 68 L26 50Z",
                            Fade(Violet, Blue, 64));
                        d.Path("M8 68 L69 8 V34 L20 77Z", candy, line, pen);
                        d.Path("M69 8 L91 17 V83 L69 92Z", Fade(p.Soft, p.Dark, 76), line, pen);
                        d.Path("M50 50 L69 36 V64Z", White, line, pen);
                        Mark(68, 72, 53, 12);
                        break;
                    case "edge":
                        Shape("M8 44 C13 9 56 -4 80 20 C104 43 90 76 63 65 Q75 43 56 39 C20 36 42 91 85 69 C71 106 5 98 7 54Z",
                            Fade(Lagoon, Blue, 65));
                        d.Path("M8 45 C23 15 74 25 64 62 C57 69 44 61 47 53 Q51 46 41 45 C24 44 19 75 37 90 Q8 81 7 53Z",
                            Fade(p.Soft, p.Main, 76), line, pen);
                        Gloss("M31 21 Q48 10 66 18");
                        Charm(72, 27, 38, 21);
                        break;
                    case "firefox":
                        Shape("M12 27 L24 33 Q30 22 42 20 L39 33 Q55 37 54 48 C42 50 42 68 57 66 C76 64 74 40 62 30 Q51 21 55 6 C65 20 80 18 88 38 C106 81 53 111 22 82 Q1 64 12 27Z",
                            Fade(Lemon, Coral, 78));
                        d.Path("M11 35 C21 48 32 41 45 53 C26 65 61 93 86 69 C65 111 1 92 11 35Z", candy, line, pen);
                        Mark(48, 53, 50, -9);
                        break;
                    case "telegram":
                        Disc(Fade(Sky, p.Main, 76));
                        d.Path("M18 45 L76 23 Q83 21 81 29 L70 77 Q68 82 62 78 L45 65 L36 73 L35 57 L18 51 Q11 48 18 45Z",
                            White, line, pen);
                        d.Path("M35 57 L67 37 L45 65 L36 73Z", p.Soft, line, 2.8);
                        Charm(69, 72, 42, -16);
                        break;
                    case "discord":
                        Shape("M9 73 Q7 35 23 22 L37 17 L42 25 H58 L63 17 L77 22 Q93 35 91 73 L72 84 L64 75 Q50 79 36 75 L28 84Z",
                            Fade(Violet, p.Soft, 65));
                        d.Oval(35, 51, 7.5, 10, White, line, 3.4);
                        d.Oval(65, 51, 7.5, 10, White, line, 3.4);
                        if (classic)
                        {
                            d.Oval(50, 60, 4.5, 3, Highlight, line, 2.2);
                            if (detail) d.Stroke("M15 54 L21 55 M16 64 L22 62 M85 54 L79 55 M84 64 L78 62", line, 3);
                        }
                        Charm(67, 24, 42, 16);
                        break;
                    case "steam":
                        Disc(Fade(Wine, p.Dark, 54));
                        d.Path("M9 47 L34 57 L50 40 L62 50 L48 72 L36 80 L11 62Z", milk, line, 3);
                        d.Oval(38, 67, 11, 11, p.Main, White, 4);
                        d.Oval(64, 37, 19, 19, null, White, 6);
                        Mark(62, 36, 54);
                        break;
                    default:
                        DrawOffice(role);
                        break;
                }
            }

            void DrawOffice(string role)
            {
                Brush accent = role == "word" ? Blue : role == "excel" ? Lagoon : Coral;
                Card(26, 10, 64, 80, 8, Fade(p.Tint, accent, 80));
                if (role == "word")
                    d.Stroke("M44 29 H77 M44 41 H77 M44 53 H77", White, 5);
                else if (role == "excel")
                    d.Stroke("M61 13 V54 M28 33 H87 M28 51 H87", White, 4);
                else d.Path("M62 23 A17 17 0 1 0 79 40 H62Z", White);
                Card(7, 26, 48, 49, 8, Fade(p.Soft, p.Dark, 70));
                string letter = role == "word" ? "M14 39 L21 63 L31 42 L41 63 L48 39" :
                    role == "excel" ? "M21 39 L41 63 M41 39 L21 63" :
                    "M24 64 V38 H35 C49 38 49 54 35 54 H24";
                d.Stroke(letter, White, 6);
                Mark(72, 70, 47, 10);
            }
        }
    }
}
