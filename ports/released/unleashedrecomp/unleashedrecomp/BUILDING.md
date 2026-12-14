# Building Sonic Unleashed Recomp
The following are build steps taken in a WSL2 chroot for Debian bookworm (arm64), with a Windows 11 host. Your steps may be different depending on your build host. If in doubt, ask AI.

Upstream added Linux ARM64 support in November 2026 ([#1796](https://github.com/hedge-dev/UnleashedRecomp/pull/1796)), so DXCompiler no longer has to be built by hand and the toolchain needs no overrides.

Bookworm is the oldest Debian that works, because the prebuilt shader compiler needs glibc 2.34. Building on a newer distro raises the glibc version the binary needs, which can shut out older CFWs.

#### Gather core game files
You need some specific files to compile `UnleashedRecomp`. Use an existing release from [UnleashedRecomp Repo](https://github.com/hedge-dev/UnleashedRecomp/releases) and install the game. Go through the setup process and install Unleashed, the DLC, and all updates.

Verify the following files exist in `UnleashedRecomp/game` and `UnleashedRecomp/update` subdirectories:

```
default.xex
default.xexp
shader.ar
```

#### Set up repository
Install dependencies and clone the UnleashedRecomp repository:

```
apt update && apt upgrade
apt install build-essential git curl zip unzip tar pkg-config ninja-build autoconf automake libtool \
  clang-16 clang-tools-16 lld-16 llvm-16 \
  libx11-dev libxext-dev libwayland-dev libxkbcommon-dev libegl-dev libdrm-dev libgbm-dev libdbus-1-dev \
  libasound2-dev libpulse-dev libpipewire-0.3-dev libudev-dev
git clone --recurse-submodules https://github.com/hedge-dev/UnleashedRecomp.git
cd UnleashedRecomp
```

SDL is built from source and leaves out any backend whose headers are missing. Without the audio packages the port runs silent; without `libwayland-dev`, `libdrm-dev` and `libgbm-dev` it loses Wayland and KMSDRM.

Copy the three files from the first step to `./UnleashedRecompLib/private/`:

```
cp "/mnt/y/Sonic Unleashed Recomp/game/default.xex" ./UnleashedRecompLib/private/
cp "/mnt/y/Sonic Unleashed Recomp/game/shader.ar" ./UnleashedRecompLib/private/
cp "/mnt/y/Sonic Unleashed Recomp/update/default.xexp" ./UnleashedRecompLib/private/
```

Change `/mnt/y/Sonic Unleashed Recomp` to the path to your UnleashedRecomp installation.

#### Build UnleashedRecomp
From the repository root:

```
export PATH=/usr/lib/llvm-16/bin:$PATH
export CC=clang CXX=clang++
unset VCPKG_FORCE_SYSTEM_BINARIES

./thirdparty/vcpkg/bootstrap-vcpkg.sh
CMAKE=$(./thirdparty/vcpkg/vcpkg fetch cmake | tail -n1)
export PATH="$(dirname "$CMAKE"):$PATH"
cmake --version

cmake . --preset linux-release -DNFD_PORTAL=ON -DCMAKE_EXE_LINKER_FLAGS="-Wl,--as-needed"
cmake --build ./out/build/linux-release --target UnleashedRecomp --parallel $(nproc)
```

The two extra flags keep the binary down to system libraries (`libdbus-1`, `libstdc++` and glibc), so the port ships no `libs/`. `NFD_PORTAL` makes the installer's file dialog use D-Bus instead of GTK3 and its whole library stack. `--as-needed` drops X11 libraries that upstream links but never calls.

Upstream's toolchain file calls the unversioned `clang`, `clang++` and `ld.lld`. Putting `/usr/lib/llvm-16/bin` first in `PATH` points them at LLVM 16. Upstream CI uses LLVM 18, so if clang-16 fails to compile the source, install `clang-18` from [apt.llvm.org](https://apt.llvm.org) and use `/usr/lib/llvm-18/bin` instead.

Bookworm's own CMake (3.25) is too old for the project's presets, so the build uses the CMake that vcpkg downloads. `cmake --version` should report 4.4.0. Leave `VCPKG_FORCE_SYSTEM_BINARIES` unset: vcpkg now ships native arm64 tools, and forcing system binaries makes it build dependencies with the old system CMake.

Copy `out/build/linux-release/UnleashedRecomp/UnleashedRecomp` to the port folder `ports/unleashedrecomp`.

## Updating a clone built with the old steps
The old steps copied a hand-built `dxc-linux` and `libdxcompiler.so` into the XenosRecomp submodule. Upstream now tracks those paths, so `git submodule update` refuses to overwrite them. Clear them out first:

```
git -C tools/XenosRecomp/thirdparty/dxc-bin clean -ffdx
git pull
git submodule update --init --recursive
rm -rf out/
```

Then continue from "Build UnleashedRecomp".
