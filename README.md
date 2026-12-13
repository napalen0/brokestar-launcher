<div align="center">

<img src="docs/cover.jpg" alt="Brokestar MP" width="100%">

# Brokestar MP · Launcher

**Play GTA VI on PC with friends, join a drift server or run your own world.**

[![Download](https://img.shields.io/github/v/release/napalen0/brokestar-launcher?style=for-the-badge&color=ffb000&label=Download)](https://github.com/napalen0/brokestar-launcher/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/napalen0/brokestar-launcher/total?style=for-the-badge&color=2b2b33)](https://github.com/napalen0/brokestar-launcher/releases)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-2b2b33?style=for-the-badge&logo=windows&logoColor=white)

[**Telegram**](https://t.me/redsuns_exe) · [**Discord**](https://discord.com/channels/1538574484905394197/1538581244353323108) · [**Fluxer**](https://fluxer.gg/0tfy2wZC) · [Website](https://redsuns.ru/brokestar/) · [Wiki](https://redsuns.ru/brokestar/wiki/) · [Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest)

</div>

Brokestar MP is a community multiplayer mod for GTA VI. The Windows launcher includes the multiplayer client and a Brokestar build of [VODKA 0.7.0](https://github.com/skuza-oss/vodka/releases/tag/v0.7.0). Use the same library to switch between online play and single player.

## Join a server

1. [Download the latest release](https://github.com/napalen0/brokestar-launcher/releases/latest). Run **Setup.exe**, or extract the **ZIP** to a writable folder and open `Brokestar Launcher.exe`.
2. Select your game folder when prompted. **Game files are not included.** You need your own copy.
3. Choose **Grand Theft Auto Online II** in **My library**. Open **All**, find **Brokestar 1** for the official Drift server or pick a community server, then select **Connect**.

<img src="docs/server-browser.png" alt="Brokestar server browser showing the official Brokestar 1 Drift server, player count, ping and Connect button" width="100%">

Check the mode, player count and ping before you join. Use **Favourites** to save servers, **Recent** to get back into a session or **Direct connect** for a server address. The **LAN** tab lists servers on your local network.

## On the road

Drive together, ride as a passenger and talk to nearby players. On **Brokestar 1**, open the garage to choose a car, visit a mod shop on the map and build a drift combo. Community servers can change the rules, controls and activities.

<img src="docs/multiplayer.jpg" alt="Players driving together under an overpass on Brokestar 1, with the multiplayer HUD and minimap visible" width="100%">

| Default key | Action |
| --- | --- |
| **V** (hold) | Proximity voice chat |
| **T** | Text chat |
| **M** | Map |
| **F6** | Garage on Brokestar 1 |
| **G** | Shop on Brokestar 1 |
| **F10** | Graphics settings |

Multiplayer is in development. Vehicle contacts, seating and character animations can still look different between clients. [Report an issue](https://github.com/napalen0/brokestar-launcher/issues) with your launcher version, GPU, server name and steps to reproduce it.

## Launcher and requirements

**Windows 10 or 11 x64** · **DirectX 12 GPU** · **16 GB RAM or more**. NVIDIA RTX is recommended. AMD RDNA 2 and newer with FSR are experimental. Leave the Windows page file enabled on 16 GB systems.

Choose from 19 interface languages. Configure keyboard and mouse controls, resolution, scaling, frame generation, HDR and frame limits in **Settings**. Available graphics options depend on your hardware.

<details>
<summary>Single-player library and updates</summary>

<img src="docs/screenshot.jpg" alt="Single-player library in Brokestar Launcher" width="100%">

Select **Grand Theft Auto VI** in the library for single player. To update, quit the game, restart the launcher and accept the update from GitHub Releases. The launcher checks the ZIP against its SHA-256 checksum and preserves your settings, saves and cache.

Upgrading from 1.5.x? Keep your existing data and shader cache. The first launch imports keyboard settings into `larp-data\bindings.ini`, preserves `controls.ini` and may rebuild some shaders. The runtime now starts from `vodka\vodka.exe`.

</details>

## Host a community server

Download the [Server Kit for Windows or Linux x64](https://github.com/napalen0/brokestar-server-kit/releases/latest), register a server in [Keymaster](https://redsuns.ru/dev/) and follow the [hosting guide](https://redsuns.ru/brokestar/wiki/hosting/). The kit includes a working Lua example. Use the [Lua API](https://redsuns.ru/brokestar/wiki/api/) to create a mode, add [map blips](https://redsuns.ru/brokestar/wiki/api/#catalog) and handle player events.

The launcher updates players' clients. Server owners update the server executable separately. Keep your server key private.

## Community

[Telegram · RedSuns](https://t.me/redsuns_exe) · [Fluxer · English community](https://fluxer.gg/0tfy2wZC) · [GitHub Issues](https://github.com/napalen0/brokestar-launcher/issues)

[Discord server rules](https://discord.com/channels/1538574484905394197/1538581244353323108) (members only) · [Telegram community chat](https://t.me/redsuns_chat)

## Support the project

Every donation goes into testing, optimisation and new builds.

[![DonationAlerts](https://img.shields.io/badge/DonationAlerts-donate-F57D07?style=for-the-badge)](https://www.donationalerts.com/r/withoutblunts)

| Coin | Address |
|---|---|
| **Bitcoin** | `bc1qcqrl8jfk4w94gq8wz04q6vgaphpg8dp4ezjk9k` |
| **USDT (TRC-20)** | `TCjiFjFGooYEroL48jwV816ztuxSU2Q7T8` |

---

## Building

Use `scripts\build-brokestar.ps1 -OutputFolder out\build -Harness` for the launcher and `out\build\harness.exe vodka` for the migration check. The runtime is built separately from [the Brokestar VODKA branch](https://github.com/napalen0/brokestar-larp/tree/brokestar-vodka-0.7.0) in the sibling `vodka` checkout. Place Microsoft's redistributable x64 MSVC DLLs (msvcp140, vcruntime140 and vcruntime140_1) in the runtime cache. Run `scripts\release-vodka.ps1 -OutputFolder <empty-dir> -RuntimeFolder <cache> -AgentExe <agent> -Zip -Setup` to package the compiled runtime and multiplayer agent. The packaging script fetches and verifies missing graphics dependencies with VODKA's helper.

<sub>GPL-3.0-or-later. Engine: [VODKA](https://github.com/skuza-oss/vodka) by skuza, based on LarpCity. Runtime changes ship with each release (`source/vodka-brokestar.patch`). Third parties include NVIDIA DLSS and Streamline, AMD FidelityFX, SDL3, Microsoft D3D12 and WebView2.</sub>
