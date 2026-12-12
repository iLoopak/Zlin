#!/bin/zsh
# Scripted play-test of „Poslední rozvoz“ in the desktop build. ./mission.command [name] [width] [height] [-realtime|-record]
set -eu
cd "${0:A:h}"
out="$PWD/Checks/${1:-mission}"
mkdir -p "$out"
./Build/Zlin-Rain.app/Contents/MacOS/Zlin -streetTest "$out" -mission -screen-fullscreen 0 -screen-width "${2:-1280}" -screen-height "${3:-720}" ${4:-} -logFile "$out/player.log" || true
grep -E "^(CHECK|MISSION|ATTENTION|PATROL|AUDIO|RECORD)" "$out/player.log" | grep -v "^ATTENTION +" || true
grep -q "MISSION PASS" "$out/player.log"
