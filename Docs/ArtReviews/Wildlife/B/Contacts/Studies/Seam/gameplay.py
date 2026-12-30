"""Extract and compare two unmodified player recordings. Needs FFmpeg, zstd and Pillow.

Use python3 -B gameplay.py BR8 BR9, with paths to both capture directories.
The script writes two gameplay sheets and a timed clip beside this file.
"""
from bisect import bisect_right
import hashlib
import json
from pathlib import Path
from statistics import mean
import subprocess
import sys

from PIL import Image

from seam import DARK, HERE, projection, screen

SHOTS = ("08CW", "08CE", "08CM")
BASE = "Live16x24 wild grove_lantern_moth"


def complete(build):
    return all((build / "bplain" / (shot + suffix)).is_file()
               for shot in SHOTS for suffix in (".rgb.sha256", ".cells.png"))


def source_xy(tile, x, y):
    # 80 x 66 crop around the moth's center, with the measured tile transform.
    u = 31 - x if tile["m00"] == -1.0 else x
    return 24 + u + round(16 * tile["m03"]), 17 + y - round(16 * tile["m13"])


def gap(crop, tile, index):
    """Mean of two vertical wing-minus-body differences in 8-bit grayscale."""
    gray = crop.convert("L")
    x, y, _ = DARK[index][-1]
    rows = []
    for u in (x + 2, x + 3):
        rows.append(gray.getpixel(source_xy(tile, u, y + 1))
                    - gray.getpixel(source_xy(tile, u, y)))
    return mean(rows)


def read(build, shot):
    path = build / "bplain" / shot
    data = json.loads(path.with_suffix(".json").read_text())
    meta, frames = data["meta"], data["frames"]
    assert meta["raw"] == "RGB24 bottom-up" and meta["trigger"] == 18
    assert (meta["width"], meta["height"], meta["scale"]) == (1280, 800, 1)
    assert (meta["sx"], meta["sy"]) == (328, 244)
    assert meta["map"] == "Overworld.2.3.0" and meta["worldSeed"] == "65"
    assert meta["tick"] == 3610 and meta["seed"] == (14 if shot == "08CM" else 2)
    assert (meta["ax"], meta["ay"]) == (20, 8)
    assert (meta["tx"], meta["ty"]) == (21 if shot == "08CE" else 19, 8)
    assert data["result"]["hpLoss"] == (0 if shot == "08CM" else 2)
    poses = (5, 6, 2, 3, 4) if shot == "08CM" else (0, 1, 2, 3, 4)
    keys = [17] + [n for n in range(18, len(frames))
                   if frames[n]["tile"]["name"] != frames[n - 1]["tile"]["name"]]
    keys = keys[:7]
    expected = [BASE] + [f"Wild strike 9 {p}" for p in poses] + [BASE]
    assert [frames[n]["tile"]["name"] for n in keys] == expected, (shot, keys)
    assert keys[1] == 18
    crops, values, torso, playback = {}, [], [], []
    digest = hashlib.sha256()
    command = ["zstd", "-dc", str(path) + ".rgb.zst"]
    with subprocess.Popen(command, stdout=subprocess.PIPE) as proc:
        for n in range(meta["count"]):
            raw = proc.stdout.read(1280 * 800 * 3)
            assert len(raw) == 1280 * 800 * 3
            digest.update(raw)
            frame = Image.frombytes("RGB", (1280, 800), raw, "raw", "RGB", 0, -1)
            playback.append(frame.crop((248, 204, 408, 284)))
            if shot == "08CM" and 17 <= n <= 41:
                low, high = frame.crop((304, 242, 320, 246)).convert("L").getextrema()
                torso.append(high - low)
            if not 17 <= n <= keys[-1]:
                continue
            if n in (17, 18, 23, 32):
                png = Image.open(str(path) + f"-{n}.png").convert("RGB")
                assert frame.tobytes() == png.tobytes()
            crops[n] = frame.crop((288, 211, 368, 277))
            if keys[1] <= n < keys[3]:
                tile = frames[n]["tile"]
                assert tile["m00"] == (-1 if shot == "08CE" else 1)
                assert tile["m03"] == (1 / 16 if shot == "08CM" else 0)
                assert tile["m13"] == 0
                index = int(tile["name"].split()[-1])
                values.append((n, gap(crops[n], tile, index)))
    assert proc.returncode == 0
    assert digest.hexdigest() == Path(str(path) + ".rgb.sha256").read_text().split()[0]
    wall = [round(1000 * (frames[n]["wall"] - frames[18]["wall"]), 1) for n in keys]
    print(shot, "samples", keys, "ms", wall, "gaps", values)
    if torso:
        print("08CM range across the traveler's chest, samples 17–41", torso)
    times = [frame["wall"] - frames[18]["wall"] for frame in frames]
    assert times[0] <= -10 / 60 and times[-1] >= 45 / 60
    indices = [bisect_right(times, t / 60) - 1 for t in range(-10, 46)]
    assert indices[10] == 18
    return [crops[n] for n in keys], [playback[i] for i in indices]


