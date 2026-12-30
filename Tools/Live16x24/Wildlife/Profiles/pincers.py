"""W13. A sand scorpion drives its needle over two planted claws.

Each stamp begins with the x,y of its top-left corner in the 32 × 32 cel.
Slashes break rows, dots preserve the drawing and dashes lift previous ink.
The isolated eyes use pale e. The sting alone uses blue v and w.
"""
from PIL import Image

INK = {symbol: (*bytes.fromhex(hexcode), 255) for symbol, hexcode in (
    ("k", "211525"), ("d", "5a2429"), ("r", "a83f20"), ("g", "f5862d"),
    ("h", "ffd272"), ("e", "afffff"), ("v", "34929a"), ("w", "60e5d5"),
)}
INK["-"] = (0, 0, 0, 0)


def _stamp(image, part):
    left, top, rows = part
    for y, line in enumerate(rows.split("/"), top):
        for x, key in enumerate(line, left):
            if key != ".":
                assert 0 < x < 31 and 0 < y < 31, (key, x, y)
                image.putpixel((x, y), INK[key])


def _stance(body, *parts):
    image = Image.new("RGBA", (32, 32))
    for y in range(13, 27):
        for x in range(8, 24):
            rgba = body.getpixel((x, y))
            if rgba[3] == 255:
                image.putpixel((x, y), rgba)
    for part in parts:
        _stamp(image, part)
    return image


# Drive the needle over the back. The far claw rolls in during the hold.
BRACE = (8, 13,
    "------kgrk/------k/------krk/-----k/--kgrk/--k/-krkekkekkk/-kgkkrgkkk/"
    "kghgrkdkd-/kggrggk/krk---k/.kgk")
BRACED = (8, 13,
    "------kgrk/------k/------krk/-----k")
HOLD = (8, 17,
    "--kgrk/--k/-krkekkekkk/-kgkkrrkkk/kghgrkdkd-/kggrggk/krk.kgk/.kgk.kk")
ARC = (3, 6,
    ".........kkkkk/.......kkghggdkk/......kgrgrdkghgkk/.....kgrkkk.kkdrgk/"
    "....kghrk......kghk/....kgrk........krk/....kdrk........kgrk/....krgk/"
    ".....kvk/.....kwk/...kvwk/.kww/kwk/kk")
SINK = (3, 7,
    ".........kkkkk/.......kkghggdkk/......kgrgrdkghgkk/.....kgrkkk.kkdrgk/"
    "....kghrk......kghk/....kgrk........kgrk/....kdrk/....krgk/.....kvk/"
    "...kvwk/.kww/kwk/kk")
EXTRACT = (8, 5,
    ".....kkkkk/...kkghgrgkk/..kghgrddkggk/.kgrk.kkkdggk/.kgrk.....kkgrk/"
    ".kdk.......khgk/.kvvk......krgk/.kvwk......kgrk/kwk/k")
SWING = (10, 3,
    "......kkkk/....kkghgrk/..kkrggrkrgk/.kghrkddkrgk/kggdk...kkdrk/"
    "krvk.....kghk/.kvvwk...krgk/....k....kkdk/.........kgrk/.........kgrk")

# Sweep along the sand. Lift one arm to clear a shallow, sideways path.
BANK = (8, 13,
    "------kk/------k/-----krk/-----kgr/-----krk/----krggkk/---kekkekkk/"
    "--kgrrkkgrk/-khgrkdkd-k/kggggrk--k/krk--kk--/kgk-----/-.krgk--/"
    "--kkk--")
WHIP = (3, 8,
    ".........kkkkk/.......kkgrgghkk/......kghgrddkrgkk/"
    ".....kgrdkkk.kghrrkk/.....kgrk......kkgrk/.....krgk/.....kghk/"
    ".....kgrk/.....kdvk/....kvvwk/.kwwwwk/kkk")
