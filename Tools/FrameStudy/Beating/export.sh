#!/bin/bash
# Preserve the player's own mix. No retiming or fabricated silent tracks.
set -euo pipefail
for stem in "$@"; do
    test -s "$stem.mkv" && test -s "$stem.f32" || { echo "Missing capture at $stem" >&2; exit 1; }
    read -r rate channels enabled <<<"$(cat "$stem.audio")"
    test "$enabled" == True
    ffmpeg -nostdin -n -loglevel error -i "$stem.mkv" -f f32le -ar "$rate" -ac "$channels" -i "$stem.f32" \
        -c:v libx264 -crf 14 -preset fast -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 \
        -vf scale=out_color_matrix=bt709:flags=accurate_rnd+full_chroma_int \
        -c:a aac -b:a 192k -movflags +faststart "$stem.mp4"
    ffprobe -v error -show_entries stream=codec_name,width,height,nb_frames,duration -of csv "$stem.mp4"
done
