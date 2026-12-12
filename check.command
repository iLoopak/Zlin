#!/bin/zsh
set -eu
cd "${0:A:h}"
out="$PWD/Checks/${1:-rain}"
mkdir -p "$out"
./Build/Zlin-Rain.app/Contents/MacOS/Zlin -streetTest "$out" -screen-fullscreen 0 -screen-width "${2:-1440}" -screen-height "${3:-833}" "${4:--realtime}" "${@:5}" -logFile "$out/player.log"
grep "ROUTE PASS" "$out/player.log"
