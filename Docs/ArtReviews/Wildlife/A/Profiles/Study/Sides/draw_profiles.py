"""W03 Gin Frog side studies. Run with Python 3 and Pillow in this directory.

The original 16-by-16 Gin Frog and Peat Works frontal art stay unchanged.
The direct pixel rows below describe six silhouettes, three painted concepts
and three revisions in common and Marsh proportions. Each color dictionary
uses the exact source RGB samples. The native common body comes from the
wildlife-pilot editable bodies.py, and the regional palettes come from
PeatWorksPalette.Copse.cs plus PeatWorksPalette.East.cs at A14 e9de244d3.
"""

from pathlib import Path
from itertools import product
import json

from PIL import Image, ImageOps

D = Path(__file__).resolve().parent
NAMES = ("GinFrog", "GinFrog-Marsh", "GinFrog-Marsh-Night")
RGBA = ({'k': '141814ff',
  't': '1e201cff',
  'a': '3f5345ff',
  'b': '768a70ff',
  'c': 'a4b496ff',
  'm': 'd6dec8ff',
  's': 'ffdf83ff',
  'p': 'fff3c0ff',
  '.': '00000000'},
 {'.': '00000000',
  '#': '141826ff',
  'm': 'b9f58bff',
  'h': 'ffdf83ff',
  'w': 'fff8cbff',
  'l': '5ab982ff',
  'o': 'e08434ff',
  'f': '99c54cff',
  'g': '306d58ff',
  's': '20343aff',
  'c': 'e4aa62ff'},
 {'.': '00000000',
  '#': '141826ff',
  'm': '99ebcaff',
  'h': 'ffda82ff',
  'w': 'fff8cbff',
  'l': '52a9a1ff',
  'o': 'e08434ff',
  'f': '8ab473ff',
  'g': '29616bff',
  's': '1b293fff',
  'c': 'd5925eff'})
PAL = tuple({k: tuple(bytes.fromhex(v)) for k, v in entries.items()} for entries in RGBA)


# Geometry thumbnails. Vary the height of the head, nose overhang, rear support,
# exposed throat and openness of the stance. A set of view studies only.
BLOCK = {
'A':('Bank crouch','Low cheek and a long planted heel.',"""
..........###...
.........#####..
..#####.#######.
.###############
################
###############.
.#############..
..###.#####.....
.###....####....
######....#####.
"""),
'B':('Lookout','Raised eye and a bent supporting arm.',"""
.........####...
........######..
.......########.
......##########
....############
...############.
..#############.
.#############..
.###########....
.######.###.....
..####...###....
.####....###....
#######..######.
"""),
'C':('Round throat','Deep sac behind a high, short nose.',"""
........###.....
.......#####....
......########..
...############.
..##############
.##############.
.##############.
###############.
#########.####..
.####.####......
..##...###......
.#####..####....
"""),
'D':('Spring coil','Forward lean from a high bent knee.',"""
...###..........
..#####...###...
.#######.#####..
###############.
################
################
.##############.
..####.####.....
.####....###....
###.###...#####.
"""),
'E':('Long reach','High back and far-reaching forearm.',"""
.........###....
........#####...
....##########..
...#############
..##############
.#############..
.###########....
###########.....
####....###.....
.###.....###....
..##......###...
..#####.....####
"""),
'F':('Chin ledge','Long chin above a tucked forearm.',"""
.........####...
........######..
......#########.
.....###########
..##############
.##############.
.###########....
##########......
#######.##......
.#####..###.....
..###....##.....
.######..####...
""")}

# Three directly painted candidates using the daylight Marsh palette.
THREE = {
'A':"""
..........###...
.........#whh#..
..#####.#mh#ho#.
.#mlllm#mgh#ohh#
#llgsgllgohhhhg#
#s#mlg#l#######.
.#lgsgg#gwwwh#..
..#sg.#mhh#.....
.#lg....#gl#....
#ohhh#....#ohh#.
""",
'B':"""
.........####...
........#whho#..
.......#mh##ho#.
......#mmh##ohg#
....#mlgoohhhlg#
...#llgg#######.
..#gglg#wwwwh#..
.#mlmmgg#hmwh#..
.#g##mlg#mh#....
.#lgs##.#l#.....
..#lg#...#l#....
.#hg#....#g#....
#ohhhg#..#ohhh#.
""",
'C':"""
........###.....
.......#who#....
......#mh#ho##..
...###lmh#ohhl#.
..#mllggoohhhlg#
.#lgslgl#######.
.#gllgg#gwwwwh#.
#mlg#lg##hmwmh#.
#gs#g#gl#.hmh#..
.#lg#.#lg#......
..##...#g#......
.#ohh#..#oh#....
"""
}
# First revision. The gap behind a tilted forearm and below the chin needs
# to remain at the same native scale as the resting feet in both directions.
PASS01 = ("""
.........kkkk...
........tpssst..
.......tcskkstt.
.....ttmcskkssct
..tttccbbcsssctt
.tcmcbbtttttttt.
tcbbccbatmppmt..
tbatbccatcmmt...
.tcbattt.bt.....
..tcat...tbt....
.ttccct...tccct.
""",
"""
.........####...
........#whho#..
.......#mh##ho#.
......#mmh##ohg#
....##lgoohhhlg#
..##llgg#######.
.#mlllg#wwwwh#..
#mlggmlg#hmwh#..
#gl#sglg#mhh#...
.#mlgg#.#l##....
..#lg#..#g#.....
.#hg#....#l##...
#ohhhg#...#ohh#.
""")

