<div align="center">

<img src="docs/logo.png" width="96" alt="Brokestar">

# Brokestar Launcher

**GTA VI on PC in one click.**<br>
A ready-to-play build, every setting in one place, updates by itself. Multiplayer is on the way.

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
| **One click to play** | Point the launcher at your game folder once, then press **Play**. No scripts, no command lines, no config files to edit by hand. |
| **The build comes with it** | The launcher ships Brokestar's build of [LARP](https://github.com/larpcity/larp) with everything it needs beside it: DLSS, FSR, frame generation, the replacement shaders. Nothing else to download or put together. |
| **Steady frame rate** | Frame-rate cap and sync interval, pipelines prepared before you play, shader waits kept short, memory budgets for your card, NVIDIA Reflex. |
| **Settings that make sense** | Console mode (Series X / S), resolution, window, upscaler and its quality, frame generation, HDR, HUD, motion blur, memory: each with a plain explanation, on one page. The in-game menu (F10) shows and changes the same settings. |
| **Your language everywhere** | 19 languages. The game and its in-game menu follow the launcher's language (English where the game has none). |
| **Keyboard and mouse** | Bindings and mouse settings in the launcher, the same ones the game uses. |
| **Updates itself** | New versions come from this page and install from the launcher, checked by SHA-256. Your saves, caches and settings stay as they are. |
| **Installer or zip** | `Setup.exe` installs into your own folder with shortcuts, no administrator rights needed. Or unpack the zip anywhere. |

## Multiplayer · in development

**Grand Theft Auto Online II** is Brokestar's multiplayer mod: free roam on community servers, the first ones built around drifting.

- Brokestar account, login and server list right in the launcher; join a server in one click.
- Our own synchronisation of cars and players, made for driving: smooth copies of other players' cars, contact that feels like a car, engine sound and gears.
- The server, its documentation (API), a reference client and the Brokestar server forum get their own home, separate from this launcher.

The launcher gives you the game build and the connection to servers. First public tests will be announced on [Telegram](https://t.me/redsuns_exe) and [Fluxer](https://fluxer.gg/0tfy2wZC).

## Quick start

1. Download from [Releases](https://github.com/napalen0/brokestar-launcher/releases/latest):
   - `Brokestar-Launcher-<version>-Setup.exe` (installs, adds shortcuts), or
   - `Brokestar-Launcher-<version>.zip` (unpack to any folder you can write to and run `Brokestar Launcher.exe`).
2. Select your game folder (the one with the game's `.exe`).
3. Press **Play**.

**Requirements:** Windows 10/11 x64 · NVIDIA GeForce graphics card (DirectX 12; RTX for DLSS) · 16 GB RAM or more (with 16 GB keep Windows' page file on).<br>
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

<sub>GPL-3.0-or-later. Engine: [LARP](https://github.com/larpcity/larp) by LarpCity (GPL-3.0); our changes to it ship with every release (`source/larp-brokestar.patch`). Third parties: NVIDIA DLSS, AMD FidelityFX, Microsoft WebView2. Build: `scripts\build-brokestar.ps1 -OutputFolder out`; release: `scripts\release-larp.ps1 -OutputFolder <dir> -Zip -Setup`.</sub>
