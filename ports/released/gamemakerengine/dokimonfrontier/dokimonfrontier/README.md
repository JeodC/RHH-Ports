# Dokimon Frontier

## Installation
The game is free on Steam. Copy all the data to `ports/dokimonfrontier/assets`, and it will be set up on first run. If there is an update to the game simply copy the new data to `ports/dokimonfrontier/assets` and the patcher will run again.

https://store.steampowered.com/app/5589330/Dokimon_Frontier/

## Using DLC
If you own the Complete Roster or Maids and Bunny Girls DLC, you can use them provided your save is created on PC first:

1. On your PC, load or start a save with the DLC installed, then save the game.
2. Copy the `frontier_*.sav` files from `%LOCALAPPDATA%\Dokimon_Frontier` to `ports/dokimonfrontier/saves`. This replaces any saves in the same slots.

A save started on your device can get the DLC the same way: copy it to your PC, load it, save, and copy it back.

## Runtimes

This port requires the following:

- [gmloadernext.squashfs](https://github.com/JeodC/RHH-Ports/raw/main/runtimes/gmloadernext.squashfs) placed in the `PortMaster/libs/` folder.

[Pharos](https://github.com/JeodC/RHH-Ports/releases/download/ports-latest/pharos.zip) will fetch this automatically when installing the port. Otherwise download it manually and add it to the correct folder.

## Default Gameplay Controls
| Button            | Action                                |
|--                 |--                                     |
| START             | Menu                                  |
| SELECT            | Map & Quests / Move info (In-Battle)  |
| D-PAD / JOYSTICK  | Move                                  |
| A                 | Confirm                               |
| B                 | Cancel / Run (Hold)                   |
| Y                 | Battle speed                          |
| L3                | Run (Hold)                            |
| R3                | Always run                            |

## Thanks
Yanako RPGs -- The amazing game  
JohnnyOnFlame -- GMLoader-Next  