PRESS = (3, 9,
    "..........kkkk/.......kkkgrghkk/......kghgrddkrgkk/"
    ".....kgrdkkk.kghrrkk/.....kgrk......kkgrk/.....krgk/.....kggk/"
    ".....krgk/.....kvvk/..kvvwk/kwwkk/k")
SIDE = (8, 8,
    ".....kkkk/...kkghrgkk/..kgrddkggrkk/..kgrkkkkrghrk/.kgrk....kkkgrk/"
    ".krgk/.kvk/kvwk/kk")
RISE = (9, 4,
    ".......kkkk/.....kkghgrk/...kkrggrkgkk/..kghrkddkrgk/.kggdk...kkdrk/"
    ".krvk.....kghk/.kvk......krgk/kvwk......kkdk/kk........kgrk")

# Hinge the rear plates upward. The tip springs back in a straight line.
LEAN = (8, 13,
    "-----krrkk/-----k-kgr/----kgrrk/----kkg/--krrkgrgk/--k.krhgrdk/"
    "-krkkrggdkkrk/-kgkekkekkrk/khgkkrrkk-k")
DRIVE = (3, 5,
    ".............kkk/...........kkghgk/..........kggrdrgk/"
    "........kkgrdkkkrgk/.......kghrkk..krgk/......kgrkk....kggrk/"
    "......kggk......krgk/.....kgrk.......kgrk/.....krgk/.....kvvk/"
    "....kvwk/..kvwk/.kw/kw/kk")
DRIVE_LOW = (3, 6,
    ".............kkk/...........kkghgk/..........kggrdrgk/"
    "........kkgrdkkkrgk/.......kghrkk..krgk/......kgrkk....kggrk/"
    ".....kggk.......kgrk/.....kgrk/.....krgk/....kvwk/...kvwk/.kvw/kwk/kk")
RETURN = (8, 3,
    "........kkk/......kkghgk/.....kgrrkrgk/....kgrdkkkgrk/...khrk...kgrk/"
    "..kgrk....kkdrk/.kgrk......kghk/.kvk.......krgk/kvwk.......kkdk/kk.........kgrk")
OPEN = (8, 4,
    "....kkkkk/..kkghgrgkk/.kghgrddrkgkk/.kgkddkkkkrgk/.kvk......kgrk/"
    ".kvwk.....kghk/...k.......krgk/...........kkdk/...........kgrk")

# Fan the plates open as the sting returns. A centered front bridges the
# return from a reflected attack to the original unreflected stand tile.
SETTLE = (9, 4,
    ".......kkkk/.....kkghgkk/..kkgrggrkrgk/.kghrkkddkrgk/kggdk....kkdrk/"
    "krvk......kghk/.kvvwk....krgk/....k.....kkdk/..........kgrk")
TURN = (11, 4,
    "...kkkk/.kkghggk/kgrdkgrk/krk.kgrk/krgk.kdrk/.kvvk.kghk/..kwk.krgk/"
    "...k..kkdk/......kgrk")
FACE = (8, 13,
    "---krrkkggkrrk--/--k---kghgk---k/-kgrrkrgrdrkrrgk/-----krddgrk/"
    "--krrkgrrgkrrk--/--k--krhgrk--k-/--krkkekkekkrk--/--kgkkkrrkkkgkk-")

# The short stroke folds the knees and brings both palms inside x10.
MISS_LEG = (8, 13,
    "-------kgrk/-------k/-------krk/-------k/-----k/----k/---kekkekkk/"
    "--kgkrrkkk/--khgrkdk-kghgrk/--kgrggk-kgggrrk/--krk--kkgrkkgrk/"
    "--kgrk--kk--kgrk/---kkk---kkkgk--/----------------")
CHECK = (10, 6,
    "....kkkk/..kkghgrkk/.kgrgddkgrkk/.kghdk.kkdrgk/.krgk....kghk/"
    ".kdk.....krgk/.kvvk....kgrk/kvwk/kwk/k")
