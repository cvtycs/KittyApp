using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal static partial class IconArt
    {
        sealed partial class Painter
        {
            // Keep each silhouette legible without the corner ornament at taskbar sizes.
            bool DrawAdditionalApp(string role)
            {
                if (!(p.Art is VesperArt)) return DrawAdditionalApp(role, false);
                // Frameless marks use the space normally occupied by a tile.
                bool drawn = false;
                d.At(50, 50, 1.18, 0, () => d.At(-50, -50, 1, 0, () => drawn = DrawAdditionalApp(role, true)));
                return drawn;
            }

            bool DrawAdditionalApp(string role, bool vesper)
            {
                bool mono = p.Art is MonoArt;
                void Tile(bool round = false)
                {
                    if (vesper) return;
                    if (mono)
                        d.Dc.DrawRoundedRectangle(line, new Pen(White, detail ? 2.5 : 3.8),
                            new Rect(5, 5, 90, 90), 22, 22);
                    else if (p.Art is PixelArt)
                        Shape("M15 7 H85 V15 H93 V85 H85 V93 H15 V85 H7 V15 H15Z", line);
                    else if (round && !p.Art.Angular) Disc(Fade(p.Dark, line, 75));
                    else Card(7, 7, 86, 86, 21, Fade(p.Dark, line, 75));
                }
                var silver = vesper ? VesperArt.Satin : mono ? White : p.Mist;
                var accent = vesper ? VesperArt.Pewter : mono ? White : p.Soft;
                void Inlay(string path, Brush fill) => d.Path(path, fill, vesper ? line : null, 1.3);
                void Stroke(string path, double width = 6)
                {
                    if (!vesper) { d.Stroke(path, silver, tiny ? width + 1 : width); return; }
                    double weight = detail ? width * .76 : width;
                    d.Stroke(path, line, weight + 2.4);
                    d.Stroke(path, silver, weight);
                }
                void Dot(double x, double y, double r = 5) => d.Oval(x, y, r, r, silver);
                switch (role)
                {
                    case "epic":
                        Tile();
                        Inlay("M25 21 H75 V65 L50 81 L25 65Z", silver);
                        d.Path("M37 31 H64 V39 H46 V46 H61 V53 H46 V60 H64 L50 69 L37 61Z", line);
                        break;
                    case "riot":
                        Tile();
                        Inlay("M17 37 L64 21 L80 25 L77 65 H68 L65 37 L62 39 L63 63 H54 L50 42 L47 43 L49 62 H40 L35 47 L32 48 L35 61 H26Z M40 67 L77 70 V79Z", silver);
                        break;
                    case "valorant":
                        Tile();
                        Inlay("M18 23 L62 74 H41 L18 47Z M82 23 V47 L70 61 H49Z", silver);
                        break;
                    case "dota":
                        Tile();
                        Inlay("M20 24 L76 21 L79 76 L24 79Z M20 24 L34 25 L78 65 L79 76 L67 76 L21 36Z M55 33 L68 30 L66 44Z M34 53 L46 66 L32 68Z", silver);
                        break;
                    case "roblox":
                        Tile();
                        d.At(50, 50, 1, 15, () => d.Path("M-25 -25 H25 V25 H-25Z M-7 -7 H7 V7 H-7Z", silver));
                        break;
                    case "genshin":
                        Tile(true);
                        Inlay("M21 32 L38 43 L50 19 L62 43 L79 32 L70 61 Q50 55 30 61Z", silver);
                        Stroke("M33 70 Q50 65 67 70", 5);
                        d.Path("M50 38 L55 47 L50 55 L45 47Z", line);
                        break;
                    case "ubisoft":
                        Tile(true);
                        Stroke("M65 23 C39 13 14 36 24 61 C35 90 81 79 78 47 C75 23 38 20 34 48 C31 66 58 74 65 55 C70 40 47 34 46 50 Q46 57 53 54", 5.2);
                        break;
                    case "faceit":
                        Tile();
                        Inlay("M18 53 L62 43 L79 22 V75Z", silver);
                        break;
                    case "exitlag":
                        Tile();
                        Inlay("M23 27 H45 L78 72 H56Z M56 27 H78 L60 48 L50 35Z M40 51 L50 64 L44 72 H22Z", silver);
                        break;
                    case "flydigi":
                        Tile();
                        Inlay("M39 32 H61 Q73 27 78 50 C88 83 73 79 62 64 H38 C27 79 12 83 22 50 Q27 27 39 32Z", silver);
                        d.Stroke("M29 48 H43 M36 41 V55", line, 5);
                        d.Oval(60, 51, 3.8, 3.8, line);
                        d.Oval(70, 44, 3.8, 3.8, line);
                        break;
                    case "nvidia":
                        Tile();
                        Stroke("M18 50 Q45 14 82 48 Q57 81 34 61 C20 47 47 27 62 47 Q68 57 52 60 L46 51", 5.8);
                        break;
                    case "nvidia-control":
                        Tile();
                        Stroke("M22 28 H78 V65 H22Z M39 75 H61", 5);
                        Inlay("M29 57 L38 46 L46 52 L59 36 L72 57Z", accent);
                        break;
                    case "rave":
                        Tile(true);
                        Stroke("M22 46 V55 M36 32 V66 M50 23 V77 M64 36 V63 M78 43 V57", 7);
                        break;
                    case "zoom":
                        Tile(true);
                        Inlay("M21 34 H50 Q58 34 58 42 V66 H30 Q21 66 21 57Z M64 44 L78 34 V66 L64 56Z", silver);
                        break;
                    case "git":
                        Tile();
                        Inlay("M50 17 L83 50 L50 83 L17 50Z", silver);
                        d.Stroke("M36 31 L61 56 M46 41 V64", line, 5);
                        d.Oval(46, 41, 5.5, 5.5, line);
                        d.Oval(61, 56, 5.5, 5.5, line);
                        d.Oval(46, 64, 5.5, 5.5, line);
                        break;
                    case "python":
                        Tile();
                        for (int i = 0; i < 2; i++)
                            d.At(50, 50, 1, i * 180, () => {
                                d.Path("M-15 -18 V-23 Q-15 -30 -5 -30 H6 Q15 -30 15 -21 V-11 Q15 -3 6 -3 H-6 Q-21 -3 -21 14 Q-30 14 -30 0 Q-30 -14 -21 -14 H0 V-18Z", i == 0 ? silver : accent);
                                d.Oval(-7, -23, 3, 3, line);
                            });
                        break;
                    case "visualstudio":
                        Tile();
                        Inlay("M20 36 L30 32 L43 44 L65 21 L79 26 V74 L65 79 L43 56 L30 68 L20 64Z M29 42 V58 L37 50Z M50 50 L65 62 V38Z", silver);
                        break;
                    case "winrar":
                        Tile();
                        for (int i = 0; i < 3; i++)
                            d.Dc.DrawRoundedRectangle(i == 1 ? accent : silver, null, new Rect(22, 24 + i * 19, 56, 14), 4, 4);
                        d.Path("M40 23 H58 V77 H40Z", line);
                        Stroke("M48 26 V74", 5);
                        Inlay("M40 42 H58 V58 H40Z M45 47 H53 V53 H45Z", silver);
                        break;
                    case "netbird":
                        Tile(true);
                        Stroke("M24 39 L50 22 L76 39 V62 L50 78 L24 62Z M24 39 L50 54 L76 39 M50 54 V78", 4);
                        Dot(24, 39); Dot(76, 39); Dot(50, 54); Dot(50, 78);
                        break;
                    default: return false;
                }
                if (!mono && !vesper && detail) Charm(78, 20, 32, 12);
                return true;
            }
        }
    }
}
