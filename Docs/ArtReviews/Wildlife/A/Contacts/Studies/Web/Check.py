"""Check projected Gin Frog source poses against the AR4 checkout.

python3 -B Check.py /path/to/caves-of-ooo
Requires Pillow. Read-only. Unity is unnecessary.
"""
import argparse
import csv
import re
import sys
from pathlib import Path

from PIL import Image, ImageOps

HERE = Path(__file__).resolve().parent
FORMS = ("Common", "Marsh", "Night")
PHASES = (0, 1, 2, 21, 23, 27)


def opaque(image):
    return {(i % image.width, i // image.width)
            for i, a in enumerate(image.getchannel("A").tobytes()) if a == 255}


def shift(points, u, v):
    return {(x + u, y + v) for x, y in points}


def connected(points):
    remaining = set(points)
    todo = [remaining.pop()]
    while todo:
        x, y = todo.pop()
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                if (x + i, y + j) in remaining:
                    remaining.remove((x + i, y + j))
                    todo.append((x + i, y + j))
    return not remaining


def eyes(image, body, form):
    # Preserve every opaque pixel of both eye windows at the same offset.
    b = 12 if form == 0 else 15
    template = {(x, y): body.getpixel((x + 11, y + b))
                for x in (0, 1, 2, 6, 7, 8) for y in range(3)
                if body.getpixel((x + 11, y + b))[3]}
    for u in range(5, 17):
        for v in range(4, 18):
            if all(image.getpixel((x + u, y + v)) == c
                   for (x, y), c in template.items()):
                return shift(template, u, v)
    raise ValueError("Eye pair differs from rest")


def travelers(render):
    text = render.REGION.read_text()
    inks = {c: bytes.fromhex(code) for c, code in re.findall(r"'(.)' => 0x([a-f0-9]{6})", text)}
    hood = re.findall(r'"([.#a-z]{16})"', text.split("string[] Hood")[1].split("};")[0])
    assert inks and len(hood) == 24
    for source in ("Peat Works", "Opening"):
        for hurt in (True, False):
            if source == "Peat Works":
                m = set()
                for y, row in enumerate(hood):
                    for x, ink in enumerate(row):
                        if ink != ".":
                            assert ink in inks
                            a, b = (x - 1, y + 2) if hurt and y < 15 else (x, y)
                            if a >= 0:
                                m.add((a, b))
                if hurt:
                    m.update(((10, 3), (12, 5), (14, 4)))
            else:
                name, x = ("opening-motion.png", 48) if hurt else ("opening-base.png", 0)
                with Image.open(render.OUT.parent / name) as im:
                    m = opaque(im.convert("RGBA").crop((x, 0, x + 16, 24)))
            for flip in (0, 1):
                yield (source, "Hurt" if hurt else "Upright", flip,
                       {(15 - x if flip else x, y) for x, y in m})


def bystanders(render):
    bodies = [render.centered(image) for image in render.BODIES.values()]
    for path in sorted((render.OUT.parent / "Wildlife").glob("*.png")):
        with Image.open(path) as im:
            bodies.append(im.crop((0, 0, 32, 32)).convert("RGBA"))
    assert len(bodies) == 31
    return set().union(*(opaque(f) for image in bodies for f in (image, ImageOps.mirror(image))))


def crop(sheet, r, c):
    return sheet.crop((32 * c, 32 * r, 32 * (c + 1), 32 * (r + 1)))


def checks(render):
    old = Image.open(HERE / "AR4.png").convert("RGBA")
    new = Image.open(HERE / "Study.png").convert("RGBA")
    atlas = Image.open(render.OUT / "wildlife_followthrough.png").convert("RGBA")
    assert old.size == new.size == (928, 96)
    assert atlas.crop((0, 128, 928, 224)).tobytes() == old.tobytes(), "Use AR4 as the reference"
    others = bystanders(render)
    subjects = list(travelers(render))
    tile = {(x, y) for x in range(8, 24) for y in range(4, 28)}
    for r, name in enumerate(FORMS):
        body = crop(old, r, 4)
        palette = {rgb for n, rgb in old.crop((0, r * 32, 928, r * 32 + 32)).getcolors()}
        for c in range(29):
            before, after = crop(old, r, c), crop(new, r, c)
            assert (before.tobytes() != after.tobytes()) == (c in (0, 1, 2, 21, 23))
            assert all(rgb in palette for n, rgb in after.getcolors())
            assert set(after.getchannel("A").tobytes()) == {0, 255}
            assert all(0 < i < 31 for p in opaque(after) for i in p)
            assert connected(opaque(after))
            eyes(after, body, r)
            if c not in PHASES:
                continue
            up = c >= 21
            dy = -int(up)
            lift = -4 if c in (21, 23) else 0
            for dx in (-1, 1):
                direction = ("N" if up else "") + ("W" if dx < 0 else "E")
                target = shift(tile, 16 * dx, 24 * dy)
                occupied, vacant = set(), set()
                for u in (-1, 0, 1):
                    for v in (-1, 0, 1):
                        if (u, v) in ((0, 0), (dx, dy)):
                            continue
                        flank = c in (21, 23) and (u, v) in ((dx, 0), (0, dy))
                        (vacant if flank else occupied).update(shift(others, 16 * u, 24 * v))
                for version, image in (("AR4", before), ("Study", after)):
                    def pose(points):
                        return {(31 - x if dx == 1 else x, y + lift) for x, y in points}
                    frog = pose(opaque(image))
                    pair = pose(eyes(image, body, r))
                    edge = set().union(*(shift(frog, i, j) for i, j in
                                         ((0, 1), (0, -1), (-1, 0), (1, 0)))) - frog
                    assert not frog & occupied
                    for source, posture, mirrored, points in subjects:
                        other = shift(points, 16 * dx + 8, 24 * dy + 4)
                        assert not pair & other
                        if c in (2, 27):
                            assert not frog & target
                        elif version == "Study":
                            assert len(frog & other) >= 3
                        yield (version, name, c, direction, source, posture, mirrored,
                               len(frog & target), len(frog & other), len((frog & target) - other),
                               len(frog & occupied), len(edge & occupied), len(frog & vacant))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path)
    parser.add_argument("--csv", action="store_true", help="Print projected masks to stdout")
    args = parser.parse_args()
    sys.path.insert(0, str(args.project.resolve() / "Tools/Live16x24/Wildlife/Profiles"))
    import render
    rows = list(checks(render))
    assert len(rows) == 576
    # Replay the existing AR4 mask observations for the two fist rolls.
    by_pose = {row[:7]: row[7:10] for row in rows}
    with (HERE / "AR4-Samples.csv").open(newline="") as stream:
        receipts = list(csv.DictReader(stream))
    assert len(receipts) == 37
    for r in receipts:
        cel = {"Reach": 0, "Press": 1}[r["phase"]]
        posture = {"Upright": "Upright", "Recoil": "Hurt"}[r["body"]]
        key = ("AR4", "Marsh", cel, r["direction"][0], "Peat Works", posture, 0)
        assert by_pose[key] == tuple(int(r[k]) for k in
                                     ("adjacentFrogPixels", "underTraveler", "clearOfTraveler"))
    if args.csv:
        writer = csv.writer(sys.stdout, lineterminator="\n")
        writer.writerow("source coat cel strike traveler pose flip inTile contact exposed neighbor rim vacant".split())
        writer.writerows(rows)
    else:
        with (HERE / "Checks.csv").open(newline="") as stream:
            records = list(csv.reader(stream))[1:]
        assert records == [list(map(str, row)) for row in rows]
        print("87 poses checked, 15 changed. All 576 placement records and 37 AR4 samples match.")


if __name__ == "__main__":
    main()
