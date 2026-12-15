# Shared helpers for build.txt recipes, sourced at /root/buildtools/lib_common.sh
# (the RHH-Ports repo root is bind-mounted at /root inside the build container).

# Libraries every supported device provides. ld-linux-aarch64.so.1 is the
# dynamic loader. A recipe adds its own with DEVICE_LIBS+=" libfoo.so.1".
DEVICE_LIBS="libSDL2-2.0.so.0 libGLESv2.so.2 libz.so.1 \
             libc.so.6 libm.so.6 libpthread.so.0 libdl.so.2 librt.so.1 \
             libstdc++.so.6 libgcc_s.so.1 \
             ld-linux-aarch64.so.1"

# Retry git clone on transient HTTP 500s.
git_clone_retry() {
    local url="" target="" attempt
    for arg in "$@"; do
        case "$arg" in
            http*|git@*|ssh://*|git://*) url="$arg" ;;
            -*) ;;
            *) [[ -n "$url" ]] && target="$arg" ;;
        esac
    done
    if [[ -z "$target" && -n "$url" ]]; then
        target="${url##*/}"
        target="${target%.git}"
    fi
    for attempt in 1 2 3 4 5; do
        if git clone "$@"; then
            return 0
        fi
        [[ -n "$target" && -d "$target" ]] && rm -rf "$target"
        local delay=$((attempt * 5))
        echo "git clone failed (attempt $attempt); retrying in ${delay}s..." >&2
        sleep "$delay"
    done
    echo "git clone failed after 5 attempts" >&2
    return 1
}

# check_needed <binary>... <libs_dir>
#   Fails unless every DT_NEEDED entry of the binaries and staged libs is in
#   <libs_dir> or DEVICE_LIBS, and every lib in <libs_dir> is NEEDED by one of them.
check_needed() {
    local libs_dir=${!#} bins=("${@:1:$#-1}") staged=() needed bin lib
    for bin in "${bins[@]}"; do
        if [[ ! -f "$bin" ]]; then
            echo "ERROR: $bin not found"; return 1
        fi
    done
    for lib in "$libs_dir"/*; do
        if [[ -f "$lib" ]]; then staged+=("$lib"); fi
    done
    needed=$(readelf -d "${bins[@]}" "${staged[@]}" | awk -F'[][]' '/NEEDED/ {print $2}' | sort -u)
    echo "NEEDED:"; echo "$needed"
    echo "Staged:"; ls "$libs_dir"

    for lib in "${staged[@]}"; do
        lib=${lib##*/}
        if ! grep -qx "$lib" <<< "$needed"; then
            echo "ERROR: staged $lib but nothing NEEDs it"; return 1
        fi
    done
    while read -r lib; do
        [[ -z "$lib" ]] && continue
        if [[ ! -f "$libs_dir/$lib" && " $DEVICE_LIBS " != *" $lib "* ]]; then
            echo "ERROR: $lib is NEEDED but it is neither staged nor a device lib"; return 1
        fi
    done <<< "$needed"
}

# build_theoradec <libs_dir>
#   Stages libtheoradec.so.1 built without telemetry. Ubuntu's needs libcairo.so.2,
#   which most CFWs lack.
build_theoradec() {
    local libs_dir src=libtheora-1.1.1
    libs_dir=$(realpath "$1")
    curl -fsSLO --retry 5 https://downloads.xiph.org/releases/theora/$src.tar.bz2
    echo "b6ae1ee2fa3d42ac489287d3ec34c5885730b1296f0801ae577a35193d3affbc  $src.tar.bz2" | sha256sum -c
    tar xf $src.tar.bz2
    cd $src
    # The 2009 configure script doesn't know aarch64
    ./configure --build=aarch64-unknown-linux-gnu --disable-static --disable-telemetry \
        --disable-examples --disable-oggtest --disable-vorbistest --disable-sdltest \
        --disable-spec CFLAGS="-O2 -g0"
    make -j$(nproc) -C lib
    strip --strip-unneeded -o "$libs_dir/libtheoradec.so.1" lib/.libs/libtheoradec.so.1
    cd ..
}
