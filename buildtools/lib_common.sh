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

# check_needed <binary> <libs_dir> [<libs staged for another staged lib>]
#   Fails unless every DT_NEEDED entry of <binary> is in <libs_dir> or
#   DEVICE_LIBS, and every lib in <libs_dir> is NEEDED by <binary> or named in
#   the third argument.
check_needed() {
    local bin=$1 libs_dir=$2 transitive=" ${3:-} " needed lib
    if [[ ! -f "$bin" ]]; then
        echo "ERROR: $bin not found"; return 1
    fi
    needed=$(readelf -d "$bin" | awk -F'[][]' '/NEEDED/ {print $2}')
    echo "Binary NEEDED:"; echo "$needed"
    echo "Staged:"; ls "$libs_dir"

    for lib in "$libs_dir"/*; do
        [[ -f "$lib" ]] || continue
        lib=${lib##*/}
        if ! grep -qx "$lib" <<< "$needed" && [[ "$transitive" != *" $lib "* ]]; then
            echo "ERROR: staged $lib but binary does not NEED it"; return 1
        fi
    done
    for lib in ${3:-}; do
        if [[ ! -f "$libs_dir/$lib" ]]; then
            echo "ERROR: transitive $lib missing from $libs_dir/"; return 1
        fi
    done
    while read -r lib; do
        [[ -z "$lib" ]] && continue
        if [[ ! -f "$libs_dir/$lib" && " $DEVICE_LIBS " != *" $lib "* ]]; then
            echo "ERROR: binary NEEDs $lib but it is neither staged nor a device lib"; return 1
        fi
    done <<< "$needed"
}
