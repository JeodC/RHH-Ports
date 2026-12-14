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
get_controls
[ -f "${controlfolder}/mod_${CFW_NAME}.txt" ] && source "${controlfolder}/mod_${CFW_NAME}.txt"

# Set variables
GAMEDIR="/$directory/ports/sonic.2"

# CD and set permissions
cd $GAMEDIR
> "$GAMEDIR/log.txt" && exec > >(tee "$GAMEDIR/log.txt") 2>&1
$ESUDO chmod +x "$GAMEDIR/RSDKv4" 2>/dev/null
$ESUDO chmod +x "$GAMEDIR/sonic2absolute" 2>/dev/null

# Exports
export LD_LIBRARY_PATH="/usr/lib:$GAMEDIR/libs":$LD_LIBRARY_PATH
export SDL_GAMECONTROLLERCONFIG="$sdl_controllerconfig"

get_res() {
    # RSDK default resolution
    BASE_WIDTH=424
    BASE_HEIGHT=240

    SCALE=$(( DISPLAY_HEIGHT / BASE_HEIGHT ))

    SCALED_WIDTH=$(( BASE_WIDTH * SCALE ))

    while [ $SCALED_WIDTH -gt $DISPLAY_WIDTH ]; do
        BASE_WIDTH=$(( BASE_WIDTH - 1 ))
        SCALED_WIDTH=$(( BASE_WIDTH * SCALE ))
    done

    WIDTH=$BASE_WIDTH

    if grep -q "^ScreenWidth=[0-9]\+" "$GAMEDIR/settings.ini"; then
        sed -i "s/^ScreenWidth=[0-9]\+/ScreenWidth=$WIDTH/" "$GAMEDIR/settings.ini"
    else
        echo "Possible invalid or missing settings.ini!"
    fi
}

# Adjust game resolution
get_res

# Extract Scripts and mod menu if needed
if [ -f "$GAMEDIR/Scripts.7z" ] && [ ! -d "$GAMEDIR/Scripts" ]; then
    echo "Extracting Scripts.7z..."
    if "$controlfolder/7zzs.${DEVICE_ARCH}" x -y -o"$GAMEDIR" "$GAMEDIR/Scripts.7z" >/dev/null 2>&1 \
       || 7z x -y -o"$GAMEDIR" "$GAMEDIR/Scripts.7z" >/dev/null 2>&1; then
        rm -f "$GAMEDIR/Scripts.7z"
    else
        echo "WARNING: failed to extract Scripts.7z; mod menu will not work."
    fi
fi

if [ -f "$GAMEDIR/mods.7z" ] && [ ! -d "$GAMEDIR/Scripts" ]; then
    echo "Extracting mods.7z..."
    if "$controlfolder/7zzs.${DEVICE_ARCH}" x -y -o"$GAMEDIR" "$GAMEDIR/mods.7z" >/dev/null 2>&1 \
       || 7z x -y -o"$GAMEDIR" "$GAMEDIR/mods.7z" >/dev/null 2>&1; then
        rm -f "$GAMEDIR/mods.7z"
    else
        echo "WARNING: failed to extract mods.7z; mod menu will not work."
    fi
fi

# Only run the patcher when there's actually Origins work to do
needs_patching=false
[ -f "$GAMEDIR/Sonic2u.rsdk" ]   && needs_patching=true
[ -f "$GAMEDIR/STH2_music.awb" ] && needs_patching=true
[ -f "$GAMEDIR/STH2_sfx.acb" ]   && needs_patching=true
[ -f "$GAMEDIR/HITE_sfx.acb" ]   && needs_patching=true
[ -f "$GAMEDIR/STH1_music.awb" ] && needs_patching=true
[ -f "$GAMEDIR/STH1_sfx.acb" ]   && needs_patching=true

