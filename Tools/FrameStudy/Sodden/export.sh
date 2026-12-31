#!/bin/bash
# The unmodified game mix (48 kHz) and each 60 Hz frame share one
# integer MP4 clock. One frame is exactly 800 ticks. With the default
# millisecond movie clock the final edit may end partway into a tick.
set -euo pipefail
for stem in "$@"; do
    test -s "$stem.mkv" && test -s "$stem.f32" && test -f "$(dirname "$stem")/done"
    test "$(cat "$stem.audio")" = '48000 2 True'
    test "$(ffprobe -v error -select_streams v:0 -show_entries stream=avg_frame_rate -of csv=p=0 "$stem.mkv")" = '60/1'
    ffmpeg -nostdin -n -xerror -loglevel error -i "$stem.mkv" -f f32le -ar 48000 -ac 2 -i "$stem.f32" \
        -c:v libx264 -crf 14 -preset fast -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 \
        -vf scale=out_color_matrix=bt709:flags=accurate_rnd+full_chroma_int \
        -c:a aac -b:a 192k -video_track_timescale 48000 -movie_timescale 48000 -movflags +faststart "$stem.mp4"
    ffprobe -v error -show_entries stream=codec_name,width,height,nb_frames,duration -of csv "$stem.mp4"
done
