#!/usr/bin/env python3
"""Queue gameplay input, encode a completed take or join encoded takes in order."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile


def queue(folder, text):
    if not (folder / "scene.txt").is_file():
        raise SystemExit("Wait for [Walk] Ready and use that session directory.")
    index = 0
    while (folder / f"run-{index}.txt").exists():
        index += 1
    with tempfile.NamedTemporaryFile("w", dir=folder, delete=False) as tmp:
        tmp.write(text + "\n")
    try:
        os.link(tmp.name, folder / f"run-{index}.txt")
    finally:
        Path(tmp.name).unlink()
    print(f"Command {index} queued. Input sequences write take-{index+1}.")


def sequence(recipe):
    frames = recipe["lead"]
    command = [f"None/{frames}"]
    presses = []
    for key, count in recipe["beats"]:
        if count < 2 or not re.fullmatch("[a-zA-Z0-9]+", key) or key.startswith("Prep"):
            raise ValueError("Expected an Input System key and a duration of at least two frames")
        presses.append((frames, key))
        command.append(f"{key}/2")
        if count > 2:
            command.append(f"None/{count-2}")
        frames += count
    command.append(f"None/{recipe['end']}")
    return "film " + " ".join(command), presses, frames + recipe["end"]


def controls(recipe, keys):
    title, before, hints, result = recipe["captions"]
    rows = [(0, "", before)]
    group, last = -1, None
    for start, key in keys:
        if key != last or key == "Enter":
            group += 1
            repeats = 0
        repeats += 1
        label = key.replace("Arrow", "").upper()
        rows.append((start, label if repeats == 1 else f"{label} x{repeats}", hints[group]))
        last = key
    if group + 1 != len(hints):
        raise ValueError("Use one instruction per repeated key group and one per Enter confirmation")
    rows.append((keys[-1][0] + 49, "", result))
    filters = ["pad=iw:1200:0:0:0x0c1718", "drawbox=x=0:y=1080:w=iw:h=3:color=0x61664b:t=fill",
               "drawbox=x=44:y=1115:w=6:h=51:color=0xf4c95d:t=fill"]
    font = os.getenv("TOOL_FONT", "/System/Library/Fonts/Supplemental/Verdana Bold.ttf")

    def text(value, x, size, color, when=""):
        if any(c in value for c in "'\\:%\n"):
            raise ValueError("Use simple captions without quotes, escapes, colons or percentages")
        filters.append(f"drawtext=fontfile={font}:text='{value}':fontsize={size}:fontcolor=0x{color}:x={x}:y=1140-text_h/2{when}")
    text(title, 76, 40, "f2ce71")
    for i, (start, button, hint) in enumerate(rows):
        stop = rows[i+1][0] - 1 if i+1 < len(rows) else 99999
        when = f":enable='between(n,{start},{stop})'"
        if button:
            filters.append("drawbox=x=547:y=1105:w=242:h=71:color=0xf7e7c3:t=fill"+when)
            text(button, "668-text_w/2", 36, "132226", when)
        text(hint, 832 if button else 547, 38 if button else 41,
             "a8e5bb" if i+1 == len(rows) else "f6f3e3", when)
    return ",".join(filters)


def check_action(folder, recipe):
    """A key sequence is not evidence of a successful transaction."""
    if "gesture" not in recipe:
        return
    commits = set()
    for line in (folder / "state.tsv").read_text(encoding="utf-8-sig").splitlines():
        # Message log entries can span several lines.
        match = re.match(r"^(\d+)\tcommit (\w+) ", line)
        if match:
            commits.add((int(match[1]), match[2]))
    if len(commits) != 1:
        raise ValueError(f"Expected one successful action, saw {commits}")
    frame, gesture = commits.pop()
    if gesture != recipe["gesture"] or frame > recipe["action_frame"] + 2:
        raise ValueError(f"Wrong action or timing in {folder.name}: {gesture} on {frame}")


def encode(folder, name, recipe, out):
    check_action(folder, recipe)
    _, keys, frames = sequence(recipe)
    actual = [(int(n), k) for n, k in (line.split() for line in (folder / "keys.tsv").read_text(encoding="utf-8-sig").splitlines())]
    if keys != actual or len(list(folder.glob("*.png"))) != frames:
        raise SystemExit("Key timing or frame count differs. Check take number, completion and recipe.")
    audio, = folder.glob("mix-*.f32")
    if not audio.stat().st_size:
        raise SystemExit("AudioRenderer did not capture a mix.")
    rate = audio.stem.split("-")[1]
    out.mkdir(parents=True, exist_ok=True)
    movie = out / (name+".mp4")
    cmd = ["ffmpeg", "-v", "error", "-nostdin", "-y"]
    subprocess.run(cmd + ["-framerate", "60", "-i", str(folder/"%04d.png"), "-f", "f32le", "-ar", rate,
                          "-ac", "2", "-i", str(audio), "-vf", controls(recipe, actual), "-c:v", "libx264",
                          "-preset", "veryfast", "-crf", "14", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
                          "-c:a", "aac", "-b:a", "160k", "-af",
                          f"apad,atrim=end_sample={round(frames * int(rate) / 60)}", str(movie)], check=True)
    finish(movie, [recipe])


def join(folder, name, recipes, names, preview=True):
    if len(names) < 2 or name in names:
        raise SystemExit("Give at least two input names and a distinct output name.")
    movie = folder / (name+".mp4")
    inputs, trims, streams = [], [], []
    for i, entry in enumerate(names):
        path = folder / (entry+".mp4")
        frames = sequence(recipes[entry])[2]
        count = subprocess.check_output(["ffprobe", "-v", "error", "-select_streams", "v:0",
                                         "-show_entries", "stream=nb_frames", "-of", "csv=p=0", str(path)])
        if int(count) != frames:
            raise SystemExit(f"Frame count differs for {entry}. Check recipe and export.")
        inputs.extend(["-threads", "2", "-i", str(path)])
        trims.append(f"[{i}:a]atrim=duration={frames/60},asetpts=PTS-STARTPTS[a{i}]")
        streams.append(f"[{i}:v][a{i}]")
    graph = ";".join(trims + ["".join(streams)+f"concat=n={len(names)}:v=1:a=1[v][a]"])
    subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-filter_complex_threads", "4", *inputs,
                    "-filter_complex", graph, "-map", "[v]", "-map", "[a]", "-c:v", "libx264",
                    "-preset", "veryfast", "-crf", "15", "-pix_fmt", "yuv420p", "-r", "60",
                    "-movflags", "+faststart", "-c:a", "aac", "-b:a", "160k", str(movie)], check=True)
    if preview:
        finish(movie, [recipes[entry] for entry in names])


def finish(movie, recipes):
    cmd = ["ffmpeg", "-v", "error", "-nostdin", "-y"]
    preview = movie.with_suffix(".gif")
    cuts, frames = [], 0
    for recipe in recipes:
        _, keys, length = sequence(recipe)
        x, y = recipe["crop"]
        cuts.append((frames, "1920:1080:0:0"))
        for at, crop in recipe.get("menus", [[keys[1][0], "1440:810:10:64"]]):
            cuts.append((frames+at, crop))
        cuts.append((frames+keys[-1][0], f"640:360:{x}:{y}"))
        frames += length
    parts = [f"[0:v]split={len(cuts)+1}[foot]"+"".join(f"[s{i}]" for i in range(len(cuts))),
             "[foot]crop=1920:120:0:1080,scale=768:48:flags=lanczos[f]"]
    for i, (start, crop) in enumerate(cuts):
        end = cuts[i+1][0] if i+1 < len(cuts) else frames
        scale = "neighbor" if i == len(cuts)-1 else "lanczos"
        parts.append(f"[s{i}]trim=start_frame={start}:end_frame={end},setpts=PTS-STARTPTS,crop={crop},scale=768:432:flags={scale},setsar=1[v{i}]")
    parts.append("".join(f"[v{i}]" for i in range(len(cuts)))+f"concat=n={len(cuts)}:v=1:a=0[g]")
    parts.extend(["[g][f]vstack=inputs=2:shortest=1,fps=25,split[a][b]",
                  "[a]palettegen=stats_mode=full[p]", "[b][p]paletteuse=dither=none[gif]"])
    subprocess.run(cmd + ["-i", str(movie), "-filter_complex", ";".join(parts), "-map", "[gif]",
                          "-loop", "0", str(preview)], check=True)
    for path in (movie, preview):
        subprocess.run(cmd + ["-xerror", "-i", str(path), "-f", "null", "-"], check=True)
        print(path)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("send", "film", "encode", "join"))
    parser.add_argument("folder", type=Path, help="Session for send/film, take-N for encode, media directory for join")
    parser.add_argument("action", help="Command string for send, recipe key for film/encode, output stem for join")
    parser.add_argument("--clips", nargs="+", help="Ordered recipe keys for join")
    parser.add_argument("--recipes", type=Path, default=Path(__file__).with_name("flow.json"))
    parser.add_argument("--out", type=Path, default=Path("exports"))
    args = parser.parse_args()
    if args.mode == "send":
        queue(args.folder, args.action)
    elif args.mode == "join":
        join(args.folder, args.action, json.loads(args.recipes.read_text()), args.clips or [])
    else:
        selected = json.loads(args.recipes.read_text())[args.action]
        if args.mode == "film":
            queue(args.folder, sequence(selected)[0])
        else:
            encode(args.folder, args.action, selected, args.out)
