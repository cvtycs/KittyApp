using System;
using System.Windows.Media;

namespace BowCursor
{
    // Match shell identities, not arbitrary title substrings. Unknown apps
    // retain their native mark so two different programs never look identical.
    internal static class ShellIconMap
    {
        public static ImageSource Preview(string role, Palette p, int size) =>
            role == "hub" ? (ImageSource)Brand.Logo : IconArt.Preview(role, p, size);

        public static string Role(string id, string label = null)
        {
            string key = (id ?? "").Trim().ToLowerInvariant();
            if (key.StartsWith("appid:", StringComparison.Ordinal)) key = key.Substring(6).TrimStart();
            int slash = key.LastIndexOf('\\');
            if (slash >= 0) key = key.Substring(slash + 1);
            if (key.EndsWith(".exe", StringComparison.Ordinal)) key = key.Substring(0, key.Length - 4);
            int package = key.IndexOf('_');
            if (package > 0 && key.IndexOf('!', package) > 0) key = key.Substring(0, package);
            if (key.StartsWith("msedge.", StringComparison.Ordinal)) return "edge";
            if (key.StartsWith("chrome.", StringComparison.Ordinal)) return "chrome";
            if (key.StartsWith("visualstudio.", StringComparison.Ordinal) && key.Length == 21 &&
                uint.TryParse(key.Substring(13), System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out _)) return "visualstudio";
            const string python = "pythonsoftwarefoundation.python.";
            if (key.StartsWith(python, StringComparison.Ordinal) && Version.TryParse(key.Substring(python.Length), out _))
                return "python";
            string known = Match(key);
            if (known != null || string.IsNullOrEmpty(label)) return known;
            string name = label.Split('\n', '\r')[0].Trim().ToLowerInvariant();
            foreach (string suffix in new[] { ", pinned", " (pinned)", ", закреплено", " (закреплено)", ", закреплено в меню «пуск»" })
                if (name.EndsWith(suffix, StringComparison.Ordinal))
                    name = name.Substring(0, name.Length - suffix.Length);
            return Match(name);
        }

        static string Match(string value)
        {
            switch (value)
            {
                case "epicgameslauncher": case "epic games launcher": return "epic";
                case "riotclientservices": case "riot client": return "riot";
                case "valorant": case "valorant-win64-shipping": return "valorant";
                case "dota": case "dota 2": case "dota2": return "dota";
                case "roblox": case "com.roblox.player": case "robloxplayerbeta": case "roblox player":
                case "robloxcorporation.roblox": return "roblox";
                case "genshin impact": case "genshinimpact": return "genshin";
                case "ubisoftconnect": case "ubisoft connect": case "upc": return "ubisoft";
                case "faceit ac": case "faceitclient": case "faceit anti-cheat": return "faceit";
                case "exitlag": return "exitlag";
                case "flydigispacestation": case "flydigi space station": return "flydigi";
                case "com.nvidia.nvapp": case "nvidia app": case "nvidiaapp": return "nvidia";
                case "nvidiacorp.nvidiacontrolpanel": case "nvidia control panel":
                case "панель управления nvidia": case "nvcplui": return "nvidia-control";
                case "rave": case "io.rave.desktop": return "rave";
                case "zoom": case "zoom workplace": case "zoom.us.zoom video meetings": return "zoom";
                case "git": case "git gui": case "git-gui": case "git bash": case "git-bash": case "git cmd":
                case "git-cmd": return "git";
                case "python": case "pythonw": return "python";
                case "visual studio": case "visual studio 2019": case "visual studio 2022":
                case "visual studio 2026": case "devenv": return "visualstudio";
                case "winrar": case "winrar.exe": return "winrar";
                case "netbird": case "netbird-ui": return "netbird";
                case "calc": return "calculator";
                case "wt": case "cmd": case "pwsh": case "powershell": case "windows powershell": return "terminal";
                case "control": case "control panel": case "панель управления": return "control";
                case "discordptb": case "discordcanary": case "discord ptb": case "discord canary": return "discord";
                case "code - insiders": case "visual studio code - insiders": return "vscode";
                case "microsoft.windows.explorer": case "explorer": case "file explorer": case "проводник": return "explorer";
                case "systemsettings": case "windows.immersivecontrolpanel": case "settings": case "параметры": return "settings";
                case "microsoft.windowsstore": case "microsoft store": case "магазин microsoft": return "store";
                case "microsoft.windowscalculator": case "calculatorapp": case "calculator": case "калькулятор": return "calculator";
                case "microsoft.windowsalarms": case "clock": case "часы": case "windows clock": return "clock";
                case "microsoft.windowsnotepad": case "notepad": case "блокнот": return "notepad";
                case "microsoft.paint": case "mspaint": case "paint": return "paint";
                case "microsoft.windowsterminal": case "windowsterminal": case "windows terminal": case "terminal": case "терминал": return "terminal";
                case "microsoft.outlookforwindows": case "outlook": case "mail": case "почта": return "mail";
                case "chrome": case "google chrome": return "chrome";
                case "msedge": case "microsoft edge": case "microsoft.microsoftedge.stable": return "edge";
                case "microsoft.visualstudiocode": case "visual studio code": case "code": case "vs code": return "vscode";
                case "firefox": case "mozilla firefox": return "firefox";
                case "valve.steam.client": case "steam": return "steam";
                case "telegram.telegramdesktop": case "telegramdesktop": case "telegram": case "telegram desktop": return "telegram";
                case "com.squirrel.discord.discord": case "discord": return "discord";
                case "spotify": case "spotifyab.spotifymusic": case "spotify music": return "spotify";
                case "com.notion.app.desktop.notion": case "notion": return "notion";
                case "happ": return "happ";
                case "xampp-control": case "xampp control panel": return "xampp";
                case "openai.codex": case "codex": return "codex";
                case "obs64": case "obs studio": return "obs";
                case "openai.chatgpt-desktop": case "openai.chatgpt": case "chatgpt": return "chatgpt";
                case "microsoft.office.winword": case "word": case "winword": return "word";
                case "microsoft.office.excel": case "excel": return "excel";
                case "microsoft.office.powerpnt": case "powerpoint": case "powerpnt": return "powerpoint";
                case "kittyapp": return "hub";
                default: return null;
            }
        }
    }
}