CHECK_DOWN = (10, 7,
    "....kkkk/..kkghggkk/.kgrgddkggrk/.kghdk.kkdrgk/.krgk....khgk/"
    ".kdk.....kgrk/.kgrk/.kvvk/kvwk/kwk/k")
RETRACT = (10, 5,
    "....kkkk/..kkghgrkk/.kgrgddkggrk/.kghdk.kkdrgk/.krgk....khgk/"
    ".kvvk....krgk/kvwk.....kkdk/kk.......kgrk")

# Aim high. The closer north angle folds the hind legs under the ridge.
HIGH_BODY = (8, 13,
    "--kgrrkkggkkrk--/--k--kghgdk-----/-kgrrkgrdrkrgk--/-k-krddggrk-----/"
    "-krrgrgggkrgk---/-k--krhgrdk-----/--krkekkekkrk---/--kgkkrrkkkrgk--/"
    "-khggkdkdkghrk--/-kgrggk-kgggrk--/-krk-kk-kgrkgk--/-kgk----kk-kgk--/"
    "--krgk----kgrk--/---kk----kkk----")
HIGH = (10, 3,
    "kkk/kwvk/.kvwwkkk/..kkvkrgkk/....kgrghgk/.....kkdrgkk/........kgrk/"
    "........kdk/.......kghk/.......kgrk")
GUARD = (8, 13,
    "----kgrrk/----k--/---kgrrk/---k/---krk/---k/--krkekkekk/--kgkkrrkk/"
    "--khggkdkd/--kgrggk/--krk-kk/--kgrk--/---krk-/---kk-")
HIGH_STEEP = (4, 3,
    "kk/kwkk/.kwwk/..kvvk/..kdrgkk/...kghgrkkk/....kddkgrggkk/"
    ".......kkddkghgkk/...........kkdrgkk/...............kgrk")
HIGH_BREAK = (10, 5,
    ".....kkkk/...kkghgrgkk/.kkgrgdrkkgrk/kvwvkkk..krgk/kk.......kkdrk/"
    "..........kghk/..........krgk/.........kgrk")
UP_SHORT = (10, 5,
    "kk/kwkk/.kvwwkk/..kkvkrgkk/....kgrghgkk/.....kkdrkgk/.........kgrk/"
    ".........kgrk")
UP_OUT = (10, 6,
    ".....kkkk/...kkghgrgkk/kkvgrgddkggrk/kwvkkk..kkgrk/..k......krgk/"
    ".........kghk/.........kgrk")

# The lower two shots turn the whole back under the claws. Fold the
# last link sideways below the occupied western cell on the diagonal.
LOW_BODY = (8, 11,
    "-----------kkgrk/---------kkghgrk/--------krgrdrkk/-------krddgrgk/"
    "-------krggrkkgk/------kekkekkrgk/------kkrrkkgrk/------khgkdkghgk/"
    "------kgrgkgkrgk/------krk-kk-kgk/-------kgk--kgk-/--------kk--kk--")
LOW = (5, 8,
    "......kkkk/....kkghggkk/..kkgrgrddrgkk/.kghgdkkkkrgrk/.kgrk.....kkgrk/"
    "kdrk/kgrk/kghk/kgrk/kdk/krk/kgk/kgrk/kdrk/.kgrk/.kgrk/.krvk/..kvvk/"
    "..kvwk/...kwk/....kk/.....k")
LOW_STEEP = (10, 8,
    "......kkkk/....kkghggkk/..kkgrgrddrgkk/.kghgdkkkkrgrk/.kgrk.....kkgrk/"
    "kdrk/kgrk/khgk/krk/kdk/krk/kgk/krk/kgrk/krgk")
NEEDLE = (3, 23,
    "......kgrk/.....kgrk/....kvvk/..kkvwk/.kvwk/kwk/kk")