# Second revision. Carry more midtone down each working limb, hold dark
# shapes under the knee and at the mouth. Reduce highlights at the feet.
PASS02 = ("""
.........tkkk...
........tppsst..
.......tmcskkst.
.....ttccbskscct
..tttcbacasssckt
.tcmcbbkttttttt.
tcbbccabtmpmmt..
tbatbcactcmmc...
.tcbaat.tct.....
..tcat...tct....
.ttbbct...tbcct.
""",
"""
.........####...
........#whho#..
.......#mmh##h#.
......#mglh#ohg#
....##lggoohhlg#
..##llgg#######.
.#mllgl#wwwwh#..
#mlggmll#hmwh#..
#gl#sggl#mmh#...
.#mlgg#.#lg#....
..#lg#..#l#.....
.#gg#....#l##...
#olhhg#...#ohh#.
""")
# Third pass. An ochre stripe runs from a highlighted eye to the nose.
# Keep a heel, a knee crease and a pale throat separate at one pixel.
PASS03 = ("""
.........tttt...
........tcssst..
.......tcmskkst.
.....ttccbskscct
..tttcbabcsssctt
.tcmcbattkkkkkt.
tmbbccbctmpmmt..
tbatbcactcmct...
.tcbaat.tctt....
..tcat...tct....
.tmcct....tmcct.
""",
"""
.........####...
........#mwho#..
.......#mlh##h#.
......#mlgh#ohg#
....##lgghohhlh#
..##llgs#######.
.#mmlgl#hwwwh#..
#mlglmmg#wmwh#..
#lgsgggl#mmh#...
.#mlg##.#lg#....
..#lg#..#l#.....
.#hg#....#lo#...
#ohhh#....#ohh#.
""")


def paint(raw, palette=PAL[1], base=15):
    """Align top-first rows to the last native toe row."""
    rows = raw.strip().split()
    assert 0 < len(rows) <= base + 1
    image = Image.new("RGBA", (16, 16))
    for y, row in enumerate(rows, base + 1 - len(rows)):
        assert len(row) == 16, row
        for x, mark in enumerate(row):
            image.putpixel((x, y), palette[mark])
    return image


def family(which, pair=PASS03):
    common, marsh = pair
    return paint(marsh, PAL[which]) if which else paint(common, PAL[0], base=14)


def stage(body, which):
    """Reproduce A14 source registration and the Peat Works ground shadow."""
    frame = Image.new("RGBA", (32, 32))
    if which:
        shadow = ((3, 10, 82), (1, 14, 148), (2, 12, 194), (4, 10, 125))
        for y, (x, width, opacity) in enumerate(shadow, 24):
            rgba = (20, 24, 38, opacity)
            frame.paste(rgba, (8 + x, y, 8 + x + width, y + 1))
    frame.alpha_composite(body, (8, 11 if which else 8))
    return frame


def compare(images, name, background="#49544e"):
    board = Image.new("RGB", (len(images) * 20, 40), background)
    for i, right in enumerate(images):
        for j, view in enumerate((right, ImageOps.mirror(right))):
            board.paste(view, (2 + 20 * i, 2 + 20 * j), view)
    board.save(D / f"{name}.png")
    zoom = (board.width * 8, board.height * 8)
    board.resize(zoom, Image.Resampling.NEAREST).save(D / f"{name}-8.png")


def check_body(image, which):
    """Confirm the profile is one connected body on its original ground line."""
    alpha = image.getchannel("A")
    cells = list(product(range(16), repeat=2))
    assert {alpha.getpixel(p) for p in cells} <= {0, 255}
    expected_box = (0, 3, 16, 16) if which else (0, 4, 16, 15)
    assert image.getbbox() == expected_box
    assert {image.getpixel(p) for p in cells} <= set(PAL[which].values())
    remaining = {p for p in cells if alpha.getpixel(p)}
    seen = {remaining.pop()}
    while seen:
        x, y = seen.pop()
        for point in ((x + 1, y), (x - 1, y), (x, y - 1), (x, y + 1)):
            if point in remaining:
                remaining.remove(point)
                seen.add(point)
    assert not remaining, (NAMES[which], remaining)


def export_profiles():
    description = {}
    for which, name in enumerate(NAMES):
        right = family(which)
        check_body(right, which)
        frame = stage(right, which)
        for label, transform in (("Right", lambda x: x), ("Left", ImageOps.mirror)):
            stem = f"{name}-{label}"
            art = transform(right)
            art.save(D / f"{stem}.png")
            full = transform(frame)
            full.save(D / f"{stem}-32.png")
            full.crop((8, 4, 24, 28)).save(D / f"{stem}-24.png")
            with Image.open(D / f"{stem}.png") as saved:
                assert saved.tobytes() == art.tobytes()

        keys = {color: symbol for symbol, color in PAL[which].items()}
        native = [
            "".join(keys[right.getpixel((x, y))] for x in range(16))
            for y in range(16)
        ]
        alpha = right.getchannel("A")
        differences = sum(
            alpha.getpixel((x, y)) != alpha.getpixel((15 - x, y))
            for x, y in product(range(16), repeat=2)
        )
        description[name] = {
            "size": [16, 16],
            "right": native,
            "left": [row[::-1] for row in native],
            "palette": RGBA[which],
            "origin_in_32px_frame": [8, 11 if which else 8],
            "origin_in_16x24_cell": [0, 7 if which else 4],
            "new_mask_difference": differences,
        }
    (D / "profiles.json").write_text(json.dumps(description, indent=2) + "\n")


if __name__ == "__main__":
    ink = {"#": (10, 15, 18, 255), ".": (0, 0, 0, 0)}
    compare([paint(v[2], ink) for v in BLOCK.values()], "Six", "#d1d3be")
    compare([paint(raw) for raw in THREE.values()], "Three-Color")
    for i, pair in enumerate((PASS01, PASS02, PASS03), 1):
        compare([family(w, pair) for w in range(3)], f"Step{i}-native")
    export_profiles()
