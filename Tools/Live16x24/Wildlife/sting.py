"""Sand scorpion. Native 16×24 drawings, from the top of the source cell.

The five-frame stand keeps its own atlas. Use its first 16×24 portrait
for the eyes, banded shell, palette and translucent shadow. Each new
cel starts with (x, y), then a row per scanline. Dots leave the layer
underneath visible. The two sides are named as seen on screen.
"""

from PIL import Image

BEHAVIORS = {
    "Scorpion": [
        "Stinger polish",
        "Claw file",
        "Sand rake",
        "Backplate stretch",
        "Shade the eyes",
        "Listen through the sand",
        "Knee ripple",
        "Tail uncoils",
        "Comb the foreleg",
        "Dust hollow",
    ],
}


def at(j, keys):
    """Exposure sheet. Keep each drawing up to the next frame number."""
    return next(value for start, value in reversed(keys) if j >= start)


# The hooked terminal carries one wet point (c), attached to the collar
# (v) at every angle. The root stays tucked under the same last plate.
TAIL = {
    "poise": (0, 1,
        "........kkkkk",
        ".....kkkhgggkk",
        "....kkgkkkkkrk",
        "...krhkk...kggk",
        "...kkgv....krkk",
        "....kkc...kgrk",
        "..........krkk"),
    "left": (0, 1,
        "........kkkkk",
        ".....kkkhgggkk",
        "...kkgkkkkkkrk",
        "..krhkk....kggk",
        "..kkgv.....krkk",
        "...kkc....kgrk",
        "..........krkk"),
    "reach": (0, 1,
        ".......kkkkk",
        "....kkkhgggrk",
        "..kkgkkkkkkkgk",
        ".krhkk.....kggk",
        ".kkgv......krkk",
        "..kkc.....kgrk",
        "..........krkk"),
    "rise": (0, 1,
        "......kkkkkk",
        "...kkkhgggrkk",
        ".kkgkkkkkkkrgk",
        "krhkk......kggk",
        "kkgv.......krkk",
        ".kkc......kgrk",
        "..........krkk"),
    "lift": (0, 0,
        ".......kkkkk",
        "....kkkhgggrk",
        "..kkgkkkkkkkgk",
        ".krhkk.....kggk",
        ".kkgv......krkk",
        "..kkc......krk",
        "..........kgrk",
        "..........krkk"),
    "high": (0, 0,
        "........kkkkk",
        ".....kkkhgggkk",
        "...kkgkkkkkkrk",
        "..krhkk....kggk",
        "..kkgv.....krkk",
        "...kkc.....krk",
        "..........kgrk",
        "..........krkk"),
    "lean": (0, 0,
        "......kkkkkk",
        "...kkkhgggrkk",
        ".kkgkkkkkkkggk",
        "krhkk......krgk",
        "kkgv.......krkk",
        ".kkc.......krk",
        "..........kgrk",
        "..........krkk"),
    "float": (0, 0,
        ".....kkkkkk",
        "..kkkhgggrkk",
        ".kghkkkkkkggk",
        ".kkgv......kgk",
        "..kkc......krkk",
        "...........krk",
        "..........kgrk",
        "..........krkk"),
    "tilt": (0, 1,
        "....kkkkkkk",
        "..kkghgggrkk",
        ".kgkkkkkkkgkk",
        "khkk......kgrk",
        "kgv........krkk",
        ".kc.......kgrk",
        "..........krkk"),
    "open": (0, 1,
        "...kkkkkk",
        ".kkghgggrkk",
        "kgkkkkkkkggkk",
        "khk.......krgk",
        "kgv........krkk",
        ".kc.......kgrk",
        "..........krkk"),
    "long": (0, 1,
        ".kkkkkk",
        "khgghggkkk",
        "krkkkkkrggkk",
        "kvg.....kkghkk",
        "kc........krgk",
        "..........kgrk",
        "..........krkk"),
    "slack": (0, 1,
        ".kkk",
        "khggkkk",
        "krkkghgkkk",
        "kvckkkkrggkk",
        ".k......kkghkk",
        "..........kgrk",
        "..........krkk"),
    "flat": (0, 1,
        ".kk",
        "khgkk",
        "krkkgkkk",
        "kvckkhggkk",
        ".k....kkggkkk",
        ".........krghk",
        "..........krkk"),
    "loose": (0, 2,
        ".kkk",
        "khggkkk",
        "krkkghgkkk",
        "kvckkkkrggkk",
        ".k......kkghkk",
        "..........krkk"),
    "rest": (0, 2,
        "......kkkkkk",
        "...kkkhgggrkk",
        "..krhgkkkkggk",
        "..kkgv....krgk",
        "...kkc....kgrk",
        "..........krkk"),
    "fold": (0, 2,
        ".......kkkkk",
        "....kkkhgggrk",
        "..krhgkkkkkkgk",
        "..kkgv.....krk",
        "...kkc....kgrkk",
        "..........krkk"),
    "tight": (0, 1,
        "........kkkkk",
        "......kkghggkk",
        ".....khgkkkkrk",
        ".....krgv..kggk",
        "......kkc..krkk",
        "..........kgrk",
        "..........krkk"),
    "curl": (0, 1,
        "........kkkkk",
        "......kkhgggkk",
        ".....kkgkkkkrk",
        "....krhkk..kggk",
        "....kkgv...krkk",
        ".....kkc..kgrk",
        "..........krkk"),
}

