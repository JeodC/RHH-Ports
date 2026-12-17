# Shared product-retrieval helpers for HarbourMasters ports.
#
# Sourced by each port's src/retrieve-products.txt. The retrieve script runs
# on the host (not in the build container) after the build completes, with
# cwd = RHH-Ports repo root.
#
# Provides:
#   retrieve_init                set up SRCDIR/DESTDIR/PROJECT_BUILD/PROJECT_SRC
#   copy_binary                  copy the main port binary from build dir
#   copy_o2r                     copy the generated .o2r (warn if missing)
#   copy_extra                   copy any extra build-dir file (e.g. gamecontrollerdb.txt)
#   copy_torch                   copy the TorchExternal torch binary to tools/torch
#   stamp_project_version        copy a recipe file with upstream's project() VERSION filled in
#   package_source_zip           zip paths straight out of the project source tree
#   package_build_zip            zip paths from a directory inside the build tree
#   replace_libs                 replace DESTDIR/libs with PROJECT_BUILD/libs
#   package_soh_extractor_zip    SoH/2s2h-style assets/extractor.zip
#   package_torch_assets         Torch-style tools/torch + tools/assets.zip + tools/config.yml

set -e

# retrieve_init <SRCDIR> <DESTDIR>
#
# Sets globals: SRCDIR, DESTDIR, PROJECT_SRC, PROJECT_BUILD.
# Cd's into DESTDIR (matches the build_port.sh contract).
retrieve_init() {
    SRCDIR=$1
    DESTDIR=$2
    PROJECT_SRC="$SRCDIR/project"
    PROJECT_BUILD="$PROJECT_SRC/build"

    if [[ -z "$DESTDIR" || ! -d "$DESTDIR" ]]; then
        echo "retrieve_init: DESTDIR not found: $DESTDIR"
        exit 1
    fi
    cd "$DESTDIR"
}

# copy_binary <build-relative-path>
#   Copies $PROJECT_BUILD/<rel> to $DESTDIR/<basename>.
copy_binary() {
    local rel=$1
    local src="$PROJECT_BUILD/$rel"
    if [[ ! -f "$src" ]]; then
        echo "copy_binary: ERROR: $src not found"
        exit 1
    fi
    cp "$src" "$DESTDIR/"
}

# copy_binary_opt <build-relative-path>
#   Same as copy_binary, but skips a missing file (Spaghettify.pdb).
copy_binary_opt() {
    local rel=$1
    local src="$PROJECT_BUILD/$rel"
    if [[ -f "$src" ]]; then
        cp "$src" "$DESTDIR/"
    else
        echo "copy_binary_opt: $src not found, skipping"
    fi
}

# copy_o2r <build-relative-path>
#   Same shape as copy_binary; warns (does not error) if absent.
copy_o2r() {
    local rel=$1
    local src="$PROJECT_BUILD/$rel"
    if [[ -f "$src" ]]; then
        cp "$src" "$DESTDIR/"
    else
        echo "copy_o2r: WARNING: no .o2r at $src"
    fi
}

# copy_extra <build-relative-path> [<dest-name>]
copy_extra() {
    local rel=$1
    local dest=${2:-$(basename "$rel")}
    local src="$PROJECT_BUILD/$rel"
    if [[ ! -f "$src" ]]; then
        echo "copy_extra: ERROR: $src not found"
        exit 1
    fi
    cp "$src" "$DESTDIR/$dest"
}

copy_torch() {
    local src="$PROJECT_BUILD/TorchExternal/src/TorchExternal-build/torch"
    if [[ ! -f "$src" ]]; then
        echo "copy_torch: ERROR: $src not found"
        exit 1
    fi
    mkdir -p "$DESTDIR/tools"
    cp "$src" "$DESTDIR/tools/torch"
}

