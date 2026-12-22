## Installation

This port runs the **Mac** version of the game natively, no emulation. You need to own Fields of Mistria on Steam.

1. Open the Steam console by entering `steam://open/console` in your browser, then run:
   ```
   download_depot 2142790 2142793
   ```
   Steam prints the folder it downloaded to (under `steamapps/content/app_2142790/`).
2. Copy the `Fields of Mistria.app` folder from there into `ports/fieldsofmistria/gamedata/`.
3. Launch the port. The first launch prepares the game files, which takes a few minutes and needs 300 MB of free space. It runs again after the game updates.

## Requirements

- 2 GB of RAM: the game keeps all its maps and scripts in memory, up to 1.5 GB.
- A GPU with OpenGL ES 3.

## Saves

Saves are in `fieldsofmistria/saves/FieldsOfMistria/saves`, the same folder the earlier version of this port used. To bring a save from another computer, copy its `.sav` file there.

## Typing names

When you name your character, farm, animals or buildings with a controller, an on-screen keyboard opens in the naming box. A types the highlighted key, X erases, Y adds a space, the shoulder buttons switch to capitals and accented letters, Start confirms and B cancels.

## Button hints

The game's button hints use Nintendo letters. If your buttons are printed differently, change them in the game under Settings, Gameplay, Button style.

## Thanks
- NPC Studio: Fields of Mistria
- bmdhacks: machismo, the Mach-O loader this port runs on ([fork used here](https://github.com/JeodC/machismo/tree/rhh))
- The Darling Project, which machismo builds on
- FMOD Studio by Firelight Technologies Pty Ltd.
- ConcernedApe: the on-screen keyboard follows Stardew Valley's layout
