using System;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed partial class VesperArt
    {
        public override void Cursor(Role role, Ink d)
        {
            void Shell(string data, Brush fill = null, double t = 2.2)
            {
                d.Stroke(data, Void, t + 2);
                d.Path(data, fill ?? Gun, RimLight, t);
            }
            void BladeLine(string path, double t = 3.1)
            {
                d.Stroke(path, Void, t + 3.1); d.Stroke(path, RimLight, t);
            }
            void Crescent(double x, double y, double z)
            {
                d.At(x, y, z, 0, () =>
                {
                    const string curve = "M10 -23 C-31 -26 -23 30 17 13 C-15 51 -52 -20 10 -23Z";
                    d.Path(curve, Moon, Void, 2.2);
                    d.Stroke("M8 -22 C-24 -20 -21 29 15 15", White, 1.35);
                    d.Path("M8 -18 Q9 -4 23 -4 Q9 -2 8 13 Q7 -1 -6 -4 Q7 -5 8 -18Z", Blade, Void, 1.7);
                    d.Oval(19, -17, 2, 2, Pearl, Void, 1);
                });
            }
            void Head()
            {
                Shell("M0 -29 Q3 -20 12 -14 L4 -15 L0 -10 L-4 -15 L-12 -14 Q-3 -20 0 -29Z", Blade, 1.5);
                d.Path("M0 -25 L0 -12 L4 -16 L9 -15Z", Smoke);
            }
            switch (role.Key)
            {
                case "Arrow":
                case "Help":
                case "AppStarting":
                    // Hilt flares into the two barbs. Keep the arrowhead at (3,3).
                    Shell("M3 3 Q23 19 49 30 Q31 28 30 34 L38 46 L44 50 L41 56 L34 56 L33 49 L24 37 Q17 36 13 54 Q12 29 3 3Z");
                    d.Path("M5 6 Q17 22 25 32 L14 45 Q14 31 5 6Z", Blade);
                    d.Path("M5 6 Q22 22 41 28 L25 32Z", Char);
                    d.Stroke("M8 10 L25 32 L39 52", Steel, 1.3);
                    d.Stroke("M15 45 Q22 25 42 29", White, 1.35);
                    Jewel(d, 26, 32, 14); Jewel(d, 39, 52, 9);
                    if (role.Key == "AppStarting")
                    {
                        d.Oval(45, 45, 16, 16, Void, Pearl, 1.6);
                        Crescent(45, 45, .54);
                    }
                    if (role.Key == "Help")
                    {
                        d.Oval(45, 45, 16, 16, Void, Pearl, 1.6);
                        d.Stroke("M39 41 C38 32 53 33 51 41 Q51 43 45 47", Pearl, 3.8);
                        Jewel(d, 45, 53, 7);
                    }
                    break;
                case "Hand":
                    // A fitted glove and a narrow silver wrist clasp. Keep the fingertip at (20, 5).
                    Shell("M20 5 C23 4 25 6 25.6 10 L28 25 Q32 20 37 25 Q42 22 46 28 Q51 26 53 33 C55 39 52 46 49 51 L48 57 Q35 60 25 57 L23 52 Q18 47 15 42 L9 34 C7 31 10 28 14 29 Q18 30 20 35 L16.5 11 Q16 6 20 5Z");
                    d.Stroke("M28 25 L29.5 32 M37 25 L38 32 M46 28 L46 33", Pewter, 1.9);
                    d.Stroke("M19 11 L20 17", Steel, 1.15);
                    d.Stroke("M25 51 Q36 55 49 51", Steel, 1.4);
                    d.Path("M25 50 Q32 47 36.5 41 Q41 47 49 50 Q42 49 36.5 53 Q31 49 25 50Z", Niello, Pewter, 1.05);
                    Jewel(d, 36.5, 48, 13);
                    break;
                case "IBeam":
                    BladeLine("M32 9 V55", 3);
                    Shell("M19 5 Q28 5 32 11 Q36 5 45 5 Q42 10 34 14 L32 22 L30 14 Q22 10 19 5Z", Blade, 1.4);
                    d.At(64, 64, 1, 180, () => Shell("M19 5 Q28 5 32 11 Q36 5 45 5 Q42 10 34 14 L32 22 L30 14 Q22 10 19 5Z", Blade, 1.4));
                    Jewel(d, 32, 32, 13, true);
                    break;
                case "Wait": Crescent(33, 31, 1.1); break;
                case "Crosshair":
                    d.Oval(32, 32, 16, 16, null, Void, 4.6); d.Oval(32, 32, 16, 16, null, Pearl, 2.1);
                    for (int i = 0; i < 4; i++) d.At(32, 32, 1, i * 90, () => Shell("M0 -28 L3 -20 L0 -8 L-3 -20Z", Blade, 1.3));
                    d.Oval(32, 32, 2.7, 2.7, Pearl, Void, 1.5); break;
                case "NWPen":
                    Shell("M5 58 L14 34 L28 19 L24 31 Q36 7 59 5 Q57 26 42 33 L49 32 Q36 47 20 45Z");
                    d.Path("M9 55 Q25 31 53 12 Q31 31 24 43 L16 46Z M25 35 Q37 14 54 11 Q35 22 25 35Z", Blade);
                    d.Stroke("M19 45 L4 59 M35 35 L45 31", Pearl, 1.8);
                    Jewel(d, 18, 46, 10); break;
                case "No":
                    d.Oval(32, 32, 23, 23, null, Void, 7); d.Oval(32, 32, 23, 23, null, Blade, 3.6);
                    d.At(32, 32, 1, 45, () => Shell("M0 -28 L3 0 L0 28 L-3 0Z", Blade, 1.8));
                    Jewel(d, 15, 16, 10); Jewel(d, 49, 48, 10); break;
                case "SizeAll":
                    // A lighter move pointer with four finials, keeping clear space between the tips.
                    BladeLine("M32 11 V53 M11 32 H53", 2.4);
                    for (int i = 0; i < 4; i++) d.At(32, 32, 1, 90 * i, () =>
                    {
                        d.Path("M0 -29 Q2 -22 9 -16 Q4 -18 0 -16 Q-4 -18 -9 -16 Q-2 -22 0 -29Z", Pewter, Void, 2.1);
                        d.Path("M0 -28 Q2 -21 8 -17 L0 -19Z", Steel);
                        d.Stroke("M0 -17 V-8", Pewter, 2.1);
                        d.Stroke("M-3 -13 H3", Steel, 1.5);
                    });
                    d.Path("M32 24 L40 32 L32 40 L24 32Z", Void, Pewter, 1.8);
                    Gleam(d, 32, 32, 8);
                    break;
                case "SizeNS":
                case "SizeWE":
                case "SizeNWSE":
                case "SizeNESW":
                    double angle = role.Key == "SizeNS" ? 0 : role.Key == "SizeWE" ? 90 : role.Key == "SizeNWSE" ? -45 : 45;
                    d.At(32, 32, angle % 90 == 0 ? 1 : 1.2, angle, () =>
                    {
                        BladeLine("M0 -18 V18", 2.4);
                        for (int i = 0; i < 2; i++) d.At(0, 0, 1, 180 * i, Head);
                        Jewel(d, 0, 0, 15, true);
                    });
                    break;
                case "UpArrow":
                    Shell("M32 3 Q35 15 51 30 Q44 27 37 27 L36 45 Q36 53 40 56 L32 60 L24 56 Q28 53 28 45 L27 27 Q20 27 13 30 Q29 15 32 3Z");
                    d.Path("M32 7 V26 Q28 23 19 27 Q29 16 32 7Z", Pewter);
                    d.Stroke("M32 27 V46", Steel, 1.25);
                    d.Stroke("M27 32 H37", Pewter, 1.7);
                    Jewel(d, 32, 51, 13);
                    break;
                case "Pin":
                    Shell("M32 60 C28 53 11 40 11 25 A21 21 0 1 1 53 25 C53 40 36 53 32 60Z");
                    d.Oval(32, 25, 8, 8, Void, Pewter, 2); break;
                case "Person":
                    Shell("M6 57 Q11 36 32 36 Q53 36 58 57 Q32 51 6 57Z");
                    d.Oval(32, 19, 14, 14, Gun, Void, 5);
                    d.Oval(32, 19, 14, 14, Gun, RimLight, 2.4);
                    Jewel(d, 32, 47, 17); break;
                default: throw new InvalidOperationException(role.Key);
            }
        }
    }
}
