<div align="center">

<img src="docs/logo.png" width="96" alt="Brokestar">

# Brokestar Launcher

**GTA VI on PC in one click.**<br>
Brokestar multiplayer and single player on VODKA, with settings and automatic updates in one launcher.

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
| **The build comes with it** | The launcher ships Brokestar's build of [VODKA 0.7.0](https://github.com/skuza-oss/vodka/releases/tag/v0.7.0) with everything it needs beside it: DLSS, FSR, frame generation, the replacement shaders. Nothing else to download or put together. |
| **Steady frame rate** | Frame-rate cap and sync interval, pipelines prepared before you play, shader waits kept short, memory budgets for your card, NVIDIA Reflex. |
| **Settings that make sense** | Console mode (Series X / S), resolution, window, upscaler and its quality, frame generation, HDR, HUD, motion blur, memory: each with a plain explanation, on one page. F10 opens the in-game picture settings. Some changes take effect after restart. |
| **Your language everywhere** | 19 languages. The game and multiplayer HUD follow the launcher's language (English where the game has none). |
| **Keyboard and mouse** | Bindings and mouse settings in the launcher, the same ones the game uses. |
| **Updates itself** | New versions come from this page and install from the launcher, checked by SHA-256. Your saves, caches and settings stay as they are. |
| **Installer or zip** | `Setup.exe` installs into your own folder with shortcuts, no administrator rights needed. Or unpack the zip anywhere. |

## Multiplayer · in development

**Grand Theft Auto Online II** is Brokestar's multiplayer mod: free roam on community servers, the first ones built around drifting.

- Brokestar account, login and server list right in the launcher; join a server in one click.
- Our own synchronisation of cars and players, made for driving: smooth copies of other players' cars, contact that feels like a car, engine sound and gears.
- The server, its documentation (API), a reference client and the Brokestar server forum get their own home, separate from this launcher.

The launcher gives you the game build and the connection to servers. News and updates on [Telegram](https://t.me/redsuns_exe) and [Fluxer](https://fluxer.gg/0tfy2wZC).

## Quick start

1. Download from [Releases](https://github.com/napalen0/brokestar-launcher/releases/latest):
   - `Brokestar-Launcher-<version>-Setup.exe` (installs, adds shortcuts), or
   - `Brokestar-Launcher-<version>.zip` (unpack to any folder you can write to and run `Brokestar Launcher.exe`).
2. Select your game folder (the one with the game's `.exe`).
3. Press **Play**.

**Requirements:** Windows 10/11 x64 · DirectX 12 GPU (NVIDIA RTX recommended; experimental support for AMD RDNA 2 and newer with FSR) · 16 GB RAM or more (with 16 GB keep Windows' page file on).<br>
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

## Upgrading from 1.5.x

Restart the launcher, apply the update and restart the game. Keep the existing data and shader cache; some shaders will be rebuilt on the first launch. The new build runs `vodka\vodka.exe`. On first use the launcher imports keyboard settings into `larp-data\bindings.ini` and keeps the original `controls.ini`. Online defaults: V for voice, M for map, G for shop, N for horn, Num2 for landing gear.

## Building

Use `scripts\build-brokestar.ps1 -OutputFolder out\build -Harness` for the launcher and `out\build\harness.exe vodka` for the migration check. The runtime is built separately from [the Brokestar VODKA branch](https://github.com/napalen0/brokestar-larp/tree/brokestar-vodka-0.7.0) in the sibling `vodka` checkout. Place Microsoft's redistributable x64 MSVC DLLs (msvcp140, vcruntime140 and vcruntime140_1) in the runtime cache. Run `scripts\release-vodka.ps1 -OutputFolder <empty-dir> -RuntimeFolder <cache> -AgentExe <agent> -Zip -Setup` to package the compiled runtime and multiplayer agent. The packaging script fetches and verifies missing graphics dependencies with VODKA's helper.

<sub>GPL-3.0-or-later. Engine: [VODKA](https://github.com/skuza-oss/vodka) by skuza, based on LarpCity. Runtime changes ship with each release (`source/vodka-brokestar.patch`). Third parties include NVIDIA DLSS and Streamline, AMD FidelityFX, SDL3, Microsoft D3D12 and WebView2.</sub>
