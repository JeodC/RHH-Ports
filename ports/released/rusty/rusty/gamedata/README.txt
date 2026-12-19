RUSTY - REQUIRED GAME FILES
===========================

This port does not include the copyrighted game data or PC-98 ROM files.
You must provide your own files from a legally obtained copy.

Place these files directly in this gamedata folder:

1. One Rusty game disk image:
   - english.hdi — English translation by 46 OkuMen, version 1.0.3
     (recommended), OR
   - rusty.hdi — Japanese original

   The launcher checks for english.hdi first. If it is not present, it
   checks for rusty.hdi. Keep the filename exactly as shown.

2. FONT.ROM
   - PC-98 kanji font ROM
   - Expected size: 288,768 bytes
   - Required for in-game text to display correctly.

3. ym2608_adpcm_rom.bin
   - YM2608 rhythm/ADPCM ROM
   - Expected size: 8,192 bytes
   - Required for rhythm/drum audio.

Folder layout:

gamedata/
  english.hdi                 (or rusty.hdi)
  FONT.ROM
  ym2608_adpcm_rom.bin
  README.txt

All three files (one HDI image plus both ROM files) are required by this
PortMaster build. Do not put them in another subfolder.

If a required file is missing, the launcher will stop and print a message
identifying the missing file. The files are not included in this package
and are not distributed by this repository.
