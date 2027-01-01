using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    // Keep icon identifiers independent of localized Explorer names and paths.
    internal static partial class IconArt
    {
        static readonly (string Key, Phrase Name)[] Catalog = {
            ("pc",Strings.ThisPC), ("recycle",Strings.EmptyBin), ("recycle-full",Strings.FullBin),
            ("user",Strings.User), ("network",Strings.Network), ("control",Strings.ControlPanel),
            ("explorer",Strings.Explorer), ("folder",Strings.Folder), ("documents",Strings.Documents),
            ("downloads",Strings.Downloads), ("pictures",Strings.Pictures), ("music",Strings.Music),
            ("videos",Strings.Videos), ("desktop",Strings.Desktop), ("settings",Strings.WindowsSettings),
            ("windows","Windows"), ("chrome","Chrome"), ("edge","Edge"), ("vscode","VS Code"),
            ("firefox","Firefox"), ("telegram","Telegram"), ("discord","Discord"),
            ("steam","Steam"), ("terminal",Strings.Terminal), ("notepad",Strings.Notepad),
            ("paint","Paint"), ("calculator",Strings.Calculator), ("mail",Strings.Mail),
            ("word","Word"), ("excel","Excel"), ("powerpoint","PowerPoint"), ("store","Microsoft Store"),
            ("clock",Strings.Clock), ("spotify","Spotify"), ("notion","Notion"), ("happ","Happ"),
            ("xampp","XAMPP"), ("codex","Codex"), ("obs","OBS Studio"), ("chatgpt","ChatGPT"), ("app",Strings.Apps),
            ("epic","Epic Games Launcher"), ("riot","Riot Client"), ("valorant","VALORANT"), ("dota","Dota 2"),
            ("roblox","Roblox"), ("genshin","Genshin Impact"), ("ubisoft","Ubisoft Connect"), ("faceit","FACEIT AC"),
            ("exitlag","ExitLag"), ("flydigi","Flydigi Space Station"), ("nvidia","NVIDIA App"),
            ("nvidia-control",new Phrase("Панель управления NVIDIA","NVIDIA Control Panel")),
            ("rave","Rave"), ("zoom","Zoom Workplace"), ("git","Git"), ("python","Python"),
            ("visualstudio","Visual Studio"), ("winrar","WinRAR"), ("netbird","NetBird")
        };
        public static readonly string[] Roles = Catalog.Select(pair => pair.Key).ToArray();
        public static string Label(string role) => role == "hub" ? "KittyApp" :
            Catalog.FirstOrDefault(pair => pair.Key == role).Name.Text ?? role;

        // Small sizes use bolder strokes and simplified emblems.
        public static DrawingImage Preview(string role, Palette p, int size) =>
            Picture(p, 100, 100, ink => new Painter(ink, size).Draw(role), size <= 32);

        internal static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
        public static byte[] FileBytes(string role, Palette p)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write((ushort)0);
                w.Write((ushort)1); // ICONDIR, not a cursor
                w.Write((ushort)Sizes.Length);
                int offset = 6 + 16 * Sizes.Length;
                foreach (int side in Sizes)
                {
                    var dib = CursorFiles.Bitmap(Preview(role, p, side), side);
                    byte dimension = (byte)(side == 256 ? 0 : side);
                    w.Write(dimension); w.Write(dimension); w.Write((ushort)0);
                    w.Write((ushort)1); w.Write((ushort)32);
                    w.Write(dib.Length); w.Write(offset);
                    long next = stream.Position;
                    stream.Position = offset;
                    w.Write(dib);
                    offset += dib.Length;
                    stream.Position = next;
                }
                return stream.ToArray();
            }
        }

        public static Dictionary<string, byte[]> Pack(Palette p) =>
            Roles.ToDictionary(role => role, role => FileBytes(role, p));

        public static void WritePack(ZipArchive zip, string folder, Dictionary<string, byte[]> icons)
        {
            foreach (var item in icons)
                using (var output = zip.CreateEntry(folder + item.Key + ".ico").Open())
                    output.Write(item.Value, 0, item.Value.Length);
        }

        sealed partial class Painter
        {
            static class Pastel
            {
                internal static readonly Brush Lemon = Ink.Color("#FFF3A6"), Apricot = Ink.Color("#FFAF4C"),
                    Lagoon = Ink.Color("#54D8C0"), Sea = Ink.Color("#2B93B6"),
                    Sky = Ink.Color("#83CCFF"), Blue = Ink.Color("#4D83EF"),
                    Violet = Ink.Color("#A487EC"), Wine = Ink.Color("#58394F"),
                    Cream = Ink.Color("#FFFAE3"), Coral = Ink.Color("#FF7567");
            }
            Brush Lemon => classic ? Pastel.Lemon : p.Tint;
            Brush Apricot => classic ? Pastel.Apricot : p.Dark;
            Brush Lagoon => classic ? Pastel.Lagoon : p.Soft;
            Brush Sea => classic ? Pastel.Sea : p.Dark;
            Brush Sky => classic ? Pastel.Sky : p.Tint;
            Brush Blue => classic ? Pastel.Blue : p.Dark;
            Brush Violet => classic ? Pastel.Violet : p.Main;
            Brush Wine => classic ? Pastel.Wine : p.Dark;
            Brush Cream => classic ? Pastel.Cream : p.Mist;
            Brush Coral => classic ? Pastel.Coral : p.Accent;
            Brush Highlight => classic ? Gold : p.Accent;
            readonly Ink d;
            readonly Palette p;
            readonly Brush line, candy, milk;
            readonly double pen;
            readonly int size;
            string iconRole;
            bool classic => p.Art is HelloKittyArt;
            bool tiny => size <= 24;
            bool detail => size >= 40;
            public Painter(Ink ink, int side)
            {
                d = ink; p = d.P; size = side;
                pen = tiny ? 5 : 3.9;
                line = d.Line;
                candy = p.Art.Enamel(p);
                milk = p.Art.Porcelain(p);
            }

            void Shape(string shape, Brush fill)
            {
                d.Stroke(shape, White, pen + 3.4);
                d.Path(shape, fill, line, pen);
            }
            void Card(double x, double y, double w, double h, double r, Brush fill, bool rim = true)
            {
                if (p.Art.Angular)
                {
                    double cut = Math.Min(Math.Min(w, h) * .28, r);
                    var path = FormattableString.Invariant($"M{x+cut} {y} H{x+w} V{y+h-cut} L{x+w-cut} {y+h} H{x} V{y+cut}Z");
                    if (rim) Shape(path, fill);
                    else d.Path(path, fill, line, pen);
                    return;
                }
                var rect = new Rect(x, y, w, h);
                if (rim) d.Dc.DrawRoundedRectangle(null, new Pen(White, pen + 3.4), rect, r, r);
                d.Dc.DrawRoundedRectangle(fill, new Pen(line, pen), rect, r, r);
            }
            void Disc(Brush fill)
            {
                d.Oval(50, 50, 43, 43, White, White, pen + 3.4);
                d.Oval(50, 50, 43, 43, fill, line, pen);
            }
            void Gloss(string path)
            {
                if (detail) d.Stroke(path, White, 3.2);
            }
            void Charm(double x, double y, double width, double tilt = 12)
            {
                if (classic) d.Bow(x, y, width, tilt, !detail, tiny ? 10 : 6.5);
                else p.Art.Charm(d, x, y, width * .89, p.Art.Angular ? 0 : tilt);
            }
            void Mark(double x, double y, double width, double tilt = -4)
            {
                if (tiny && width < 54) Charm(x, y, width, tilt);
                else if (classic) d.Kitty(x, y, width, tilt, size * width < 5400);
                else d.At(x, y, width * .0084, p.Art.Angular ? 0 : tilt,
                    () => p.Art.IconMark(d, iconRole, size * width >= 3200));
            }
            void DrawHub()
            {
                if (!classic)
                {
                    Card(6, 6, 88, 88, 24, Fade(p.Dark, line, 75));
                    Mark(50, 50, 88);
                    return;
                }
                Card(6, 6, 88, 88, 25, Fade(p.Tint, p.Main, 70));
                Gloss("M14 30 Q15 14 32 14 H45");
                if (tiny) { Mark(50, 49, 96); return; }
                Mark(50, 44, 87);
                d.Oval(28, 75, 9, 8, White, line, 3.6);
                d.Oval(72, 75, 9, 8, White, line, 3.6);
                d.Heart(50, 79, 24, 0, Gold, line, 4.5);
            }
            void DrawMonitor(bool desktop)
            {
                Shape("M42 67 H58 L61 82 H71 Q77 82 77 89 H23 Q23 82 29 82 H39Z", candy);
                Card(6, 12, 88, 62, 10, milk);
                Card(13, 19, 74, 46, 5, desktop ? Fade(Sky, classic ? p.Soft : p.Dark, 70) : candy, false);
                if (desktop)
                {
                    d.Path("M16 58 L37 36 L58 58 L70 45 L84 62 H16Z", Fade(White, p.Mist, 90));
                    d.Oval(64, 32, 7, 7, Lemon);
                    Charm(76, 64, 37, -14);
                }
                else
                {
                    Gloss("M21 27 H29 M71 56 H79");
                    Mark(50, 42, 55);
                }
            }
            void DrawRecycle(bool full)
            {
                Shape("M15 27 H85 L76 84 Q75 92 65 92 H35 Q25 92 24 84Z", full ? candy : milk);
                d.Oval(50, 27, 35, 10, p.Dark, line, pen);
                d.Oval(50, 27, 27, 6, full ? p.Soft : p.Main);
                if (full)
                {
                    Shape("M25 29 L16 15 L26 8 L36 12 L42 7 L58 24 L55 34Z", Cream);
                    Shape("M44 33 L51 12 L60 14 L68 6 L81 16 L72 30 Q58 35 44 33Z", White);
                    if (detail) d.Stroke("M29 17 L37 24 M63 21 L59 27", p.Main, 3.4);
                }
                Gloss("M26 41 L30 74");
                Mark(50, 63, 48, 4);
            }
            void DrawFolder(bool explorer)
            {
                if (!classic)
                {
                    Shape("M7 79 V24 Q7 15 16 15 H38 L47 24 H82 Q91 24 91 33 V78Z", p.Dark);
                    Card(13, 30, 71, 34, 5, p.Mist, false);
                    Shape(p.Art.Angular ? "M6 38 H37 L45 44 H94 L90 77 L80 87 H11Z" :
                        "M7 45 Q7 38 14 38 H36 L46 43 H88 Q95 43 94 51 L90 79 Q89 87 81 87 H18 Q10 87 10 80Z",
                        explorer ? milk : candy);
                    Gloss("M16 46 H32");
                    if (explorer)
                    {
                        d.Path("M10 72 H90 L89 81 Q88 87 81 87 H18 Q11 87 10 80Z", candy, line, pen);
                        d.Stroke("M20 79 H34", line, 4);
                        Mark(63, 54, 64, 5);
                    }
                    else Mark(50, 62, 51);
                    return;
                }
                Shape("M7 79 V24 Q7 15 16 15 H38 L47 24 H82 Q91 24 91 33 V78Z",
                    explorer ? Gold : p.Main);
                Card(14, 30, 70, 32, 6, Cream, false);
                if (explorer) Mark(57, 27, 55, 6);
                Shape("M7 45 Q7 39 13 39 H38 L48 46 H88 Q95 46 94 54 L90 79 Q89 87 81 87 H18 Q10 87 10 80Z",
                    explorer ? Fade(Lemon, Apricot, 80) : candy);
                Gloss("M16 47 H34");
                if (explorer)
                {
                    d.Path("M28 66 Q28 61 33 61 H67 Q72 61 72 66 V87 H28Z", candy, line, pen);
                    d.Stroke("M42 72 H58", line, 4);
                    d.Oval(40, 48, 6, 5, White, line, 3);
                    d.Oval(76, 49, 6, 5, White, line, 3);
                }
                else Mark(51, 65, 50);
            }
            void DrawDocument()
            {
                Shape("M16 17 Q16 8 25 8 H59 L84 33 V83 Q84 92 75 92 H25 Q16 92 16 83Z", milk);
                d.Path("M59 8 V26 Q59 33 66 33 H84Z", candy, line, pen);
                d.Stroke("M29 26 H46 M29 38 H52", p.Dark, tiny ? 6 : 4.5);
                Mark(50, 65, 56);
            }
            void DrawNetwork()
            {
                Disc(Fade(p.Tint, p.Main, 68));
                d.Oval(50, 50, 22, 43, null, line, pen);
                d.Stroke("M11 33 Q50 43 89 33 M11 67 Q50 57 89 67 M50 7 V93", line, pen);
                Mark(64, 70, 65, 8);
            }
        }
    }
}
