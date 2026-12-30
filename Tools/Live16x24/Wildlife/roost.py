"""The cave bat's rest tile, hinged membranes and suspended poses."""

from math import pi, sin

from PIL import Image

PALETTE = {
    "#": "14141b",
    "x": "292434",
    "v": "483b55",
    "m": "735871",
    "u": "9680a6",
    "s": "b2a2bd",
    "p": "d36b78",
    "d": "ec9a8e",
    "a": "ffdf84",
    "r": "f25d3b",
    "g": "a07378",
}
BODY = (
    PALETTE,
    (
        ".....#....#.....",
        ".....#p..p#.....",
        ".#...#d##g#...#.",
        ".##..######..##.",
        "#us#.#a##a#.#um#",
        "#vmu##r##r##mmv#",
        "#xxv##xdgx##vxx#",
        "#.#mx######xm#.#",
        "#..#.##vv##.#..#",
        "...#..#vv#..#...",
        "......#xx#......",
        ".......##.......",
        "................",
        "................",
        "................",
        "................",
    ),
)

# Broad ears, braced wrists and open notches under the membrane.
PERCH = (PALETTE, (
    "....##....##....",
    ".#..#p#..#p#..#.",
    "##..#gd##dg#..##",
    "#s#..######..#u#",
    "#us#.#a##a#.#mu#",
    "#vmu##r##r##umv#",
    "#xxv##xdgx##vxx#",
    "#..#mx####xm#..#",
    "#...##xvvx##...#",
    "#...#.#vv#.#...#",
    "......#xx#......",
    ".......##.......",
    "................",
    "................",
    "................",
    "................",
))

COLORS = {k: tuple(bytes.fromhex(v)) for k, v in PALETTE.items()}


def membranes(wing, body, reach, lift, tilt, bank, fold, ears):
    # Only the outer five columns articulate. The ears stay on the head
    # while each wrist leads the downstroke and the second spur trails it.
    for sign, root in ((-1, 5), (1, 10)):
        width = max(1, min(5, round(7 * (reach + sign * bank)) - 2))
        columns = ((3,), (2, 4), (1, 3, 5), (1, 2, 4, 5), (1, 2, 3, 4, 5))[width - 1]
        stroke = lift + sign * tilt
        for n in range(1, width + 1):
            r = n / width
            src = root + sign * columns[n - 1]
            x = root + sign * n
            shift = round(-0.8 * stroke * r + (fold - 0.15 * abs(stroke)) * sin(pi * r))
            for y in range(2, 10):
                c = body.getpixel((src, y))
                if c[3]:
                    wing.dot(x, y + shift, c)
            if n == 1:
                wing.line(COLORS["#"], (x, 6), (x, 6 + shift))
    for x in range(5, 11):
        for y in range(12):
            c = body.getpixel((x, y))
            if c[3]:
                if x in (6, 9) and y in (4, 5):
                    c = COLORS["#"]
                if ears > 0.8 and y == 0:
                    tip = x - 1 if x == 5 else x + 1
                    wing.line(c, (tip, 0), (tip, 1))
                else:
                    wing.dot(x, y, c)


# Heels clasp above the wings. The same bright eye pair and warm inner
# ears used in flight turn over with the muzzle below the folded shoulders.
CATCH = (
    "..........##....",
    ".........##.....",
    "......###vv#....",
    "...#.#xxvxx##...",
    "...##vxvvxvxx#..",
    "..#v#x##xx#vxx#.",
    ".#xv##vvx#xvvx#.",
    ".#u##xx##xm#vm#.",
    "..##xxdg##su##..",
    "...##rxxxxx##...",
    "...##a##r###....",
    "..#g####a#......",
    "..#p######......",
    "..##..#d##......",
    ".......p#.......",
    ".......#........",
)
HOOKS = (
    "....##....##....",
    "....#x####x#....",
    ".....#mxxm#.....",
)
OPEN = (
    "...#.##xx##.#...",
    "#..#x#xvvx#x#..#",
    "#.##x#xvvx#x##.#",
    "#xvxv######vvvx#",
    "#vmmu######umsu#",
    ".###.######.###.",
)
FOLD = (
    ".....##xx##.....",
    "....#xxvvxx#....",
    "...#xvxvvxvx#...",
    "..#vxx#xx#xv##..",
    "..#mx#xxxx#vm#..",
    "...##.####.##...",
)
WRAP = (
    ".....#mxxu#.....",
    "....#vxxvvx#....",
    "...#vxxvuxxv#...",
    "...#vvuxxxxm#...",
    "...#mx#xx#xm#...",
    "....#x#vv#x#....",
)
FACE = (
    "....##xgdx##....",
    "....##r##r##....",
    "....##a##a##....",
    ".....######.....",
    ".....#g##d#.....",
    ".....#p..p#.....",
    "......#..#......",
)


def hanging(frame):
    # Angular momentum carries the face past center twice while the
    # toes stay still. A small tug precedes the return stroke.
    if frame in (10, 26):
        shift, pose = 0, CATCH
    else:
        shift = (0, 1, 2, 2, 1, 1, 0, -1, -1, 0, 0, 0, 0, 1, 0)[frame - 11]
        wings = OPEN if frame in (11, 25) else FOLD if frame in (12, 24) else WRAP
        pose = HOOKS + wings + FACE
    image = Image.new("RGBA", (32, 32))
    for i, row in enumerate(pose):
        dx = round(shift * min(1, max(0, (i - 2) / 7)))
        for x, mark in enumerate(row, 8 + dx):
            if mark != ".":
                image.putpixel((x, i + 5), COLORS[mark])
    return image