if [ "$needs_patching" = "true" ]; then
    if [ -f "$controlfolder/utils/patcher.txt" ]; then
        export PATCHER_FILE="$GAMEDIR/tools/patchscript"
        export PATCHER_GAME="$(basename "${0%.*}")"
        export PATCHER_TIME="2-10 minutes"
        export controlfolder
        export ESUDO
        export DEVICE_ARCH
        chmod +x "$PATCHER_FILE"
        source "$controlfolder/utils/patcher.txt"
        $ESUDO kill -9 $(pidof gptokeyb) 2>/dev/null
    else
        echo "This port requires the latest version of PortMaster."
    fi
elif [ ! -f "$GAMEDIR/Data.rsdk" ] && [ ! -f "$GAMEDIR/Data/Game/GameConfig.bin" ]; then
    echo "ERROR: no game data found in $GAMEDIR."
    echo "Drop either a mobile Data.rsdk, or the Origins bundle"
    echo "(Sonic2u.rsdk + STH2_music.acb/awb + STH2_sfx.acb + HITE_sfx.acb"
    echo " + STH1_music.awb + STH1_sfx.acb for cues shared with Sonic 1)."
    exit 1
fi

# Binary selection:
#   sonic2absolute: spec58's RSDKv4 build for the Sonic 2 Absolute mod, used when
#                   its flag is on. Reads a mobile Data.rsdk or the loose Origins Data/.
#   RSDKv4:         everything else.
#
# GameType must match the chosen binary + data:
#   Absolute + mobile       -> GameType=0 (Standalone scripts), DataFile=Data.rsdk
#   RSDKv4   + Origins data -> GameType=1 (USE_ORIGINS branches), DataFile=Data.rsdk.disabled
#   RSDKv4   + mobile only  -> GameType=0, DataFile=Data.rsdk
# Disabling Data.rsdk keeps the engine on the loose Data/.
GAME=RSDKv4
GAMETYPE=0
DATAFILE=Data.rsdk
MENU_RECREATION=true
if [ -f "$GAMEDIR/sonic2absolute" ] \
   && grep -q "^Sonic2Absolute=true" "$GAMEDIR/mods/modconfig.ini" 2>/dev/null; then
    GAME=sonic2absolute
    GAMETYPE=0
    DATAFILE=Data.rsdk
    MENU_RECREATION=false
elif [ -f "$GAMEDIR/Data/Game/GameConfig.bin" ]; then
    GAMETYPE=1
    [ -f "$GAMEDIR/Data.rsdk" ] && DATAFILE=Data.rsdk.disabled
fi

# Mutex the mod sets. Menu Recreation and Sonic 2 Absolute both provide a menu
# system and can't run together. Absolute deletes the `Menu Recreation=` line on
# startup, so it may need re-inserting under [mods].
MODCFG="$GAMEDIR/mods/modconfig.ini"
if [ -f "$MODCFG" ]; then
    want="Menu Recreation=$MENU_RECREATION"
    if grep -q "^Menu Recreation=" "$MODCFG"; then
        sed -i "s/^Menu Recreation=.*/$want/" "$MODCFG"
    elif grep -q "^\[mods\]" "$MODCFG"; then
        sed -i "/^\[mods\]/a $want" "$MODCFG"
    else
        printf '[mods]\n%s\n' "$want" >> "$MODCFG"
    fi
fi

# Sync settings.ini to match. The Absolute binary deletes the GameType line on startup.
INI="$GAMEDIR/settings.ini"
if [ -f "$INI" ]; then
    if ! grep -q "^GameType=$GAMETYPE" "$INI"; then
        if grep -q "^GameType=" "$INI"; then
            sed -i "s/^GameType=[01]/GameType=$GAMETYPE/" "$INI"
        else
            sed -i "/^\[Game\]/a GameType=$GAMETYPE" "$INI"
        fi
        echo "settings.ini: GameType -> $GAMETYPE ($GAME)"
    fi
    if ! grep -q "^DataFile=$DATAFILE\$" "$INI"; then
        sed -i "s|^DataFile=.*|DataFile=$DATAFILE|" "$INI"
        echo "settings.ini: DataFile -> $DATAFILE"
    fi
fi

# Run the game
$GPTOKEYB "$GAME" -c "sonic.gptk" &
pm_platform_helper "$GAME" > /dev/null
"$GAMEDIR/$GAME"

# Cleanup
pm_finish
