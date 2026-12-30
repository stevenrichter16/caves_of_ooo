"""W18, W19 and W20 static profiles. The only dependency is Pillow.

Run with python3 -B amphibians.py [output_directory] to reconstruct every drawing
and its registered left-facing counterpart. Rows run top down at source size.
The right view is authored. The Summit Singer sits at a three-quarter angle
with a folded knee and an exposed dorsal marking. Mirror the whole pose
for the opposite side. Every frame has a center pivot and 16 pixels per unit.
The symbols used by MawToad-Marsh match PeatWorksFigures.Ink.
"""
from pathlib import Path
import json
import hashlib
import sys
from PIL import Image, ImageOps

BODIES = {
    "SummitSinger": (
        {
            "k": "130d18",
            "s": "4a2825",
            "m": "916041",
            "l": "c2995b",
            "g": "ecab22",
            "f": "ffdc72",
            "w": "fffbdc",
        },
        (
            "................",
            "................",
            ".....kkk..kkk...",
            "....kwffkkfwfk..",
            "..kklwkfllfkflk.",
            ".kllllllmllllmk.",
            "klklllklkkkkkk..",
            "klklklklfwwwfmk.",
            "kllklklkffggglk.",
            "kllllmkfgggglmlk",
            "klmsmlklggglkllk",
            ".klmkmlklllkmkk.",
            "..kmk.klk..kmk..",
            ".lflk.lflk.kflk.",
            "................",
            "................",
        ),
    ),
    "MawToad": (
        {
            "k": "251d20",
            "h": "51322d",
            "b": "a36240",
            "g": "bf8143",
            "m": "71633e",
            "s": "d2ac70",
            "f": "ffe398",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".......kkk.kkk..",
            "......kgfgkfsgk.",
            "....kkbfksbfkhk.",
            "...kggggkgbbkgbk",
            "..ksbhhbbbsffssk",
            ".kgbbggkgfkffgsk",
            ".khhgsgkfkkkfk..",
            ".kgbhhbkkhhk....",
            ".kbmghbkkhhbbgkk",
            ".kmhhbmkssffffsk",
            "..kkbgkmbgbbgbk.",
            "..kbbk.kbbk.bk..",
            ".ksggk.kgsk.gsk.",
            "................",
        ),
    ),
    "MawToad-Marsh": (
        {
            "#": "10111d",
            "k": "221829",
            "b": "55302a",
            "e": "95522d",
            "g": "d78a30",
            "y": "ffca48",
            "f": "ffedac",
            "o": "f05d2f",
            "r": "b22f2c",
            "d": "702038",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "......####.###..",
            ".....#gyfy#gyy#.",
            "....#ooy#ogoy#o#",
            "..##grry#oroy#r#",
            ".#ygooorrroyyog#",
            ".#gorrogyyffyyg#",
            "#oggooyf######f#",
            "#orbyo#f##kk##..",
            "#or#go#kk#####..",
            ".#r#go#kddk###.#",
            ".#g#ro#rroygyyf#",
            ".#o#rrogyyfffy#.",
            "..#ro##orr####..",
            ".#go#.#gr#.#r#..",
            "#gyo#.#gy#.#gy#.",
            "................",
        ),
    ),
    "GlasspaneFrog": (
        {
            "k": "111d21",
            "s": "1e4a40",
            "m": "3b885d",
            "l": "8cce80",
            "a": "70d8cd",
            "y": "f0ce66",
            "w": "e7fbe5",
            "r": "e55066",
            "h": "872c4f",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....kkk..kkk...",
            "....kwylkklywk..",
            "....kykyllykyk..",
            "....kmlsssslmk..",
            "..kmlawwwwwmlk..",
            ".klmklwrwrwlkmlk",
            "klmsklwrrhwlkmlk",
            "kmmkmlawhawlmlmk",
            "..kslmwaawksmk..",
            "...klmk..kmlmk..",
            ".klalak..klallk.",
        ),
    ),
}

# Top-left native source coordinates of visible anatomical points.
LANDMARKS = {
    "SummitSinger": {
        "pupil": (11, 4),
        "near_pupil": (6, 4),
        "snout": (13, 5),
        "jaw": (10, 6),
        "throat": (10, 8),
        "shoulder": (5, 9),
        "wrist": (7, 12),
        "near_web": (7, 13),
        "hock": (3, 12),
        "rear_web": (2, 13),
        "far_web": (12, 13),
        "fold": (4, 7),
    },
    "MawToad": {
        "pupil": (8, 12),
        "far_pupil": (12, 12),
        "snout": (15, 13),
        "jaw": (7, 16),
        "upper_lip": (14, 15),
        "lower_lip": (14, 19),
        "shoulder": (6, 16),
        "wrist": (8, 21),
        "near_web": (8, 22),
        "far_web": (13, 22),
        "hock": (3, 21),
        "rear_web": (3, 22),
        "dorsal_plate": (5, 12),
    },
    "MawToad-Marsh": {
        "pupil": (8, 10),
        "far_pupil": (13, 10),
        "snout": (15, 12),
        "jaw": (6, 15),
        "upper_lip": (14, 14),
        "lower_lip": (13, 19),
        "shoulder": (5, 15),
        "wrist": (8, 21),
        "near_web": (8, 22),
        "far_web": (12, 22),
        "hock": (3, 21),
        "rear_web": (2, 22),
        "dorsal_plate": (5, 11),
    },
    "GlasspaneFrog": {
        "pupil": (11, 15),
        "other_pupil": (6, 15),
        "snout": (12, 16),
        "jaw": (9, 16),
        "heart": (8, 19),
        "shoulder": (11, 19),
        "wrist": (11, 22),
        "near_web": (13, 23),
        "hock": (4, 22),
        "rear_web": (3, 23),
    },
}

