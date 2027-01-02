# Builds D1X and D2X together from one DXX-Rebirth tree.
FROM rhh-base

RUN printf 'Acquire::ForceIPv4 "true";\nAcquire::Retries "5";\n' > /etc/apt/apt.conf.d/99force-ipv4

# DXX-Rebirth needs C++23 (GCC 13). Binaries link libstdc++ statically, so
# focal's glibc stays the runtime floor.
RUN apt update && apt install -y --no-install-recommends \
        gnupg software-properties-common \
 && add-apt-repository -y ppa:ubuntu-toolchain-r/test \
 && apt update && apt install -y --no-install-recommends \
        gcc-13 g++-13 libphysfs-dev libpng-dev libgles-dev

# Its SConstruct needs Python 3.10+ and focal has 3.8, with no PPA left for it.
ARG PYTHON_BUILD=20261215
ARG PYTHON_VERSION=3.12.16
ARG PYTHON_SHA256=71bdb4f0109369e12e46517eaf12b0b665164afa7742845e7bca9344ae66e7ae
RUN curl -fsSL --retry 5 -o /tmp/python.tar.gz \
        "https://github.com/astral-sh/python-build-standalone/releases/download/${PYTHON_BUILD}/cpython-${PYTHON_VERSION}%2B${PYTHON_BUILD}-aarch64-unknown-linux-gnu-install_only.tar.gz" \
 && echo "${PYTHON_SHA256}  /tmp/python.tar.gz" | sha256sum -c \
 && tar -xzf /tmp/python.tar.gz -C /opt \
 && rm /tmp/python.tar.gz \
 && /opt/python/bin/python3 -m venv /opt/scons \
 && /opt/scons/bin/pip install --no-cache-dir scons

# SDL 2.32 to link against. Devices provide libSDL2-2.0.so.0 at runtime.
ARG SDL2_TAG=release-2.32.0
RUN git clone --depth 1 --branch "$SDL2_TAG" https://github.com/libsdl-org/SDL.git /tmp/SDL2 \
 && cmake -S /tmp/SDL2 -B /tmp/SDL2/build -G Ninja -DCMAKE_BUILD_TYPE=Release \
        -DSDL_STATIC=OFF -DSDL_TEST=OFF \
 && cmake --build /tmp/SDL2/build \
 && cmake --install /tmp/SDL2/build \
 && rm -rf /tmp/SDL2

# FluidSynth for SDL_mixer's MIDI (the ports play HMP music through a
# soundfont). No audio drivers, D-Bus, readline or glib: SDL_mixer only uses
# the synth, and distro builds pull in PulseAudio, whose client libs need
# libX11. Shared and LGPL, so it ships as its own lib.
ARG FLUIDSYNTH_TAG=v2.6.4
RUN git clone --depth 1 --branch "$FLUIDSYNTH_TAG" https://github.com/FluidSynth/fluidsynth.git /tmp/fluidsynth \
 && cmake -S /tmp/fluidsynth -B /tmp/fluidsynth/build -G Ninja -DCMAKE_BUILD_TYPE=Release \
        -DCMAKE_C_COMPILER=gcc-13 -DCMAKE_CXX_COMPILER=g++-13 \
        -DBUILD_SHARED_LIBS=ON -Dosal=cpp11 \
        -Denable-alsa=OFF -Denable-aufile=OFF -Denable-dbus=OFF -Denable-ipv6=OFF \
        -Denable-jack=OFF -Denable-ladspa=OFF -Denable-libinstpatch=OFF \
        -Denable-libsndfile=OFF -Denable-midishare=OFF -Denable-network=OFF \
        -Denable-openmp=OFF -Denable-oss=OFF -Denable-pipewire=OFF \
        -Denable-pulseaudio=OFF -Denable-readline=OFF -Denable-sdl3=OFF \
        -Denable-systemd=OFF -Denable-native-dls=OFF -Denable-signalsmith=OFF \
        -DCMAKE_SHARED_LINKER_FLAGS="-static-libstdc++ -static-libgcc -Wl,--exclude-libs,ALL" \
        -DCMAKE_EXE_LINKER_FLAGS="-static-libstdc++ -static-libgcc" \
 && cmake --build /tmp/fluidsynth/build \
 && cmake --install /tmp/fluidsynth/build \
 && rm -rf /tmp/fluidsynth

# SDL_mixer with its bundled OGG/MP3/FLAC decoders and FluidSynth linked in,
# so nothing is loaded from the system at runtime.
ARG SDL2_MIXER_TAG=release-2.8.2
RUN git clone --depth 1 --branch "$SDL2_MIXER_TAG" https://github.com/libsdl-org/SDL_mixer.git /tmp/SDL_mixer \
 && cmake -S /tmp/SDL_mixer -B /tmp/SDL_mixer/build -G Ninja -DCMAKE_BUILD_TYPE=Release \
        -DSDL2MIXER_VENDORED=OFF -DSDL2MIXER_DEPS_SHARED=OFF \
        -DSDL2MIXER_SAMPLES=OFF -DSDL2MIXER_CMD=OFF \
        -DSDL2MIXER_FLAC=ON -DSDL2MIXER_FLAC_DRFLAC=ON -DSDL2MIXER_FLAC_LIBFLAC=OFF \
        -DSDL2MIXER_MP3=ON -DSDL2MIXER_MP3_MINIMP3=ON -DSDL2MIXER_MP3_MPG123=OFF \
        -DSDL2MIXER_VORBIS=STB \
        -DSDL2MIXER_MIDI=ON -DSDL2MIXER_MIDI_FLUIDSYNTH=ON -DSDL2MIXER_MIDI_FLUIDSYNTH_SHARED=OFF \
        -DSDL2MIXER_MIDI_NATIVE=OFF -DSDL2MIXER_MIDI_TIMIDITY=ON \
        -DSDL2MIXER_GME=OFF -DSDL2MIXER_MOD=OFF -DSDL2MIXER_OPUS=OFF -DSDL2MIXER_WAVPACK=OFF \
 && cmake --build /tmp/SDL_mixer/build \
 && cmake --install /tmp/SDL_mixer/build \
 && rm -rf /tmp/SDL_mixer

# SDL_image only decodes the games' PCX files. stb covers PNG and JPEG, so it
# needs no image libraries.
ARG SDL2_IMAGE_TAG=release-2.8.12
RUN git clone --depth 1 --branch "$SDL2_IMAGE_TAG" https://github.com/libsdl-org/SDL_image.git /tmp/SDL_image \
 && cmake -S /tmp/SDL_image -B /tmp/SDL_image/build -G Ninja -DCMAKE_BUILD_TYPE=Release \
        -DSDL2IMAGE_VENDORED=OFF -DSDL2IMAGE_DEPS_SHARED=OFF \
        -DSDL2IMAGE_SAMPLES=OFF -DSDL2IMAGE_TESTS=OFF -DSDL2IMAGE_BACKEND_STB=ON \
        -DSDL2IMAGE_AVIF=OFF -DSDL2IMAGE_JXL=OFF -DSDL2IMAGE_TIF=OFF -DSDL2IMAGE_WEBP=OFF \
 && cmake --build /tmp/SDL_image/build \
 && cmake --install /tmp/SDL_image/build \
 && rm -rf /tmp/SDL_image \
 && ldconfig
