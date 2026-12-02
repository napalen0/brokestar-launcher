<div align="center">

<img src="docs/logo.png" width="96" alt="Brokestar">

# Brokestar Launcher

**Play the GTA VI PC build faster.**<br>
Two tuned Victory forks, DLSS / FSR with frame generation, one click to play.

[![Release](https://img.shields.io/github/v/release/napalen0/brokestar-launcher?style=for-the-badge&color=8f7cff&label=release)](https://github.com/napalen0/brokestar-launcher/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/napalen0/brokestar-launcher/total?style=for-the-badge&color=2b2b33)](https://github.com/napalen0/brokestar-launcher/releases)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-2b2b33?style=for-the-badge&logo=windows&logoColor=white)
![Languages](https://img.shields.io/badge/languages-19-2b2b33?style=for-the-badge)

[**Download**](https://github.com/napalen0/brokestar-launcher/releases/latest) · [Telegram](https://t.me/redsuns_exe) · [Fluxer](https://fluxer.gg/0tfy2wZC) · [Support](#support-the-project)

<img src="docs/screenshot.jpg" alt="Brokestar Launcher" width="100%">

</div>

## Why Brokestar

| | |
|---|---|
| **Two engines, one launcher** | Leonida Continued (default) and VIctory-SandBar. Switch in Settings. |
| **More FPS, fewer freezes** | 17 → 21 FPS without frame generation. No multi-second shader stalls. |
| **DLSS · FSR · frame generation** | Up to 6× frame generation on RTX 20/30 through the MFG Unlocker. Every DLL included. |
| **Ready before you play** | Shaders and pipelines prepared before the start, with progress. |
| **Simple settings** | Console mode, upscaler, frame generation, render scale. Synced with the in-game F1 menu. |
| **Clean files** | Each engine keeps its own cache and settings. Saves are shared. |
| **Self-updating** | New versions install from the launcher, checked by SHA-256. |
| **19 languages** | |

## Performance

| Test laptop: i9-12900H · RTX 3080 Ti Laptop · 24 GB | Stock fork | Brokestar |
|---|:---:|:---:|
| FPS, no frame generation | 17 | **21** |
| Wait on a new shader | seconds | **≤ 100 ms** |
| Frame generation on RTX 20/30 | — | **2× – 6×** |

## Engines

### Leonida Continued · default
- DLSS frame generation on RTX 20/30 through the MFG Unlocker
- New shaders are waited for 100 ms at most: no freezes of several seconds
- FSR quality follows the render scale: no picture shake below DLSS Quality
- Mouse look with raw input
- One set of settings in the launcher and the F1 menu
- Window named GTA VI with the game's icon

### VIctory-SandBar
- Shaders and pipelines prepared before the start, with progress in the launcher
- Starts with the launcher's graphics settings; its F1 menu keeps the same ones
- DLSS, FSR and frame generation pack included

## Online free-roam · in development

A multiplayer free-roam mode is in the works. Online runs with steadier FPS and a lower CPU load than the story mode.<br>
First tests will be announced on [Telegram](https://t.me/redsuns_exe) and [Fluxer](https://fluxer.gg/0tfy2wZC).

## Quick start

1. Download the zip from [Releases](https://github.com/napalen0/brokestar-launcher/releases/latest).
2. Unpack it to any folder you can write to and run `Brokestar Launcher.exe`.
3. Select your game folder (the one with the game's `.exe`) and press **Play**.

**Requirements:** Windows 10/11 x64 · DirectX 12 GPU (NVIDIA RTX for DLSS) · 24 GB RAM recommended.<br>
**No game files are included.** You need your own copy of the game.

## Community

[![Telegram](https://img.shields.io/badge/Telegram-redsuns__exe-26A5E4?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/redsuns_exe)
[![Fluxer](https://img.shields.io/badge/Fluxer-English%20community-4641D9?style=for-the-badge)](https://fluxer.gg/0tfy2wZC)

## Support the project

Every donation goes into testing, optimisation and new builds.

[![DonationAlerts](https://img.shields.io/badge/DonationAlerts-donate-F57D07?style=for-the-badge)](https://www.donationalerts.com/r/withoutblunts)

| Coin | Address |
|---|---|
| **Bitcoin** | `bc1qcqrl8jfk4w94gq8wz04q6vgaphpg8dp4ezjk9k` |
| **USDT (TRC-20)** | `TCjiFjFGooYEroL48jwV816ztuxSU2Q7T8` |

---

<sub>GPL-3.0-or-later. Engines: [Leonida Continued](https://github.com/ProjectLeonida/mandy) and [VIctory-SandBar](https://github.com/SandBar-developer/VIctory-SandBar) (GPL-3.0); our engine changes ship with every release (`source/`). Third parties: NVIDIA DLSS & Streamline, AMD FidelityFX, [MFG Unlocker](https://github.com/dashdogy/MFG-Unlocker), Microsoft WebView2. Build: `scripts\build-brokestar.ps1 -OutputFolder out`.</sub>
