#!/usr/bin/env bash
# Builds sigrok-pico (PulseView "raspberrypi-pico" driver firmware) for the
# Raspberry Pi Pico 2 with the dig24 channel mapping of the LogicAnalyzer board.
#
# Usage: ./build.sh            -> out/sigrok-pico_pico2_dig24.uf2
# Needs: git, cmake, ninja (or make), python3, gcc/g++, arm-none-eabi-gcc
#        (Ubuntu/WSL: sudo apt install git cmake ninja-build python3 build-essential gcc-arm-none-eabi libnewlib-arm-none-eabi libstdc++-arm-none-eabi-newlib)
set -euo pipefail

SIGROK_PICO_REPO=https://github.com/pico-coder/sigrok-pico.git
SIGROK_PICO_COMMIT=9b7d1442be236d38c87959eb1475ce17a6e2cdd9   # 2026-08-07 "Build with RLE encoding fix"
PICO_SDK_REPO=https://github.com/raspberrypi/pico-sdk.git
PICO_SDK_TAG=2.1.1
PICO_BOARD=pico2

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORK="${WORK_DIR:-$HERE/.work}"
OUT="$HERE/out"

for tool in git cmake python3 arm-none-eabi-gcc; do
    command -v "$tool" >/dev/null || { echo "Missing tool: $tool" >&2; exit 1; }
done
GENERATOR=()
command -v ninja >/dev/null && GENERATOR=(-G Ninja)

mkdir -p "$WORK" "$OUT"

# pico-sdk (only TinyUSB is needed among the submodules)
if [ ! -d "$WORK/pico-sdk/.git" ]; then
    git clone --depth 1 -b "$PICO_SDK_TAG" "$PICO_SDK_REPO" "$WORK/pico-sdk"
    git -C "$WORK/pico-sdk" submodule update --init --depth 1 lib/tinyusb
fi

# sigrok-pico at the pinned commit, reset to a clean tree, then patched
if [ ! -d "$WORK/sigrok-pico/.git" ]; then
    git clone "$SIGROK_PICO_REPO" "$WORK/sigrok-pico"
fi
git -C "$WORK/sigrok-pico" fetch -q origin
git -C "$WORK/sigrok-pico" checkout -q -f "$SIGROK_PICO_COMMIT"
git -C "$WORK/sigrok-pico" clean -q -fdx
git -C "$WORK/sigrok-pico" apply "$HERE/dig24.patch"

SRC="$WORK/sigrok-pico/pico_sdk_sigrok"
BUILD="$WORK/build"
rm -rf "$BUILD"
PICO_SDK_PATH="$WORK/pico-sdk" cmake -S "$SRC" -B "$BUILD" "${GENERATOR[@]}" \
    -DPICO_BOARD="$PICO_BOARD" -DCMAKE_BUILD_TYPE=Release
cmake --build "$BUILD" -j"$(nproc 2>/dev/null || echo 4)"

cp "$BUILD/pico_sdk_sigrok.uf2" "$OUT/sigrok-pico_${PICO_BOARD}_dig24.uf2"
echo
echo "Firmware: $OUT/sigrok-pico_${PICO_BOARD}_dig24.uf2"
