# Not rhh-base: SuperEngine needs C++20 <format> (GCC 13+), and rhh-base's
# focal has GCC 9.4.
FROM ubuntu:24.04

ENV DEBIAN_FRONTEND=noninteractive

RUN apt-get update && apt-get install -y --no-install-recommends \
        ca-certificates curl wget git file \
        build-essential pkg-config make cmake ninja-build \
        libsdl2-dev libsdl2-image-dev libsdl2-mixer-dev libsdl2-ttf-dev \
        libboost-program-options-dev libboost-serialization-dev \
        libboost-iostreams-dev libboost-filesystem-dev \
        libboost-log-dev libboost-date-time-dev libboost-system-dev \
        libgl1-mesa-dev libegl1-mesa-dev libgles2-mesa-dev \
        libvorbis-dev zlib1g-dev libfreetype6-dev gettext \
        libjpeg-dev \
        squashfs-tools \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /root
CMD ["bash"]
