"""Optional MP4 contact playback for the designer. Never used by the runner."""

import argparse
import os
import subprocess

from player_sim import replay, reports, viewer
from player_sim.storage import ROOT, config, require, safe, uid


def select_steps(timeline, steps):
    """Preserve every input between the requested bounds and the first before-view."""
    if not steps:
        return "replay.mp4", timeline
    first, last = steps
    require(1 <= first <= last and last - first < len(timeline), "invalid replay range")
    selected = [row for row in timeline if first <= row["step"] <= last]
    require([r["step"] for r in selected] == list(range(first, last + 1)), "missing steps")
    return f"replay-{first}-{last}.mp4", selected


def export(run, timeline, label, steps=None):
    filename, timeline = select_steps(timeline, steps)
    require(timeline, "no inputs to show")
    title = {
        "live model": "Silent model",
        "live model · experimental turn layout": "Silent model (experimental turns)",
        "guided": "Guided control",
        "synthetic fixture": "Synthetic",
    }[label]
    views = [timeline[0]["before"]]
    filters = [
        "pad=iw:ih+56:0:0:color=0x12191a",
        f"drawtext=font=monospace:text='{title}  /  accelerated replay':"
        "fontsize=18:fontcolor=0xb5c6c0:x=w-tw-24:y=h-35",
    ]
    first = timeline[0]["step"]
    labels = ["Opening view" if first == 1 else f"Before step {first:02d}"]
    for row in timeline:
        views.append(row["after"])
        action = row["action"]
        key = " + ".join(action["keys"]) or "pause"
        labels.append(f"Step {row['step']:02d}  /  after {key}")
    for i, text in enumerate(labels):
        filters.append(
            f"drawtext=font=monospace:text='{text}':fontsize=22:"
            f"fontcolor=0xf3cc81:x=24:y=h-37:enable='eq(n,{i})'"
        )
    filters.append("fps=12")
    tmp = safe(run / (uid() + ".mp4"))
    try:
        command = [
            "ffmpeg",
            "-v",
            "error",
            "-n",
            "-f",
            "image2pipe",
            "-vcodec",
            "png",
            "-framerate",
            "1/2",
            "-i",
            "pipe:0",
            "-an",
            "-vf",
            ",".join(filters),
            "-c:v",
            "libx264",
            "-threads",
            "2",
            "-crf",
            "15",
            "-pix_fmt",
            "yuv420p",
            "-movflags",
            "+faststart",
            str(tmp),
        ]
        with subprocess.Popen(command, stdin=subprocess.PIPE) as child:
            for view in views:
                child.stdin.write(replay.image(run, view))
            child.stdin.close()
            require(child.wait() == 0, "FFmpeg failed")
        return tmp.replace(safe(run / filename))
    finally:
        tmp.unlink(missing_ok=True)


if __name__ == "__main__":
    os.umask(0o077)
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--run", required=True)
    args.add_argument("--offline", required=True, action="store_true")
    args.add_argument("--steps", type=int, nargs=2, metavar=("FIRST", "LAST"))
    requested = args.parse_args()
    run = replay.resolve(requested.run, config()["campaign"])
    require(run.is_relative_to(ROOT), "private local playback only")
    summary, _ = reports.generate(run)
    print(export(run, summary["timeline"], viewer.label(summary), requested.steps))
