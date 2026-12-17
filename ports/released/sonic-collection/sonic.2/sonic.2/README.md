## Installation

This port accepts data from either **Sonic Origins** (recommended) or the **mobile Sonic The Hedgehog 2** Android APK. Drop the appropriate files into `ports/sonic.2/` and launch. The port patcher handles the rest on first run.

### Origins data (recommended)

Sonic 2 shares several audio cues with Sonic 1 that Origins only ships under the S1 pack, so the Origins path requires files from **both games' packs**. Copy these from your Sonic Origins install (`image/x64/raw/` path shown for the Steam version):

| File | Source | Notes |
|--|--|--|
| `Sonic2u.rsdk` | `image/x64/raw/retro/Sonic2u.rsdk` | Game data container |
| `STH2_music.acb` | `image/x64/raw/sound/STH2_music.acb` | S2 music pack |
| `STH2_music.awb` | `image/x64/raw/sound/STH2_music.awb` | |
| `STH2_sfx.acb` | `image/x64/raw/sound/STH2_sfx.acb` | S2 SFX pack |
| `HITE_sfx.acb` | `image/x64/raw/sound/HITE_sfx.acb` | SEGA chant + menu ding |
| `STH1_music.awb` | `image/x64/raw/sound/STH1_music.awb` | Drowning + 1Up jingle |
| `STH1_sfx.acb` | `image/x64/raw/sound/STH1_sfx.acb` | Score Add + Event sting |

On first launch the patcher will:

- Extract the RSDK container to loose data
- Transcode Origins CRIWARE audio to the engine-expected `.ogg` (Global)
  / `.wav` (Stage) layout
- Pull shared cues from the STH1 packs (Drowning music, 1Up jingle,
  Score Add / Event SFX)
- Synthesize the `_F` speed-shoes music variants by resampling zone
  tracks to 1.25x tempo (Origins doesn't ship these)
- Flip the GameConfig into Anniversary mode + unlock the full 7-slot
  Plus roster (Amy, Knuckles & Tails, etc.). Playing as them requires
  a Plus-enabled RSDKv4 rebuild; see BUILDING.md
- Delete the source files

The full patch takes around 30 seconds depending on device.

### Alternate soundtracks (Ultrafix)

The [Sonic Origins Ultrafix](https://www.sonichacking.org/entries/contest2024/981) mod ships alternate music packs with matching cue tables (drop-in compatible). If you prefer Genesis sound-chip emulation or remastered orchestration, substitute Ultrafix's `STH2_music.awb` for the Origins original:

- `<Ultrafix>/ModConfig/S2OST/Hardware/raw/sound/STH2_music.awb` -- Genesis-style
- `<Ultrafix>/ModConfig/S2OST/Remastered/raw/sound/STH2_music.awb` -- remastered

Ultrafix's `STH2_sfx.acb` is a re-encode of the same cues (no new content for Sonic 2). Drop-in compatible if you prefer the quality.

### Mobile Data.rsdk (legacy)

Drop a mobile-format `Data.rsdk` (from the Android APK) into `ports/sonic.2/` and launch. The engine loads it directly; no patching or extraction runs. Drop Dash and Plus-roster features are **not** available on this path.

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

### Sonic 2 Absolute

The port ships `RSDKv4Plus`, a build of [RSDKv4-Plus](https://github.com/prodnw/rsdkv4-plus), for the [Sonic 2 Absolute](https://teamforeverdev.github.io/) mod. The mod is **not** included. To use it:

1. Download the latest `ModOnly` zip from [TeamForeverDev/Sonic2Absolute](https://github.com/TeamForeverDev/Sonic2Absolute) and copy the `Sonic 2 Absolute` folder from its `Mods` folder into `mods/`.
2. Set `Sonic 2 Absolute=true` under `[mods]` in `mods/modconfig.ini`.
3. Launch. The port automatically switches to `RSDKv4Plus` when both conditions are met, disables the Menu Recreation mod (Absolute brings its own menu), and sets `GameType=0` in settings.ini.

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
