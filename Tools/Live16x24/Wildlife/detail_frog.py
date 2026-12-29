"""Gin Frog of the Sodden. The raised eye rims, lids, vocal sac and each
set of toes are drawn separately in native 96-pixel frame coordinates.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw

INK, DEEP, REED, JADE = "#141827", "#173039", "#20534a", "#2f8460"
GREEN, MINT, LIME, LEMON = "#50b876", "#9be685", "#a4ca4d", "#ebef85"
BARK, RUSSET, HONEY, SHELL = "#773b32", "#ca6931", "#f4ac40", "#ffd969"
BUTTER, GLOW, IVORY = "#f9e099", "#fff4bf", "#fffdeb"
SILT, MUD, DUSK = "#c7a764", "#966447", "#503239"
TIDE, WATER, SPRAY = "#2e7293", "#59c9cf", "#befff3"
TAU = 2 * pi


def sat(x):
    return min(1, max(0, x))


def ease(t, a, b):
    q = sat((t - a) / (b - a))
    return q * q * (3 - 2 * q)


def hold(t, a, b, c, d):
    return ease(t, a, b) * ease(t, d, c)


def arc(t, a, b):
    q = sat((t - a) / (b - a))
    return 4 * q * (1 - q)


def lerp(a, b, k):
    return a + k * (b - a)


def point(x, y):
    return round(x), round(y)


class Brush:
    def __init__(self):
        self.image = Image.new("RGBA", (96, 96))
        self.d = ImageDraw.Draw(self.image)

    def dot(self, c, x, y):
        self.d.point(point(x, y), fill=c)

    def row(self, c, x, y, w):
        self.d.line([point(x, y), point(x + w - 1, y)], fill=c)

    def line(self, c, *coords, width=1):
        self.d.line([point(*v) for v in coords], fill=c, width=width)

    def fill(self, c, *coords):
        self.d.polygon([point(*v) for v in coords], fill=c)

    def oval(self, c, x, y, w, h):
        self.d.ellipse([point(x - w, y - h), point(x + w, y + h)], fill=c)

    def tube(self, c, r, *coords):
        # Round joints with no gaps at the inside knee.
        self.line(c, *coords, width=r * 2 + 1)
        for x, y in coords:
            self.oval(c, x, y, r, r)

    def tile(self, x, y, rows, colors):
        for j, line in enumerate(rows):
            for i, key in enumerate(line):
                if key != ".":
                    self.dot(colors[key], x + i, y + j)


# Gold and deep orange form a crescent around the dark iris.
EYE_RIM = (
    "....#####....",
    "...#mlbgg#...",
    "..#myLLlgg#..",
    ".#mlgggrrdr#.",
    ".#lggrrrrdd#.",
    "#lggrrrrddd#.",
    "#ggrrrrdddd#.",
    "#grrrrddddd#.",
    "#grrrdddddgd.",
    ".grrdddddgg..",
    ".grrdddrggg..",
    "..ggrrgggl...",
    "...ggglg.....",
)
IRIS = (
    "..#######..",
    ".#yYYYhhH#.",
    "#yYYhHhHHo#",
    "#YhhhhhHoo#",
    "#hHhHHHooo#",
    "#HooooooBo#",
    "#oBohoohBB#",
    ".#BohhhoB#.",
    "..#######..",
)
PIGMENTS = {
    "#": INK,
    "m": MINT,
    "l": LIME,
    "b": LEMON,
    "g": GREEN,
    "r": JADE,
    "d": REED,
    "y": IVORY,
    "Y": GLOW,
    "L": LEMON,
    "h": SHELL,
    "H": HONEY,
    "o": RUSSET,
    "B": BARK,
}


def eye(p, x, y, blink, look, rise):
    x, y = point(x, y)
    # Keep the upper contour of each eye visible through the blink.
    p.tile(x - 6, y - 7, EYE_RIM, PIGMENTS)
    p.tile(x - 5, y - 4, IRIS, PIGMENTS)
    px = x + round(look * 1.55)
    py = y - round(rise * 1.4)
    p.oval(INK, px, py, 2, 3)
    p.row(DEEP, px - 1, py - 2, 2)
    p.row(IVORY, px - 2, py - 2, 2)
    p.dot(IVORY, px - 2, py - 1)
    p.dot(SPRAY, px + 1, py + 1)
    p.dot(LEMON, x + 3, y - 2)
    if blink > 0.06:
        close = round(8 * blink)
        for j in range(close + 1):
            half = 3 if j == 0 or j >= 7 else 4 if j in (1, 6) else 5
            z = y - 4 + j
            p.row(
                [GREEN, JADE, GREEN, MINT, LIME, GREEN, JADE, REED, REED][j],
                x - half,
                z,
                half * 2 + 1,
            )
            p.row(REED, x + half - 1, z, 2)
        if close > 0:
            h = min(close, 6)
            p.line(
                INK,
                (x - 5, y - 5 + h),
                (x - 3, y - 4 + h),
                (x + 3, y - 4 + h),
                (x + 5, y - 5 + h),
            )
        if close > 4:
            p.row(MINT, x - 3, y - 2, 3)
            p.dot(GLOW, x - 2, y - 2)
        if close >= 7:
            p.line(REED, (x - 5, y - 1), (x - 3, y), (x + 3, y), (x + 5, y - 1))
            p.line(
                INK,
                (x - 5, y),
                (x - 3, y + 1),
                (x - 1, y + 2),
                (x + 2, y + 2),
                (x + 5, y),
            )
            p.row(INK, x - 2, y + 1, 6)
            p.row(JADE, x - 4, y + 3, 8)
            p.row(REED, x - 2, y + 4, 5)
            p.dot(MINT, x + 3, y - 1)


def face(p, x, y, lids, look, rise, gape=0):
    # x,y are the center of the mouth. The bridge passes under the eye rims.
    x, y = point(x, y)

    def poly(c, *xy):
        p.fill(c, *[(x + a, y + b) for a, b in xy])

    poly(
        INK,
        (-19, -1),
        (-19, -6),
        (-17, -10),
        (-16, -14),
        (-12, -17),
        (-6, -17),
        (-3, -15),
        (3, -15),
        (6, -17),
        (12, -17),
        (16, -14),
        (17, -10),
        (19, -5),
        (19, -1),
        (16, 3),
        (10, 5),
        (-10, 5),
        (-16, 3),
    )
    poly(
        REED,
        (-18, -2),
        (-17, -8),
        (-15, -12),
        (-10, -15),
        (-5, -13),
        (4, -13),
        (12, -15),
        (16, -10),
        (18, -4),
        (16, 1),
        (12, 3),
        (-12, 3),
    )
    poly(
        JADE,
        (-17, -2),
        (-14, -11),
        (-7, -14),
        (5, -14),
        (14, -11),
        (16, -3),
        (9, -1),
        (-11, 1),
    )
    poly(
        GREEN,
        (-16, -4),
        (-11, -13),
        (-4, -13),
        (5, -13),
        (13, -10),
        (13, -6),
        (9, -3),
        (-9, -1),
    )
    poly(LIME, (-9, -6), (-5, -11), (-2, -13), (3, -12), (8, -7), (4, -4), (-6, -3))
    poly(MINT, (-5, -10), (-3, -13), (2, -13), (4, -11), (0, -11), (-3, -9))
    p.row(LEMON, x - 3, y - 12, 3)
    # Large blotches along the jaw and the dark stripe under each eye.
    for j, s in enumerate((-1, 1)):
        u = x + 9 * s
        p.oval(INK, u, y - 10, 7, 8)
        p.oval(JADE, u, y - 10, 6, 7)
        p.line(
            DEEP, (x + s * 10, y - 6), (x + s * 14, y - 6), (x + s * 16, y - 3), width=3
        )
        p.line(
            REED, (x + s * 12, y - 7), (x + s * 17, y - 7), (x + s * 17, y - 4), width=2
        )
        p.dot(SHELL, x + s * 17, y - 6)
        p.dot(RUSSET, x + s * 16, y - 7)
        eye(p, u, y - 10, lids[j], look, rise)
        p.line(
            JADE, (x + s * 13, y - 3), (x + s * 7, y - 4), (x + s * 4, y - 5), width=2
        )
        p.line(MINT, (x + s * 11, y - 3), (x + s * 8, y - 3), (x + s * 6, y - 4))
        p.dot(LEMON, x + s * 14, y - 5)
    # Muzzle and nostrils.
    poly(LIME, (-8, -3), (-5, -7), (0, -8), (5, -6), (7, -3), (3, -2), (-5, -1))
    p.row(LEMON, x - 3, y - 7, 4)
    p.row(MINT, x - 1, y - 8, 3)
    p.row(GLOW, x - 3, y - 6, 2)
    p.dot(LEMON, x + 3, y - 9)
    for s in (-1, 1):
        p.line(REED, (x + 3 * s, y - 5), (x + 4 * s, y - 4))
        p.dot(INK, x + 3 * s, y - 4)
        p.dot(LEMON, x + 4 * s, y - 6)
        p.dot(JADE, x + 5 * s, y - 2)
        p.dot(GREEN, x + 2 * s, y - 2)
    # The broken line at the corners continues beneath the round, pale jaw.
    offset = round(gape * 4)
    poly(
        INK,
        (-17, -2),
        (-12, -1),
        (-7, -1),
        (-4, 0),
        (4, 0),
        (7, -1),
        (13, -1),
        (17, -2),
        (14, 2),
        (7, 3 + offset),
        (-6, 3 + offset),
        (-13, 2),
    )
    if offset:
        p.oval("#772843", x, y + 2, 7, offset // 2)
        p.row("#ef8e7c", x - 4, y + offset, 9)
    poly(
        SILT,
        (-15, 0),
        (-10, 1),
        (-6, 2 + offset),
        (5, 2 + offset),
        (11, 1),
        (14, 0),
        (12, 3),
        (6, 4 + offset),
        (-5, 4 + offset),
        (-12, 3),
    )
    p.line(
        GLOW,
        (x - 12, y + 1),
        (x - 4, y + 2 + offset),
        (x + 5, y + 2 + offset),
        (x + 10, y + 1),
    )
    p.dot(IVORY, x - 7, y + 2 + offset)
    p.dot(HONEY, x + 15, y)
    p.dot(HONEY, x - 15, y)


def abdomen(p, x, y, upper, lift, breath):
    # Taper from the shoulder to the weight-bearing part of the belly.
    cy = round(y + 68 + min(2, lift * 0.32))
    h = round(9 + breath * 0.7 - lift * 0.42)
    x = round(x + 47)
    p.oval(INK, x, cy, 16, h + 1)
    p.oval(REED, x, cy, 15, h)
    p.oval(MUD, x, cy, 13, h)
    p.oval(SILT, x, cy - 1, 12, h - 1)
    p.oval(BUTTER, x, cy - 2, 11, max(3, h - 2))
    p.oval(GLOW, x - 2, cy - 2, 8, max(2, h - 3))
    p.row(IVORY, x - 6, cy, 5)
    p.row(IVORY, x - 5, cy + 1, 4)
    p.dot(GLOW, x + 5, cy + 3)
    p.dot(SILT, x + 7, cy + 4)
    p.row(MUD, x + 4, cy + h - 1, 3)
    p.dot(SILT, x - 8, cy + 3)
    p.row(LEMON, x - 10, cy + 1, 2)
    p.row(BUTTER, x - 2, cy + h - 2, 3)
    # Green collar unites a tilted upper trunk with the pale throat.
    p.fill(
        JADE,
        (x - 15, cy),
        (upper - 14, cy - 11),
        (upper + 14, cy - 11),
        (x + 15, cy),
        (x + 11, cy + 1),
        (x + 7, cy - 4),
        (x - 9, cy - 4),
        (x - 11, cy + 1),
    )


def toes(p, x, y, sign, spread=1, rear=False):
    # Toe tips flare and catch a warm strip of light.
    s = sign
    for j in (2, 1, 0):
        dx = ((j * 3 - 3) if not rear else j * 2) * spread
        u = x + s * dx
        v = y + ([3, 4, 3] if not rear else [2, 1, -1])[j]
        p.tube(INK, 1, (x, y - 1), (u, v))
        p.line(RUSSET, (x, y - 1), (u, v))
        p.row(HONEY, u - 1, v - 1, 2)
        p.dot(SHELL, u - 1, v - 1)
        p.dot(RUSSET, u, v)


def haunch(p, x, y, s, air, leg, push, tuck):
    # Hips draw up just before touchdown. At the top the stifle unfolds
    # and the heel whips behind, beneath the forward hands.
    thigh = (x + 11 * s, y + 67)
    knee = (
        x + (18 + 2 * leg + 3 * air + s * 0.5 * air) * s,
        y + 65 + air * 4 + push * 2 - tuck * 4,
    )
    ankle = (
        x + (14 + 3 * leg - 4 * air + push) * s,
        y + 72 + air * 9 + 5 * push - tuck * 6,
    )
    toe = (
        x + (17 + 4 * leg + 7 * air) * s,
        y + 74 + air * 3 + 12 * push - tuck * 7 + s * 2 * air,
    )
    if air:
        heel = point(
            lerp(ankle[0], toe[0], 0.6), lerp(ankle[1], toe[1], 0.6) + 1.5 * air
        )
        p.tube(INK, 3, ankle, heel)
        p.tube(INK, 2, heel, toe)
        p.tube(REED, 2, ankle, heel)
        p.tube(JADE, 1, heel, toe)
        p.line(
            GREEN,
            (ankle[0], ankle[1] - 1),
            (heel[0], heel[1] - 1),
            (toe[0], toe[1] - 1),
        )
        p.dot(MINT, heel[0] - s, heel[1])
        p.dot(LEMON, toe[0] - s, toe[1] - 1)
    p.tube(INK, 4, knee, ankle)
    p.tube(REED, 3, knee, ankle)
    if not air:
        p.tube(JADE, 2, ankle, toe)
    else:
        p.line(JADE, (knee[0] - s, knee[1] + 2), (ankle[0], ankle[1] - 2), width=2)
        p.dot(LIME, ankle[0] + 2 * s, ankle[1] - 4)
    p.tube(INK, 5, thigh, knee)
    p.tube(JADE, 4, thigh, knee)
    u, v = knee
    p.oval(GREEN, u - 1, v - 2, 3, 2)
    p.row(LIME, u - 2, v - 3, 3)
    p.dot(GLOW, u - 2, v - 3)
    p.row(REED, u - 1, v + 1, 3)
    p.dot(LEMON, u + 2, v)
    p.dot(REED, u + 3, v - 1)
    p.dot(INK, u + 4 * s, v + 1)
    if air:
        p.line(DEEP, (u + 2 * s, v + 2), (u - s, v + 4), (ankle[0] - s, ankle[1]))
    else:
        p.line(INK, (u + 2 * s, v + 2), (u, v + 5), ankle)
    p.oval(GREEN, *ankle, 2, 2)
    p.dot(LIME, ankle[0] - 1, ankle[1] - 1)
    toes(p, *toe, s, 0.7 + 0.52 * air, True)


def arm(p, s, shoulder, elbow, wrist, up):
    # A cupped hand sweeps the eye during washing. Other gestures pivot
    # at the shoulder without moving an ordinary planted toe.
    a, b = shoulder
    u, v = elbow
    w, h = wrist
    p.tube(INK, 3, shoulder, elbow, wrist)
    p.tube(REED, 2, shoulder, elbow, wrist)
    p.tube(JADE, 2, (a, b - 1), (u, v - 1), (w, h - 1))
    p.line(GREEN, (a, b - 1), (u - 1, v - 1), (w - 1, h - 1), width=2)
    p.row(MINT, u - 2, v - 1, 3)
    p.row(LIME, w - 1, h - 2, 2)
    p.dot(SHELL, a + s, b + 1)
    p.dot(BUTTER, u + 1, v + 1)
    p.dot(LEMON, w + 1, h)
    if up < 0.13:
        toes(p, w, h, s)
        return
    p.oval(REED, w, h, 3, 2)
    p.row(GREEN, w - 1, h, 3)
    for i in (-1, 0, 1):
        tx = w + i * 3 - s * 2 * up
        ty = h + lerp(4, -4, up) + abs(i)
        p.tube(INK, 1, (w + i, h), (tx, ty))
        p.line(RUSSET, (w + i, h), (tx, ty))
        p.row(SHELL, tx - 1, ty, 2)
        p.dot(BUTTER, tx - 1, ty - 1)


def shadow(p, x, height):
    a = round(68 - 45 * height)
    p.oval((12, 15, 24, a), x, 78, round(23 - 5 * height), 4)
    p.oval((14, 20, 25, a), x, 78, round(20 - 5 * height), 3)
    p.oval((14, 19, 26, a + 35), x, 78, round(15 - 4 * height), 2)


def gnat(p, x, y, t, small=False):
    # Two pale pairs of wings change exposure on alternate beats.
    beat = 1 if int(t * 35) % 2 else -1
    p.oval(INK, x, y, 2, 1)
    p.dot(HONEY, x - 1, y)
    if not small:
        p.row(BARK, x - 2, y + 1, 3)
        p.line(INK, (x + 1, y + 1), (x + 2, y + 2))
        p.line(INK, (x - 1, y + 1), (x - 2, y + 2))
    span = 2 if small else 3
    for s in (-1, 1):
        a = x + span * s
        b = y - 1 + (1 if small else 2) * beat
        p.line(REED, (a + s, b + 1), (x + s, y))
        p.line(MINT if small else SPRAY, (x + s, y - 1), (a, b))
        p.dot(IVORY, a, b)


def bead(p, x, y, size=3, stretch=0):
    p.oval(TIDE, x, y, size, size + stretch)
    p.oval(WATER, x, y - 1, size - 1, max(1, size + stretch - 2))
    p.dot(SPRAY, x + 1, y + size + stretch - 1)
    p.row(IVORY, x - 1, y - 1 - stretch, 2)
    p.dot(SPRAY, x - 1, y - stretch)


def spatter(p, t, a, b, x, y, w, h, amount=8, mud=False):
    for i in range(amount):
        q = (t - a) / (b - a) - 0.022 * i
        if not 0 < q < 0.8:
            continue
        u = q / 0.8
        px = x + w * u * (0.32 + 0.68 * ((i * 3) % 7) / 6) * (-1 if i % 2 == 0 else 1)
        py = y - h * arc(u, 0, 1) * (0.46 + 0.54 * ((i * 5) % 8) / 7)
        if u < 0.7:
            p.dot(REED if mud else TIDE, px, py + 1)
        if u < 0.5:
            p.dot(MINT if mud else WATER, px + 1, py)
        p.dot(LIME if mud else SPRAY, px, py)


def tongue(p, x, y, u, v, bow):
    # A fast tip, a trailing bend and a heavy root against the jaw.
    vertices = []
    for j in range(17):
        a = j / 16
        vertices.append((lerp(x, u, a), lerp(y, v, a) + bow * 4 * a * (1 - a)))
    p.tube("#531e38", 2, *vertices)
    p.tube("#ce4554", 1, *vertices)
    p.line("#fa8170", *[(a - 1, b - 1) for a, b in vertices])
    p.line("#ffc18a", *[(a - 1, b - 1) for a, b in vertices[2:6]])
    p.oval("#75203b", u, v, 3, 2)
    p.oval("#f56d66", u, v - 1, 2, 1)
    p.row("#ffd5a0", u - 1, v - 2, 2)
    p.oval("#a42b42", x, y, 4, 1)
    p.row("#f87972", x - 2, y - 1, 5)


def froglet(p, x, y, closed=False, jump=0, squash=0):
    x, y = point(x, y)
    body_y = y + round(squash * 2)
    p.oval(INK, x, body_y, 6, 4)
    p.oval(GREEN, x, body_y, 5, 3)
    p.oval(LIME, x - 1, body_y - 1, 4, 2)
    p.row(MINT, x - 2, body_y - 2, 4)
    for s in (-1, 1):
        p.oval(INK, x + s * 3, body_y - 3, 2, 2)
        if closed:
            p.row(GREEN, x + s * 3 - 1, body_y - 4, 3)
            p.dot(MINT, x + s * 3, body_y - 5)
        else:
            p.oval(HONEY, x + s * 3, body_y - 3, 1, 1)
            p.dot(INK, x + s * 3, body_y - 3)
            p.dot(IVORY, x + s * 3 - 1, body_y - 4)
        knee = (x + 6 * s, y + 2 - 3 * jump)
        foot = (x + s * (5 + 3 * jump), y + 4 + 2 * jump)
        p.tube(INK, 1, (x + 4 * s, body_y + 1), knee, foot)
        p.line(JADE, (x + 4 * s, body_y + 1), knee, foot)
        p.dot(SHELL, *foot)
        p.dot(HONEY, x + s * 2, y + 4)
    p.row(INK, x - 3, body_y, 7)
    p.row(GLOW, x - 3, body_y + 1, 7)
    p.row(BUTTER, x - 2, body_y + 2, 5)
    p.row(SILT, x - 1, body_y + 3, 3)


def throat(p, x, top, swell):
    # The sac hangs from the lower lip. Curved, translucent bands flatten
    # across its middle, then turn tightly beneath the fold.
    w = round(6 + 12 * swell)
    h = round(2 + 12 * swell)
    x, y = point(x, top + h)
    p.oval(INK, x, y, w, h)
    p.oval(BARK, x, y, w - 1, h - 1)
    p.oval(RUSSET, x, y - 1, w - 2, h - 2)
    p.oval(HONEY, x, y - 2, w - 3, max(1, h - 3))
    if h < 5:
        return
    p.oval(SHELL, x - 1, y - 2, w - 5, h - 4)
    p.oval(BUTTER, x - 2, y - 3, w - 7, max(1, h - 6))
    if h >= 8:
        p.oval(GLOW, x - 4, y - 4, w // 3, h // 3)
        p.line(
            IVORY,
            (x - w + 5, y - 3),
            (x - w + 7, y - 5),
            (x - w + 9, y - 6),
            (x - w + 11, y - 6),
        )
        p.row(IVORY, x - w + 6, y - 4, 2)
        p.dot(GLOW, x - w + 4, y)
        p.line(HONEY, (x + 6, y - h + 3), (x + w - 6, y - 4), (x + w - 5, y + 1))
        p.row(GLOW, x + w - 5, y - 3, 2)
        p.row(SHELL, x - 2, y + h - 3, 5)
        p.dot(BUTTER, x + 5, y + h - 4)
        p.dot(GLOW, x + 3, y + 2)
        p.dot(SHELL, x - w + 5, y + 5)
        p.line(SILT, (x - 8, y + h - 4), (x - 5, y + h - 3), (x - 3, y + h - 2))


def leech(p, x, y, t, angle, length):
    # The free end twists over the attached end, then curls in flight.
    out = []
    for j in range(9):
        dx = -1.55 * j * length
        dy = length * (-sin(j * pi / 8) * (3 + 2.4 * sin(48 * t)) - j * 0.22)
        out.append(
            (
                x + dx * cos(angle) - dy * sin(angle),
                y + dy * cos(angle) + dx * sin(angle),
            )
        )
    p.tube("#200f2b", 2, *out)
    p.tube("#852348", 1, *out)
    p.line("#d35060", *[(a, b - 1) for a, b in out])
    for a, b in out[1::2]:
        p.dot("#4c1940", a, b + 1)
    p.oval("#3f1737", x, y, 2, 2)
    p.dot("#f9897a", x - 1, y - 1)


def draw(index, t):
    """Return one complete 96x96 frame. Both ends share a held rest."""
    if not 0 <= index < 10:
        raise IndexError(index)
    p = Brush()
    x = 47
    body = y = 0
    lean = rise = gaze = look = 0
    push = air = tuck = limbs = 0
    wipe = [0.0, 0.0]
    hands = [(0.0, 0.0), (0.0, 0.0)]
    lids = [0.0, 0.0]
    gape = 0
    breath = hold(t, 0, 0.12, 0.86, 1) * sin(TAU * 2 * t)
    behind = []
    front = []
    if index == 0:  # Gnat catch
        watch = hold(t, 0.03, 0.32, 0.61, 0.8)
        reach = hold(t, 0.38, 0.46, 0.49, 0.61)
        swallow = arc(t, 0.60, 0.84)
        lean = -5 * watch + reach
        rise = -3 * watch - 5 * reach + 2 * swallow
        gaze = watch
        look = -watch
        lids = [hold(t, 0.61, 0.65, 0.721, 0.8)] * 2
        gape = hold(t, 0.36, 0.426, 0.596, 0.645)
        breath += 2 * swallow
    elif index == 1:  # Brood scramble
        out = hold(t, 0.14, 0.39, 0.66, 0.91)
        lean = 5 * out
        rise = 3 * out - 4 * arc(t, 0.66, 0.875) + arc(t, 0.86, 0.96)
        lids = [hold(t, 0.85, 0.89, 0.92, 0.96)] * 2
        a = hold(t, 0.035, 0.13, 0.9, 0.975)
        look = out
        gaze = a - 2 * out
        # The froglet clears the parent in two jumps and makes a smaller
        # unsuccessful hop while still on the ground beside it.
        if a > 0:
            h = arc(t, 0.14, 0.39) + arc(t, 0.66, 0.91)
            hop = arc(t, 0.44, 0.59)
            u = 50 + 30 * out
            v = 51 + 37 * out - 12 * a - 28 * h - 10 * hop
            crumple = arc(t, 0.37, 0.47) + arc(t, 0.57, 0.65)
            (front if 0.2 < t < 0.85 else behind).append(
                (u, v, False, h + 0.6 * hop, crumple)
            )
    elif index == 2:  # Throat drums
        air_in = hold(t, 0.02, 0.25, 0.66, 0.96)
        swell = air_in * (0.78 + 0.22 * cos(t * TAU * 4))
        rise = -7 * air_in - 2 * swell
        lids = [hold(t, 0.52, 0.569, 0.7, 0.79)] * 2
        limbs = air_in
        gaze = 0.6 * air_in
        hands = [(-3 * air_in, 0), (3 * air_in, 0)]
    elif index == 3:  # Wash both eyes, with a separate wrist and elbow arc.
        for j, (s, a) in enumerate(((-1, 0.01), (1, 0.45))):
            q = hold(t, a, a + 0.16, a + 0.27, a + 0.48)
            stroke = ease(t, a + 0.145, a + 0.325)
            wipe[j] = q
            lids[j] = hold(t, a + 0.075, a + 0.14, a + 0.3, a + 0.39)
            lean += 3 * s * q
            rise += 3 * q
            hands[j] = (s * (4 - 10 * stroke) * q, -22 * q)
            look += s * q
        gaze = sum(wipe) * 0.5
    elif index == 4:  # Jump
        push = arc(t, 0.25, 0.475)
        air = arc(t, 0.25, 0.65)
        tuck = arc(t, 0.415, 0.64)
        crouch = hold(t, 0.04, 0.17, 0.23, 0.31) + hold(t, 0.6, 0.68, 0.72, 0.91)
        y = -round(24 * air)
        rise = 6 * crouch - 5 * air
        limbs = 1.35 * crouch + air
        lids = [hold(t, 0.10, 0.17, 0.21, 0.27) + hold(t, 0.62, 0.67, 0.715, 0.8)] * 2
        hands = [
            (s * (15 * air + 4 * crouch), -16 * air - 6 * tuck + 2 * push + s * 2 * air)
            for s in (-1, 1)
        ]
        gaze = push - tuck
    elif index == 5:  # Sleepy pile
        sleep = hold(t, 0.16, 0.38, 0.7, 0.87)
        rise = 6 * sleep + sleep * sin(19 * t)
        body = 2 * sleep
        lids = [hold(t, 0.21, 0.35, 0.7, 0.81)] * 2
        for j in range(3):
            q = hold(
                t, j * 0.09 + 0.013, j * 0.09 + 0.17, 0.8 - j * 0.08, 0.98 - j * 0.08
            )
            if q:
                u = 47 + (j - 1) * 12
                v = (
                    48
                    + rise
                    - q * (8 - 2 * (j == 1))
                    - 2 * arc(q, 0, 1)
                    + 0.65 * sin(j + 20 * t)
                )
                behind.append((u, v, sleep > 0.7))
    elif index == 6:  # Leech
        creep = hold(t, 0.05, 0.30, 0.42, 0.66)
        kick = hold(t, 0.42, 0.48, 0.56, 0.76)
        lean = 7 * kick - 3 * creep
        rise = -5 * kick + 2 * creep
        look = -creep
        gaze = -creep
        lids = [hold(t, 0.44, 0.49, 0.566, 0.64)] * 2
        hands[0] = (-9 * kick, -14 * kick)
        limbs = 0.8 * kick
    elif index == 7:  # Midges
        shake = hold(t, 0.39, 0.46, 0.67, 0.78)
        lean = 6 * shake * sin(t * 64)
        rise = -3 * shake
        lids = [hold(t, 0.41, 0.45, 0.68, 0.76)] * 2
        gaze = hold(t, 0.07, 0.29, 0.55, 0.86)
        look = gaze * sin(18 * t)
    elif index == 8:  # Dew
        tip = hold(t, 0.1, 0.29, 0.66, 0.85)
        lick = hold(t, 0.463, 0.554, 0.598, 0.724)
        lean = 4 * tip
        rise = 4 * arc(t, 0.28, 0.46) - 2 * tip
        lids[1] = hold(t, 0.295, 0.333, 0.438, 0.49)
        look = tip
        gaze = tip
        gape = hold(t, 0.45, 0.52, 0.695, 0.76)
    else:  # Two careful steps across, a wink, and a skitter back.
        across = hold(t, 0.09, 0.35, 0.56, 0.88)
        run = hold(t, 0.01, 0.09, 0.32, 0.42) - hold(t, 0.48, 0.56, 0.87, 0.98)
        step = sin(4 * TAU * t) * run
        x -= round(15 * across)
        lean = -5 * run
        rise = -3 * abs(step)
        look = -run
        hands = [(5 * step, -7 * max(0, step)), (-5 * step, -7 * max(0, -step))]
        lids[0] = hold(t, 0.37, 0.43, 0.485, 0.56)
    x, y = point(x, y)
    hx, hy = point(x + lean, 60 + y + rise)
    shadow(p, x, air)
    for args in behind:
        froglet(p, *args)
    for s in (-1, 1):
        haunch(p, x, y, s, air, limbs, push, tuck)
    abdomen(p, x - 47, y + round(body), hx, rise, breath)
    limbs_geometry = []
    for j, s in enumerate((-1, 1)):
        shoulder = point(x + lean * 0.6 + s * 12, y + 64 + 0.5 * rise)
        elbow = point(
            x + s * (15 + 8 * wipe[j] + 4 * air + 2 * limbs),
            y + 69 + rise * 0.23 + hands[j][1] * 0.22,
        )
        wrist = point(x + 12 * s + hands[j][0], y + 76 + hands[j][1])
        args = (s, shoulder, elbow, wrist, wipe[j])
        if wipe[j] > 0.12:
            limbs_geometry.append(args)
        else:
            arm(p, *args)
    face(p, hx, hy, lids, look, gaze, gape)
    for args in limbs_geometry:
        arm(p, *args)
    for args in front:
        froglet(p, *args)

    if index == 0:
        emergence = hold(t, 0.015, 0.19, 0.595, 0.62)
        u = 7 + 20 * ease(t, 0.02, 0.44) + 2 * sin(19 * t)
        v = 40 - 17 * ease(t, 0.04, 0.446) + sin(27 * t) * 4
        if reach:
            u = lerp(hx, u, reach)
            v = lerp(hy + 2, v, reach)
            tongue(p, hx, hy + 2, u, v, 3 + 4 * (1 - reach))
        if emergence:
            gnat(p, u, v, t)
        if swallow:
            p.oval(SILT, hx, hy + 5 + swallow * 4, 6 * swallow, 3 * swallow)
            p.oval(GLOW, hx - 1, hy + 4 + swallow * 4, 5 * swallow, 2 * swallow)
    elif index == 2 and swell > 0.06:
        throat(p, hx, hy + 2, swell)
    elif index == 3:
        for s, a in [(-1, 0.22), (1, 0.665)]:
            spatter(p, t, a, a + 0.29, x + 8 * s, 52, 13, 6, 3)
    elif index == 4:
        spatter(p, t, 0.64, 0.964, x, 79, 39, 15, 10)
    elif index == 6:
        # Uncurl from shallow water, catch the forefoot, then tumble free.
        wakes = arc(t, 0.015, 0.36) + arc(t, 0.638, 0.925)
        if wakes:
            p.row(TIDE, 12 - round(wakes * 9), 78, round(wakes * 18) + 1)
            p.row(SPRAY, 10 - round(wakes * 6), 77, round(wakes * 5) + 1)
        if 0.03 < t < 0.71:
            z = sat((t - 0.46) / 0.23)
            departure = ease(t, 0.51, 0.69)
            length = hold(t, 0.045, 0.222, 0.60, 0.71)
            u = lerp(lerp(9, 34, creep) - 9 * kick, 11, departure)
            v = 76 - 14 * kick * (1 - departure) - 22 * arc(t, 0.45, 0.695)
            leech(p, u, v, t, pi * 1.85 * z, length)
        spatter(p, t, 0.49, 0.82, x - 17, 65, 17, 13, 5)
        spatter(p, t, 0.675, 0.925, 11, 78, 9, 6, 6)
    elif index == 7:
        for j in range(5):
            z = sat((t - j * 0.034) / 0.83)
            if 0 < z < 1:
                u = 47 + (15 + 25 * (1 - arc(z, 0, 1))) * sin(j * 2 + z * 13)
                v = 11 + 27 * arc(z, 0, 1) + 8 * sin(j + z * 17)
                gnat(p, u, v, t + 0.06 * j, True)
        spatter(p, t, 0.51, 0.875, 47, 50, 33, 21)
    elif index == 8:
        if 0.015 < t < 0.728:
            if t < 0.335:
                z = sat(t / 0.335)
                u, v = 61, 6 + 36 * z * z
                bead(p, u, v, 3, 2)
            else:
                z = sat((t - 0.335) / 0.394)
                u, v = 61 + 21 * z, 42 + 27 * z - 25 * arc(z, 0, 1)
                if t >= 0.55:
                    u = lerp(hx, 73, lick)
                    v = lerp(hy + 2, 33, lick)
                if lick:
                    tongue(
                        p,
                        hx,
                        hy + 2,
                        lerp(hx, u, min(1, lick * 1.25)),
                        lerp(hy + 2, v, min(1, lick * 1.25)),
                        2,
                    )
                if t < 0.71:
                    bead(p, u, v, 3)
        spatter(p, t, 0.33, 0.56, 61, 43, 18, 8, 5)
    elif index == 9:
        spatter(p, t, 0.22, 0.46, x + 14, 78, 10, 6, 4, True)
        spatter(p, t, 0.76, 0.965, x - 14, 78, 10, 6, 4, True)
    return p.image
