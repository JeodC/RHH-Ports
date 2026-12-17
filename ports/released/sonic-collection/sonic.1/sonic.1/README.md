## Installation

This port accepts data from either **Sonic Origins** (recommended) or the **mobile Sonic The Hedgehog** Android APK. Drop the appropriate files into `ports/sonic.1/` and launch. The port patcher handles the rest on first run.

### Origins data (recommended)

Copy these files from your Sonic Origins install (`image/x64/raw/` path shown for the Steam version):

| File | Source |
|--|--|
| `Sonic1u.rsdk` | `image/x64/raw/retro/Sonic1u.rsdk` |
| `STH1_music.acb` | `image/x64/raw/sound/STH1_music.acb` |
| `STH1_music.awb` | `image/x64/raw/sound/STH1_music.awb` |
| `STH1_sfx.acb` | `image/x64/raw/sound/STH1_sfx.acb` |
| `HITE_sfx.acb` | `image/x64/raw/sound/HITE_sfx.acb` |

On first launch the patcher will extract the RSDK container, transcode the Origins CRIWARE audio to the engine-expected `.wav` / `.ogg` layout, flip the GameConfig into Anniversary mode (Drop Dash enabled), and delete the source files. Takes a few seconds.

### Alternate soundtracks (Ultrafix)

The [Sonic Origins Ultrafix](https://www.sonichacking.org/entries/contest2024/981) mod ships alternate music packs with matching cue tables (drop-in compatible). If you prefer the Genesis sound-chip emulation or the remastered orchestration, substitute Ultrafix's `STH1_music.awb` for the Origins original:

- `<Ultrafix>/ModConfig/S1OST/Hardware/raw/sound/STH1_music.awb` -- Genesis-style
- `<Ultrafix>/ModConfig/S1OST/Remastered/raw/sound/STH1_music.awb` -- remastered

Ultrafix's `STH1_sfx.acb` is also a re-encode of the same cues (no new content for Sonic 1, unlike its Sonic CD variant). Drop-in compatible if you prefer the quality.

### Mobile Data.rsdk (legacy)

Drop a mobile-format `Data.rsdk` (from the Android APK) into `ports/sonic.1/` and launch. The engine loads it directly; no patching or extraction runs. Drop Dash and Plus-roster features are **not** available on this path (they require Origins scripts + Anniversary GameConfig).

Guidance for extracting `Data.rsdk` from a legal source is [here](https://github.com/RSDKModding/RSDKv4-Decompilation?tab=readme-ov-file#support-the-official-release-of-sonic-1--2).

## Default Controls
| Button | Action |
|--|--|
| START | Pause / Accept |
| SELECT | Dev menu |
| D-PAD | Move |
| LEFT ANALOG | Move |
| ABXY | Jump |
| DOWN + ABXY | Spindash |

## Using mods

The Menu Recreation mod is enabled by default. It adds the full mobile-style menu (character select, save slots, options). Open the dev menu with SELECT to toggle mods or access stage select.

To add more mods, drop them into the `mods/` folder. Enable/disable from the dev menu.

### Sonic Forever

The port ships `RSDKv4Plus`, a build of [RSDKv4-Plus](https://github.com/prodnw/rsdkv4-plus), for the [Sonic Forever](https://teamforeverdev.github.io/) mod. The mod is **not** included. To use it:

1. Download the latest `ModOnly` zip from [TeamForeverDev/Sonic1Forever](https://github.com/TeamForeverDev/Sonic1Forever) and copy the `Sonic Forever` folder from its `Mods` folder into `mods/`.
2. Set `Sonic Forever=true` under `[mods]` in `mods/modconfig.ini`.
3. Launch. The port automatically switches to `RSDKv4Plus` when both conditions are met, disables the Menu Recreation mod (Forever brings its own menu), and sets `GameType=0` in settings.ini.

Works on either mobile `Data.rsdk` or loose Origins-extracted data. Turning the flag back off returns to the standard `RSDKv4` binary + Menu Recreation automatically.

## Rebuilding

See [BUILDING.md](BUILDING.md) if you want to rebuild RSDKv4 or RSDKv4Plus with Plus-roster characters unlocked (Amy, Knuckles & Tails, etc.).

## Thanks

- christianhaitan — the original port
- [Rubberduckycooly](https://github.com/Rubberduckycooly/Sonic-1-2-2013-Decompilation)
  for the decompilation work that makes this possible
- Leonx254 — Menu Recreation mod
- [ProdNW](https://github.com/prodnw/rsdkv4-plus) and Team Forever — RSDKv4-Plus
- Testers and Devs from the PortMaster Discord
