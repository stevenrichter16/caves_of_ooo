"""Recheck this source projection against the two body drawings and the mask ledger.

python3 -B Check.py /path/to/pilot [path/to/pounce.py]

Reads the A14 source cels, the two travelers, the projection module and Mask.csv.
Writes nothing. This is a native art check. Run the player for shader and timing evidence.
"""
import argparse
import csv
from functools import lru_cache
import hashlib
import importlib.util
from pathlib import Path
import re

from PIL import Image, ImageOps


DIRECTIONS = {
    "W": (-1, 0), "E": (1, 0), "N": (0, -1), "S": (0, 1),
    "NW": (-1, -1), "NE": (1, -1), "SW": (-1, 1), "SE": (1, 1),
}
LIVING = {
    "02": "Furrowstalker",
    "05": "PrickleBrowGecko",
}
COMPANY = (
    *LIVING.values(), "ReedbackGrazer", "ReedbackGrazer-Field",
    "Riverwarden", "GinFrog", "GinFrog-Marsh",
)
# Each row gives the impact, closure, empty reach and empty close.
ANGLES = ((0, 1, 5, 6), (7, 9, 14, 15), (8, 18, 16, 17), (10, 20, 14, 15), (11, 19, 16, 17))


def pose(dx, dy, hit, phase):
    if phase > 1:
        return (2 if hit else 13, 3, 4 if dx > 0 else 12)[phase - 2], 0, 0
    slot = 0 if not dy else (1 if dy < 0 else 2) + (2 if dx else 0)
    cel = ANGLES[slot][phase + (0 if hit else 2)]
    x = dx * 2 if dy and hit else 0
    y = dy * (5 if dx else 3) if hit else 0
    return cel, x, y


def sample(path, x=0, w=32, h=32):
    with Image.open(path) as im:
        return im.crop((x, 0, x + w, h)).convert("RGBA")


def mask(image):
    return frozenset((x, y) for x in range(image.width) for y in range(image.height)
                     if image.getpixel((x, y))[3] >= 128)


def shift(points, dx, dy):
    return frozenset((x + dx, y + dy) for x, y in points)


def views(image):
    return mask(image), mask(ImageOps.mirror(image))


def peat(root, hurt):
    # Sample the south-facing hood without a shader, camera transform or poison pose.
    source = (root / "Assets/Scripts/Presentation/Rendering/PeatWorksFigures.cs").read_text()
    rows = re.findall(r'"([.#a-z]{16})"', source.split("string[] Hood")[1].split("};")[0])
    assert len(rows) == 24
    image = Image.new("L", (16, 24))
    for y, line in enumerate(rows):
        for x, key in enumerate(line):
            if key != ".":
                u, v = (x - 1, y + 2) if hurt and y < 15 else (x, y)
                if u >= 0:
                    image.putpixel((u, v), 255)
    if hurt:
        for xy in ((10, 3), (12, 5), (14, 4)):
            image.putpixel(xy, 255)
    result = Image.new("RGBA", image.size)
    result.putalpha(image)
    return result


def connected(points):
    pending = set(points)
    stack = [pending.pop()]
    while stack:
        x, y = stack.pop()
        for i in (x - 1, x, x + 1):
            for j in (y - 1, y, y + 1):
                if (i, j) in pending:
                    pending.remove((i, j))
                    stack.append((i, j))
    return not pending


def check_row(actor, take, cells, body):
    assert len(cells) == len({im.tobytes() for im in cells}) == 21
    for index, image in enumerate(cells):
        assert image.size == (32, 32) and image.mode == "RGBA"
        left, top, right, bottom = image.getbbox()
        assert min(left, top, 32 - right, 32 - bottom) >= 1
        assert set(image.getchannel("A").tobytes()) == {0, 255}
        rgba = image.tobytes()
        assert all(rgba[p+3] or rgba[p:p+4] == bytes(4) for p in range(0, len(rgba), 4))
        assert connected(mask(image)), (actor, take, index)
    assert ImageOps.mirror(cells[4]).tobytes() == body.tobytes()
    if actor == "05":
        for k in (0, 1, 2, 3, 4, 5, 6, 12, 13):
            lower = mask(cells[k])
            assert all((x, 23) in lower for x in range(14, 17))
            assert (17, 23) not in lower


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("source", nargs="?", type=Path)
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError("Run without -O so that checks are enabled.")
    root = args.root
    source = args.source or Path(__file__).with_name("pounce.py")
    spec = importlib.util.spec_from_file_location("pounce", source)
    art = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(art)
    print("Generator", hashlib.sha256(source.read_bytes()).hexdigest())
    live = root / "Assets/Resources/Sprites/Live16x24"
    with Image.open(Path(__file__).with_name("First.png")) as image:
        assert image.mode == "RGBA" and image.size == (672, 288)
        sheet = image.copy()
    bodies = {name: sample(live / "Wildlife" / (name + ".png")) for name in COMPANY}
    nearby = frozenset().union(*(a for b in bodies.values() for a in views(b)))
    player = (
        *views(peat(root, True)), *views(sample(live / "opening-motion.png", 48, 16, 24)),
        *views(peat(root, False)), *views(sample(live / "opening-base.png", 0, 16, 24)),
    )

    @lru_cache(None)
    def setup(dx, dy):
        x0, y0 = 8 + 16 * dx, 4 + 24 * dy
        target = [shift(m, x0, y0) for m in player]
        cue = {(x0 + u, y0 + v) for u in range(16) for v in range(10, 14)}
        avoid = cue.union(*target[4:])
        others = frozenset().union(*(shift(nearby, 16*x, 24*y)
                                     for x, y in DIRECTIONS.values() if (x, y) != (dx, dy)))
        return target, avoid, others

    with Path(__file__).with_name("Mask.csv").open() as stream:
        rows = csv.reader(stream)
        next(rows)
        for actor, name in LIVING.items():
            for take in range(3):
                cells = art.frames(name, bodies[name].copy(), take)
                check_row(actor, take, cells, bodies[name])
                if take == 0:
                    y0 = (3 if actor == "02" else 8) * 32
                    for k, frame in enumerate(cells):
                        box = (32*k, y0, 32*k + 32, y0 + 32)
                        assert sheet.crop(box).tobytes() == frame.tobytes(), (actor, k)
                for d, (dx, dy) in DIRECTIONS.items():
                    target, avoid, others = setup(dx, dy)
                    for hit in (True, False):
                        for phase in range(5):
                            index, x, y = pose(dx, dy, hit, phase)
                            cel = cells[index]
                            shape = shift(mask(ImageOps.mirror(cel) if dx > 0 else cel), x, y)
                            overlaps = [len(shape & m) for m in target]
                            margin = ""
                            if hit and phase < 2:
                                assert min(overlaps) > 0
                            if not hit and phase < 3:
                                margin = min(abs(u-a) + abs(v-b) for u, v in shape for a, b in avoid)
                                assert margin >= 3
                            if not hit or phase >= 2:
                                assert max(overlaps) == 0
                            assert not shape & others
                            expected = next(rows)
                            row = [actor, take, d, hit, phase, index, x, y, *overlaps, margin, 0]
                            assert list(map(str, row)) == expected, (row, expected)
        assert not list(rows)
    print("126 cels, 42 atlas comparisons and 480 registered states verified.")


if __name__ == "__main__":
    main()
