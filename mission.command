#!/bin/zsh
# ./mission.command [name] [width] [height] [-storyCheck|-odvozCheck|-barumkaCheck|-nocniCheck|-myckaCheck|-kotelnaCheck|-storyGuideCheck|-realtime|-record] [additional player options]
set -eu
cd "${0:A:h}"
out="$PWD/Checks/${1:-mission}"
mkdir -p "$out"
expected=MISSION
for arg in "${@:4}"; do
    if [[ "$arg" == -storyCheck ]]; then expected=RANNI; fi
    if [[ "$arg" == -odvozCheck ]]; then expected=ODVOZ; fi
    if [[ "$arg" == -barumkaCheck ]]; then expected=BARUMKA; fi
    if [[ "$arg" == -nocniCheck ]]; then expected=NOCNI; fi
    if [[ "$arg" == -kotelnaCheck ]]; then expected=KOTELNA; fi
    if [[ "$arg" == -myckaCheck ]]; then expected=MYCKA; fi
    if [[ "$arg" == -storyGuideCheck ]]; then expected=GUIDE; fi
done
# A missing or crashed build must never reuse the previous run's PASS marker.
log="$out/player.log"
: > "$log"
rc=0
./Build/Zlin-Rain.app/Contents/MacOS/Zlin -streetTest "$out" -mission -screen-fullscreen 0 -screen-width "${2:-1280}" -screen-height "${3:-720}" "${@:4}" -logFile "$log" || rc=$?
grep -E "^(CHECK|MISSION|RANNI|ODVOZ|BARUMKA|NOCNI|MYCKA|KOTELNA|GUIDE|ATTENTION|PATROL|AUDIO|RECORD)" "$log" | grep -v "^ATTENTION +" || true
if (( rc != 0 )); then exit "$rc"; fi
grep -q "^$expected PASS" "$log"
