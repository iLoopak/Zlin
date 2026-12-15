#!/usr/bin/env bash
# C# mesh + pose regression. Unity's renderer and the actual scene are not emulated.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=${DAGMAR_QA:-"$PWD/Build/DagmarQA"}
mkdir -p "$work"
work=$(cd "$work" && pwd)
export RESOURCE_PATH="$PWD/District/Assets/Resources"
unset ZANKA_ASSET
dotnet build Tools/DagmarPortrait/Probe.csproj -c Release --disable-build-servers
lab="$PWD/Tools/DagmarPortrait/bin/Release/net8.0/Probe.dll"

run() {
    local state=$1 expected=$2
    shift 2
    mkdir -p "$work/$state"
    (cd "$work/$state" && dotnet "$lab" "$@" >pass.log)
    grep -F "Dagmar · $expected" "$work/$state/pass.log"
}
both() {
    local tier=$1
    shift
    run "old-$tier" "stock · $tier" -dagmar-original "$@"
    run "new-$tier" "new · $tier" "$@"
    for record in controls.txt pose-checksum.txt; do
        cmp "$work/old-$tier/$record" "$work/new-$tier/$record"
    done
    test "$(wc -l < "$work/new-$tier/controls.txt")" -eq 16
    test "$(wc -l < "$work/new-$tier/pose-checksum.txt")" -eq 240
    for dump in stand.bin stride.bin; do
        if cmp -s "$work/old-$tier/$dump" "$work/new-$tier/$dump"; then
            echo "no change: $tier $dump" >&2
            exit 1
        fi
    done
}
both street
both close -close-cast
dotnet "$lab" -lineup
dotnet "$lab" -lineup -street-cast -dagmar-proof
dotnet "$lab" -lineup -dagmar-proof -dagmar-original

# Build throwaway resource roots, never change the project's .bytes in place.
fixture=$(mktemp -d "$work/faults.XXXXXX")
for mode in missing wrong-tag truncated nan bad-index; do
    python3 - "$RESOURCE_PATH" "$fixture" "$mode" <<'PY'
from pathlib import Path
import struct,sys
source,target=map(Path,sys.argv[1:3])
mode=sys.argv[3]
for f in source.glob("ZankaPortrait*.bytes"):
    link=target/f.name
    if not link.exists():link.symlink_to(f)
if mode!="missing":
    path=source/"DagmarPortraitStreet.bytes"
    b=bytearray(path.read_bytes())
    if mode=="wrong-tag":b[:4]=b"ZP02"
    if mode=="truncated":b=b[:-1]
    if mode=="nan":struct.pack_into("<f",b,20,float("nan"))
    if mode=="bad-index":b[-2:]=b"\xff\xff"
    (target/path.name).write_bytes(b)
PY
    RESOURCE_PATH="$fixture" run fallback "stock · street"
    for file in stand.bin stride.bin controls.txt pose-checksum.txt; do
        cmp "$work/old-street/$file" "$work/fallback/$file"
    done
    echo "$mode: identical to procedural"
done

# Optional offline image pairs: same pose cache, lights, film, lens and unscaled crop.
if [[ ${1:-} == --render ]]; then
    for state in old-street new-street; do
        blender -b -t 3 --disable-autoexec --python-exit-code 1 \
            --python Tools/ZankaPortrait/compare.py -- "$work/$state" "$work/$state-images" \
            --views dagmar,dagmar-side,dagmar-mid,dagmar-body,dagmar-back,dagmar-play \
            --samples 5 --matte-proof
    done
fi
echo "Dagmar: PASS · two tiers, 16 controls, 240 poses per tier, 5 fault cases."
