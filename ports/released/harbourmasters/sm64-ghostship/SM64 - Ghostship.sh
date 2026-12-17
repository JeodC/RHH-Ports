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

# Set variables
GAMEDIR="/$directory/ports/sm64-ghostship"
CONFIG="ghostship.cfg.json"

# Exports
export LD_LIBRARY_PATH="$GAMEDIR/libs:$LD_LIBRARY_PATH"
export SDL_GAMECONTROLLERCONFIG="$sdl_controllerconfig"

# Set up logging
cd $GAMEDIR
> "$GAMEDIR/log.txt" && exec > >(tee "$GAMEDIR/log.txt") 2>&1

# Permissions
$ESUDO chmod +x "$GAMEDIR/Ghostship"
$ESUDO chmod +x "$GAMEDIR/tools/otrgen"
$ESUDO chmod +x "$GAMEDIR/tools/torch"

# -------------------- BEGIN FUNCTIONS --------------------

unzip_assets() {
    [ -f "$GAMEDIR/assets.zip" ] || return 0

    SEVENZIP="$controlfolder/7zzs.${DEVICE_ARCH}"
    if [ ! -x "$SEVENZIP" ]; then
        pm_message "This port requires the latest version of PortMaster."
        return 1
    fi

    echo "Unpacking extractor assets..."
    $ESUDO rm -rf "$GAMEDIR/assets"
    if $ESUDO "$SEVENZIP" x -y "$GAMEDIR/assets.zip" -o"$GAMEDIR" >/dev/null; then
        $ESUDO rm -f "$GAMEDIR/assets.zip"
    else
        pm_show_error "Unable to unpack assets.zip."
        return 1
    fi
}

edit_json() {
    [ -f "$CONFIG" ] || return 0

    # Close the menu, force controller navigation, and correct the window
    # backend (3.0.0 renumbered the enum: Id 1 is now DX11, OpenGL moved to 2)
    sed -i -e 's/"Menu":[[:space:]]*1/"Menu": 0/' \
           -e 's/"gControlNav":[[:space:]]*[0-9]*/"gControlNav": 1/' \
           -e 's/"Id":[[:space:]]*1,/"Id": 2,/' \
           "$CONFIG"
}

# --------------------- END FUNCTIONS ---------------------

# Log origin
echo "[RHH-Ports]"

# Unpack shipped assets
unzip_assets || exit 1

# Edit json
edit_json

# Regenerate sm64.o2r if it is older than Ghostship
if [ -f "$GAMEDIR/sm64.o2r" ] && [ "$GAMEDIR/Ghostship" -nt "$GAMEDIR/sm64.o2r" ]; then
    echo "Notice: sm64.o2r is older than Ghostship. Forcing regeneration."
    rm -f "$GAMEDIR/sm64.o2r"
fi

# Generate sm64.o2r with Torch
if [ ! -f "$GAMEDIR/sm64.o2r" ]; then
    if find "$GAMEDIR/baseroms" "$GAMEDIR" -maxdepth 1 -type f -name "*.z64" | grep -q .; then
        if [ -f "$controlfolder/utils/patcher.txt" ]; then
            export PATCHER_FILE="$GAMEDIR/tools/otrgen"
            export PATCHER_GAME="$(basename "${0%.*}")"
            export PATCHER_TIME="under a minute"
            export controlfolder
            source "$controlfolder/utils/patcher.txt"
            pid=$(pidof gptokeyb) && [ -n "$pid" ] && $ESUDO kill -9 $pid
        else
            pm_message "This port requires the latest version of PortMaster."
        fi
    else
        pm_message "Missing ROM files! Can't generate o2r!"
    fi
fi

if [ ! -f "$GAMEDIR/sm64.o2r" ]; then
    echo "No o2r found, can't run the game!"
    pm_finish
    exit 1
fi

# Run the game
$GPTOKEYB "Ghostship" -c "ghostship.gptk" &
pm_platform_helper "$GAMEDIR/Ghostship" > /dev/null
./Ghostship

# Cleanup
rm -rf "$GAMEDIR/logs/"
pm_finish
