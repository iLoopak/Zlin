#!/bin/zsh
set -eu
cd "${0:A:h}"
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
command -v ffmpeg >/dev/null || { echo 'Pro vytvoření MP4 je potřeba FFmpeg.'; exit 1; }
./check.command people-frames 1440 832 -recordCast
ffmpeg -v error -framerate 30 -start_number 0 -i Checks/people-frames/%04d.png -frames:v 320 \
    -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -y Checks/locomotion.mp4
