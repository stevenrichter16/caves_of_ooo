"""A sand scorpion seen from above, looking down and slightly left.

The first portrait, the other four standing cels and all ten gestures
use the same parts. Coordinates are local to the upper left of a 16×24
cell. Each cel holds its x and y followed by rows of pixel keys. Dots
leave the layer below visible. Left and right are screen directions.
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

# Only the two eye slits use the pale ink. A darker blue-green edge
# runs to the sting, ending inside a black point.
PALETTE = {
    "k": "211525", "d": "5a2429", "r": "a83f20", "g": "f5862d",
    "h": "ffd272", "e": "afffff", "v": "34929a", "w": "60e5d5",
}
INK = {name: tuple(bytes.fromhex(rgb)) + (255,) for name, rgb in PALETTE.items()}
INK["s"] = INK["k"][:3] + (52,)
INK["S"] = INK["k"][:3] + (75,)


def at(j, keys):
    """Hold each drawing up to the next authored frame number."""
    return next(value for start, value in reversed(keys) if j >= start)


# The final joint swings over clear ground. In the wipe the tip moves
# from x3 to x5, resting its dark lower edge on the raised tarsus.
TAIL = {
    "poise": (2, 0,
        "......kkkk",
        "....kkghgkk",
        "..kkrggrkrgk",
        ".kghrkddkrgk",
        "kggdk...kkdrk",
        "krvk.....kghk",
        ".kvvwk...krgk",
        "....k....kkdk"),
    "left": (1, 0,
        ".......kkkk",
        ".....kkghgkk",
        "..kkgrggrkrgk",
        ".kghrkkddkrgk",
        "kggdk....kkdrk",
        "krvk......kghk",
        ".kvvwk....krgk",
        "....k.....kkdk"),
    "near": (0, 0,
        ".......kkkk",
        "....kkkghgrkk",
        "..kkgrggrdkrgk",
        ".kghrkkddkkrgk",
        ".kgdk.....kkdrk",
        ".kvk.......kghk",
        ".kvvwk.....krgk",
        "....k......kkdk"),
    "sweep": (0, 0,
        "......kkkk",
        "...kkkghgrkk",
        "..kgrggrddkgkk",
        ".khgkkddkkkrgk",
        ".kgk......kkdrk",
        ".kvk.......kghk",
        ".kvwk......krgk",
        "...k.......kkdk"),
    "lift": (0, 0,
        ".....kkkkk",
        "..kkkghgrgkk",
        ".kghggrddkkgk",
        ".kgkkddkk.krgk",
        ".kvk......kkdrk",
        ".kvvwk.....kghk",
        "....k......krgk",
        "...........kkdk"),
    "curl": (3, 0,
        ".....kkkk",
        "...kkghgkk",
        "..krggrkrgk",
        ".kghrddkrgk",
        "kggdk..kkdrk",
        "krvk....kghk",
        ".kvvwk..krgk",
        "....k...kkdk"),
    "tight": (4, 0,
        "....kkkk",
        "..kkghgkk",
        ".kghgrkrgk",
        "kgrkddkrgk",
        "krvk..kkdrk",
        ".kvvwk.kghk",
        "....k..krgk",
        ".......kkdk"),
    "reach": (0, 0,
        "....kkkkk",
        "..kkghgrgkk",
        ".kghgrddrkgkk",
        ".kgkddkkkkrgk",
        ".kvk......kgrk",
        ".kvwk.....kghk",
        "...k.......krgk",
        "...........kkdk"),
    "long": (0, 0,
        "...kkkk",
        ".kkghgrkkk",
        ".khgrddrggkk",
        ".krkddkkkrgkk",
        ".kvk.....kgrk",
        ".kwk......kghk",
        "..k........krgk",
        "...........kkdk"),
    "slant": (0, 0,
        ".kkkk",
        ".kggrkkk",
        ".krkdrggkk",
        ".kvkkdrggrkk",
        ".kwk..kkdrgk",
        "..k.....kghrk",
        ".........kkrgk",
        "...........kkdk"),
    "flat": (0, 0,
        ".kkk",
        ".kgrk",
        ".krkgrkk",
        ".kvkdghgkk",
        ".kwk.kdrgrkk",
        "..k...kkdghk",
        ".........kgrkk",
        "..........kkrdk"),
    "sag": (0, 1,
        ".kkk",
        ".kgrkk",
        ".krkggkkk",
        ".kvkdghggkk",
        ".kwk.kddrghk",
        "..k....kkkgrk",
        "..........kkrdk"),
    "nest": (1, 0,
        "......kkkk",
        "...kkkghgrkk",
        "..kgrggrddkgk",
        ".khgkkddkkrgk",
        "krvk.....kkdrk",
        ".kvvwk....kghk",
        "....k.....krgk",
        "..........kkdk"),
    "hood": (2, 0,
        ".....kkkk",
        "..kkkghgrkk",
        ".kghggrddkgk",
        "krgkkddkkrgk",
        "kvvk....kkdrk",
        ".kwk.....kghk",
        "..k......krgk",
        ".........kkdk"),
}
ROOT = (9, 8, "..kgrk", "kkggk", "krdk")
SHADOW = (4, 19, ".SSSSSS", "ssssssss")
# The ridge climbs from between the eyes into the tail, with a dark
# break between successive plates. Shorten the seams when crouching.
SHELL = {
    0: ("....kkggk", "...kghgdk", "..krgrdrk", ".krddggrk", "kgrgggrk", "krhgrdk"),
    1: ("....kkggk", "...kghgdk", "..krggdrk", "..krddggk", ".kddggrk", "krghgrk", "krggrdk"),
    2: ("....kkggk", "...kghgdk", "..krggdrk", "..krddggk", ".kddggrk", ".krgggrk", "krggrdk", "krhgrdk"),
   -1: ("....kgggk", "..kghgddk", ".krddggrk", "krgggrrk", "krhgrdk"),
}

# Pairs in rear to front order. The narrow side of the body is on
# the left. A rising rear foot never borrows the neighboring leg.
LEGS = (
    ((2, 9, ".krrrkk", "kk"), (11, 9, "krrrk")),
    ((1, 11, "kgrrkkk"), (11, 11, "krrgk")),
    ((1, 13, "krrrkk", "k"), (10, 13, "kkrgk")),
    ((1, 15, "krrk", "k"), (10, 15, "krrrrk")),
)
# Crouched, lifted and extended knees. The wave crosses the near
# shoulder and returns up the other flank.
KNEES = (
    (((4, 9, "krgkk", "k"), (2, 9, "kgrrkkk", "k"), (1, 8, "kk", "khgrrkkk", "...k")),
     ((11, 9, "krk"), (11, 8, "..k", "krgk"), (11, 8, "...kk", "krghk"))),
    (((3, 11, "kgrkk"), (1, 10, "kk", ".kgrkk"), (1, 10, "kk", "khgrrkk")),
     ((11, 11, "krk"), (11, 10, "..kk", "krgk"), (11, 10, "...kk", "krghk"))),
    (((2, 13, "krgkk"), (1, 12, "kk", ".krgkk"), (1, 12, "kk", "khgrkk")),
     ((10, 13, "krrk"), (10, 13, "krrgk"), (10, 12, "...kkk", "krrghk"))),
    (((2, 14, ".krk", ".k"), (1, 14, ".kgrk", "kk"), (1, 14, "khgrk", "k")),
     ((10, 15, "krk"), (10, 15, "krgkk"), (10, 15, "krgghk", ".....k"))),
)
# The hind foot opens into a short pad. The tip sweeps two pixels
# along its upper edge. Keep one dark pixel between warm and cool.
OPEN_HEEL = (2, 9, "kkggrkk", "k")
PLANT = (1, 9, "kgrgrkkk", "k")
CURL_FOOT = (1, 8, "kk", "kgrdrkkk")
REACH_FOOT = (1, 8, "kgk", "kgrdrkkk")
BRUSH_A = (1, 8, "krhgk", "kgk..krk", ".krrkk")
BRUSH_B = (1, 8, "krghrk", "kgk..krk", ".krrkk")
BRUSH_C = (1, 8, "krgrhk", "kgk..krk", ".krrkk")

# Opposing claws. Both hands include their wrists. The palm on the
# right is the near one, broad enough to see its underside on a turn.
LEFT = (0, 15, "..krk", ".kkgk", "khggrk", "kggrggk", "krk..kk", ".kgk", "..krgk", "...kk")
RIGHT = (8, 15, "..krk", "..krgkk", "..kghgrk", ".kgggrrk", "kgrkkgrk", "kk..kgrk", "...kgrk", "..kkk")
L_UP = (0, 14, *LEFT[2:])
R_UP = (8, 14, *RIGHT[2:])
L_HALF = (0, 15, "..krk", ".kkgk", "khggrk", "kggrgk", "krk.kgk", ".kgk.k", "..krgk", "...kk")
R_HALF = (8, 15, "..krk", "..krgkk", "..kghgrk", ".kgggrrk", ".kgkkgrk", ".kk.kgrk", "..kgrk", "...kk")
L_CLOSED = (0, 15, "..krk", ".kkgk", "khggrk", "kggrgk", "krgkgk", ".kggrk", "..kkk")
R_CLOSED = (8, 15, "..krk", "..krgk", "..kghgrk", ".kgggrrk", ".kgkrgk", "..kggrk", "...kkk")
L_DOWN = (0, 15, "..krk", ".kkgk", "khggrk", "kggrgk", "krk.kgk", ".kgk.kk", ".krgk", "..kk")
R_DOWN = (8, 15, "..krk", "..krgkk", "..kghgrk", "..kggrrk", ".kgkkgrk", ".kk.kgrk", "....kgrk", "....kkk")
L_PULL = (1, 16, ".krk", ".kkgk", "khggrk", "kggrgk", "krk.kgk", ".kgkkk", "..krgk", "...kk")
R_PULL = (7, 16, "...krk", "..krgkk", "..kghgrk", ".kgggrrk", ".kgkkgrk", ".kk.kgrk", "..kgrk", "...kk")
L_TUCK = (1, 15, ".krk", ".kkgk", "khggrk", "kggrgk", "krgkgk", ".kggrk", "..kkk")
R_TUCK = (7, 15, "...krk", "..krgk", "..kghgrk", ".kgggrrk", ".kgkrgk", "..kggrk", "...kkk")

# Only the upper tips touch during filing. The open notch below
# them separates the two hands, even when their outlines meet.
REST = (8, 15, "..krk", "..krgk", "..krrkk", ".kghggk", "kgrkgrk", "kk..kgk", "...kgk", "..kkk")
TILT = (0, 15, "..krk", ".kkgk", "khggrkk", "kggrggk", "krk..kk", ".kgk", "..kkk")
FILE = (1, 15, ".krk", ".kkgk", "khggrkk", "kggrggk", "krk..kk", ".kgk", "..kkk")
SAW = (1, 15, ".krk", "..kgk", ".khggrk", ".kgrrgk", ".krk.gg", "..kgk.k", "...kkk")
SLIP = (2, 15, "krk", "..krk", ".kghgk", "kgrrg", "krk.kg", "kgk..g", ".kk..k")
# Roll the fingers over the eye line.
L_ROLL = (0, 14, "..krk", ".kgrk", "khgrk", "kgrkk", "krk.k", ".kgk", "..kk")
R_ROLL = (9, 14, "..krk", ".kgrk", ".krghgk", "kgggrrk", "kk.kgrk", "...kgk", "..kkk")
L_SIDE = (0, 13, "...kk", ".khggk", "kgrkk", "kgkkk", "krgk", ".kgk", "..k")
R_SIDE = (9, 13, "..kk", ".kgghgk", ".kkkrgk", ".kgkkgk", "..krgk", "..kgk", "...k")
L_SHADE = (0, 13, "..kkkk", ".khgggk", "krgkk", "kgkkgk", "krkk", ".kgk", "..k")
R_SHADE = (8, 13, ".kkkk", "kggghgk", "..kkkrgk", ".kgkkgrk", "...kgrk", "...kgk", "....k")
L_BROW = (1, 13, "..kkkkk", ".khgggk", "krgk", "krkkgk", "kgrk", ".kgk", "..k")
R_BROW = (8, 13, "kkkkk", "kggghgk", ".kkkgrk", ".kgkkrk", "...krgk", "...kgk", "....k")
# Broad hand against the sand.
EDGE = (8, 15, "..krk", "..krgk", "...kgk", "...krgk", "..krrgk", ".kgggrrk", "kgrkkgrk", "kk..kgrk", "....kkk")
FLAT = (8, 15, "..krk", "..krgk", "...kgk", "...krgk", "...kgrk", "..kgrrk", ".kggkkgk", "kgrkkghk", ".kk..kk")
PALM = (8, 15, "..krk", "..krgk", "...kgk", "...krgk", "...kgrk", "..kgrrk", ".kggkkgk", "khggrghk", ".kkkkkk")
# Turn the near hand outward and slide it along the exposed foot.
R_IN = (8, 15, "..krk", ".krgkk", ".kghgrk", "kgggrrk", "kgrkgrk", "k..kgrk", "..kgrk", ".kkk")
CATCH = (8, 15, "..krk", ".krk", "kghggk", "kgrkk", "krgggk", ".kkkk")
COMB = (7, 15, "...krk", "..krk", "kghgk", "kgrk", "krggghk", ".kkkk")
GRIP = (7, 15, "...krk", "..kgk", "..krk", "kghgk", "kgrk", "krggghk", ".kkkk")
SLIDE = (7, 15, "...krk", "...krk", "..kgk", "..krk", "kghgk", "kgrk", "krggghk", ".kkkk")
FOOT = (11, 15, "kgrrk", "..kgk", "..krk", "..kgk", "..krk", "..kgk", "...k")


def actor(*, tail="poise", legs=None, left=LEFT, right=RIGHT,
          rear=0, chin=0, look=0, lids=False):
    im = Image.new("RGBA", (16, 24))
    p = im.load()

    def stamp(cel, dy=0):
        x, y, *rows = cel
        for v, row in enumerate(rows, y + dy):
            for u, index in enumerate(row, x):
                if index != ".":
                    p[u, v] = INK[index]

    stamp(SHADOW)
    legs = legs or {}
    for pair, parts in enumerate(LEGS):
        for side, leg in enumerate(parts):
            stamp(legs.get((side, pair), leg))
    stamp(TAIL[tail], max(0, rear))
    stamp(ROOT, max(0, rear))
    stamp((4, 9 + rear, *SHELL[chin - rear]))
    stamp((4 + look, 15 + chin, "kekkek", "kkrrkk", ".kdkd"))
    if lids:
        p[5 + look, 15 + chin] = p[8 + look, 15 + chin] = INK["d"]
    stamp(left)
    stamp(right)
    return im


def stand():
    """Five cels. The tile plays 0,0,0,1,2,3,4,0,0,0,0,0,0 at 7 Hz."""
    atlas = Image.new("RGBA", (80, 24))
    for i, opts in enumerate(({}, dict(tail="left"), dict(tail="left", left=L_UP),
                              dict(left=L_UP), dict(right=R_UP))):
        atlas.paste(actor(**opts), (i * 16, 0))
    return atlas


def polish(j):
    # The right claw holds the ground. Open the heel to the left and
    # present the toe upward. Separate completely between the two wipes.
    right = at(j, ((0, RIGHT), (2, R_HALF), (5, R_CLOSED), (27, R_HALF), (32, RIGHT)))
    tail = at(j, ((0, "poise"), (3, "curl"), (5, "poise"), (6, "left"),
                  (8, "near"), (9, "lift"), (12, "sweep"), (14, "near"),
                  (15, "left"), (16, "near"), (17, "lift"), (20, "sweep"), (22, "near"),
                  (23, "left"), (25, "lift"), (27, "near"), (29, "left"),
                  (31, "poise")))
    foot = at(j, ((0, LEGS[0][0]), (3, OPEN_HEEL), (5, PLANT), (7, CURL_FOOT),
                  (9, REACH_FOOT), (11, BRUSH_A), (14, BRUSH_B), (15, BRUSH_C),
                  (16, BRUSH_B), (17, REACH_FOOT), (18, CURL_FOOT), (19, REACH_FOOT),
                  (20, BRUSH_A), (22, BRUSH_B), (23, BRUSH_C), (25, BRUSH_B),
                  (26, REACH_FOOT), (27, CURL_FOOT), (28, PLANT),
                  (30, OPEN_HEEL), (33, LEGS[0][0])))
    return dict(tail=tail, right=right, legs={(0, 0): foot})


def file_claw(j):
    # Roll the lower jaw of the far claw under the other one's hooked
    # edge. Slide the palms across each other without closing both gaps.
    right = at(j, ((0, RIGHT), (2, R_HALF), (4, R_IN), (6, REST),
                   (26, R_IN), (29, R_HALF), (31, RIGHT)))
    left = at(j, ((0, LEFT), (4, L_HALF), (6, TILT), (8, FILE), (9, SAW),
                  (10, SLIP), (12, SAW), (13, FILE), (14, TILT),
                  (15, FILE), (16, SAW), (17, SLIP), (19, SAW),
                  (20, FILE), (21, TILT), (22, FILE), (23, SAW), (24, SLIP),
                  (26, SAW), (27, FILE), (29, TILT), (31, L_HALF), (32, LEFT)))
    return dict(left=left, right=right)


def sand_rake(j):
    # Alternate open rakes and closed returns. The only prints on the
    # sand are the real ones left by a creature moving out of a cell.
    def stroke(age, shapes):
        return shapes[at(age, ((-36, 0), (0, 1), (2, 0), (3, 2), (6, 3),
                               (8, 4), (9, 5), (11, 6), (12, 0)))]

    left = stroke(j - (19 if j >= 19 else 2),
                  (LEFT, L_UP, L_DOWN, L_PULL, L_TUCK, L_CLOSED, L_HALF))
    right = stroke(j - 10,
                   (RIGHT, R_UP, R_DOWN, R_PULL, R_TUCK, R_CLOSED, R_HALF))
    tail = at(j, ((0, "poise"), (5, "curl"), (11, "poise"), (14, "left"),
                  (19, "poise"), (23, "curl"), (29, "poise")))
    return dict(tail=tail, left=left, right=right)


def stretch(j):
    # Open the knees. The upper plates rise and the jaws reach down
    # while the ends of both claws and the middle feet remain planted.
    rear = -1 if 6 <= j < 25 else 0
    chin = int(10 <= j < 24)
    tail = at(j, ((0, "poise"), (4, "curl"), (8, "poise"), (12, "left"),
                  (14, "near"), (19, "left"), (23, "poise"), (28, "curl"),
                  (31, "poise")))
    legs = {}
    for side in (0, 1):
        if 3 <= j < 31:
            legs[side, 3] = KNEES[3][side][2 if 5 <= j <= 27 else 1]
        if 4 <= j < 30:
            legs[side, 0] = KNEES[0][side][1 if side == 0 or 7 <= j < 26 else 0]
    return dict(tail=tail, rear=rear, chin=chin, legs=legs, lids=15 <= j <= 17)


def shade(j):
    # Show the eye pair under the raised palms before they close.
    left = at(j, ((0, LEFT), (3, L_UP), (5, L_ROLL), (6, L_SIDE), (8, L_SHADE),
                  (11, L_BROW), (22, L_SHADE), (24, L_SIDE), (25, L_ROLL),
                  (27, L_UP), (29, LEFT)))
    right = at(j, ((0, RIGHT), (5, R_UP), (7, R_ROLL), (9, R_SIDE),
                   (10, R_SHADE), (12, R_BROW), (25, R_SHADE), (27, R_SIDE),
                   (28, R_ROLL), (30, R_UP), (32, RIGHT)))
    tail = at(j, ((0, "poise"), (9, "curl"), (13, "tight"), (22, "curl"), (27, "poise")))
    return dict(tail=tail, left=left, right=right, lids=12 <= j <= 14 or 21 <= j <= 22)


def listen(j):
    # Turn toward the weight-bearing palm. Rest it on the sand, lift
    # one edge, listen again and roll it off the ground.
    right = at(j, ((0, RIGHT), (4, R_DOWN), (6, EDGE), (8, FLAT), (10, PALM),
                   (16, FLAT), (18, PALM), (24, FLAT), (26, EDGE),
                   (28, R_DOWN), (30, RIGHT)))
    left = at(j, ((0, LEFT), (2, L_HALF), (4, L_CLOSED), (7, L_TUCK),
                  (26, L_CLOSED), (29, L_HALF), (32, LEFT)))
    tail = at(j, ((0, "poise"), (7, "curl"), (11, "tight"), (24, "curl"), (29, "poise")))
    return dict(tail=tail, chin=int(8 <= j <= 26), left=left, right=right,
                look=int(5 <= j <= 28), lids=12 <= j <= 15 or 19 <= j <= 23)


# Each pair opens at the knee before settling into a lower, wider arch.
# The two forefeet stay under the wrists to support the lifted plates.
BENT = (
    ((1, 8, "khhgk", "kr.krggk", ".k"), (11, 8, "....k", "krghk", "...k")),
    ((1, 9, ".kkk", "khhgrk", "k..krk"), (11, 9, "..kk", "..hhk", "krggk")),
    ((1, 11, ".kkk", "khhgk", "k..rk"), (10, 11, "...kk", "..khhk", "krrg.k")),
    ((1, 13, "khhgk", "k..rk", "k"), (10, 13, "..khhk", "..krk", "....kk")),
)
SPREAD = (
    ((2, 8, "krgk", "k.krggk"), (11, 9, "krggk")),
    ((1, 10, "kgrrrkk", "...krk"), (11, 10, "..rgk", "krgk")),
    ((2, 12, "kgrrk", "k..rk"), (10, 12, "..krgk", "krrk")),
    ((1, 14, "kgrrk", "k"), (10, 14, ".krgk", "kr..kk")),
)


def ripple(j):
    # Spread from the tail toward the face. Fold in the same order,
    # with the right knee a frame behind its partner on each pass.
    legs = {}
    for pair in range(4):
        for side in (0, 1):
            age = j - 6 - 3 * pair - side
            if 0 <= age < 14:
                pose = SPREAD if 3 <= age < 11 else BENT
                legs[side, pair] = pose[pair][side]
            elif pair < 3 and 2 + pair <= j < 29 + pair:
                legs[side, pair] = KNEES[pair][side][0]
    return dict(legs=legs, rear=-int(6 <= j < 28))


def uncoil(j):
    # Unhook to the left and let the stinger sag under its weight.
    # Fold the links back in before the heel returns under the root.
    tail = at(j, ((0, "poise"), (2, "curl"), (4, "poise"), (6, "left"),
                  (7, "near"), (8, "sweep"), (9, "lift"), (10, "reach"),
                  (11, "long"), (13, "slant"), (15, "flat"), (19, "sag"),
                  (22, "slant"), (23, "long"), (24, "reach"), (25, "lift"),
                  (26, "sweep"), (27, "near"), (28, "left"), (29, "poise"),
                  (30, "curl"), (33, "poise")))
    heel = at(j, ((0, LEGS[0][1]), (6, KNEES[0][1][1]), (8, KNEES[0][1][2]),
                  (27, KNEES[0][1][1]), (29, LEGS[0][1])))
    return dict(tail=tail, legs={(1, 0): heel})


def comb(j):
    # Extend the foot once. Hold it outside the wrist on both passes,
    # letting the claw move independently along its outer edge.
    toe = at(j, ((0, LEGS[3][1]), (3, KNEES[3][1][1]), (5, KNEES[3][1][2]),
                 (6, (11, 15, "kgrrk", "..kgk", "..krk", "...k")),
                 (7, (11, 15, "kgrrk", "..kgk", "..krk", "..kgk", "..krk", "...k")),
                 (8, FOOT), (23, (11, 15, "kgrrk", "..kgk", "..krk", "...k")),
                 (25, KNEES[3][1][2]), (27, KNEES[3][1][1]), (29, LEGS[3][1])))
    right = at(j, ((0, RIGHT), (3, R_HALF), (5, R_IN), (7, CATCH), (9, COMB),
                   (11, GRIP), (13, SLIDE), (15, GRIP), (17, COMB),
                   (19, GRIP), (20, SLIDE), (23, GRIP), (25, CATCH),
                   (27, R_IN), (30, R_HALF), (32, RIGHT)))
    return dict(legs={(1, 3): toe}, right=right)


def hollow(j):
    # Draw both hands inward and let the back settle into their shade.
    # The legs fold under the shell in sequence as the plates overlap.
    rear = at(j, ((0, 0), (6, 1), (10, 2), (24, 1), (28, 0)))
    tail = at(j, ((0, "poise"), (5, "left"), (8, "nest"), (14, "hood"),
                  (21, "nest"), (26, "left"), (31, "poise")))
    left, right = at(j, ((0, (LEFT, RIGHT)), (2, (L_DOWN, R_DOWN)),
                         (5, (L_PULL, R_PULL)), (7, (L_CLOSED, R_CLOSED)),
                         (12, (L_TUCK, R_TUCK)), (22, (L_CLOSED, R_CLOSED)),
                         (27, (L_HALF, R_HALF)), (31, (LEFT, RIGHT))))
    legs = {}
    for side in (0, 1):
        for pair in range(4):
            if 11 - pair <= j <= 22 + pair:
                legs[side, pair] = KNEES[pair][side][0]
    return dict(tail=tail, rear=rear, chin=int(8 <= j <= 26), left=left,
                right=right, legs=legs, lids=12 <= j <= 21)


ACTIONS = (polish, file_claw, sand_rake, stretch, shade, listen, ripple, uncoil, comb, hollow)


def draw(species, i, t, body=None):
    """Center one exposure. An explicit body is the first 16×24 stand cel."""
    j = round(t * 35)
    frame = Image.new("RGBA", (32, 32))
    cel = body if body is not None and j in (0, 35) else actor(**ACTIONS[i](j))
    frame.paste(cel, (8, 4))
    return frame
