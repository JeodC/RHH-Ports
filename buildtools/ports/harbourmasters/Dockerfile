FROM rhh-base

RUN printf 'Acquire::ForceIPv4 "true";\nAcquire::Retries "5";\n' > /etc/apt/apt.conf.d/99force-ipv4

# Clang-18 from LLVM's apt script, since focal's clang is too old. Every
# HarbourMasters port builds with it.
RUN apt update && apt install -y --no-install-recommends \
        gnupg software-properties-common
RUN for attempt in 1 2 3 4 5; do \
        wget -4 https://apt.llvm.org/llvm.sh && break; \
        echo "llvm.sh fetch failed (attempt $attempt); retrying" >&2; sleep $((attempt * 5)); \
    done && \
    test -s llvm.sh && \
    chmod +x llvm.sh && \
    ./llvm.sh 18 && \
    rm llvm.sh

# Autotools (opusfile's build), explicit libstdc++ version pin.
RUN apt install -y --no-install-recommends \
        libstdc++-10-dev autoconf automake libtool

# libsdl2-dev, libsdl2-net-dev, libopus-dev and libopusfile-dev are left out
# on purpose: lib_build.sh builds them from source into /usr/local.
# libssl-dev is for opusfile's ./configure (HTTPS URL fetching).
RUN apt install -y --no-install-recommends \
        libpng-dev libzip-dev \
        libogg-dev libvorbis-dev \
        libssl-dev \
        libboost-dev libopengl-dev \
        nlohmann-json3-dev libtinyxml2-dev libspdlog-dev \
        zipcmp zipmerge ziptool

ENV CC=clang-18
ENV CXX=clang++-18
ENV LD=lld-18