def estimate(board):
    """Repeat the first forecast using only neighboring ink in these captures."""
    source = Image.open(HERE / "Source.png")
    poses = [source.crop((32 * (i + 1), 0, 32 * (i + 2), 32)) for i in range(10)]
    predicted = projection(board, poses).convert("L")
    observed = board.convert("L")
    for row, shot in enumerate(SHOTS):
        x, y, _ = DARK[5 if row == 2 else 0][-1]
        pair = []
        for image in (observed, predicted):
            gaps = [image.getpixel(screen(row, 1, u, y + 1))
                    - image.getpixel(screen(row, 1, u, y)) for u in (x + 2, x + 3)]
            pair.append(mean(gaps))
        print(shot, "event frame, measured and estimated from neighbors", *pair)


def comparison(before, after):
    assert complete(before) and complete(after)
    native = Image.new("RGB", (560, 408), (26, 24, 26))
    detail = Image.new("RGB", (6 * 44 + 4, 3 * 32 + 4), (26, 24, 26))
    playback = {}
    print("BR7 source study")
    estimate(Image.open(HERE / 'Control.png'))
    for version, build in enumerate((before, after)):
        board = Image.new('RGB', (560, 198))
        print(build.name, (build / "revision.txt").read_text().strip())
        for row, shot in enumerate(SHOTS):
            crops, playback[version, shot] = read(build, shot)
            for col, crop in enumerate(crops):
                native.paste(crop, (col * 80, row * 138 + version * 66))
                board.paste(crop, (col * 80, row * 66))
            for phase, crop in enumerate(crops[1:4]):
                # Include the traveler at both attack orientations.
                left = 26 if shot == "08CE" else 10
                focus = crop.crop((left, 17, left + 44, 49))
                detail.paste(focus, (phase * 90 + 44 * version, row * 34))
        estimate(board)
    native.save(HERE / "Gameplay.png")
    detail.resize((detail.width * 4, detail.height * 4), Image.Resampling.NEAREST).save(
        HERE / "Detail.png")

    # Existing captures held until the next sample, at the recorded wall time.
    # Keep the bodies at their original pixel size and align on the resolver.
    command = ["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24",
               "-s", "320x180", "-r", "60", "-i", "-", "-an", "-c:v", "libx264",
               "-pix_fmt", "yuv420p", "-crf", "6", "-g", "56", "-movflags", "+faststart",
               str(HERE / "Replay.mp4")]
    with subprocess.Popen(command, stdin=subprocess.PIPE) as proc:
        canvas = Image.new("RGB", (320, 180), (26, 24, 26))
        for shot in SHOTS:
            for frame in range(56):
                for version in (0, 1):
                    canvas.paste(playback[version, shot][frame], (80, 8 + 84 * version))
                proc.stdin.write(canvas.tobytes())
    assert proc.returncode == 0


if __name__ == "__main__":
    comparison(Path(sys.argv[1]), Path(sys.argv[2]))
