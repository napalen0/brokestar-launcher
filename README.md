<div align="center">

# Brokestar MP & Launcher

**Play on community servers, host your own GTA VI game mode or enjoy single player on PC.**

[![Download](https://img.shields.io/github/v/release/napalen0/brokestar-launcher?style=for-the-badge&color=ffb000&label=Download)](https://github.com/napalen0/brokestar-launcher/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/napalen0/brokestar-launcher/total?style=for-the-badge&color=2b2b33)](https://github.com/napalen0/brokestar-launcher/releases)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-2b2b33?style=for-the-badge&logo=windows&logoColor=white)

[**Telegram**](https://t.me/redsuns_exe) · [**Discord**](https://discord.com/channels/1538574484905394197/1538581244353323108) · [**Fluxer**](https://fluxer.gg/0tfy2wZC) · [Website](https://redsuns.ru/brokestar/) · [Wiki](https://redsuns.ru/brokestar/wiki/) · [Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest)

<img src="docs/screenshot.jpg" alt="Brokestar Launcher showing the game library, single player and Grand Theft Auto Online II" width="100%">

</div>

## Multiplayer

> [!NOTE]
> The official server is offline while we work on a large update. Community servers and direct connect are not affected.

Play on community servers or run a dedicated one with the [Brokestar Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest). The Windows launcher includes the multiplayer client and a Brokestar build of [VODKA 0.7.2](https://github.com/skuza-oss/vodka/releases/tag/v0.7.2).

| Available now | What you can do |
| --- | --- |
| **Server browser** | Find official and community servers in the same list. Compare modes, player counts and ping, save favourites or connect by address. |
| **Player and vehicle sync** | See nearby players move, enter cars and ride together. The server reserves seats during entry and transfers control when the driver sits down. |
| **Voice, chat and maps** | Talk to players nearby, send text messages and find teammates using overhead names and map markers. Hosts can set the voice range and player visibility. |
| **Official Drift server** (offline for an update) | Choose a vehicle from your garage, visit tuning shops and chain drifts for a higher score. |
| **Community servers** | Run a dedicated Windows or Linux server, set your own rules and build a game mode with Lua 5.4. |

## Join a server

1. [Download the latest release](https://github.com/napalen0/brokestar-launcher/releases/latest). Run **Setup.exe**, or extract the **ZIP** to a writable folder and open `Brokestar Launcher.exe`.
2. Select your game folder when prompted. **Game files are not included.** You need your own copy.
3. Choose **Grand Theft Auto Online II** in **My library**. Open **All**, pick a server, then select **Connect**. You can also connect by address.

<img src="docs/server-browser.png" alt="Brokestar server browser showing the official Brokestar 1 Drift server, player count, ping and Connect button" width="100%">

Use **Recent** to rejoin a session or **LAN** to look for servers on your local network. For single player, select **Grand Theft Auto VI** in the same library.

## Brokestar 1: Official Drift Server

**Brokestar 1 is our playable demo of what you can build with the [Brokestar Server Kit](https://github.com/napalen0/brokestar-server-kit).** It is offline for an update at the moment. The section below describes how it works when it is up.

Open the garage with **F6**, pick a car and head to a tuning shop marked on the map. Take a friend along as a passenger, chain a few drifts and type `/top` in chat to see how your best run compares with the rest of the session.

**How the leaderboard works:** when a player finishes a drift, the server sends the [`drift` event](https://redsuns.ru/brokestar/wiki/api/server/#event-drift) to Lua with the player, score, multiplier and duration. Our Drift script keeps each player's best run, announces a new leader and answers `/top`. Your own script could use the same event to run timed competitions or team challenges.

The Server Kit gives community hosts the same multiplayer core, the Lua API and a [starter resource](https://github.com/napalen0/brokestar-server-kit/tree/main/resources/welcome). The official Drift mode, its garage and its economy are specific to Brokestar 1 and are not bundled with the kit.

<img src="docs/multiplayer.jpg" alt="Players driving together under an overpass on Brokestar 1, with the multiplayer HUD and minimap visible" width="100%">

| Default key | Action |
| --- | --- |
| **V** (hold) | Proximity voice chat |
| **T** | Text chat |
| **M** | Map |
| **F6** | Garage on Brokestar 1 |
| **G** | Shop on Brokestar 1 |
| **F10** | Graphics settings |

Vehicle contacts, seating transitions and character animations can still look different between clients. [Report an issue](https://github.com/napalen0/brokestar-launcher/issues) with your launcher version, GPU, server name and steps to reproduce it.

## Host a community server

1. Download the [Windows or Linux x64 Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest). No game files or GPU are needed on the server.
2. Register your server in [Keymaster](https://redsuns.ru/dev/). Put the key in your private `server.cfg` and follow the [hosting guide](https://redsuns.ru/brokestar/wiki/hosting/) to configure the network and start the server.
3. Try `/online` in the included [welcome resource](https://github.com/napalen0/brokestar-server-kit/tree/main/resources/welcome). It replies in the player's launcher language. Use the [Lua API](https://redsuns.ru/brokestar/wiki/api/) to handle joins, create commands, share game state and add [map blips](https://redsuns.ru/brokestar/wiki/api/#catalog).

The launcher updates the client for every server. Hosts [update the server executable separately](https://redsuns.ru/brokestar/wiki/hosting/#upgrade) and keep their own configuration and resources.

## Launcher and requirements

**Windows 10 or 11 x64** · **DirectX 12 GPU** · **16 GB RAM or more**. NVIDIA RTX is recommended. AMD RDNA 2 and newer with FSR are experimental. Leave the Windows page file enabled on 16 GB systems.

Choose from 19 interface languages. Configure keyboard and mouse controls, resolution, scaling, frame generation, HDR and frame limits in **Settings**. Available graphics options depend on your hardware.

<details>
<summary>Updates and migration from earlier versions</summary>

To update, quit the game, restart the launcher and accept the update from GitHub Releases. The launcher checks the ZIP against its SHA-256 checksum and preserves your settings, saves and cache.

Upgrading from 1.5.x? Keep your existing data and shader cache. The first launch imports keyboard settings into `larp-data\bindings.ini`, preserves `controls.ini` and may rebuild some shaders. The runtime now starts from `vodka\vodka.exe`.

</details>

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

Build the Windows launcher with `scripts\build-brokestar.ps1 -OutputFolder out\build -Harness`. Run `out\build\harness.exe updater` to check rollback and `out\build\harness.exe vodka` to check migration.

Packaging requires Python 3.10+, Git, a separately built multiplayer agent and a VODKA runtime built with our patch, which ships with each release as `source/vodka-brokestar.patch`. Build each program separately to keep the client and host dependencies apart. Run `scripts\release-vodka.ps1 -OutputFolder out\Brokestar-Launcher-<version> -RuntimeFolder <cache> -AgentExe <agent> -Zip -Setup`. The packaging script checks client build roles, the list of approved files, dependency checksums, the runtime patch and the final ZIP. It does not publish to GitHub.

<sub>GPL-3.0-or-later. Engine: [VODKA](https://github.com/skuza-oss/vodka) by skuza, based on LarpCity. Runtime changes ship with each release (`source/vodka-brokestar.patch`). Third parties include NVIDIA DLSS and Streamline, AMD FidelityFX, SDL3, Microsoft D3D12 and WebView2.</sub>