REFERENCE_BOUNDS = {
    "SummitSinger": (0, 2, 16, 14),
    "MawToad": (1, 10, 16, 23),
    "MawToad-Marsh": (0, 8, 16, 23),
    "GlasspaneFrog": (0, 13, 16, 24),
}


def body(name):
    palette, rows = BODIES[name]
    image = Image.new("RGBA", (16, len(rows)))
    for y, row in enumerate(rows):
        assert len(row) == 16
        for x, key in enumerate(row):
            if key != ".":
                image.putpixel((x, y), (*bytes.fromhex(palette[key]), 255))
    assert image.getbbox() == REFERENCE_BOUNDS[name]
    return image


def center(image, size):
    w, h = size
    assert w >= image.width and h >= image.height
    out = Image.new("RGBA", size)
    out.paste(image, ((w-image.width)//2, (h-image.height)//2))
    return out


def recolor(image, mask=False):
    converted = Image.new("RGBA", image.size) if mask else ImageOps.grayscale(image).convert("RGBA")
    converted.putalpha(image.getchannel("A"))
    return converted


def region(image):
    pts = {(i, j) for i in range(image.width) for j in range(image.height)
           if image.getpixel((i, j))[3]}
    fringe = [next(iter(pts))]
    seen = set()
    while fringe:
        x, y = fringe.pop()
        if (x, y) in seen or (x, y) not in pts:
            continue
        seen.add((x, y))
        fringe.extend([(x-1, y), (x+1, y), (x, y-1), (x, y+1)])
    assert seen == pts
    return pts


def export(dest):
    sides = dest / "Sides"
    sides.mkdir(parents=True, exist_ok=True)
    info = {}
    atlas = Image.new("RGBA", (32, 24 * len(BODIES)))
    for index, name in enumerate(BODIES):
        image = body(name)
        assert set(image.getchannel("A").getcolors()) and len(image.getchannel("A").getcolors()) == 2
        pts = region(image)
        assert all(q in pts for q in LANDMARKS[name].values())
        baseline = image.getbbox()[3] - 1
        record = info[name] = {
            "rows": BODIES[name][1],
            "palette": BODIES[name][0],
            "native": image.size,
            "bounds_inclusive_exclusive": image.getbbox(),
            "pivot": [0.5, 0.5],
            "pixels_per_unit": 16,
            "origin": "top left",
            "baseline": baseline,
            "occupied": len(pts),
            "mirrored_mask_changes": len(pts ^ {(15-x, y) for x, y in pts}),
            "right_source": True,
            "left": {},
            "right": {},
        }
        for side in ["Right", "Left"]:
            oriented = image if side == "Right" else ImageOps.mirror(image)
            atlas.paste(center(oriented, (16, 24)), (16 if side == "Right" else 0, 24*index))
            for fmt, size in [("native", image.size), ("24", (16, 24)), ("32", (32, 32))]:
                filename = f"{name}-{side}" + ("" if fmt == "native" else "-"+fmt) + ".png"
                registered = center(oriented, size)
                registered.save(sides / filename)
                dx, dy = (size[0]-16)//2, (size[1]-image.height)//2
                marks = {key: (dx + (x if side == "Right" else 15-x), y + dy)
                         for key, (x, y) in LANDMARKS[name].items()}
                assert all(registered.getpixel(xy)[3] for xy in marks.values())
                record[side.lower()][fmt] = {
                    "path": "Sides/" + filename, "size": size,
                    "baseline": baseline + dy, "landmarks": marks,
                    "rgba_sha256": hashlib.sha256(registered.tobytes()).hexdigest(),
                }
    atlas.save(dest / "registered.png")
    recolor(atlas).save(dest / "gray.png")
    recolor(atlas, True).save(dest / "masks.png")
    (dest / "profile.json").write_text(json.dumps(info, indent=2) + "\n")
    print(f"Wrote {len(BODIES)} authored profiles, 24 registered views and 3 sheets in {dest}")


if __name__ == "__main__":
    export(Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent)
