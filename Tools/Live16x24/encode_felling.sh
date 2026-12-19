#!/bin/bash
# The recorder emits one native-size PNG per rendered frame and Unity's master mix.
set -euo pipefail
if [[ $# != 2 ]]; then
    echo "Usage: bash $0 Library/Felling/TAKE OUTPUT.mp4" >&2
    exit 2
fi
take=$1
mix=("$take"/mix-*.f32)
frames=("$take"/*.png)
if [[ ${#frames[@]} != 1800 || ${#mix[@]} != 1 || ! -s ${mix[0]} ]]; then
    echo "Expected a complete 30-second take at 60 fps with one audio stream." >&2
    exit 1
fi
format=${mix[0]##*/mix-}
format=${format%.f32}
ffmpeg -hide_banner -loglevel warning -n -framerate 60 -i "$take/%04d.png" \
    -f f32le -ar "${format%-*}" -ac "${format#*-}" -i "${mix[0]}" \
    -vf 'scale=1920:1080:flags=neighbor:out_color_matrix=bt709,setsar=1' \
    -c:v libx264 -crf 15 -preset fast -pix_fmt yuv420p -colorspace bt709 \
    -color_primaries bt709 -color_trc bt709 -fps_mode passthrough \
    -c:a aac -b:a 256k -af volume=5dB -movflags +faststart "$2"
