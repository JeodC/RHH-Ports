#!/bin/bash

XDG_DATA_HOME=${XDG_DATA_HOME:-$HOME/.local/share}

if [ -d "/opt/system/Tools/PortMaster/" ]; then
  controlfolder="/opt/system/Tools/PortMaster"
elif [ -d "/opt/tools/PortMaster/" ]; then
  controlfolder="/opt/tools/PortMaster"
elif [ -d "$XDG_DATA_HOME/PortMaster/" ]; then
  controlfolder="$XDG_DATA_HOME/PortMaster"
else
  controlfolder="/roms/ports/PortMaster"
fi

source $controlfolder/control.txt
[ -f "${controlfolder}/mod_${CFW_NAME}.txt" ] && source "${controlfolder}/mod_${CFW_NAME}.txt"
get_controls

# Variables
GAMEDIR="/$directory/ports/fieldsofmistria"
APP="$GAMEDIR/gamedata/Fields of Mistria.app"
BINARY="$APP/Contents/MacOS/FieldsOfMistria"

# CD and set log
cd "$GAMEDIR"
> "$GAMEDIR/log.txt" && exec > >(tee "$GAMEDIR/log.txt") 2>&1

# Check for game files
if [ ! -f "$BINARY" ]; then
  pm_message "Game files not found. See README.md for installation instructions."
  sleep 5
  pm_finish
  exit 1
fi

# Check if we need to patch the game
FOM_STAMP="$(md5sum "$BINARY" "$GAMEDIR/tools/patch_gml.py" "$GAMEDIR"/tools/scripts/*.gml)"
if [ "$FOM_STAMP" != "$(cat "$GAMEDIR/gamedata/.patched" 2>/dev/null)" ]; then
  if [ -f "$controlfolder/utils/patcher.txt" ]; then
    export PATCHER_FILE="$GAMEDIR/tools/patchscript"
    export PATCHER_GAME="$(basename "${0%.*}")"
    export PATCHER_TIME="1 to 5 minutes"
    export GAMEDIR APP FOM_STAMP controlfolder ESUDO DEVICE_ARCH
    chmod +x "$PATCHER_FILE"
    source "$controlfolder/utils/patcher.txt"
    $ESUDO kill -9 $(pidof gptokeyb)
  else
    pm_message "This port requires the latest version of PortMaster."
  fi
fi

# Bail if the patch failed
if [ "$FOM_STAMP" != "$(cat "$GAMEDIR/gamedata/.patched" 2>/dev/null)" ]; then
  pm_finish
  exit 1
fi

# Display loading splash
chmod +x "$GAMEDIR/tools/splash"
[ "$CFW_NAME" == "muOS" ] && $ESUDO "$GAMEDIR/tools/splash" "$GAMEDIR/splash.png" 1
$ESUDO "$GAMEDIR/tools/splash" "$GAMEDIR/splash.png" 30000 &

# SDL3 shim
if [ -n "$SDL_VIDEODRIVER" ]; then
  export SDL3SHIM_SDL2_VIDEODRIVER="$SDL_VIDEODRIVER"
  export SDL_VIDEODRIVER=sdl2
fi
if [ -n "$SDL_AUDIODRIVER" ]; then
  export SDL3SHIM_SDL2_AUDIODRIVER="$SDL_AUDIODRIVER"
  export SDL_AUDIODRIVER=sdl2
fi

# Exports
export LD_LIBRARY_PATH="$GAMEDIR/libs:$LD_LIBRARY_PATH"
export SDL_GAMECONTROLLERCONFIG="$sdl_controllerconfig"
export MACHISMO_CONFIG="$GAMEDIR/conf/machismo.conf"
export MACHISMO_GL_PROFILE=es
export MACHISMO_HOME="$HOME"
export MACHISMO_PALETTE_TEXTURES=1
export MALLOC_ARENA_MAX=2
# glibc's defaults, but setting them stops it from raising them
export MALLOC_MMAP_THRESHOLD_=131072
export MALLOC_TRIM_THRESHOLD_=131072

# Share the pages of lists the game fills with one value
export MACHISMO_SHARE_PAGES=1
# Return freed memory to the system after loading
export MACHISMO_TRIM_HEAP=1

# Bind saves
mkdir -p "$GAMEDIR/saves/FieldsOfMistria" "$HOME/Library/Application Support"
bind_directories "$HOME/Library/Application Support/FieldsOfMistria" "$GAMEDIR/saves/FieldsOfMistria"

# ROCKNIX's default layout maps A, B, X and Y by their print, not their position
case "$sdl_controllerconfig" in
  *"# nintendo layout"*) export RHH_SWAP_FACE_GLYPHS=1 ;;
esac

# Audio enumeration fallback
FOM_ASOUNDRC=""
if command -v aplay >/dev/null 2>&1 \
   && ! aplay -L 2>/dev/null | grep -qx default \
   && pidof pipewire >/dev/null 2>&1 \
   && [ ! -e "$HOME/.asoundrc" ]; then
  cp -f "$GAMEDIR/tools/asound-default.conf" "$HOME/.asoundrc" && FOM_ASOUNDRC="1"
  echo "Audio: exposed a hinted pipewire 'default' via ~/.asoundrc"
fi

# Point FMOD at the CFW's default ALSA device when there is no PulseAudio server
if ! pidof pipewire-pulse pulseaudio >/dev/null 2>&1; then
  for conf in /usr/share/alsa/alsa.conf /etc/alsa/alsa.conf; do
    if [ -f "$conf" ]; then
      export ALSA_CONFIG_PATH="$conf:$GAMEDIR/tools/asound-fom.conf"
      export FMOD_ALSA_DEVICE=fom_default
      echo "Audio: FMOD uses ALSA 'default' via fom_default"
      break
    fi
  done
fi

# Run the game
chmod +x "$GAMEDIR/bin/machismo"
$GPTOKEYB "machismo" &
pm_platform_helper "$GAMEDIR/bin/machismo" > /dev/null
"$GAMEDIR/bin/machismo" "$BINARY"

# Cleanup
$ESUDO pkill -9 -f "$GAMEDIR/tools/splash" 2>/dev/null
[ "$FOM_ASOUNDRC" = "1" ] && rm -f "$HOME/.asoundrc"
pm_finish
