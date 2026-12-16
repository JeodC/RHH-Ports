# Dokimon Quest

## Installation
This port comes with the demo! You can try the game and play up until you're required to leave the first town.

To use the full version, buy the game on Steam or Itch.io and copy all the data from the Steam version to `ports/dokimon/assets`. On first run the game will be patched. If there is an update to the game simply copy the new data to `ports/dokimon/assets` and the patcher will run again.

The port needs the current Steam version, as maps won't display correctly with older ones. Buying on Itch.io gets you a Steam key, so use that to download the game instead of the PORTMASTER files listed there.

https://store.steampowered.com/app/2019300/Dokimon_Quest/

https://yanako-rpgs.itch.io/dokimon-quest

## Using DLC

GMLoader-Next correctly claims that we do not have access to Steam and can't verify DLC licensure. If you own the Dokimon DLC content, you can transfer your save back to a PC or Steam Deck and begin the DLC. Once you get to the new area, you can save and transfer your save back to continue.

## Runtimes

This port requires the following:

- [gmtoolkit.aarch64](https://github.com/JeodC/gmtoolkit/releases/latest) placed in the `PortMaster/` folder.
- [gmloadernext.squashfs](https://github.com/JeodC/RHH-Ports/raw/main/runtimes/gmloadernext.squashfs) placed in the `PortMaster/libs/` folder.

[Pharos](https://github.com/JeodC/RHH-Ports/releases/download/ports-latest/pharos.zip) will fetch these automatically when installing the port. Otherwise download them manually and add them to the correct folders.

## Default Gameplay Controls
| Button            | Action                                |
|--                 |--                                     |
| START             | Menus                                 |
| SELECT            | Map                                   |
| D-PAD / JOYSTICK  | Move                                  |
| A                 | Confirm / FFWD (In-Battle)            |
| B                 | Cancel / Run (Hold)                   |
| L1                | Take screenshot                       |
| R1                | Stats (In-Battle)                     |

## Thanks
Yanako RPGs -- The amazing game  
JohnnyOnFlame -- GMLoader-Next  