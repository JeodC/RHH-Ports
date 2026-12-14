#!/bin/bash

# Shared build driver for RHH-Ports buildtools/
# Usage: ./build_port.sh <portdir>
# where <portdir> is e.g. buildtools/ports/sonic/rsdkv4/rsdkv4

set -e

HOSTROOT=`pwd`
DOCKERROOT=/root
BUILDTOOLS=$HOSTROOT/buildtools

PORTDIR=$1
PORTNAME=`basename $PORTDIR`
SRCDIR=$PORTDIR/src
SETUPSCRIPT=$BUILDTOOLS/docker-setup.sh
PRODUCTSCRIPT=$SRCDIR/retrieve-products.txt
BUILDSCRIPT=$SRCDIR/build.txt

# The port's src/Dockerfile, or else the nearest one in an ancestor dir, such as
# a port group's shared buildtools/ports/harbourmasters/Dockerfile.
DOCKERFILE=$SRCDIR/Dockerfile
_d=$SRCDIR
while [ ! -f "$DOCKERFILE" ]; do
    _d=$(dirname "$_d")
    if [ "$_d" = "." ] || [ "$_d" = "/" ]; then
        break
    fi
    DOCKERFILE=$_d/Dockerfile
done
if [ ! -f "$DOCKERFILE" ]; then
    echo "ERROR: no Dockerfile found for $PORTDIR (looked in src/ and shared ancestor dirs)" >&2
    exit 1
fi

BUILDDIR=build-port
CONTAINER=$PORTNAME-build

cleanup() {
    [ "${KEEP_BUILD:-0}" = 1 ] && return
    docker rm -f $CONTAINER >/dev/null 2>&1 || true
    if [ -z "$CI" ] && [ "$CONTAINER" != gmloadernext-build ]; then
        docker rmi $CONTAINER >/dev/null 2>&1 || true
        docker image prune -f >/dev/null 2>&1 || true
    fi
}
trap cleanup EXIT

if grep -q '^FROM rhh-base' "$DOCKERFILE"; then
    if ! docker image inspect rhh-base >/dev/null 2>&1; then
        echo "Building rhh-base image..."
        docker build --platform linux/aarch64 -t rhh-base -f $BUILDTOOLS/Dockerfile.base $BUILDTOOLS
    fi
fi

# Clean the shared staging dir, or a previous port in the same run leaks its
# src/* and build outputs into this one.
docker rm -f $CONTAINER 2>/dev/null || true
sudo rm -rf $HOSTROOT/$BUILDDIR
mkdir -p $HOSTROOT/$BUILDDIR
cd $HOSTROOT/$BUILDDIR
cp $HOSTROOT/$SRCDIR/* .
cp "$HOSTROOT/$DOCKERFILE" ./Dockerfile

bash $SETUPSCRIPT $CONTAINER

sleep 5

docker exec -e FORCE_HEAD=${FORCE_HEAD:-false} -e REPO_URL -e REF $CONTAINER /bin/bash -c "cd $BUILDDIR && bash $DOCKERROOT/$BUILDSCRIPT"

bash $HOSTROOT/$PRODUCTSCRIPT $HOSTROOT/$BUILDDIR $HOSTROOT/$PORTDIR
