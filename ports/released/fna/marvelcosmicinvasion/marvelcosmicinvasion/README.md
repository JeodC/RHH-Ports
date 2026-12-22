# Installation

Buy MARVEL Cosmic Invasion on [Steam](https://store.steampowered.com/app/2753970/) and copy the **entire** game folder (Windows install) into `marvelcosmicinvasion/gamedata/`.

## Setup choices

Setup asks whether to re-encode the intro movie and whether to spend extra time so the game loads faster and stutters less. To answer again, delete `gamedata/.mci_patched` and the matching `gamedata/.intro_done` or `gamedata/.aot_choice`, then launch the port.

## Aspect ratio

The game fills screens narrower than 16:9 instead of letterboxing. To pick a shape yourself, set **Aspect Ratio** in the main menu's **Options**: AUTO (the default), 16:9, 4:3 or SQUARE.

SQUARE is slightly wider than 1:1, so square screens keep thin bars. With four players, the XP numbers on its results screen are too small to read.

## LAN co-op

This port replaces the game's Epic Online Services matchmaking with local-network play. Devices with this port installed can play co-op together (up to four players):

1. Install the port and game data on every device, all on the same network.
2. Host: **LAN -> Create Party**, Public or Private.
3. Others: **LAN -> Quick Join**, or **Join Party Code** for private parties.

Player names are the device hostnames. Discovery is UDP broadcast on port 55123, so all devices must be on the same subnet - a phone hotspot works too.

**The LAN layer is fully isolated from the real online services and does not interfere with them.** It never contacts Epic or Steam; all traffic stays on the local network between your devices. No account is used, read, or modified, and your game installs elsewhere (and their online play) are completely unaffected. Friends, invites, and crossplay are hidden in the port's menus because those only exist on the real online services.

## Notes

DLC is packaged with the base game and is enabled with an entitlement check. Therefore, this port **cannot** distinguish between game data with DLC purchased vs not purchased. In accordance, DLC is left disabled.

This port has been tested from first run patching to playable runtime on an H700 device with a Mali-G31 GPU. As always with ports, for the best experience, play with a stronger device.

## Thanks

**MARVEL Cosmic Invasion** is developed by **Tribute Games**. This port only wraps their game. Please buy it on Steam to support them.

Port by Jeod. The engine patches, launcher, patch scripts, and the bundled FNA3D/FAudio/ffmpeg builds are RHH work. Everything below is not:

- **JohnnyonFlame**: this port is possible because of Johnny's [FNAPatches](https://github.com/JohnnyonFlame/FNAPatches) and TMNT: Shredder's Revenge groundwork.
- **orlax**: the aspect ratio support is adapted from orlax's [4:3 mod](https://github.com/orlax/marvel_invassion_4x3mod).
- **MonoMod** (0x0ade & contributors) and **Mono.Cecil** (Jb Evain).
- **Ethan "flibitijibibo" Lee**: FNA, FNA3D, FAudio, and Theorafile, the stack that makes the game run at all. The bundled `libFNA3D.so.0` is an RHH-modified build and is not an official FNA3D binary. The bundled `libFAudio.so.0` is likewise RHH-modified: one instruction is changed to work around a NULL-deref in SDL 2.32.10's ALSA backend that would otherwise crash the port at startup. Neither binary is upstream's fault.
- **FFmpeg** and the **Xiph.Org** codecs (libtheora, libogg, libvorbis): the bundled `tools/ffmpeg` is an RHH slim LGPL build that links them to re-encode the intro video.
- **Arm**: the astc-encoder library, embedded in the bundled `libastcUtil.so`.
- **DotNetZip** contributors.
- **Firelight Technologies Pty Ltd**: FMOD Studio audio engine, bundled under its license terms.
- **K-Dog**: the original swapabxy tool (extended by RHH).
- **Mono Project**: the runtime.

License texts for all of the above are in `licenses/`.