stamp_project_version() {
    local src="$SRCDIR/$1" dest="$DESTDIR/$2" version
    if ! grep -qF '@PROJECT_VERSION@' "$src" 2>/dev/null; then
        echo "stamp_project_version: ERROR: no @PROJECT_VERSION@ in $src"
        exit 1
    fi
    version=$(sed -nE 's/^project\([^ ]+ VERSION ([0-9]+\.[0-9]+\.[0-9]+).*/\1/p' "$PROJECT_SRC/CMakeLists.txt" | head -n 1)
    if [[ -z "$version" ]]; then
        echo "stamp_project_version: ERROR: no project() VERSION in $PROJECT_SRC/CMakeLists.txt"
        exit 1
    fi
    mkdir -p "$(dirname "$dest")"
    sed "s/@PROJECT_VERSION@/$version/g" "$src" > "$dest"
    chmod +x "$dest"
}

package_source_zip() {
    local dest=$1
    shift
    local out="$DESTDIR/$dest"

    local p
    for p in "$@"; do
        if [[ ! -e "$PROJECT_SRC/$p" ]]; then
            echo "package_source_zip: ERROR: $PROJECT_SRC/$p not found"
            exit 1
        fi
    done

    mkdir -p "$(dirname "$out")"
    rm -f "$out"
    (cd "$PROJECT_SRC" && zip -r "$out" "$@")
}

# package_build_zip <dest> <build-relative-dir> <paths...>
package_build_zip() {
    local dest=$1 base="$PROJECT_BUILD/$2"
    shift 2
    local out="$DESTDIR/$dest"

    local p
    for p in "$@"; do
        if [[ ! -e "$base/$p" ]]; then
            echo "package_build_zip: ERROR: $base/$p not found"
            exit 1
        fi
    done

    mkdir -p "$(dirname "$out")"
    rm -f "$out"
    (cd "$base" && zip -r "$out" "$@")
}

# replace_libs
#   Wipe DESTDIR/libs and replace with PROJECT_BUILD/libs.
replace_libs() {
    rm -rf "$DESTDIR/libs"
    cp -r "$PROJECT_BUILD/libs" "$DESTDIR/"
}

copy_tcc_runtime() {
    local src="$PROJECT_BUILD/.tcc"
    if [[ ! -d "$src" ]]; then
        echo "copy_tcc_runtime: WARNING: no .tcc at $src"
        return 0
    fi
    rm -rf "$DESTDIR/.tcc"
    cp -r "$src" "$DESTDIR/.tcc"
}

# package_soh_extractor_zip <extractor-src-rel> <xml-src-rel>
#   Contents of <extractor-src> at the zip root + the <xml-src> directory itself.
package_soh_extractor_zip() {
    local extractor_rel=$1 xml_rel=$2
    local extractor_src="$PROJECT_SRC/$extractor_rel"
    local xml_src="$PROJECT_SRC/$xml_rel"

    if [[ ! -d "$extractor_src" || ! -d "$xml_src" ]]; then
        echo "package_soh_extractor_zip: WARNING: extractor or xml dir missing, skipping"
        return 0
    fi

    local stage="$DESTDIR/assets/tmp_zip"
    mkdir -p "$DESTDIR/assets"
    rm -rf "$stage"
    mkdir -p "$stage"

    cp -r "$extractor_src/." "$stage/"
    cp -r "$xml_src" "$stage/"

    # zip -r updates an existing archive rather than replacing it, which would
    # leave entries from a previous build's layout behind.
    rm -f "$DESTDIR/assets/extractor.zip"
    (cd "$stage" && zip -r "$DESTDIR/assets/extractor.zip" ./*)
    rm -rf "$stage"
}

# package_torch_assets <project-asset-dirs...>
#   Stage tools/torch + tools/config.yml (if present), zip the listed asset
#   dirs into tools/assets.zip. Preserves any non-staged files already in
#   DESTDIR/tools (otrgen, portVersion, etc.).
package_torch_assets() {
    copy_torch

    rm -f "$DESTDIR/tools/assets.zip" "$DESTDIR/tools/config.yml"

    if [[ -f "$PROJECT_SRC/config.yml" ]]; then
        cp "$PROJECT_SRC/config.yml" "$DESTDIR/tools/"
    fi

    (cd "$PROJECT_SRC" && zip -r "$DESTDIR/tools/assets.zip" "$@")
}
