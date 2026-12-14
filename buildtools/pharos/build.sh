#!/bin/bash
# Pharos PyInstaller build.

set -e

PYTHON_MIN=3.11
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
SOURCE_DIR="$SCRIPT_DIR/app"
DIST_DIR="$SCRIPT_DIR/dist"
BUILD_DIR="$SCRIPT_DIR/build"

# ---- Python version gate ---------------------------------------------------
PYTHON_BIN=""
for cand in python3.13 python3.12 python3.11 python3; do
    bin=$(command -v "$cand" || true)
    [ -z "$bin" ] && continue
    ver_major=$("$bin" -c 'import sys; print(sys.version_info.major)')
    ver_minor=$("$bin" -c 'import sys; print(sys.version_info.minor)')
    if [ "$ver_major" -ge 3 ] && [ "$ver_minor" -ge 11 ]; then
        PYTHON_BIN="$bin"
        break
    fi
done
if [ -z "$PYTHON_BIN" ]; then
    echo "No Python $PYTHON_MIN+ found." >&2
    echo "On Ubuntu/Debian: sudo apt install python3.11 python3.11-venv" >&2
    echo "If unavailable in apt: add the deadsnakes PPA first:" >&2
    echo "  sudo add-apt-repository ppa:deadsnakes/ppa && sudo apt update" >&2
    exit 1
fi
PYTHON_VER=$($PYTHON_BIN -c 'import sys; print(f"{sys.version_info.major}.{sys.version_info.minor}")')
echo "Using Python $PYTHON_VER at $PYTHON_BIN"

# ---- System build deps -----------------------------------------------------
# PyInstaller calls objdump on Linux; bullseye-slim doesn't ship binutils.
if command -v apt-get >/dev/null 2>&1 && ! command -v objdump >/dev/null 2>&1; then
    sudoer=""
    if [ "$(id -u)" -ne 0 ] && command -v sudo >/dev/null 2>&1; then
        sudoer="sudo"
    fi
    echo "Installing binutils (needed by PyInstaller for objdump)"
    $sudoer apt-get -o Acquire::Check-Valid-Until=false -o Acquire::Retries=5 update -qq
    $sudoer env DEBIAN_FRONTEND=noninteractive \
        apt-get -o Acquire::Retries=5 install -y -q binutils >/dev/null
fi

# ---- Python deps -----------------------------------------------------------
$PYTHON_BIN -m pip install --upgrade pip
$PYTHON_BIN -m pip install --upgrade -r "$SCRIPT_DIR/requirements.txt"

# ---- Build -----------------------------------------------------------------
rm -rf "$DIST_DIR" "$BUILD_DIR"
cd "$SCRIPT_DIR"

# Headless, so no SDL2. --name matches DAEMON_NAME in service.py.
pyinstaller \
    --onefile \
    --clean \
    --noconfirm \
    --name pharos-daemon \
    --distpath "$DIST_DIR" \
    --workpath "$BUILD_DIR/daemon" \
    --specpath "$BUILD_DIR/daemon" \
    "$SOURCE_DIR/daemon.py"

# Pharos carries the daemon as a resource. libSDL2 is the CFW's (the launcher sets PYSDL2_DLL_PATH).
pyinstaller \
    --onefile \
    --clean \
    --noconfirm \
    --name Pharos \
    --collect-all sdl2 \
    --add-data "$SOURCE_DIR/fonts:fonts" \
    --add-data "$SOURCE_DIR/resources:resources" \
    --add-binary "$DIST_DIR/pharos-daemon:." \
    --paths "$SOURCE_DIR" \
    --distpath "$DIST_DIR" \
    --workpath "$BUILD_DIR/pharos" \
    --specpath "$BUILD_DIR/pharos" \
    "$SOURCE_DIR/main.py"

# Only Pharos is published
rm -f "$DIST_DIR/pharos-daemon"

echo
echo "Build complete: $DIST_DIR/Pharos"
ls -lh "$DIST_DIR/Pharos"
