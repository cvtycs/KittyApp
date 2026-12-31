# Building KittyApp on Windows

Use a .NET SDK with WPF support and the .NET Framework 4.8 Developer Pack. From the repository root in PowerShell, run `.\build.ps1`. The script runs the tests, refreshes the screenshots, and creates `KittyApp.exe`, `Hello-Kitty.zip`, and `Hello-Kitty-Icons.zip`.

## Isolated preview

Run `.\preview.ps1` and open `artifacts\preview\KittyAppPreview.exe` to try UI changes. This build uses its own profile in `%LOCALAPPDATA%\KittyAppPreview`. It disables installation, updates, and changes to Windows. The regular build includes the same appearance controls.

## Release versions

The project version in `src/KittyApp.csproj` sets the release line. A push to `main` starts the GitHub release workflow. The first release on the 0.6 line displays **0.6**. Each subsequent push increments the last published patch.

To check the version calculation locally, run `.\.github\next-release.ps1 -LatestTag v0.5.8`. The result should be version `0.6` and tag `v0.6.0`. Keep the three-part tag in the GitHub download URL and `update.json`. Earlier clients require it to find and verify the EXE.
