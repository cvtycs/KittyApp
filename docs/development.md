# Building KittyApp on Windows

Use a .NET SDK with WPF support and the .NET Framework 4.8 Developer Pack. From the repository root in PowerShell, run `.\build.ps1`. The script runs the tests, refreshes the screenshots, and creates `KittyApp.exe`, `KittyApp-Cursors.zip` and `KittyApp-Icons.zip`. The original `Hello-Kitty.zip` and `Hello-Kitty-Icons.zip` are still exported separately.

## Checking artwork

After building, run `.\tests\bin\Release\net48\Tests.exe --sheet kittyapp-v1` for one preview per palette in `artifacts`. Pass `--collection kittyapp-v1` to also open each cursor and icon in Windows at every exported size. The full build checks all collections and exercises search, favorites, preview, apply and restore in a disposable profile.

## Isolated preview

Run `.\preview.ps1` and open `artifacts\preview\KittyAppPreview.exe` to try UI changes. This build uses its own profile in `%LOCALAPPDATA%\KittyAppPreview`. It disables installation, updates, and changes to Windows. The regular build includes the same appearance controls.

The test runner prefers a secondary display. Set `$env:KITTYAPP_TEST_DISPLAY = '\\.\DISPLAY2'` in the test shell to require a specific secondary monitor. Run `.\tests\bin\Release\net48\Tests.exe --display` to verify its position using a hidden window. Use `--headless` for local checks that do not show windows. The full release build always includes the UI and sign-in scenarios.

## Release versions

The project version in `src/KittyApp.csproj` sets the release line. A push to `main` starts the GitHub release workflow. The first release on the 0.7 line displays **0.7**. Each subsequent push increments the last published patch.

To check the version calculation locally, run `.\.github\next-release.ps1 -LatestTag v0.7.0`. Keep the three-part tag in the GitHub download URL and `update.json`. Earlier clients require it to find and verify the EXE.

## Taskbar checks

Run `.\tests\bin\Release\net48\Tests.exe --taskbar` for compact buttons, icon alignment, partial layouts, DPI, fallback colors and slow shell responses. The color tests use a memory surface with known values.

Fullscreen detection checks each display separately. The companion checks which window occupies the taskbar and compares its visible bounds with that monitor. A second check catches a player with a separate control strip. These checks use window geometry only. The UI tests also exercise 300 focus and visibility combinations on two simulated displays, a display disconnect and a change of scale.

For a two-monitor release check, enable both the pattern and app icons. Play a video in full screen on one display and click the desktop, a window and Start on the other. The video should stay clear. Exit full screen and check that both parts return. Repeat with the displays reversed and with only the icons enabled.

With **Taskbar · Other apps** enabled, the companion draws an opaque center behind each recognized overlay. It samples one pixel from the side of each visible button to match the taskbar and its focus highlight. A worker reads the colors in a clipped row, excluding the pixels between sample points. Colors stay in memory and are discarded with the layer. Obscured buttons keep the last valid tone or fall back to the Windows light or dark setting. Native themed pins, unknown apps, indicators and exported icons are separate from this layer.

## Sign-in regression checks

After building, run `.\tests\bin\Release\net48\Tests.exe --login` to repeat the interrupted-apply and companion tests. The full build also exercises the taskbar window geometry and recovery controls. Tests use disposable profiles. They do not install the application, elevate, restart Explorer, or reboot the computer.

For a release check on a disposable Windows account, apply a theme with Taskbar and Standard folders selected. Sign out after confirming the folder change. Check for lace before opening the hub, then open Settings → Taskbar and confirm the status. Restart Explorer and check that each visible taskbar recovers. Turn off the companion, sign out again, and confirm the decorations stay off.

Keep published collection and palette IDs stable. The sign-in entry, cursor paths, icon journal and saved choices all refer to these IDs. Only the user's Windows startup entry authorizes a companion launch. Old theme files and native icons alone cannot opt a user in.
