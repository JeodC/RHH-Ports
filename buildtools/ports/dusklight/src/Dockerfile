# Trixie, since Dusklight uses <format> and that needs libstdc++ 13+. Glibc
# floor is 2.41, matching port.json's min_glibc.
FROM debian:trixie

ENV DEBIAN_FRONTEND=noninteractive

# Mirrors upstream Dusklight's CI install step. Aurora's vendored SDL3 fails
# configure on any missing subsystem.
# llvm-19 is for llvm-ar-19, since plain ar can't index the ThinLTO bitcode from
# build.txt's IPO. Without it abseil fails on `CMAKE_CXX_COMPILER_AR-NOTFOUND`.
RUN apt-get update && apt-get install -y --no-install-recommends \
        ca-certificates wget curl git zip unzip pkg-config \
        build-essential cmake ninja-build make \
        clang-19 lld-19 llvm-19 clang-tools-19 \
        libvulkan-dev \
        libcurl4-openssl-dev libpng-dev libfreetype-dev libjpeg-dev \
        libgtk-3-dev \
        libssl-dev zlib1g-dev libglu1-mesa-dev libdbus-1-dev \
        libxi-dev libxrandr-dev libxinerama-dev libxcursor-dev libxss-dev \
        libx11-xcb-dev libxkbcommon-dev libwayland-dev libdecor-0-dev \
        libasound2-dev libpulse-dev libudev-dev libusb-1.0-0-dev \
        libpipewire-0.3-dev libncurses-dev \
        autoconf automake libtool python3 python3-markupsafe \
    && update-alternatives --install /usr/bin/ld.lld ld.lld /usr/bin/ld.lld-19 100 \
    && update-alternatives --install /usr/bin/lld lld /usr/bin/lld-19 100 \
    && rm -rf /var/lib/apt/lists/*

# Aurora builds nod (Rust) from source, since linux-aarch64 has no prebuilt
# release. rustup's stable matches what nod is tested against.
# /opt, not $HOME/.cargo: docker-setup.sh bind-mounts the repo over /root.
ENV CARGO_HOME=/opt/cargo \
    RUSTUP_HOME=/opt/rustup
RUN curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs \
        | sh -s -- -y --default-toolchain stable --profile minimal --no-modify-path \
    && /opt/cargo/bin/rustc --version
ENV PATH="/opt/cargo/bin:${PATH}"

WORKDIR /root

CMD ["bash"]
