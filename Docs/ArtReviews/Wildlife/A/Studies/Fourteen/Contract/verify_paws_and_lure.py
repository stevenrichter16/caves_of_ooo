"""Compare two build.py export directories for the Batch A paw and gecko edits.

Run with Python 3 and Pillow. Use the export before these edits as the first
argument. Coordinates start at the top left of the unpadded body, poses at 0.
Use verify.py separately for installed textures and Unity importer settings.
"""

import argparse
from itertools import product
import json
from pathlib import Path

from PIL import Image


HUNTER = "Furrowstalker"
GECKO = "PrickleBrowGecko"
CLOSE = "Context/CloseQuarters"
BODY = "Bodies/wild_pricklebrow_gecko"
DIRT = ("663d27", "aa6737", "dfac58")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def palette(image):
    colors = image.getcolors()
    require(colors and all(c[3] in (0, 255) for _, c in colors), "Unexpected palette or alpha")
    return {c for _, c in colors}


def pose(sheet, row, j):
    x, y = 32 * (j % 18), 64 * row + 32 * (j // 18)
    return sheet.crop((x, y, x + 32, y + 32))


def pixels(image):
    p = image.load()
    return {(x - 8, y - 8): bytes(p[x, y][:3]).hex()
            for x, y in product(range(32), repeat=2) if p[x, y][3]}


def points(p, *colors):
    return {xy for xy, color in p.items() if color in colors}


def components(p):
    """Include diagonal contact. Two components have at least one clear pixel."""
    unseen = set(p)
    groups = []
    while unseen:
        todo = [unseen.pop()]
        group = set(todo)
        while todo:
            x, y = todo.pop()
            for dx, dy in product((-1, 0, 1), repeat=2):
                q = (x + dx, y + dy)
                if q in unseen:
                    unseen.remove(q)
                    group.add(q)
                    todo.append(q)
        groups.append(group)
    return sorted(groups, key=len, reverse=True)


def hunter(p, row, j, label):
    # The near paw can cross the far forefoot. The other supports stay planted.
    require(all(p.get((x, 15)) == "161b18" for x in (5, 11, 12)), f"{label} lost support")
    body = p.keys() - points(p, *DIRT)
    require(len(components(body)) == 1, f"{label} detached limb")
    eye = points(p, "f0c850")
    cream = points(p, "fff0c2")
    if row == 5:
        blink = 25 <= j <= 28
        toe = {(x, y) for x, y in cream if p.get((x - 1, y)) == p.get((x - 2, y)) == "ffc976"}
        if 5 <= j <= 21:
            # Lift, reach, plant, then rake four pixels toward the body.
            target = ((11, 12), (14, 12), (14, 14), (12, 14), (10, 14))[j % 5]
            if j >= 20:
                target = (j - 9, 14)
            require(toe == {target}, f"{label} dig path {toe}")
            require(p.get((target[0], target[1] + 1)) == "161b18", f"{label} missing toe edge")
        require(all(0 <= x < 16 and 0 <= y < 16 for x, y in body), f"{label} digging out of cell")
        if 7 <= j <= 22:
            require(eye == {(11, 7)}, f"{label} muzzle dropped into paw")
    else:
        blink = 9 <= j <= 13 or 17 <= j <= 22 or 25 <= j <= 29
        # Read the two pale toes and ochre pad separately from the pale jaw.
        pad = {(x, y) for x, y in cream if (x + 1, y) in cream and p.get((x, y + 1)) == "ffc151"}
        if 7 <= j <= 30:
            arc = ((12, 12), (10, 10), (7, 9), (6, 7), (7, 5), (8, 5), (9, 7), (11, 10))
            require(pad == {arc[(j - 7) % 8]}, f"{label} wash path {pad}")
        elif j in (5, 6, 31):
            require(pad == {(12, 12 if j == 6 else 13)}, f"{label} wash transition {pad}")
    require(len(eye) == int(not blink) and eye <= {(11, 7), (11, 8)}, f"{label} iris {eye}")


def gecko(old, p, row, j, compact, label):
    require(points(old, "fffec1") == points(p, "fffec1"), f"{label} eye or glint moved")
    if row not in (2, 3, 4):
        return
    groups = components(p)
    if row == 2:
        skin = points(p, "e1dcc1", "98aea5")
        require(skin == points(old, "e1dcc1", "98aea5"), f"{label} skin path changed")
        separate = 26 <= j <= 30
        require(len(groups) == 1 + separate and (not separate or groups[1] == skin),
                f"{label} skin should release on pose 26")
    elif row == 3:
        require(len(groups) == 1 + (2 <= j <= 32), f"{label} gnat gap")
        tip = {(x, y) for x, y in points(p, "dedbed") if y >= 7}
        if compact and j in (11, 20):
            require(tip == {(4, 15)} and all((x, 14) not in p for x in (3, 4, 5)),
                    f"{label} tip touches heel")
        else:
            expected = {(x, y) for x, y in points(old, "dedbed") if y >= 7}
            require(len(tip) == 1 and tip == expected, f"{label} tail path changed")
        if 2 <= j <= 32:
            drift = int(compact and j == 20)
            baseline = components(old)
            require(len(baseline) == 2, f"{label} missing baseline gnat")
            fly = {(x + drift, y): old[x, y] for x, y in baseline[1]}
            require({xy: p[xy] for xy in groups[1]} == fly, f"{label} gnat flight")
    else:
        require(len(groups) == 1 + (3 <= j < 17), f"{label} beetle should touch on pose 17")
        for color in ("f48428", "972e47", "f28976"):
            require(points(old, color) == points(p, color), f"{label} prey or tongue moved")
        beetle = points(p, "f48428")
        if 3 <= j < 17:
            previous = components(old)
            require(len(previous) == 2 and previous[1] == groups[1] and beetle <= groups[1],
                    f"{label} beetle outline changed before contact")
        if not compact and 15 <= j <= 21:
            # The near wrist folds in flight and holds still during the swallow.
            wrist = ((11, 11), (13, 10), (15, 11), (16, 13), (16, 14))[min(j - 15, 4)]
            require(p.get(wrist) == "8ba8fc", f"{label} missing wrist at {wrist}")
            if j >= 19:
                require(p.get((12, 15)) == "8ba8fc", f"{label} unplanted rear foot")
        if j == 21:
            lip = (12, 7) if compact else (19, 6)
            require(beetle == {lip}, f"{label} missed lip")


def verify(before, after):
    def names(folder):
        return {f.relative_to(folder).with_suffix("").as_posix() for f in folder.rglob("*.png")}

    files = names(before)
    require(files == names(after) and {HUNTER, GECKO, CLOSE, BODY} <= files, "Texture set differs")
    manifest = (before / "behaviors.json").read_bytes()
    require(manifest == (after / "behaviors.json").read_bytes(), "Gesture list or order changed")
    actions = json.loads(manifest)
    require(len(actions) >= 10 and all(len(set(v)) == len(v) == 10 for v in actions.values()),
            "Expected ten gestures per species")
    require(set(actions) <= files, "Missing species sheet")
    with Image.open(after / (BODY + ".png")) as gecko_body:
        require(gecko_body.size == (16, 16), "Gecko body dimensions")
        rest = gecko_body.tobytes()
        bounds = tuple(8 + v for v in gecko_body.getbbox())
    short = {}
    total = changed = 0
    for key in sorted(files):
        with Image.open(before / (key + ".png")) as a, Image.open(after / (key + ".png")) as b:
            require(a.size == b.size and a.mode == b.mode == "RGBA", f"{key} format")
            if key not in (HUNTER, GECKO, CLOSE, BODY):
                require(a.tobytes() == b.tobytes(), f"{key} control changed")
            else:
                require(palette(a) == palette(b), f"{key} palette changed")
            if key.startswith("Bodies/"):
                continue
            compact = key.startswith("Context/")
            n = 4 if key == CLOSE else 2 if compact else 10
            require(b.size == (576, 64 * n), f"{key} dimensions")
            for row in range(n):
                prior = current = None
                for j in range(36):
                    total += 1
                    label = f"{key} row {row} pose {j}"
                    u, v = pose(a, row, j), pose(b, row, j)
                    first, second = u.tobytes(), v.tobytes()
                    require((first == prior) == (second == current), f"{label} hold changed")
                    prior, current = first, second
                    box = v.getbbox()
                    require(box, f"{label} empty")
                    if compact:
                        require(box[0] >= 8 and box[1] >= 4 and box[2] <= 24 and box[3] <= 28,
                                f"{label} outside cell")
                    if key == HUNTER and row in (5, 8):
                        if j in (0, 35):
                            require(first == second, f"{label} rest changed")
                        hunter(pixels(v), row, j, label)
                    elif key == GECKO or (key == CLOSE and row in (1, 2)):
                        if j in (0, 35):
                            require(v.crop((8, 8, 24, 24)).tobytes() == rest and box == bounds,
                                    f"{label} differs from standing body")
                        p = pixels(v)
                        gecko(pixels(u), p, row + 2 if compact else row, j, compact, label)
                        if compact:
                            short[label] = p
                    else:
                        require(first == second, f"{label} control changed")
                    if first != second:
                        require(0 not in box and 32 not in box, f"{label} touches slice edge")
                        changed += 1
    # Two neighboring 16-pixel cells can touch only along these two columns.
    for (a, left), (b, right) in product(short.items(), repeat=2):
        require(all((0, y + d) not in right for x, y in left if x == 15 for d in (-1, 0, 1)),
                f"Compact geckos touch at {a} and {b}")
    print(f"{len(files)} textures, {len(actions) * 10} gestures, {total} poses, {changed} changed.")
    print(f"Paw paths, support, blinks, peel, lure, catch and {len(short) ** 2} compact pairs passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    verify(args.before, args.after)
