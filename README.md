<h1 align="center">
  <img src="docs/kittyapp.png" width="84" alt=""><br>
  KittyApp
</h1>

<p align="center">
  Customize Windows with cursor sets, icons, and desktop themes.<br>
  <a href="https://github.com/cvtycs/KittyApp/releases/latest/download/KittyApp.exe"><strong>Download KittyApp for Windows</strong></a> ·
  <a href="https://github.com/cvtycs/KittyApp/releases">Release notes</a> ·
  <a href="README.ru.md">На русском</a>
</p>

![KittyApp catalog with the Hello Kitty collection and direct links to cursors, icons, and theme settings](docs/screenshots/catalog.png)

KittyApp opens in the catalog. Pick a collection, try a cursor, or choose exactly which parts of your desktop to change. **Hello Kitty** is the first collection, with **17 cursors, 41 icons, and six colors**. You can apply each set separately and restore your original settings later.

## Window appearance in the preview build

Run [`./preview.ps1`](preview.ps1) in PowerShell from the project directory, then open `artifacts\preview\KittyAppPreview.exe`. The preview uses its own profile in `%LOCALAPPDATA%\KittyAppPreview`. Installation, updates, and applying changes to Windows are disabled.

Click the palette in the title bar or press **Ctrl+,**. Changes appear immediately and save automatically.

- **Стиль** offers eight themes, a custom accent color, and controls for panel transparency and blur.
- **Фон** starts without a background image. Select a PNG, JPG, or BMP up to 16 MB and 32 megapixels, drag it into the window, or press **Ctrl+V** in the appearance panel. **Убрать** deletes only the copy in the preview profile.
- **Эффекты** lets you choose transitions, pendants, stars, or snow and turn animations off.

## Get started

1. Run [KittyApp.exe](https://github.com/cvtycs/KittyApp/releases/latest/download/KittyApp.exe) from your regular Windows account. Choose **Установить и открыть** to install it for your account and add shortcuts to the desktop and Start menu.
2. Open **Каталог**, press **Ctrl+F**, and try searching for `lilac` or `сирень`. Open the matching collection to see that color selected. Click the heart to save the collection to **Избранное**.
3. Pick one of the three options below the collection. You can browse colors and previews without changing Windows. For example, **Применить курсоры** applies the cursor set.

The screenshots show [KittyApp 0.5.8](https://github.com/cvtycs/KittyApp/releases/tag/v0.5.8). The interface is in Russian, so the guide uses the same labels as the app.

| Open | What you can do |
| --- | --- |
| [Курсоры · Cursors](docs/screenshots/colors.png) | Hover over a design to try it. Switch between light and dark backgrounds, then choose 32, 48, or 64 px in **Настройки**. |
| [Иконки · Icons](docs/screenshots/icons.png) | Click an icon to enlarge it. Select **Применить иконки** to review individual folders and shortcuts before confirming. |
| [Настроить тему · Customize theme](docs/screenshots/customize.png) | Combine cursors, desktop icons, folders, shortcuts, window decorations, and the taskbar. KittyApp remembers your choices after you apply the theme. |

<p align="center">
  <a href="docs/screenshots/colors.png"><img src="docs/screenshots/colors.png" width="49%" alt="Lilac cursor set on a dark background"></a>
  <a href="docs/screenshots/icons.png"><img src="docs/screenshots/icons.png" width="49%" alt="Icons for folders, Windows, and app shortcuts"></a>
</p>

**Want the files?** Download the [cursor pack (.cur)](https://github.com/cvtycs/KittyApp/releases/latest/download/Hello-Kitty.zip) or [icon pack (.ico)](https://github.com/cvtycs/KittyApp/releases/latest/download/Hello-Kitty-Icons.zip). Both ZIPs include all six colors. To export just one color, choose **Сохранить ZIP** in its gallery.

## Try a theme

For a matching cursor and folder set, open **Настроить тему**, click **Снять выбор**, then select **Курсоры** and **Папки**. Choose a color, press **Применить тему**, and review the folders you want to change.

![Eight theme options and a live preview of the taskbar in the selected color](docs/screenshots/customize.png)

- **Window companion.** Enable it for File Explorer, Windows Settings, or Microsoft Store. Click Hello Kitty to [open the companion menu](docs/screenshots/companion.png), move her to another corner, or hide her until you switch windows.
- **Taskbar.** Add lace to a horizontal taskbar and choose which pinned shortcuts to customize. The [extra icon overlays](docs/screenshots/surfaces.png) for Start and the taskbar are off by default. Windows may show its own icons while Start is open.
- **Ordinary folders.** The optional **Обычные папки для всего ПК** setting changes the default folder icon for every account. New folders use it too. Windows asks for confirmation. Folders with custom icons or thumbnails may still look different.

The companion runs at sign-in when you enable decorations. Applied cursor sets and regular icon changes work with the app closed.

<details>
<summary>Preview the six Hello Kitty colors</summary>

Strawberry, Cherry, Peach, Mint, Sky, and Lilac, from top to bottom.

![Taskbar trim in all six colors](docs/previews/taskbar.png)

[Full cursor sheet](docs/previews/cursors.png) · [Full icon sheet](docs/previews/icons.png)

</details>

## Restore your desktop

**Вернуть прежние** restores the section you are viewing. Use it in **Курсоры** or **Иконки** to restore just that set. In **Каталог** or **Темы**, it restores both and turns off decorations.

| If you want to… | Choose |
| --- | --- |
| Hide the companion and decorations only | **Настройки → Отключить помощника и убрать декор** |
| Restore the default folder icon for all accounts | Clear **Обычные папки для всего ПК** and apply again |
| Refresh an icon that still looks old | [Настройки → Обновить значки](docs/screenshots/settings.png), then reopen Start or File Explorer. Some changes appear after you sign out and back in. |
| Restore the desktop and reset KittyApp | [Настройки → Очистить данные](docs/screenshots/cleanup.png). This removes favorites, preferences, and local theme files. KittyApp stays installed. |

Keep `%LOCALAPPDATA%\BowCursor` while a theme is active. KittyApp stores the files Windows uses and your original settings there. To remove KittyApp, uninstall it from Windows Settings so it can restore your desktop first.

## Updates

Open **Обновления → Проверить сейчас** to check GitHub for a new version. Automatic updates are on by default. Windows Task Scheduler checks daily at 13:00 local time, even when the catalog is closed. You can turn this off under **Обновления**.

<details>
<summary>Build and test on Windows</summary>

Use a .NET SDK with WPF support and the .NET Framework 4.8 Developer Pack. Open PowerShell in the repository root and run the build script.

```powershell
.\build.ps1
```

The script runs the tests, refreshes the screenshots, and creates `KittyApp.exe`, `Hello-Kitty.zip`, and `Hello-Kitty-Icons.zip` in the repository root.

</details>

*KittyApp is an independent fan project and is not affiliated with Sanrio.*
