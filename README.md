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
> The open beta has started: **Server 1 OBT**, our official role-play server, needs Launcher 1.8.0 or later; 1.8.4 is recommended. Its game mode is in every language of the launcher.

Play on community servers or run a dedicated one with the [Brokestar Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest). The Windows launcher includes the multiplayer client and a Brokestar build of VODKA 1.1.3.

| Available now | What you can do |
| --- | --- |
| **Server browser** | Find official and community servers in the same list. Compare modes, player counts and ping, save favourites or connect by address. |
| **Player and vehicle sync** | See nearby players move, enter cars and ride together. The server reserves seats during entry and transfers control when the driver sits down. |
| **Voice, chat and maps** | Talk to players nearby, send text messages and find teammates using overhead names and map markers. Hosts can set the voice range and player visibility. |
| **Official role-play server** (open beta) | Create a character, take a job, buy cars and clothes and play with other people on Server 1 OBT. |
| **Community servers** | Run a dedicated Windows or Linux server, set your own rules and build a game mode with Lua 5.4. |

## Join a server

1. [Download the latest release](https://github.com/napalen0/brokestar-launcher/releases/latest). Run **Setup.exe**, or extract the **ZIP** to a writable folder and open `Brokestar Launcher.exe`.
2. Select your game folder when prompted. **Game files are not included.** You need your own copy.
3. Choose **Grand Theft Auto Online II** in **My library**. Open **All**, pick a server, then select **Connect**. You can also connect by address.

<img src="docs/server-browser.png" alt="Brokestar server browser with a server, its player count, ping and Connect button" width="100%">

Use **Recent** to rejoin a session or **LAN** to look for servers on your local network. For single player, select **Grand Theft Auto VI** in the same library.

## Server 1 OBT: the official server

Server 1 OBT is Brokestar's own role-play server, in open beta. Pick it in the server list (it has the official mark), sign in with your Brokestar account or create one, fill in your character and spawn.

This is a test: expect bugs and restarts, and [tell us](https://github.com/napalen0/brokestar-launcher/issues) what broke. The game mode, its shops and its economy belong to this server and are not bundled with the Server Kit. The kit gives community hosts the same multiplayer core and [server API](https://github.com/napalen0/brokestar-server-kit/blob/main/docs/sdk21/README.md).

<img src="docs/multiplayer.jpg" alt="Players driving together under an overpass with the multiplayer HUD and minimap visible" width="100%">

| Default key | Action |
| --- | --- |
| **V** (hold) | Proximity voice chat |
| **T** | Text chat |
| **M** | Map |
| **E** | Action on Server 1 OBT |
| **B** | Inventory on Server 1 OBT |
| **F6** | Menu on Server 1 OBT |
| **F10** | Graphics settings |

Vehicle contacts, seating transitions and character animations can still look different between clients. [Report an issue](https://github.com/napalen0/brokestar-launcher/issues) with your launcher version, GPU, server name and steps to reproduce it.

## Host a community server

1. Download the [Windows or Linux x64 Server Kit](https://github.com/napalen0/brokestar-server-kit/releases/latest). No game files or GPU are needed on the server.
2. Register your server in [Keymaster](https://redsuns.ru/dev/). Put the key in your private `server.cfg` and follow the [hosting guide](https://redsuns.ru/brokestar/wiki/hosting/) to configure the network and start the server.
3. The kit starts an empty world. Try `/online` with the sample [welcome resource](https://github.com/napalen0/brokestar-server-kit/tree/main/resources/welcome). It replies in the player's launcher language. Use the [Lua API](https://redsuns.ru/brokestar/wiki/api/) to handle joins, create commands, share game state and add [map blips](https://redsuns.ru/brokestar/wiki/api/#catalog).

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

The `launcher` folder still holds the source of 1.7.7. For the source of 1.8.x [open an issue](https://github.com/napalen0/brokestar-launcher/issues); its engine changes are in the release as `source/vodka-brokestar.patch`.

Build the Windows launcher with `scripts\build-brokestar.ps1 -OutputFolder out\build -Harness`. Run `out\build\harness.exe updater` to check rollback and `out\build\harness.exe vodka` to check migration.

Packaging requires Python 3.10+, Git, a separately built multiplayer agent and a VODKA runtime built with our patch, which ships with each release as `source/vodka-brokestar.patch`. Build each program separately to keep the client and host dependencies apart. Run `scripts\release-vodka.ps1 -OutputFolder out\Brokestar-Launcher-<version> -RuntimeFolder <cache> -AgentExe <agent> -Zip -Setup`. The packaging script checks client build roles, the list of approved files, dependency checksums, the runtime patch and the final ZIP. It does not publish to GitHub.

<sub>GPL-3.0-or-later. Engine: [VODKA](https://github.com/skuza-oss/vodka) by skuza, based on LarpCity, with changes from [vodka-continued](https://git.gtahub.st/ClemEsBot1/vodka-continued). Runtime changes ship with each release (`source/vodka-brokestar.patch`). Third parties include NVIDIA DLSS and Streamline, AMD FidelityFX, SDL3, Microsoft D3D12 and WebView2.</sub>
