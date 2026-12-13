#!/usr/bin/env bash
# Independent offline mesh/pose checks. Never starts or installs Unity.
set -euo pipefail
cd "$(dirname "$0")"
here=$PWD
root="$(cd ../.. && pwd)"
export RESOURCE_PATH="$root/District/Assets/Resources"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
lab="$here/RigLab/bin/Release/net8.0/RigLab.dll"
dotnet build RigLab/RigLab.csproj -c Release --disable-build-servers
dest="$root/Build/PortraitCheck"
mkdir -p "$dest"
cd "$dest"
capture(){
    local label=$1 mode=$2
    shift 2
    mkdir -p "$label"
    (cd "$label"; ZANKA_ASSET="$mode" dotnet "$lab" "$@") > "$label.log"
    test "$(wc -l < "$label/pose-checksum.txt")" -eq 304
}
for tier in street close; do
    base=original-$tier
    test=portrait-$tier
    capture "$base" "" "-$tier-cast"
    capture "$test" "" "-$tier-cast" -zanka-portrait
    for file in jindra.bin extra.bin pose-checksum.txt; do cmp "$base/$file" "$test/$file"; done
    if cmp -s "$base/stand.bin" "$test/stand.bin"; then echo "Unchanged subject: $tier"; exit 1; fi
    for mode in missing bad truncated nan overflow; do
        capture fallback "$mode" "-$tier-cast" -zanka-portrait
        for file in stand.bin head-local.bin evening.bin intro612.bin pose-checksum.txt; do
            cmp "$base/$file" "fallback/$file"
        done
    done
    head -2 "$test.log"
    echo "PASS: $tier · 304 rig poses, unchanged guest and Jindra, five asset failures"
done
