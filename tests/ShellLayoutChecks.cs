using System;
using System.Windows;
using System.Windows.Media;
using BowCursor;

static partial class Checks
{
    static void ShellLayoutTests()
    {
        string[] ids = { "Microsoft.Windows.Explorer", "Microsoft.VisualStudioCode", "Chrome", "Valve.Steam.Client",
            "com.notion.app.desktop.notion_test!Main", @"C:\Program Files\Spotify\Spotify.exe", @"{folder}\Happ\Happ.exe",
            "Telegram.TelegramDesktop", "com.squirrel.Discord.Discord", @"C:\Tools\xampp-control.exe",
            "MSEdge.UserData.Profile1", "OpenAI.Codex_test!App" };
        string[] roles = { "explorer", "vscode", "chrome", "steam", "notion", "spotify", "happ", "telegram",
            "discord", "xampp", "edge", "codex" };
        for (int i = 0; i < roles.Length; i++)
            Check(ShellIconMap.Role("Appid: " + ids[i]) == roles[i], "Taskbar identity " + roles[i]);
        Check(ShellIconMap.Role("StartButton", "Microsoft Store, pinned") == "store" &&
            ShellIconMap.Role("", "Калькулятор (закреплено)") == "calculator", "App labels with pin suffixes");
        Check(ShellIconMap.Role("unknown", "Chrome tutorial") == null, "No substring guessing");
        Check(ShellIconMap.Role("Microsoft.WindowsStore_8wekyb3d8bbwe!App") == "store" &&
            ShellIconMap.Role("", "Параметры") == "settings" && ShellIconMap.Role("", "Калькулятор") == "calculator" &&
            ShellIconMap.Role("", "Clock") == "clock", "Pinned app identities");
        Check(ShellTiles.FolderRole("Изображения") == "pictures" && ShellTiles.FolderRole("Downloads") == "downloads", "Home roles");
        foreach (double scale in new[] { 1, 1.25, 1.5, 2 })
        {
            var host = new Rect(-2200, 0, 2100, 1600);
            var pin = new Rect(-1900, 150, 96 * scale, 94 * scale);
            var box = ShellTiles.IconBounds(pin, host, scale, true, false);
            Check(pin.Contains(box) && box.Bottom < pin.Top + 54 * scale && box.Width == 36 * scale,
                "Preserve app labels on a secondary display");
            Check(ShellTiles.IconBounds(new Rect(-1600, 110, 260 * scale, 56 * scale), host, scale, true, false).IsEmpty,
                "Exclude recommended documents");
            Check(!ShellTiles.IconBounds(new Rect(-1600, 110, 310 * scale, 38 * scale), host, scale, true, false, true).IsEmpty,
                "Start All list row");
            Check(!ShellTiles.IconBounds(new Rect(-1600, 110, 260 * scale, 60 * scale), host, scale, false, false).IsEmpty,
                "Home quick access geometry");
            Check(ShellTiles.IconBounds(new Rect(-125, 150, 96 * scale, 94 * scale), host, scale, true, false).IsEmpty,
                "Exclude clipped tiles");
        }
        var preview = new DrawingVisual();
        using (var dc = preview.RenderOpen())
        {
            var p = Palette.All[0];
            dc.DrawRectangle(Ink.Color("#25252B"), null, new Rect(0,0,660,164));
            string[] pins = { "store", "settings", "calculator", "clock", "explorer", "folder" };
            for (int i = 0; i < pins.Length; i++)
                dc.DrawImage(ShellTiles.Picture(p,pins[i],48), new Rect(25+i*108,21,48,48));
            dc.DrawImage(TaskbarTrim.Preview(p,660,52,256,true), new Rect(0,112,660,52));
        }
        Png(preview,"artifacts/ShellPreview.png",660,164);
        Console.WriteLine("OK    Shell icon identity, pinned layout, Quick access, clipping and multi-monitor DPI.");
    }
}
