# Brokestar Launcher

A launcher for the two most active Victory forks, the PC runtimes for the GTA VI Xbox build:

- **Leonida Continued** (default)
- **VIctory-SandBar**

Pick an engine, point the launcher at your game folder, press Play.

## What it does

- Fewer freezes in Leonida Continued; 17 → 21 FPS without frame generation on our test laptop (i9-12900H, RTX 3080 Ti Laptop, 24 GB).
- NVIDIA DLSS and AMD FSR upscaling with frame generation; the MFG Unlocker sets the multiplier on RTX 20/30.
- Shaders and pipelines prepared before the game starts.
- Simple graphics and controls settings, kept in step with the in-game F1 menu.
- Each engine keeps its own shader cache and settings; the saves are shared.
- Updates itself from this repository's releases (the download's SHA-256 is checked).
- 19 languages.
- GTA VI name and icon for the game window.

## Download

Get the latest zip from [Releases](../../releases/latest), unpack it anywhere you can write to, run `Brokestar Launcher.exe`.

**No game files are included.** The launcher asks for the folder of your own copy of the game.

## Building

Windows with the .NET Framework 4.8 (part of Windows 10/11); nothing else to install.

```powershell
scripts\build-brokestar.ps1 -OutputFolder out
```

`scripts\release-brokestar.ps1` builds a release with both engines beside the launcher.

## Licence

GPL-3.0-or-later. The engines are GPL-3.0 projects of their own; our changes to Leonida Continued ship in each release as `source\leonida-brokestar.patch`. Third-party files are listed in each release's `THIRD-PARTY.txt`.
