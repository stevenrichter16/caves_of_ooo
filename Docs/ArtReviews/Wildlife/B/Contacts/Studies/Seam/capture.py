"""Extract reference crops from BR7. Requires Pillow and the zstd executable.

Pass the folder containing bplain and bwest as the only argument.
Only Control.png in the current study directory will be written.
"""
import hashlib
import json
from pathlib import Path
import subprocess
import sys

from PIL import Image

SHOTS = {
    "08CW": [17, 18, 20, 22, 24, 27, 31],
    "08CE": [17, 18, 21, 23, 26, 31, 34],
    "08CM": [17, 18, 22, 24, 25, 29, 33],
    "08W": [17, 18, 20, 23, 25, 30, 33],
}


def capture(source):
    sheet = Image.new("RGB", (80 * 7, 66 * len(SHOTS)))
    for row, (shot, samples) in enumerate(SHOTS.items()):
        path = source / ("bwest" if shot == "08W" else "bplain") / shot
        data = json.loads(path.with_suffix(".json").read_text())
        meta = data["meta"]
        frames = data["frames"]
        assert meta["raw"] == "RGB24 bottom-up" and meta["trigger"] == 18
        assert (meta["width"], meta["height"], meta["scale"]) == (1280, 800, 1)
        keys = [17] + [n for n in range(18, 36)
                       if frames[n]["tile"]["name"] != frames[n - 1]["tile"]["name"]]
        assert keys == samples
        sx, sy = int(meta["sx"]), int(meta["sy"])
        assert (sx, sy) == ((486, 268) if shot == "08W" else (328, 244))
        crop = sx - 40, sy - 33, sx + 40, sy + 33
        digest = hashlib.sha256()
        command = ["zstd", "-dc", str(path) + ".rgb.zst"]
        with subprocess.Popen(command, stdout=subprocess.PIPE) as proc:
            for n in range(meta["count"]):
                raw = proc.stdout.read(1280 * 800 * 3)
                assert len(raw) == 1280 * 800 * 3
                digest.update(raw)
                if n not in samples:
                    continue
                frame = Image.frombytes("RGB", (1280, 800), raw, "raw", "RGB", 0, -1)
                if n in (17, 18, 23, 32):
                    png = Image.open(str(path) + f"-{n}.png").convert("RGB")
                    assert frame.tobytes() == png.tobytes()
                sheet.paste(frame.crop(crop), (samples.index(n) * 80, row * 66))
                if n not in (samples[0], samples[-1]):
                    pose = frames[n]["tile"]
                    assert pose["m00"] == (-1 if shot == "08CE" else 1)
                    assert pose["m03"] == (1 / 16 if shot == "08CM" and n <= 24 else 0)
        assert proc.returncode == 0
        assert digest.hexdigest() == Path(str(path) + ".rgb.sha256").read_text().split()[0]
        print("Verified", shot, samples)
    sheet.save(Path(__file__).with_name("Control.png"))


if __name__ == "__main__":
    capture(Path(sys.argv[1]))
