## Installation
Download the Windows or Linux version from Steam or GOG and put all gamedata in `ports/undertale/assets`. You want to copy over the contents of the folder that has all the `.ogg` files. For Windows this is just `/Undertale`, for Linux this is `/Undertale/assets`.

Disclaimer: some translations compatible with latest Steam version were found to be working, but these are mostly untested. Use at your discretion.

## Default Gameplay Controls
| Button | Action |
|--|--|
|START|Confirm|
|D-PAD|Move|
|LEFT ANALOG|Move|
|A|Confirm|
|B|Cancel|
|X|In-Game Menu|
|Y|In-Game Menu|

## Runtimes

This port requires the following runtimes in `PortMaster/libs`:

- **GMLoader-Next** -- [gmloadernext.squashfs](https://github.com/JeodC/RHH-Ports/raw/main/runtimes/gmloadernext.squashfs)

[Pharos](https://github.com/JeodC/RHH-Ports/releases/download/ports-latest/pharos.zip) will fetch these automatically when installing the port. Otherwise download them manually from the [runtimes folder](https://github.com/JeodC/RHH-Ports/tree/main/runtimes) and drop them in `PortMaster/libs`.

## Thanks
TobyFox -- For the game  
krishenriksen -- For the original box86 port  
JohnnyOnFlame -- For GMLoader 
Jeod -- For making it possible using GMLoader 
curious_idiot -- For figuring out the 64bit compatibility 

