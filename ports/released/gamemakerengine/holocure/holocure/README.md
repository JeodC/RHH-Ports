## Installation
Add your game data from the Windows version on Steam to `ports/holocure/assets`. First-time run converts the game, which takes 3 to 8 minutes.

## Notes
This port is experimental: the game's Windows code is translated to run on your device, so it may have problems not yet discovered.

## Default Gameplay Controls
| Button            | Action |
|--                 |--|
| START             | Start |
| SELECT            | Menu |
| D-PAD / JOYSTICK  | Move |
| RIGHT JOYSTICK    | Aim |
| A                 | Confirm / Strafe |
| B                 | Cancel / Special |
| L2                | Strafe |
| R2                | Special |

## Runtimes

This port requires the following:

- [gmtoolkit.aarch64](https://github.com/JeodC/gmtoolkit/releases/latest) placed in the `PortMaster/` folder.
- [gmloadernext.squashfs](https://github.com/JeodC/RHH-Ports/raw/main/runtimes/gmloadernext.squashfs) placed in the `PortMaster/libs/` folder.

[Pharos](https://github.com/JeodC/RHH-Ports/releases/download/ports-latest/pharos.zip) will fetch these automatically when installing the port. Otherwise download them manually and add them to the correct folders.

## Thanks
KayAnimate -- The game  
JohnnyOnFlame -- GMLoader-Next  
