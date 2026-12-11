#!/usr/bin/env bash
# Turns Screenshots/demo/frame_*.png (from the DemoRecorder test) into Docs/demo.gif and Builds/trailer.mp4.
set -euo pipefail
cd "$(dirname "$0")/.."
in="Screenshots/demo/frame_%04d.png"
mkdir -p Docs Builds
# MP4: full quality, for the itch.io page / LinkedIn.
ffmpeg -y -loglevel error -framerate 30 -i "$in" -c:v libx264 -pix_fmt yuv420p -crf 18 Builds/trailer.mp4
# GIF: 12 fps, 640 px wide (GitHub stops rendering images over 10 MB), with a generated palette so colours stay clean. Shown at the top of the README.
ffmpeg -y -loglevel error -framerate 30 -i "$in" \
  -vf "fps=12,scale=640:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4" \
  Docs/demo.gif
echo "Docs/demo.gif $(du -h Docs/demo.gif | cut -f1) · Builds/trailer.mp4 $(du -h Builds/trailer.mp4 | cut -f1)"