# Pull clear of the hood and keep the needle outside the near wrist.
LOW_BRAKED = (8, 12,
    "-----------kkgrk/---------kkghgrk/--------krgrdrkk/--------krddgrgk/"
    "-------krggrkkgk/-------kekkekkrk/-------kkrrkkgrk/------khgkdkghgk/"
    "------kggrkgkrgk/------krk-kk-kgk/-------kgk--kgk-/--------kk--kk--")
DOWN_SHORT = (9, 8,
    ".....kkkk/...kkghggkk/..kgrgrdkrgkk/.kghdk..kkrgk/.kgrk....kkgrk/.kdk/"
    ".kgk/.khk/.krk/.kdk/kgrk/krk/krk/kvk/kvwk/.kwk/..kk/...k")
DOWN_OUT = (9, 7,
    "......kkkk/....kkghggkk/...kgrgdkrggkk/..kghdkk.kkrgk/..kgrk....kkgrk/"
    ".kdrk/.kgrk/.khgk/.krk/.kdk/.krk/.krk/kvvk/kwk/kk")
DOWN_BREAK = (9, 8,
    "......kkkk/....kkghggkk/...kgrgdkrggkk/..kghdkk.kkrgk/..kgrk....kkgrk/"
    ".kdrk/.kgrk/.khgk/.krk/.kdk/.kgk/krk/kgrk/krgk/.kvk/.kvwk/..kvwk/"
    "....kk")
DOWN_DIAG = (8, 8,
    ".......kkkk/.....kkghggkk/....kgrgdkrggkk/...kghdkk.kkrgk/"
    "...kgrk....kkgrk/..kdrk/..kgrk/..khgk/..krk/..kdk/..kgk/.kgrk/.kgrk/"
    ".krk/.kvk/.kwk/kwk/k")


def _south(diagonal):
    image = Image.new("RGBA", (32, 32))
    x, y, rows = LOW_BODY
    _stamp(image, (x if diagonal else x - 4, y, rows))
    _stamp(image, LOW_STEEP if diagonal else LOW)
    if diagonal:
        _stamp(image, NEEDLE)
    return image


def _lower_return(tail):
    image = Image.new("RGBA", (32, 32))
    _stamp(image, LOW_BRAKED)
    _stamp(image, tail)
    return image


def frames(name, body, take=0):
    """Make one 20-cel attack row. The standing sheet never turns."""
    assert name == "Scorpion" and body.mode == "RGBA"
    assert take in range(3)
    if body.size == (16, 24):
        centered = Image.new("RGBA", (32, 32))
        centered.paste(body, (8, 4))
        body = centered
    assert body.size == (32, 32)

    def draw(*parts):
        return _stance(body, *parts)

    strike = (
        ((BRACE, ARC), (BRACED, HOLD, SINK), (BRACED, EXTRACT), (SWING,)),
        ((BANK, WHIP), (BANK, PRESS), (BANK, SIDE), (RISE,)),
        ((LEAN, DRIVE), (LEAN, DRIVE_LOW), (LEAN, RETURN), (OPEN,)),
    )[take]
    empty = (CHECK_DOWN, CHECK) if take == 1 else (CHECK, CHECK_DOWN)
    return [draw(*parts) for parts in strike] + [
        draw(SETTLE),
        draw(MISS_LEG, empty[0]), draw(MISS_LEG, empty[1]),
        draw(HIGH_BODY, HIGH), _south(False), draw(GUARD, HIGH_BREAK),
        draw(GUARD, HIGH_STEEP), _south(True),
        draw(FACE, TURN), draw(MISS_LEG, RETRACT),
        draw(MISS_LEG, UP_SHORT), draw(MISS_LEG, UP_OUT),
        _lower_return(DOWN_SHORT), _lower_return(DOWN_OUT),
        _lower_return(DOWN_BREAK), _lower_return(DOWN_DIAG),
    ]
