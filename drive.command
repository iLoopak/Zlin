#!/bin/zsh
set -eu
cd "${0:A:h}"
game="$PWD/Build/Zlin-Rain.app/Contents/MacOS/Zlin"
if [[ ! -x "$game" ]]; then
    print >&2 "Nejdřív vytvoř macOS build: ./build.command"
    exit 2
fi
if [[ "${1:-}" == -driveFeelCheck ]]; then
    shift
    out="$PWD/Checks/drive-feel"
    mkdir -p "$out"
    : > "$out/player.log"
    rc=0
    "$game" -batchmode -nographics -driveFeelCheck -logFile "$out/player.log" "$@" || rc=$?
    grep -E "^(DRIVE FEEL|CHECK)" "$out/player.log" || true
    if (( rc != 0 )); then exit "$rc"; fi
    grep -q '^DRIVE FEEL PASS$' "$out/player.log"
else
    exec "$game" -driveFeel -screen-fullscreen 0 "$@"
fi
