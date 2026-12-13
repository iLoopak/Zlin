#!/usr/bin/env bash
# Run verify.sh first. All poses are the in-repo meshes and skeleton samples;
# the light and camera in these diagnostic renders are approximations, not Unity.
set -euo pipefail
cd "$(dirname "$0")"
here=$PWD
cd ../../Build/PortraitCheck
capture(){
    local label=$1 scene=$2 light=$3 views=$4
    [ -s "$label/pose-checksum.txt" ]
    blender -b --threads "${THREADS:-3}" --disable-autoexec --python-exit-code 1 \
        --python "$here/compare.py" -- "$label" "$label-$scene" --samples 6 \
        "$light" --views "$views" > "$label-$scene.log"
}
for model in portrait original; do
    capture "$model-street" cafe --cafe-proof counter,turn
    capture "$model-street" flat --matte-proof walk,back,cafe,intro
    capture "$model-close" flat --matte-proof portrait,profile,apron,after-hours,body,fullback
done
