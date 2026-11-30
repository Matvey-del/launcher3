# Dooms Launcher — Fabric Edition

A WPF Minecraft launcher prototype with a dark glass interface, animated hover states, separate game profiles, Fabric installation, Microsoft sign-in, and configurable Java/RAM.

## Project target

- Windows desktop app: WPF / .NET Framework 4.8 (`net48`)
- Intended runtime: Windows 7 SP1 and newer Windows versions
- Minecraft support: Fabric profiles installed into isolated instance folders
- Authentication: Microsoft Java Edition account through CmlLib.Core.Auth.Microsoft
- Fabric metadata and installer: official Fabric Meta API and Fabric Maven installer

## Build

Build on Windows with the .NET SDK and .NET Framework 4.8 reference assemblies available:

1. Extract the project folder.
2. Run `build.bat`.
3. The executable will be produced at `bin\Release\net48\DoomsLauncher.exe`.
4. Copy the full `bin\Release\net48` output folder when distributing; this is a framework-dependent WPF app, not a self-contained one-file package.

Visual Studio can also open `DoomsLauncher.sln` and build the Release configuration. A GitHub Actions workflow is included: push the project to a repository and run the **Build Dooms Launcher** workflow; its `DoomsLauncher-Windows-net48` artifact contains the executable and required libraries.

The app itself requires .NET Framework 4.8 on Windows 7 SP1. Windows 7 must be fully updated enough to install .NET Framework 4.8 and make modern HTTPS connections.

## Current prototype features

- Dark translucent glass panels, white typography, rounded cards.
- Hover/pressed states on buttons and navigation, page fade/slide transitions.
- Fabric game/loader versions loaded from Fabric Meta.
- New profile creation with a separate game directory.
- Fabric Installer downloaded and run through the selected Java executable.
- Microsoft account login flow.
- Minecraft launch via CmlLib with per-profile Java path and RAM settings.
- Java path browse/check and RAM slider.
- Profile save/load under `%AppData%\DoomsLauncher`.

## Compatibility notes

The launcher UI target is Windows 7 SP1, but that does **not** make every Minecraft release compatible with Windows 7. Minecraft 1.20.5 introduced a Java 21 requirement and a 64-bit OS requirement. Newer releases have raised their Java requirement further. Java distributions and graphics drivers must independently support the Windows version on the target PC. The launcher checks the selected Java executable but cannot override Minecraft's own minimum requirements.

Microsoft sign-in is implemented through CmlLib.Core.Auth.Microsoft, but its interactive flow has not been tested on Windows 7. That package documents WebView2 and MSAL-based OAuth options; Microsoft Edge WebView2 Runtime 109 was the final runtime version for Windows 7 and is no longer receiving updates. If the sign-in window fails on Windows 7, authentication needs a dedicated compatible browser/device-code fallback.

A successful build has not been verified in this workspace because a Windows/.NET Framework WPF build toolchain is not installed here. The project files and CI workflow are prepared, but the generated executable and in-game launch still require verification on Windows.

For the simplest build, upload this folder to a GitHub repository, open **Actions → Build Dooms Launcher → Run workflow**, then download the `DoomsLauncher-Windows-net48` artifact from the completed run. The same build can be run locally on a Windows machine with a compatible .NET SDK and reference assemblies.

## Libraries

- CmlLib.Core 4.1.0 (MIT, .NET Standard 2.0 target)
- CmlLib.Core.Auth.Microsoft 3.5.2 (MIT, .NET Standard 2.0 target)
- Newtonsoft.Json 13.0.3 (MIT)

The launcher obtains Fabric metadata from `https://meta.fabricmc.net/` and the installer from `https://maven.fabricmc.net/`.
