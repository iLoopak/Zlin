#!/bin/zsh
set -eu
cd "${0:A:h}"
game="$PWD/Build/Zlin-Rain.app/Contents/MacOS/Zlin"
if [[ ! -x "$game" ]]; then
    print >&2 "Nejdřív vytvoř macOS build: ./build.command"
    exit 2
fi
if [[ "${1:-}" == -driveFeelCheck || "${1:-}" == -driveReserveCheck || "${1:-}" == -bodyWearCheck || "${1:-}" == -parkedWearCheck ]]; then
    flag="$1"
    shift
    out="$PWD/Checks/drive-feel"
    prefix="DRIVE FEEL"
    if [[ "$flag" == -driveReserveCheck ]]; then
        out="$PWD/Checks/drive-reserve"
        prefix="DRIVE RESERVE"
    fi
    if [[ "$flag" == -bodyWearCheck || "$flag" == -parkedWearCheck ]]; then
        out="$PWD/Checks/body-wear"
        prefix="BODY WEAR"
    fi
    mkdir -p "$out"
    : > "$out/player.log"
    rc=0
    "$game" -batchmode -nographics "$flag" -logFile "$out/player.log" "$@" || rc=$?
    grep -E "^($prefix|CHECK)" "$out/player.log" || true
    if (( rc != 0 )); then exit "$rc"; fi
    grep -q "^$prefix PASS$" "$out/player.log"
else
    exec "$game" -driveFeel -screen-fullscreen 0 "$@"
fi
