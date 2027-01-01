using System;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal static partial class IconArt
    {
        sealed partial class Painter
        {
            public void Draw(string role)
            {
                iconRole = role;
                if (DrawAdditionalApp(role)) return;
                if (p.Art.DrawIcon(d, role, detail)) return;
                switch (role)
                {
                    case "hub": DrawHub(); break;
                    case "store":
                        d.Stroke("M31 35 V24 C31 2 69 2 69 24 V35", line, 10);
                        d.Stroke("M31 35 V24 C31 2 69 2 69 24 V35", candy, 4);
                        Shape("M15 27 H85 L91 81 Q92 92 81 92 H19 Q8 92 9 81Z", candy);
                        d.Oval(31, 35, 3.4, 3.4, line);
                        d.Oval(69, 35, 3.4, 3.4, line);
                        Mark(50, 63, 63, -5);
                        break;
                    case "pc": DrawMonitor(false); break;
                    case "desktop": DrawMonitor(true); break;
                    case "network": DrawNetwork(); break;
                    case "recycle": DrawRecycle(false); break;
                    case "recycle-full": DrawRecycle(true); break;
                    case "explorer": DrawFolder(true); break;
                    case "folder": DrawFolder(false); break;
                    case "documents": DrawDocument(); break;
                    case "user":
                        Shape("M15 83 Q20 49 50 49 Q80 49 85 83 Q86 91 77 91 H23 Q14 91 15 83Z", candy);
                        if (classic) d.Heart(50, 77, 17, -6, White, null);
                        else Charm(50, 79, 24, 0);
                        Mark(50, 37, 86);
                        break;
                    case "downloads":
                        Shape("M13 57 H87 Q93 57 93 64 V80 Q93 89 84 89 H16 Q7 89 7 80 V64 Q7 57 13 57Z", milk);
                        Shape("M38 9 H62 V39 H81 L50 73 L19 39 H38Z", candy);
                        d.Oval(79, 76, 4, 4, p.Dark);
                        Charm(56, 20, 42, -12);
                        break;
                    case "pictures":
                        d.At(50, 50, 1, -8, () =>
                        {
                            Card(-38, -39, 76, 78, 7, milk);
                            Card(-30, -31, 60, 53, 4, Fade(p.Tint, p.Soft, 70), false);
                            d.Oval(14, -17, 7, 7, Highlight, line, 2.8);
                            d.Path("M-30 6 L-13 -13 L5 7 L14 -3 L30 14 V22 H-30Z", candy, line, pen);
                        });
                        Mark(71, 70, 50, 12);
                        break;
                    case "videos":
                        Card(10, 28, 80, 60, 10, candy);
                        Shape("M9 34 L6 24 Q5 19 10 18 L81 7 Q86 6 87 11 L89 21Z", Wine);
                        d.Path("M17 17 L27 15 L37 27 L27 29Z M40 13 L50 11 L60 23 L50 25Z M63 9 L73 8 L83 20 L73 22Z", White);
                        d.Stroke("M11 41 H89", line, pen);
                        d.Path("M40 52 Q40 49 44 51 L63 62 Q67 64 63 67 L44 78 Q40 80 40 77Z", White, line, pen);
                        Charm(75, 38, 35, 18);
                        break;
                    case "music":
                        Shape("M30 64 V28 Q30 22 36 21 L80 10 Q86 9 86 15 V66 C86 81 53 89 53 72 Q53 58 74 57 V34 L42 42 V77 C42 93 8 100 8 82 Q8 67 30 64Z", candy);
                        Gloss("M39 29 L77 19");
                        if (classic) d.Heart(15, 42, 16, -18, Highlight, line, 5);
                        else d.Sparkle(15, 42, 16, -10, p.Accent, line);
                        Charm(65, 53, 39, 20);
                        break;
                    case "control":
                        Card(7, 13, 86, 74, 12, milk);
                        d.Stroke("M20 33 H80 M20 51 H80 M20 69 H80", line, pen);
                        d.Oval(34, 33, 7, 7, Highlight, line, pen);
                        d.Oval(66, 51, 7, 7, p.Soft, line, pen);
                        Charm(40, 69, 37, -8);
                        break;
                    case "settings":
                        const string gear = "M42 6 H58 L61 16 L67 19 L77 14 L86 23 L81 33 L84 39 L94 42 V58 L84 61 L81 67 L86 77 L77 86 L67 81 L61 84 L58 94 H42 L39 84 L33 81 L23 86 L14 77 L19 67 L16 61 L6 58 V42 L16 39 L19 33 L14 23 L23 14 L33 19 L39 16Z";
                        Shape(gear, candy);
                        d.Oval(50, 51, 26, 26, milk, line, pen);
                        Mark(50, 51, 47);
                        break;
                    case "windows":
                        Card(8, 8, 38, 38, 6, candy);
                        Card(54, 8, 38, 38, 6, Fade(Lemon, Highlight, 68));
                        Card(8, 54, 38, 38, 6, Fade(Sky, Blue, 68));
                        Card(54, 54, 38, 38, 6, Fade(p.Soft, p.Dark, 68));
                        Mark(50, 50, 57);
                        break;
                    case "terminal":
                        Card(6, 14, 88, 72, 10, Fade(Wine, line, 75));
                        d.Path("M6 32 V24 Q6 14 16 14 H84 Q94 14 94 24 V32Z", candy, line, pen);
                        if (detail) for (int i = 0; i < 3; i++)
                            d.Oval(18 + i * 10, 23, 2.5, 2.5, White);
                        d.Stroke("M21 45 L36 58 L21 71 M44 71 H62", White, 6);
                        Charm(76, 34, 35, 13);
                        break;
                    case "notepad":
                        Card(15, 14, 70, 78, 9, milk);
                        d.Path("M15 33 V23 Q15 14 24 14 H76 Q85 14 85 23 V33Z", candy, line, pen);
                        d.Stroke("M31 8 V21 M50 8 V21 M69 8 V21", line, 6);
                        d.Stroke("M29 47 H70 M29 59 H56 M29 71 H48", p.Dark, 4);
                        Mark(70, 73, 51, 11);
                        break;
                    case "paint":
                        Shape("M8 52 C7 24 29 8 51 9 C76 9 94 29 93 49 C92 61 86 67 75 66 C59 64 55 68 60 79 C63 87 55 95 39 90 C21 85 9 71 8 52Z", milk);
                        d.Oval(26, 61, 8, 8, Violet, line, 3.2);
                        d.Oval(27, 38, 8, 8, Lagoon, line, 3.2);
                        d.Oval(46, 26, 8, 8, Highlight, line, 3.2);
                        d.Oval(68, 32, 8, 8, p.Main, line, 3.2);
                        Mark(60, 63, 53, -11);
                        break;
                    case "calculator":
                        Card(16, 7, 68, 86, 10, candy);
                        Card(25, 16, 50, 22, 4, milk, false);
                        for (int i = 0; i < 9; i++)
                            d.Oval(32 + i % 3 * 18, 50 + i / 3 * 15, 5, 5, i % 3 == 2 ? Highlight : White, line, 2.5);
                        Charm(72, 24, 39, 17);
                        break;
                    case "mail":
                        Card(7, 20, 86, 63, 10, candy);
                        d.Stroke("M12 79 L47 49 H53 L88 79", line, pen);
                        d.Path("M7 30 Q7 20 17 20 H83 Q93 20 93 30 L55 58 Q50 62 45 58Z", milk, line, pen);
                        Mark(50, 52, 48, 0);
                        break;
                    case "chrome": case "vscode": case "edge": case "firefox":
                    case "telegram": case "discord": case "steam": case "word":
                    case "excel": case "powerpoint": case "clock": case "notion": case "spotify":
                    case "happ": case "xampp": case "codex": case "obs": case "chatgpt":
                        DrawApp(role);
                        break;
                    default:
                        Card(8, 12, 84, 76, 14, candy);
                        d.Stroke("M9 31 H91", line, pen);
                        if (detail) for (int i = 0; i < 3; i++)
                            d.Oval(20 + i * 10, 22, 2.6, 2.6, White);
                        Mark(50, 59, 66);
                        break;
                }
            }
        }
    }
}
