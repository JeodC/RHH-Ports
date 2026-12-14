#!/bin/bash
set -e

# Builds the port's image and starts a long-running container for build_port.sh
# to `docker exec` into.
#
# Usage: docker-setup.sh <container-name>
#   Run from the staging dir build_port.sh fills with the port's src/ files.

NAME=$1
ARCH=aarch64

docker build --platform linux/${ARCH} -t ${NAME} .

if tty -s; then
  echo INTERACTIVE
  docker run -it -v `realpath ..`:/root --name=${NAME} --hostname=${NAME} \
    ${NAME}
else
  echo NONINTERACTIVE
  docker run -d -v `realpath ..`:/root --name=${NAME} --hostname=${NAME} \
    ${NAME} sleep infinity
fi
