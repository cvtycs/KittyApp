using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class Role
    {
        public readonly string Key;
        readonly Phrase caption, description;
        public string Caption => caption.Text;
        public string Description => description.Text;
        public readonly Point Tip;
        public string FileName => Key + ".cur";

        Role(string key, Phrase caption, Phrase description, double x, double y)
        {
            Key = key; this.caption = caption; this.description = description; Tip = new Point(x, y);
        }

        // Windows stores this list positionally in the named pointer scheme.
        public static readonly Role[] All = {
            new Role("Arrow", Strings.Normal, Strings.NormalSelect, 3,3),
            new Role("Help", Strings.Help, Strings.HelpSelect, 3,3),
            new Role("AppStarting", Strings.BackgroundMode, Strings.Working,3,3),
            new Role("Wait", Strings.Wait, Strings.Busy,32,32),
            new Role("Crosshair", Strings.Precision, Strings.PrecisionSelect,32,32),
            new Role("IBeam", Strings.Text, Strings.TextSelect,32,32),
            new Role("NWPen", Strings.Pen, Strings.Handwriting,4,59),
            new Role("No", Strings.Unavailable, Strings.ActionUnavailable,32,32),
            new Role("SizeNS", Strings.Vertical, Strings.VerticalResize,32,32),
            new Role("SizeWE", Strings.Horizontal, Strings.HorizontalResize,32,32),
            new Role("SizeNWSE", Strings.DiagonalDown, Strings.DiagonalDownResize,32,32),
            new Role("SizeNESW", Strings.DiagonalUp, Strings.DiagonalUpResize,32,32),
            new Role("SizeAll", Strings.Move, Strings.MoveObject,32,32),
            new Role("UpArrow", Strings.Alternate, Strings.AlternateSelect,32,3),
            new Role("Hand", Strings.Link, Strings.LinkSelect,20,5),
            new Role("Pin", Strings.Location, Strings.LocationSelect,32,60),
            new Role("Person", Strings.Person, Strings.PersonSelect,32,32)
        };

        // Put frequently used pointers first in the UI only.
        public static readonly Role[] Gallery = new[] {
            "Arrow","Hand","IBeam","Wait","AppStarting","Help",
            "Crosshair","NWPen","No","SizeAll","Pin","Person",
            "SizeNS","SizeWE","SizeNWSE","SizeNESW","UpArrow"
        }.Select(key => All.Single(r => r.Key == key)).ToArray();

        public int HotX(int side) => Math.Min(side - 1, (int)(Tip.X * side / 64));
        public int HotY(int side) => Math.Min(side - 1, (int)(Tip.Y * side / 64));
        public DrawingImage Draw(Palette palette) => Picture(palette, 64, 64, d => palette.Owner.Draw(this, d), true);

        internal void PaintKitty(Ink d)
        {
            var p = d.P;
            var edge = d.Line;
            var fill = Fade(p.Soft, p.Main, 60);
            void Shape(string path, Brush color, double width = 3.2)
            {
                d.Stroke(path, White, width + 2.3);
                d.Path(path, color, edge, width);
            }
            void Arrow()
            {
                Shape("M3 3 L7 47 Q7 50 10 48 L19 39 L27 56 Q28 58 31 57 L38 54 Q40 53 39 51 L31 34 L45 33 Q48 33 46 30 Z", fill);
                d.Stroke("M8 13 L10.5 39 M10 13 L32 28", White, 2.4);
            }
            void Resize(double angle, bool diagonal)
            {
                d.At(32, 32, 1, angle, () =>
                {
                    Shape("M0 -29 L-13 -14 Q-14 -12 -11 -12 L-5 -12 L-5 12 L-12 12 Q-14 12 -13 14 L0 29 L13 14 Q14 12 12 12 L5 12 L5 -12 L11 -12 Q14 -12 13 -14 Z", fill, 3);
                    d.Stroke("M-5 -16 L0 -22 M-5 16 L0 22", White, 2.2);
                });
                if (diagonal)
                    d.Kitty(32, 32, 28, angle > 0 ? 8 : -8, true);
                else
                    d.Bow(32, 32, 27, angle == 0 ? -12 : 15, true, 8);
            }

            switch (Key)
            {
                case "Arrow":
                    Arrow();
                    d.Kitty(43, 44, 36, 9, true);
                    break;
                case "Hand":
                    Shape("M14 31 L14 11 Q14 4 20 4 Q26 4 26 11 L26 23 C27 16 37 17 37 24 C39 19 47 21 47 27 C51 22 57 25 57 31 L57 38 Q57 45 50 53 L49 58 L20 58 L19 53 Q16 50 8 38 C2 31 8 26 14 31Z", White);
                    d.Stroke("M26 21 V28 M37 23 V29 M47 26 V31 M14 31 L18 36", edge, 2.6);
                    d.Path("M19 48 L51 48 Q54 48 54 51 L54 58 Q54 61 51 61 L19 61 Q16 61 16 58 L16 51 Q16 48 19 48Z", fill, edge, 2.9);
                    d.Bow(35, 47, 30, 0, true, 7);
                    break;
                case "IBeam":
                    const string text = "M18 7 Q32 7 32 14 V50 Q32 57 18 57 M46 7 Q32 7 32 14 M32 50 Q32 57 46 57";
                    d.Stroke(text, White, 9);
                    d.Stroke(text, edge, 6.6);
                    d.Stroke(text, p.Main, 2.6);
                    d.Bow(41, 12, 28, 18, true, 7.8);
                    break;
                case "Wait":
                    Shape("M13 8 H51 C51 24 40 24 37 32 C40 40 51 41 51 55 L13 55 C13 41 23 40 27 32 C24 25 13 24 13 8Z", White);
                    d.Path("M19 16 H45 Q44 22 32 29 Q20 22 19 16 M17 53 Q20 47 32 42 Q44 47 47 53Z", p.Main);
                    d.Oval(32, 34, 2, 2.5, p.Main);
                    d.Path("M12 5 H52 Q59 9 52 13 H12 Q5 9 12 5 M12 52 H52 Q59 56 52 60 H12 Q5 56 12 52", fill, edge, 3.2);
                    d.Bow(47, 14, 28, 22, true, 7);
                    break;
                case "AppStarting":
                    Arrow();
                    d.Oval(44, 43, 17, 17, White, edge, 3);
                    d.Oval(44, 43, 13, 13, null, p.Soft, 3);
                    d.Stroke("M44 34 L44 43 L50 47", edge, 3.3);
                    d.Bow(48, 27, 25, 11, true, 7);
                    break;
                case "Help":
                    Arrow();
                    d.Oval(44, 43, 17, 17, White, edge, 3);
                    d.Stroke("M38 38 C38 29 54 31 49 40 Q44 44 44 46", p.Dark, 4.7);
                    d.Oval(44, 52, 2.6, 2.6, p.Dark);
                    d.Bow(49, 25, 24, 16, true, 7);
                    break;
                case "Crosshair":
                    d.Oval(32, 32, 17, 17, null, White, 8);
                    d.Oval(32, 32, 17, 17, null, edge, 6);
                    d.Oval(32, 32, 17, 17, null, p.Main, 2.5);
                    const string cross = "M32 5 V23 M32 41 V59 M5 32 H23 M41 32 H59";
                    d.Stroke(cross, White, 6); d.Stroke(cross, edge, 3.8);
                    d.Oval(32, 32, 2.1, 2.1, edge, White, 1);
                    d.Bow(48, 15, 24, 28, true, 7.5);
                    break;
                case "NWPen":
                    Shape("M4 59 L9 42 L43 8 Q50 1 57 8 Q64 15 57 22 L23 54Z", fill);
                    d.Path("M5 58 L9 42 L23 54Z", Color("#FFE7BC"), edge, 2.5);
                    d.Path("M4 59 L6 49 L14 56Z", edge);
                    d.Stroke("M16 42 L39 19", White, 3);
                    d.Kitty(46, 17, 28, 23, true);
                    break;
                case "No":
                    d.Oval(32, 32, 25, 25, p.Mist, White, 11);
                    d.Oval(32, 32, 25, 25, null, edge, 9);
                    d.Oval(32, 32, 25, 25, null, p.Main, 4);
                    d.Stroke("M15 15 L49 49", edge, 9);
                    d.Stroke("M15 15 L49 49", p.Main, 4);
                    d.Bow(49, 14, 26, 29, true, 8);
                    break;
                case "SizeAll":
                    Shape("M32 3 L43 15 H36 V28 H49 V21 L61 32 L49 43 V36 H36 V49 H43 L32 61 L21 49 H28 V36 H15 V43 L3 32 L15 21 V28 H28 V15 H21Z", fill, 2.8);
                    d.Bow(32, 32, 24, -14, true, 7.6);
                    break;
                case "SizeNS": Resize(0, false); break;
                case "SizeWE": Resize(90, false); break;
                case "SizeNWSE": Resize(-45, true); break;
                case "SizeNESW": Resize(45, true); break;
                case "UpArrow":
                    Shape("M32 3 L55 28 Q57 31 54 31 L41 31 L41 56 H23 V31 L10 31 Q7 31 9 28Z", fill);
                    d.Stroke("M18 25 L32 10", White, 2.5);
                    d.Kitty(35, 45, 36, -6, true);
                    break;
                case "Pin":
                    Shape("M32 60 C28 56 9 40 9 26 A23 23 0 1 1 55 26 C55 40 36 56 32 60Z", fill);
                    d.Kitty(32, 25, 36, -6, true);
                    break;
                case "Person":
                    Shape("M7 56 Q8 33 32 33 Q56 33 57 56 Q57 60 53 60 H11 Q7 60 7 56Z", fill);
                    d.Heart(32, 50, 12, 0, White, null);
                    d.Kitty(32, 23, 49, 0, true);
                    break;
                default: throw new InvalidOperationException(Key);
            }
        }
    }
}