# Four bilateral walking pairs, ordered from the tail to the face.
# At ease the far rear knee is behind the root, the first toes behind
# the two palp wrists. Use the open poses to separate those overlaps.
LEGS = (
    (2, 7, "k", "kgrk"),
    (0, 9, "k", "kgrkk"),
    (0, 12, "khrkk", "k"),
    (2, 14, "kkk", "kk"),
)
SPREAD = (0, 7, "kk", ".kgrkk")
TUCK = (1, 7, "kk", "kgrkk")
SPLAY = (0, 6, "k", "kg", ".krgkk")
TOE = (0, 14, ".kgrk", "kk", "k")
BENT = (1, 14, ".krrk", "kgk", "k")
PLANT = (0, 8, "kkgrkk")
UP = (0, 7, "kk", "kgrrkk")
TILL = (0, 6, ".kk", "kgk", "kgrkkk")
FLEX = (0, 6, ".kkk", "kghk", "krkrkk")
HOIST = (0, 6, ".kghk", "krk", "kgrrkk")
SKIM = (0, 5, "..kk", ".khgk", "kgk", "krrrkk")
ROLL = (0, 6, "..kghk", ".kgk", "krrrkk")
BEND = (0, 6, ".kk", "khgk", "krrrkk")

# These left-hand cels each include the wrist. Reflect only the palp
# across the abdomen. The shell, light source and tail keep their facing.
OPEN = (0, 16, "..krk", "kkkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
HALF = (0, 16, "..krk", "kkkkkk", "khrggk", "krkkgk", "khkgk", ".k.k")
CLOSE = (0, 16, "..krk", ".kkkkk", "khrggk", "krkgk", "khkk", ".kk")
RAISE = (0, 15, "..krk", "kkkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
IN = (1, 16, ".krk", "kkkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
TURN = (2, 16, ".krk", "kkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
FILE = (1, 16, "..krk", ".kkkk", "khrggk", "krgk", ".khgggk", "..kkkk")
REST = (0, 16, "..krk", "..kgk", "..krk", ".khrggk", ".krgk", ".khggggk", "..kkkkk")
SAW = (2, 16, ".krk", ".kkkk", "khrggk", "krgk", ".khggghk", "..kkk")
LOOSE = (0, 16, "..krk", ".kkkk", "khrggk", "krgk", ".khgggk", "..kkk")
TOUCH = (0, 16, "..krk", "..krk", "kkkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
REACH = (0, 16, "..krk", "..krk", "..kgk", "kkkkkk", "khrggk", "krkkgk", "khk.k", ".k..k")
RAKE = (1, 16, ".krk", ".krk", ".kgk", "kkkkkk", "khrggk", "krkkgk", "khkgk", ".k.k")
PULL = (2, 16, ".krk", ".krk", "kkkkkk", "khrggk", "krkgk", "khgk", ".kk")
DRAW = (1, 16, ".krk", ".kkkkk", "khrggk", "krkgk", "khgk", ".kk")
CROOK = (0, 14, "..kkk", ".krgkk", "khrkgk", "krk.k", "khk", ".k")
SIDE = (0, 13, "...k.k", ".khggk", "krgkkk", ".krkgk", "..kkk")
SHADE = (0, 13, "..kkkk", ".khgggk", "krgkkk", "kgkkgk", "krkk", ".kgk", "..k")
BROW = (1, 13, "..kkkkk", ".khgggk", "krgkk", "krkkgk", "kgrk", ".kgk", "..k")
FLAT = (0, 16, "..krk", "..krk", "..kgk", ".kgrk", ".krkk", "khrggk", "kk.kgk", "...kk")
PALM = (0, 16, "..krk", "..krk", "..kgk", ".kgrk", ".krgk", "krkkgk", "khkkgk", ".kkkk")
SHUT = (1, 16, "..krk", ".kkk", "khrgk", "krgk", ".khk", "..k")
GUARD = (1, 16, "..krk", ".kkkk", "khrggk", "krggk", ".kkk")
CUP = (1, 16, "..krk", ".kkkkk", "khrggk", "krkkgk", ".khgk", "..kk")
BOWL = (1, 16, "..krk", ".kkkk", "khrggk", "krkgk", ".khkk", "..k")
# The long gold forefoot is held apart from the inner wrist. At
# contact, leave the ankle visible between the fingers of the claw.
BRACE = (2, 16, ".krk", ".kghkk", "krgkgk", ".krggk", "..kkk")
COMB = (2, 16, "..krk", "khgggk", "..krgk", "khggrk", ".kkkk")
GRIP = (2, 16, "..krk", "..kgk", "khgggk", "..krgk", "khggrk", ".kkkk")
SLIDE = (2, 16, "..krk", "..krk", "..kgk", "khgggk", "..krgk", "khggrk", ".kkkk")
RELEASE = (1, 16, "..krk", "..krk", ".kkkgk", "khgggk", "krkkgk", "khk.k", ".k..k")

# The plates telescope over the dark flexible bands. The difference
# between the chin and rear offsets determines how many bands show.
RIDGE, GAP = "krgggrrk", "kddddddk"
BANDS = {
    -1: (RIDGE, GAP, "krggrrdk", RIDGE, GAP),
    1: (RIDGE, "krggrrdk", GAP, RIDGE, GAP, RIDGE, GAP),
    2: (RIDGE, "krggrrdk", GAP, RIDGE, "krggrrdk", GAP, RIDGE, GAP),
}


def actor(body, *, tail="poise", legs=None, claws=(OPEN, OPEN), lids=False,
          rear=0, chin=0, look=0):
    im = Image.new("RGBA", (16, 24))
    p = im.load()
    ink = {k: body.getpixel(xy) for k, xy in (
        ("k", (4, 10)), ("d", (5, 10)), ("r", (5, 9)), ("g", (6, 9)),
        ("h", (1, 18)), ("c", (6, 6)), ("v", (6, 5)))}

    def stamp(cel, side=0, dy=0):
        x, y, *rows = cel
        for v, row in enumerate(rows, y + dy):
            for u, index in enumerate(row, x):
                if index != ".":
                    p[15 - u if side else u, v] = ink[index]

    # Leave both shadow values on the ground when the pincers lift.
    im.paste(body.crop((6, 19, 10, 20)), (6, 19))
    im.paste(body.crop((5, 20, 11, 21)), (5, 20))
    legs = legs or {}
    for side in (0, 1):
        for pair, leg in enumerate(LEGS):
            stamp(legs.get((side, pair), leg), side)
    # Plate edges and eye positions are taken from the actual portrait.
    im.paste(body.crop((6, 7, 11, 8)), (6, 7 + rear))
    im.paste(body.crop((5, 8, 11, 9)), (5, 8 + rear))
    if chin == rear:
        im.paste(body.crop((4, 9, 12, 15)), (4, 9 + chin))
    else:
        stamp((4, 9 + rear, *BANDS[chin - rear]))
    im.paste(body.crop((4, 15, 12, 17)), (4 + look, 15 + chin))
    im.paste(body.crop((5, 17, 11, 18)), (5 + look, 17 + chin))
    if look:
        # Keep the near shoulder closed as the face turns right.
        p[4, 15 + chin] = p[5, 17 + chin] = ink["k"]
    if lids:
        p[6 + look, 15 + chin] = p[9 + look, 15 + chin] = ink["d"]
    stamp(TAIL[tail], dy=rear)
    for side, claw in enumerate(claws):
        stamp(claw, side)
    return im


def polish(j):
    # The right palm closes on the ground. The opposite hind leg opens
    # over the heel and draws twice under the point before folding down.
    right = at(j, ((0, OPEN), (2, HALF), (6, CLOSE), (28, HALF), (32, OPEN)))
    tail = at(j, ((0, "poise"), (3, "curl"), (5, "poise"), (6, "left"),
                  (7, "high"), (8, "lift"), (10, "float"), (12, "lean"),
                  (14, "lift"), (15, "high"), (17, "lift"), (18, "float"),
                  (20, "lean"), (22, "lift"), (24, "high"), (27, "left"),
                  (30, "poise")))
    foot = at(j, ((0, LEGS[0]), (3, TUCK), (4, PLANT), (6, UP), (8, TILL),
                  (10, FLEX), (11, HOIST), (12, SKIM), (14, HOIST),
                  (15, ROLL), (16, HOIST), (17, BEND), (18, TILL),
                  (19, FLEX), (20, SKIM), (22, HOIST), (23, ROLL),
                  (25, HOIST), (26, BEND), (28, UP), (30, PLANT),
                  (31, TUCK), (33, LEGS[0])))
    return dict(tail=tail, claws=(OPEN, right), legs={(0, 0): foot})


def file_claw(j):
    # Bring the two edges together below the jaw. Keep the lower claw
    # steady and slide the other serrated edge up and across it.
    right = at(j, ((0, OPEN), (2, IN), (4, TURN), (5, FILE), (6, REST),
                   (26, FILE), (27, TURN), (29, IN), (31, OPEN)))
    left = at(j, ((0, OPEN), (4, IN), (6, TURN), (8, FILE), (10, SAW),
                  (12, FILE), (14, LOOSE), (15, FILE), (16, SAW), (19, FILE),
                  (21, LOOSE), (22, FILE), (23, SAW), (25, FILE), (27, TURN),
                  (29, IN), (32, OPEN)))
    return dict(claws=(left, right), legs={
        (0, 3): BENT if 5 <= j <= 29 else LEGS[3],
        (1, 3): BENT if 3 <= j <= 27 else LEGS[3],
    })


def sand_rake(j):
    # Alternate open rakes and closed returns. No new sand print is
    # drawn. A true track belongs to the cell the animal stepped off.
    def stroke(age):
        return at(age, ((-36, OPEN), (0, RAISE), (2, OPEN), (3, TOUCH),
                        (4, REACH), (6, RAKE), (8, PULL), (9, DRAW),
                        (10, CLOSE), (11, HALF), (12, OPEN)))

    tail = at(j, ((0, "poise"), (5, "curl"), (11, "poise"), (14, "left"),
                  (19, "poise"), (23, "curl"), (29, "poise")))
    left = stroke(j - (19 if j >= 19 else 2))
    right = stroke(j - 10)
    brace = {(0, 3): BENT} if 12 <= j <= 19 else {}
    if 4 <= j <= 11 or 21 <= j <= 28:
        brace = {(1, 3): BENT}
    return dict(tail=tail, claws=(left, right), legs=brace)


def stretch(j):
    # Open the knees first. The rear plate rises and the face reaches
    # forward while the middle feet and both pincer tips stay planted.
    rear = -1 if 6 <= j < 25 else 0
    chin = 1 if 10 <= j < 24 else 0
    tail = at(j, ((0, "poise"), (4, "curl"), (8, "poise"), (12, "left"),
                  (14, "reach"), (19, "left"), (23, "poise"), (28, "curl"),
                  (31, "poise")))
    toe = at(j, ((0, LEGS[3]), (3, BENT), (5, TOE), (28, BENT), (31, LEGS[3])))
    heel = at(j, ((0, LEGS[0]), (4, TUCK), (5, SPREAD), (7, SPLAY),
                  (26, SPREAD), (27, TUCK), (30, LEGS[0])))
    return dict(tail=tail, rear=rear, chin=chin, lids=15 <= j <= 17,
                legs={(side, pair): leg for side in (0, 1) for pair, leg in ((0, heel), (3, toe))})


def shade(j):
    # Rotate the palms up and over the brow. One opens a slit first.
    left = at(j, ((0, OPEN), (3, RAISE), (5, CROOK), (6, SIDE), (8, SHADE),
                  (11, BROW), (22, SHADE), (24, SIDE), (25, CROOK),
                  (27, RAISE), (29, OPEN)))
    right = at(j, ((0, OPEN), (5, RAISE), (7, CROOK), (9, SIDE), (10, SHADE),
                   (12, BROW), (25, SHADE), (27, SIDE), (28, CROOK),
                   (30, RAISE), (32, OPEN)))
    tail = at(j, ((0, "poise"), (9, "curl"), (13, "tight"), (22, "curl"), (27, "poise")))
    return dict(tail=tail, claws=(left, right), lids=12 <= j <= 14 or 21 <= j <= 22)


def listen(j):
    # Lower the right palm edge-first. Flatten it, hold for a vibration,
    # lift one finger, listen again, then roll the wrist off the ground.
    right = at(j, ((0, OPEN), (4, TOUCH), (6, REACH), (8, FLAT), (10, PALM),
                   (16, FLAT), (18, PALM), (24, FLAT), (26, REACH),
                   (28, TOUCH), (30, OPEN)))
    left = at(j, ((0, OPEN), (2, HALF), (4, CLOSE), (7, SHUT), (26, CLOSE),
                  (29, HALF), (32, OPEN)))
    tail = at(j, ((0, "poise"), (7, "curl"), (11, "tight"), (24, "curl"), (29, "poise")))
    return dict(tail=tail, chin=int(8 <= j <= 26), claws=(left, right),
                look=int(5 <= j <= 28), lids=12 <= j <= 15 or 19 <= j <= 23)


# Each knee takes its turn, with its neighbors carrying the load.
KNEES = (
    (TUCK, SPREAD, (0, 6, "k", "kh", ".krgkk")),
    ((0, 9, ".k", "kgrkk"), (1, 9, "kgk", ".krk"), (2, 9, "khk", "krk")),
    ((0, 12, "khrkk", ".k"), (1, 12, ".krk", "khk"), (2, 12, "krk", "khk")),
    (BENT, TOE, (0, 14, ".krrk", "khk", "k")),
)


def ripple(j):
    legs = {}
    for side in (0, 1):
        for pair, (bend, reach, flex) in enumerate(KNEES):
            age = j - 2 - (7 - pair if side else pair) * 3
            if 0 <= age < 8:
                legs[side, pair] = at(age, ((0, bend), (1, reach), (2, flex),
                                            (5, reach), (6, bend)))
    return dict(legs=legs)


def uncoil(j):
    # Unhook laterally, then let the end sag by a link. Fold the same
    # links back in toward the last plate before lifting the point home.
    tail = at(j, ((0, "poise"), (2, "curl"), (4, "poise"), (6, "left"),
                  (7, "reach"), (8, "rise"), (9, "tilt"), (10, "open"),
                  (11, "long"), (13, "slack"), (15, "flat"), (19, "loose"),
                  (22, "slack"), (23, "long"), (24, "open"), (25, "tilt"),
                  (26, "rise"), (27, "reach"), (28, "left"), (29, "poise"),
                  (30, "curl"), (33, "poise")))
    heel = at(j, ((0, LEGS[0]), (6, TUCK), (7, SPREAD), (8, SPLAY),
                  (27, SPREAD), (28, TUCK), (29, LEGS[0])))
    return dict(tail=tail, legs={(1, 0): heel})


def comb(j):
    # Slip the right forefoot between the turned fingers and draw
    # down to its tip. The other three legs on this side stay down.
    toe = at(j, ((0, LEGS[3]), (3, BENT), (5, TOE),
                 (7, (0, 14, ".kgrk", "kgk", "krk", ".k")),
                 (9, (0, 14, ".kgrk", "kgk", "krk", "kgk", ".k")),
                 (11, (0, 14, ".kgrk", "kgk", "krk", "kgk", "kgk", ".k")),
                 (13, (0, 14, ".kgrk", "kgk", "krk", "kgk", "krk", ".kgk", "..k")),
                 (21, (0, 14, ".kgrk", "kgk", "krk", "kgk", ".k")),
                 (23, TOE), (25, BENT), (28, LEGS[3])))
    claw = at(j, ((0, OPEN), (4, IN), (6, TURN), (7, BRACE), (9, COMB),
                  (11, GRIP), (13, SLIDE), (15, GRIP), (17, COMB),
                  (19, GRIP), (20, SLIDE), (24, RELEASE), (26, TOUCH),
                  (28, OPEN), (30, HALF), (32, OPEN)))
    return dict(legs={(1, 3): toe}, claws=(OPEN, claw))


def hollow(j):
    # Fold into the shade of the two cupped palms. The banded plates
    # overlap, the knees tuck and the hook sinks with the rump.
    rear = at(j, ((0, 0), (6, 1), (10, 2), (24, 1), (28, 0)))
    tail = at(j, ((0, "poise"), (5, "left"), (8, "reach"), (12, "fold"),
                  (15, "rest"), (21, "fold"), (23, "reach"), (26, "left"),
                  (31, "poise")))
    palm = at(j, ((0, OPEN), (2, HALF), (4, SHUT), (7, GUARD), (9, CUP),
                  (13, BOWL), (22, CUP), (25, GUARD), (27, SHUT), (30, HALF),
                  (32, OPEN)))
    # Roll the legs down in sequence, keeping the middle toes at
    # (0,9) and (0,13) and their counterparts on the opposite edge.
    legs = {}
    for side in (0, 1):
        legs[side, 3] = at(j, ((0, LEGS[3]), (5, BENT), (7, (1, 15, "kgrk", "k")),
                                (27, BENT), (29, LEGS[3])))
        if 8 <= j <= 25:
            legs[side, 2] = (0, 13, "khrkk")
        if 9 <= j <= 24:
            legs[side, 1] = (0, 9, "k", "kgk", ".krgk")
        if 10 <= j <= 23:
            legs[side, 0] = (2, 7, "k", "kg", ".krkk")
    return dict(tail=tail, rear=rear, chin=int(8 <= j <= 26), claws=(palm, palm),
                legs=legs, lids=14 <= j <= 20)


ACTIONS = (polish, file_claw, sand_rake, stretch, shade, listen, ripple, uncoil, comb, hollow)


def draw(species, i, t, body):
    frame = Image.new("RGBA", (32, 32))
    j = round(t * 35)
    frame.paste(body if j in (0, 35) else actor(body, **ACTIONS[i](j)), (8, 4))
    return frame
