#!/usr/bin/env python3
"""Build full control-by-control reels and short action-only loops at normal speed."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile

import capture


GROUPS = {
    "Camp": [
        "Set-Hearth",
        "Camp-Hearth",
        "Hearth-Nozzle",
        "Shade-Awning",
        "Place-Bedroll",
        "Sleep",
        "Peatlantern",
        "Glow-Quartz"
    ],
    "Storage": [
        "Set-Box",
        "Store-Cord",
        "Set-Guard",
        "Assign-Guard",
        "Set-Chest",
        "Store-Spike"
    ],
    "Timber": [
        "Timber-Wall",
        "Gripfrond",
        "Set-Door",
        "Close-Door",
        "Hinged-Door",
        "Iron-Spike",
        "Field-Haft",
        "Cargo-Sled"
    ],
    "Routes": [
        "Sounding-Rod",
        "Silver-Sand",
        "Ironshod-Boots",
        "Hush-Strip",
        "Hand-Bellows",
        "Lampvein-Fan"
    ],
    "Devices": [
        "Charge-Rod",
        "Discharge",
        "Groundwire",
        "Load-Trap",
        "Spring-Trap"
    ]
}


def build(folder, out, name, recipes):
    shots = GROUPS[name]
    capture.join(folder, name, recipes, shots, preview=False)
    movie = out / (name + ".mp4")
    (folder / movie.name).replace(movie)
    font = os.getenv("TOOL_FONT", "/System/Library/Fonts/Supplemental/Verdana Bold.ttf")
    cmd = ["ffmpeg", "-v", "error", "-nostdin", "-y"]
    filters = []
    with tempfile.TemporaryDirectory() as d:
        raw = Path(d) / "actions.rgb"
        with raw.open("wb") as stream:
            for i, shot in enumerate(shots):
                recipe = recipes[shot]
                start = recipe["action_frame"]
                frames = capture.sequence(recipe)[2]
                end = min(frames, start + 65)
                if shot in ("Spring-Trap", "Hush-Strip", "Shade-Awning", "Place-Bedroll", "Peatlantern"):
                    end = frames
                title = recipe["captions"][0]
                # Exclude setup and captions from the loop. Take the real
                # menu close and complete recovery at the source frame rate.
                filters = [f"trim=start_frame={start}:end_frame={end}", "setpts=PTS-STARTPTS",
                           "crop=400:210:530:358", "fps=25", "scale=600:316:flags=neighbor",
                           "pad=600:364:0:0:0x0d1a18",
                           "drawbox=x=17:y=329:w=4:h=22:color=0xd8ad62:t=fill",
                           f"drawtext=fontfile={font}:text='{title}':fontsize=20:fontcolor=0xf6e6bf:x=33:y=340-text_h/2",
                           f"drawtext=fontfile={font}:text='{i+1} / {len(shots)}':fontsize=16:fontcolor=0xb5d2bf:x=580-text_w:y=340-text_h/2"]
                subprocess.run(cmd + ["-i", str(folder / (shot + ".mp4")), "-vf", ",".join(filters),
                                      "-an", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=stream, check=True)
        preview = movie.with_suffix(".gif")
        graph = "split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none"
        subprocess.run(cmd + ["-f", "rawvideo", "-s", "600x364", "-pix_fmt", "rgb24", "-r", "25",
                              "-i", str(raw), "-filter_complex", graph, "-loop", "0", str(preview)], check=True)
    for path in (movie, preview):
        subprocess.run(cmd + ["-xerror", "-i", str(path), "-f", "null", "-"], check=True)
        print(path, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("clips", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("groups", nargs="*")
    args = parser.parse_args()
    recipes = json.loads(Path(__file__).with_name("field.json").read_text())
    assert sorted(recipes) == sorted(shot for group in GROUPS.values() for shot in group)
    args.out.mkdir(exist_ok=True, parents=True)
    for group in args.groups or GROUPS:
        build(args.clips, args.out, group, recipes)
