# MIDNIGHT SCRATCH: Route 66 Fuel & Fortune

> **Walk into Sal's 24-Hour Highway Gas Station with $12 and scratch your way to $50 Billion.**
> Built in **Unity 7 (`7000.0.0b2`)** with 100% original 2D illustrations, Blender 5.3 stylized 3D-to-2D tabletop props, procedural synth soundtrack & tactile SFX, and native **Mouse & Keyboard**, **Xbox Gamepad**, and **Touch** support.

[![Play in your browser](https://img.shields.io/badge/Play%20Now-In%20Your%20Browser-ffc23a?style=for-the-badge)](https://nearbycoder.github.io/midnight-scratch/play/)
[![Marketing Site & Trailer](https://img.shields.io/badge/Play%20Trailer%20%26%20Site-GitHub%20Pages-ff3db4?style=for-the-badge)](https://nearbycoder.github.io/midnight-scratch/)
[![Downloads](https://img.shields.io/badge/Downloads-macOS%20%7C%20Win%20%7C%20Linux%20%7C%20Android%20%7C%20iOS-53ff9a?style=for-the-badge)](https://github.com/nearbycoder/midnight-scratch/releases/latest)

![Midnight Scratch Title](docs/assets/screenshots/01_title.png)

## Features

- **Walk-In 2D Gas Station & 6-Act Storyline (~3 Hours Average Playthrough)** — Stroll through Sal's automatic glass sliding doors (*ding-dong!*), poke the 2003 Roller Grill (watch out for flying mystery hot dogs), chat with **Sal**, **Brenda**, **Vinnie Two-Coins**, and **Inspector Sterling**, and renovate the station from Exit 49 into the Route 66 Neon Palace.
- **Real Pixel-Mask Metallic Foil Scratching** — Drag your coin across brushed metallic & holographic 3x foil with flake particles, haptic rumble, pop-open spot thresholds, and 6 upgradeable Coin Tiers (Copper Penny → Silver Quarter → Gold Half-Dollar → Platinum Token → Diamond Razor → Illegal Laser Coin).
- **12 Original Scratch-Off Cards & 6 Distinct Mechanics**:
  - *Match 2* (**Lucky Penny**)
  - *Match 3* (**Roadside Diner**, **Diesel Dash**)
  - *Add / Subtract Risk Grid* (**Roller Grill Riches**, **Tornado Alley**)
  - *Match 3 + 2X Wilds* (**Neon Arcade**, **Highway Heist**)
  - *Pick-a-Vault Door* (**Coyote Vault**, **Syndicate Black**)
  - *3×3 Stacked Bingo & Mythic Finale* (**Midnight Express**, **Golden Rig**, **Route 66 Crown Jewel**)
- **Counter Toys & Automation** — Wooden Upgrades Clipboard, Pink Strip Scissors (scatter physical mini tickets on the felt!), Tabletop Auto-Scratcher Machine, Magnetic Ticket Vacuum, 3-Stage Lucky Bobble-Coyote (pet for +15% Coyote Hype!), Sal's Zero-Softlock Tip Jar, and 12 Collectible Holo Stickers.
- **Almanac of Fortune Prestige Skill Book** — Open leather-bound skill map with 16 permanent upgrades across 4 branches (Luck, Automation, Coin, Mogul) unlocked via Shift Change Rebirths.
- **Sal's Pocket Pager Settings Menu** — Full Graphics Fidelity, Audio Mixer, Accessibility, and live **Xbox Controller Visual Reference Diagram** with hot-swap support for Mouse & Keyboard, Xbox Gamepad, and Touch.
- **Verified ~3-Hour Balance** — Validated with automated Unity EditMode & Python fast-forward campaign simulations (100% completion rate, zero soft-locks, ~170–185 min average human pace).

## Screenshots

| Gas Station Counter | Big Prize Explosion | Almanac Skill Book | Sal's Pocket Pager (Xbox) |
|---|---|---|---|
| ![Counter](docs/assets/screenshots/04_counter_fresh_card.png) | ![Big Prize](docs/assets/screenshots/05_counter_big_prize.png) | ![Almanac](docs/assets/screenshots/06_almanac_skill_book.png) | ![Pager](docs/assets/screenshots/07_settings_xbox_controls.png) |

## Cross-Platform Builds (Unity 7)

**[Play the full game in your browser](https://nearbycoder.github.io/midnight-scratch/play/)** (WebGL 2; saves stay in that browser). To rebuild it, run `ProjectSetupAndBuilder.BuildWebGL`, then `tools/publish_web.sh` to copy the build into `docs/play/`.

Grab prebuilt binaries from [**GitHub Releases**](https://github.com/nearbycoder/midnight-scratch/releases/latest):
- **macOS** (`MidnightScratch-macOS.zip`) — Apple Silicon / Metal native `.app`
- **Windows** (`MidnightScratch-Windows.zip`) — Windows 64-bit `.exe`
- **Linux** (`MidnightScratch-Linux.tar.gz`) — Linux x86_64 binary
- **Android** (`MidnightScratch-Android.apk`) — ARM64 IL2CPP `.apk`
- **iOS** (`MidnightScratch-iOS-Xcode.zip`) — Ready-to-archive Unity 7 Xcode project

## Project Structure

- `MidnightScratch/` — Complete Unity 7 (`7000.0.0b2`) project, C# scripts, scenes, tests, and original art/audio assets
- `tools/` — Reproducible asset & verification pipeline:
  - `pixel/` — hand-authored pixel-art pipeline: `pixlib.py` (palette + drawing kit), `packs/*.py` (one generator per asset family), `build_all.py` (rebuild every asset + manifest), `STYLE.md` (art bible)
  - `generate_audio.py` — Procedural synth soundtrack & SFX synthesizer
  - `generate_and_simulate_config.py` — Master balance generator & 25-run fast-forward economy simulator
  - `build_trailer.py` — 48-second pixel-art gameplay trailer renderer
- `docs/` — GitHub Pages pixel-art marketing site + playable browser scratcher + gameplay trailer, with the full game (Unity Web build) at `docs/play/`
