using System;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    // Geometry is in the same 64 x 64 coordinates as Role.Tip. No cursor
    // inherits its hot spot from the bounds of a decorative element.
    internal sealed class PointerArt
    {
        public readonly Ink D;
        readonly Palette p;
        readonly PackArt art;
        readonly Brush edge, fill, light;
        public PointerArt(Ink d)
        {
            D = d;
            p = d.P; art = p.Art;
            edge = d.Line; fill = art.Enamel(p); light = art.Porcelain(p);
        }

        public void Shape(string path, Brush color, double width = 3)
        {
            D.Stroke(path, White, width + 2.4);
            D.Path(path, color, edge, width);
        }

        public void StandardArrow()
        {
            Shape("M3 3 L6 49 L18 39 L27 58 L39 52 L30 34 L47 32 Z", fill);
            D.Path("M7 10 L9 42 L15 34 Z M9 10 L37 29 L19 26Z", White);
            D.Stroke("M20 33 L29 51", p.Dark, 2.5);
        }

        void Ring(double x, double y, double radius, Brush color)
        {
            D.Oval(x, y, radius, radius, White, White, 5);
            D.Oval(x, y, radius, radius, color, edge, 3);
        }

        public void Hourglass()
        {
            Shape("M14 9 H50 C50 23 38 26 36 32 C39 40 50 42 50 55 H14 C14 42 26 40 28 32 C26 26 14 23 14 9Z", light);
            D.Path("M19 16 H45 Q43 22 32 29 Q21 22 19 16 M17 54 Q21 47 32 42 Q44 47 47 54Z", p.Main);
            D.Oval(32, 35, 2, 3, p.Dark);
            Shape("M11 5 H53 V12 H11Z M11 52 H53 V59 H11Z", fill, 2.6);
            art.Charm(D, 45, 16, 25, 10);
        }

        void Resize(double angle, bool diagonal)
        {
            D.At(32, 32, diagonal ? 1.13 : 1, angle, () =>
            {
                Shape(art.Angular
                    ? "M0 -29 L-13 -16 V-10 L-4 -14 V14 L-13 10 V16 L0 29 L13 16 V10 L4 14 V-14 L13 -10 V-16Z"
                    : "M0 -29 L-13 -14 Q-14 -12 -11 -12 H-5 V12 H-11 Q-14 12 -13 14 L0 29 L13 14 Q14 12 11 12 H5 V-12 H11 Q14 -12 13 -14Z", fill, 2.8);
                D.Stroke("M-5 -16 L0 -22 M-5 16 L0 22", White, 2.1);
            });
            if (diagonal) art.Mark(D, 32, 32, 26, angle / 7);
            else art.Charm(D, 32, 32, 25, angle == 0 ? 0 : 12);
        }

        public void Paint(string role)
        {
            switch (role)
            {
                case "Arrow":
                    art.Arrow(this);
                    art.Mark(D, 44, 44, 35, 6);
                    break;
                case "Hand":
                    Shape("M14 31 V10 C14 2 26 2 26 10 V23 C27 16 37 17 37 24 C39 19 47 21 47 27 C51 22 57 25 57 31 V38 Q57 45 50 53 V58 H20 L19 53 Q16 50 8 38 C2 31 8 26 14 31Z", light);
                    D.Stroke("M26 21 V28 M37 23 V29 M47 26 V31 M14 31 L18 36", edge, 2.6);
                    Shape(art.Angular ? "M16 47 H37 L43 42 H55 L49 60 H21Z" : "M19 47 H51 Q54 47 54 51 V56 Q54 60 51 60 H19 Q16 60 16 56 V51 Q16 47 19 47Z", fill, 2.6);
                    art.Mark(D, 35, 46, 31, -6);
                    break;
                case "IBeam":
                    string text = art.Angular ? "M16 6 H26 L32 12 L38 6 H48 M32 12 V52 L26 58 H16 M32 52 L38 58 H48"
                        : "M17 7 Q32 7 32 14 V50 Q32 57 17 57 M47 7 Q32 7 32 14 M32 50 Q32 57 47 57";
                    D.Stroke(text, White, 9);
                    D.Stroke(text, edge, 6.5);
                    D.Stroke(text, p.Main, 2.5);
                    art.Charm(D, 44, 13, 23, 12);
                    break;
                case "Wait":
                    art.Wait(this);
                    break;
                case "Help":
                case "AppStarting":
                    art.Arrow(this);
                    Ring(44, 43, 16, light);
                    if (role == "Help")
                    {
                        D.Stroke("M38 38 C38 29 54 31 49 40 Q44 44 44 46", edge, 4.5);
                        D.Oval(44, 52, 2.6, 2.6, edge);
                    }
                    else
                    {
                        D.Oval(44, 43, 12, 12, null, p.Main, 3.2);
                        D.Stroke("M44 35 V43 L50 47", edge, 3.6);
                    }
                    art.Charm(D, 51, 26, 21, 12);
                    break;
                case "Crosshair":
                    D.Oval(32, 32, 17, 17, null, White, 8);
                    D.Oval(32, 32, 17, 17, null, edge, 6);
                    D.Oval(32, 32, 17, 17, null, p.Main, 2.6);
                    const string cross = "M32 5 V23 M32 41 V59 M5 32 H23 M41 32 H59";
                    D.Stroke(cross, White, 6.6);
                    D.Stroke(cross, edge, 3.8);
                    D.Oval(32, 32, 2.1, 2.1, edge, White, 1.2);
                    art.Charm(D, 51, 13, 20, 12);
                    break;
                case "NWPen":
                    Shape(art.Angular ? "M4 59 L13 35 L42 6 L57 7 L58 22 L29 51Z" :
                        "M4 59 L9 42 L43 8 Q50 1 57 8 Q64 15 57 22 L23 54Z", fill);
                    D.Path("M5 58 L10 41 L23 54Z", light, edge, 2.5);
                    D.Path("M4 59 L6 49 L14 56Z", edge);
                    D.Stroke("M16 41 L39 18", White, 3);
                    art.Mark(D, 47, 17, 28, 14);
                    break;
                case "No":
                    D.Oval(32, 32, 24, 24, p.Mist, White, 12);
                    D.Oval(32, 32, 24, 24, null, edge, 9);
                    D.Oval(32, 32, 24, 24, null, p.Main, 4.5);
                    D.Stroke("M15 15 L49 49", edge, 9);
                    D.Stroke("M15 15 L49 49", p.Main, 4);
                    art.Charm(D, 49, 15, 25, 16);
                    break;
                case "SizeAll":
                    Shape("M32 3 L43 15 H36 V28 H49 V21 L61 32 L49 43 V36 H36 V49 H43 L32 61 L21 49 H28 V36 H15 V43 L3 32 L15 21 V28 H28 V15 H21Z", fill, 2.8);
                    art.Charm(D, 32, 32, 23);
                    break;
                case "SizeNS": Resize(0, false); break;
                case "SizeWE": Resize(90, false); break;
                case "SizeNWSE": Resize(-45, true); break;
                case "SizeNESW": Resize(45, true); break;
                case "UpArrow":
                    Shape("M32 3 L56 30 H42 V56 H22 V30 H8Z", fill);
                    D.Stroke("M18 25 L32 10", White, 2.6);
                    art.Mark(D, 32, 44, 34, -6);
                    break;
                case "Pin":
                    Shape("M32 60 C28 56 9 40 9 26 A23 23 0 1 1 55 26 C55 40 36 56 32 60Z", fill);
                    art.Mark(D, 32, 25, 35);
                    break;
                case "Person":
                    Shape("M7 56 Q8 33 32 33 Q56 33 57 56 Q57 60 53 60 H11 Q7 60 7 56Z", fill);
                    D.At(32, 24, .46, 0, () => art.IconMark(D, "user", false));
                    art.Charm(D, 32, 52, 15);
                    break;
                default: throw new InvalidOperationException(role);
            }
        }
    }
}
