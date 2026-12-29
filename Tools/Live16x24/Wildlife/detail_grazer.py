"""The Reedback at 48 pixels per tile. All marks are native to the 96px frame.
The hip, shoulder and jaw pivots carry the individual accents of the coat.
Legs contact the ground independently of the pitch of the back.
"""

from math import cos, hypot, pi, sin

from PIL import Image, ImageDraw

# The thin outer seam is common to the animal, reeds and visitors.
INK = "#211727"
RIM = "#40202a"
DEEP = "#622936"
RUSSET = "#90382d"
BROWN = "#b9512a"
GINGER = "#d97532"
HONEY = "#f69c42"
GOLD = "#ffc65a"
OAT = "#ffe189"
IVORY = "#fff1b2"
PINK = "#eb8056"
MOSS = "#43462c"
REED = "#738739"
LEAF = "#a9ba49"
LEMON = "#d6df6b"
HOOF = "#493246"
BRASS = "#a45f46"


def ease(t, a, b):
    f = max(0, min(1, (t - a) / (b - a)))
    return f * f * (3 - 2 * f)


def arc(t, a, b):
    f = max(0, min(1, (t - a) / (b - a)))
    return 4 * f * (1 - f)


def mix(a, b, k):
    return a + (b - a) * k


def blend(a, b, k):
    return mix(a[0], b[0], k), mix(a[1], b[1], k)


def rounded(p):
    return round(p[0]), round(p[1])


class Marks:
    """A local coordinate system for one rigid group of pixel clusters."""

    def __init__(self, pen, xy=(0, 0), angle=0, flip=False):
        self.pen = pen
        self.x, self.y = rounded(xy)
        self.c = cos(angle)
        self.s = sin(angle)
        self.m = -1 if flip else 1

    def at(self, x, y):
        return self.x + round(x * self.c * self.m - y * self.s), self.y + round(
            x * self.s * self.m + y * self.c
        )

    def dot(self, c, x, y):
        self.pen.point(self.at(x, y), fill=c)

    def line(self, c, *points, width=1):
        self.pen.line([self.at(*p) for p in points], fill=c, width=width)

    def shape(self, c, *points):
        self.pen.polygon([self.at(*p) for p in points], fill=c)

    def patch(self, c, x, y, w, h):
        if w == 1 or h == 1:
            self.line(c, (x, y), (x + w - 1, y + h - 1))
        else:
            self.shape(
                c, (x, y), (x + w - 1, y), (x + w - 1, y + h - 1), (x, y + h - 1)
            )

    def hinge(self, x, y, angle=0):
        return Marks(self.pen, self.at(x, y), angle)


def ear(base, far):
    # The far ear is slim and rises above the blaze.
    if far:
        base.shape(
            INK,
            (-2, 2),
            (-3, -4),
            (-1, -8),
            (3, -11),
            (4, -11),
            (4, -6),
            (2, -1),
            (0, 2),
        )
        base.shape(BROWN, (-1, 1), (-2, -4), (0, -8), (3, -10), (2, -5), (1, -1))
        base.line(GOLD, (-1, -6), (1, -8), (3, -9))
        base.line(DEEP, (1, -6), (0, -4), (0, -1))
        return
    base.shape(
        INK,
        (0, 3),
        (-4, 1),
        (-6, -2),
        (-7, -7),
        (-7, -10),
        (-4, -10),
        (1, -7),
        (3, -3),
        (3, 0),
    )
    base.shape(
        GINGER, (0, 2), (-3, 0), (-5, -2), (-6, -9), (-4, -9), (0, -6), (2, -3), (2, -1)
    )
    base.line(OAT, (-6, -9), (-4, -8), (-1, -7), (1, -5))
    base.shape(DEEP, (-1, 0), (-4, -3), (-5, -7), (-3, -6), (0, -4), (1, -2))
    base.line(PINK, (-4, -6), (-2, -5), (0, -2))
    base.line(RUSSET, (-4, -2), (-1, 1))
    base.line(HONEY, (-2, -1), (-1, 0))


def face(p, eyes, ears, open_mouth, gaze):
    # Broad bridge, light poll, mutton-chop cheeks and a dark velvet nose.
    ear(p.hinge(5, -6, p.s * 0.3 + ears * 0.45), True)
    p.shape(
        INK,
        (-9, -4),
        (-7, -7),
        (-2, -10),
        (1, -10),
        (1, -12),
        (6, -10),
        (9, -6),
        (10, -2),
        (12, 1),
        (13, 5),
        (11, 9),
        (5, 12),
        (-3, 12),
        (-9, 7),
        (-8, 3),
        (-11, 4),
        (-9, 0),
    )
    p.shape(
        RUSSET,
        (-8, -3),
        (-5, -7),
        (1, -9),
        (5, -9),
        (8, -6),
        (10, 2),
        (10, 8),
        (3, 11),
        (-3, 10),
        (-8, 7),
        (-7, 1),
        (-9, 2),
    )
    p.shape(
        GINGER,
        (-7, -2),
        (-4, -6),
        (1, -9),
        (6, -8),
        (8, -5),
        (9, -1),
        (5, 3),
        (2, 5),
        (-3, 6),
        (-5, 8),
        (-5, 4),
        (-7, 5),
    )
    p.shape(BROWN, (-6, -3), (-3, -3), (-2, 1), (-3, 3), (-5, 2), (-7, 4))
    p.shape(
        HONEY,
        (-4, -5),
        (-2, -7),
        (2, -9),
        (6, -7),
        (7, -4),
        (5, -3),
        (0, 0),
        (-3, 3),
        (-2, -2),
    )
    p.shape(
        GOLD, (-3, -6), (0, -8), (2, -10), (5, -9), (7, -7), (4, -5), (1, -5), (0, -3)
    )
    p.shape(OAT, (0, -7), (2, -9), (5, -8), (6, -6), (3, -5))
    p.line(IVORY, (2, -8), (4, -8))
    p.shape(RUSSET, (7, -5), (8, -3), (10, 0), (10, 4), (5, 4), (6, 0))
    p.line(GOLD, (7, -5), (8, -3), (9, 1))
    p.line(HONEY, (-3, 3), (-2, 2))
    p.dot(GOLD, -4, 4)
    p.line(IVORY, (0, -5), (1, -6), (3, -6))
    p.dot(OAT, 6, -6)
    # Grey-black lid hides the glint of the amber iris as it closes.
    if eyes > 0.74:
        p.line(RUSSET, (0, -2), (3, -1), (5, -2))
        p.line(INK, (0, -1), (2, 0), (4, 0), (6, -2))
        p.line(GOLD, (1, 1), (3, 1))
    else:
        top = -4 + round(3 * eyes)
        p.shape(
            INK,
            (-1, top + 2),
            (1, top),
            (4, top),
            (6, top + 2),
            (6, 0),
            (4, 2),
            (1, 2),
            (-1, 0),
        )
        p.line(RIM, (-1, top + 1), (0, top), (3, top), (5, top + 1))
        p.line(IVORY, (1, 3), (4, 3))
        p.line(HONEY, (5, 2), (6, 1))
        p.line(BRASS, (1, 1), (4, 1))
        p.line(GOLD, (2, 1), (3, 1))
        hx = round(3 + gaze)
        p.patch(INK, hx - 1, top + 1, 3, 3)
        p.dot(IVORY, 0, top + 2)
        if eyes < 0.40:
            p.line("#fffada", (hx - 1, top + 1), (hx, top + 1))
            p.dot("#ffffef", hx - 1, top + 2)
            p.dot("#ffffef", 5, 0)
    # Cream bib comes down from the cheek. Tufts alternate in length.
    p.shape(BRASS, (-5, 6), (-2, 5), (1, 6), (4, 4), (6, 5), (5, 11), (-2, 10))
    p.shape(
        GOLD,
        (-5, 5),
        (-1, 6),
        (2, 4),
        (7, 4),
        (8, 8),
        (4, 10),
        (1, 9),
        (-1, 10),
        (-1, 8),
        (-4, 8),
    )
    p.line(OAT, (-3, 6), (0, 7), (3, 5))
    p.dot(IVORY, -2, 6)
    # Lower lip pivots separately. A round tongue appears in the long yawn.
    jaw = p.hinge(2, 7, open_mouth * 0.55)
    p.shape(DEEP, (2, 6), (12, 6), (11, 10 + round(open_mouth * 4)), (4, 11))
    if open_mouth > 0.35:
        p.shape(
            "#c6514a",
            (6, 9),
            (8, 8),
            (10, 9),
            (10, 10 + round(open_mouth * 3)),
            (7, 11),
        )
        p.line("#ff9a6a", (6, 10), (8, 10))
    jaw.shape(INK, (-1, 0), (12, 0), (11, 4), (9, 5), (2, 5), (0, 3))
    jaw.shape(BRASS, (0, 0), (10, 1), (10, 3), (8, 4), (3, 4), (1, 3))
    jaw.line(GOLD, (2, 2), (9, 2))
    jaw.line(OAT, (6, 2), (9, 2))
    # Blunt, pale muzzle. The dark nostril and lower smile read at one cell.
    p.shape(
        INK,
        (3, 5),
        (7, 2),
        (10, 1),
        (14, 2),
        (16, 4),
        (16, 7),
        (14, 9),
        (7, 9),
        (4, 8),
        (2, 9),
        (1, 7),
    )
    p.shape(
        BRASS,
        (2, 6),
        (7, 3),
        (11, 2),
        (14, 4),
        (14, 7),
        (12, 8),
        (7, 8),
        (4, 7),
        (2, 8),
    )
    p.shape(
        GOLD, (0, 6), (3, 4), (8, 3), (11, 2), (13, 4), (12, 7), (6, 7), (4, 6), (2, 7)
    )
    p.shape(OAT, (-1, 5), (4, 4), (9, 2), (12, 3), (9, 5), (5, 6))
    p.line(IVORY, (3, 4), (7, 3), (9, 3))
    p.line(IVORY, (4, 5), (5, 5))
    p.dot(BRASS, 6, 6)
    p.dot(BRASS, 8, 5)
    p.shape(RIM, (11, 3), (14, 3), (15, 4), (15, 7), (12, 7), (10, 6), (10, 4))
    p.patch(INK, 12, 5, 2, 2)
    p.line("#d27c5e", (11, 4), (13, 4))
    p.dot("#ffba75", 12, 4)
    ear(p.hinge(-5, -5, -0.29 * ears), False)


def trunk(p):
    # Upper curve has a gentle saddle just ahead of the croup.
    p.shape(
        INK,
        (-12, 5),
        (-12, -5),
        (-10, -9),
        (-7, -12),
        (-2, -13),
        (4, -13),
        (9, -12),
        (14, -12),
        (18, -9),
        (21, -4),
        (22, 4),
        (19, 12),
        (14, 15),
        (12, 13),
        (9, 15),
        (4, 14),
        (-2, 12),
        (-8, 11),
    )
    p.shape(
        DEEP,
        (-11, 4),
        (-11, -4),
        (-8, -10),
        (-2, -12),
        (4, -12),
        (9, -11),
        (14, -11),
        (19, -6),
        (21, 4),
        (17, 12),
        (13, 13),
        (10, 12),
        (8, 14),
        (-8, 10),
    )
    p.shape(
        RUSSET,
        (-11, 3),
        (-10, -5),
        (-7, -10),
        (-3, -11),
        (4, -11),
        (12, -10),
        (15, -7),
        (18, 1),
        (15, 9),
        (10, 11),
        (5, 10),
        (3, 8),
        (-6, 9),
    )
    p.shape(
        BROWN,
        (-10, -2),
        (-9, -7),
        (-4, -11),
        (4, -11),
        (11, -9),
        (15, -5),
        (14, 3),
        (9, 8),
        (8, 6),
        (5, 8),
        (5, 6),
        (1, 7),
        (-3, 5),
        (-8, 6),
    )
    p.shape(
        GINGER,
        (-9, 0),
        (-9, -5),
        (-6, -9),
        (1, -11),
        (8, -9),
        (10, -6),
        (15, -4),
        (11, -1),
        (8, 0),
        (7, 3),
        (4, 2),
        (-1, 4),
        (-1, 2),
        (-5, 4),
        (-4, 2),
        (-8, 3),
    )
    p.shape(
        HONEY,
        (-9, -2),
        (-7, -7),
        (-4, -9),
        (2, -10),
        (6, -8),
        (6, -5),
        (3, -6),
        (0, -3),
        (-2, -4),
        (-6, 0),
        (-7, -2),
    )
    p.line(GOLD, (-8, -5), (-7, -7), (-4, -9), (-1, -9))
    p.shape(GOLD, (-5, -7), (-2, -8), (0, -8), (-2, -6), (-6, -4))
    p.line(OAT, (-7, -7), (-5, -8))
    # Cream speckles flow along the contour of the rib cage.
    for x, y, w in [
        (-7, 0, 2),
        (-3, -3, 3),
        (1, -1, 2),
        (4, -3, 2),
        (7, -1, 2),
        (5, 3, 1),
        (-4, 3, 1),
    ]:
        p.line(BROWN, (x, y + 1), (x + w - 1, y + 1))
        p.line(OAT, (x, y), (x + w - 1, y))
        if w > 1:
            p.dot(IVORY, x + 1, y - 1)
    p.line(RUSSET, (0, 8), (3, 6), (4, 4))
    p.line(GINGER, (4, 5), (6, 4))
    p.line(HONEY, (8, -6), (11, -7))
    p.line(DEEP, (8, 7), (11, 5), (12, 1))
    p.dot(BROWN, -9, -2)
    p.dot(RUSSET, -8, 4)
    p.dot(BROWN, 3, 3)
    p.shape(INK, (11, -5), (13, -7), (16, -5), (18, 0), (15, 9), (11, 6))
    p.shape(DEEP, (11, -3), (16, -4), (14, 6), (12, 3), (10, 5))


def cattails(p, sway, pressure):
    # Individual seed heads bend more at their tips; the tufts stay planted.
    roots = [(-6, -8, -7, -17), (-2, -10, -3, -23), (3, -9, 3, -27), (8, -8, 7, -21)]
    tops = []
    for i, (x, y, a, b) in enumerate(roots):
        sx, sy = p.at(x, y)
        tipx, tipy = p.at(a, b)
        bend = sway * (0.67 + 0.15 * i)
        q = Marks(p.pen)
        tx = tipx + round(bend)
        ty = tipy + round(pressure * 3 * (i == 2) + 0.28 * abs(sway))
        mx = round(mix(sx, tx, 0.42) + 1)
        my = round(mix(sy, ty, 0.47))
        q.line(INK, (sx, sy), (mx, my), (tx, ty + 3), width=4)
        q.line(MOSS, (sx, sy), (mx, my), (tx, ty + 3), width=2)
        q.line(LEAF, (sx - 1, sy - 1), (mx - 1, my), (tx - 1, ty + 3))
        q.line(REED, (sx + 1, sy), (mx + 1, my), (tx + 1, ty + 3))
        cap = Marks(p.pen, (tx, ty), 0.047 * bend - 0.1)
        cap.shape(INK, (-2, 1), (-1, 0), (1, 0), (2, 1), (2, 5), (0, 7), (-2, 6))
        cap.patch("#a8511e", -1, 1, 3, 5)
        cap.patch(GOLD, -1, 1, 2, 4)
        cap.line(IVORY, (-1, 1), (0, 1))
        cap.dot(HONEY, 1, 3)
        cap.line(REED, (0, 6), (0, 7))
        tops.append((tx, ty))
    for i, (x, y, a, b) in enumerate(
        [
            (-7, -8, -13, -15),
            (1, -9, -6, -20),
            (5, -8, 9, -18),
            (-3, -6, -5, -12),
            (5, -7, 2, -15),
            (10, -7, 14, -15),
        ]
    ):
        swayx = round(sway * 0.6)
        dx = 1 if x > a else -1
        p.shape(
            INK,
            (x + dx * 2, y - 1),
            (a + swayx, b),
            (a + swayx - dx * 3, b + 1),
            (x - dx * 2, y + 1),
            (x, y),
        )
        p.shape(
            REED,
            (x + dx, y),
            (a + swayx - dx, b + 1),
            (a + swayx - dx * 2, b + 2),
            (x - dx, y),
        )
        p.line(LEAF, (a + swayx - dx, b + 1), (x, (b + y) // 2 + 1), (x, y - 1))
        p.dot(LEMON, a + swayx - dx, b + 2)
        p.line(MOSS, (x, y), (x - dx * 2, y + 2))
    return tops[2]


def tuft_tail(p, lift, whip):
    x, y = p.at(-10, -5)
    tip = Marks(p.pen, (x, y), 1.52 * lift + 0.5 * whip)
    tip.shape(
        INK, (1, -2), (-3, -1), (-6, 2), (-7, 7), (-6, 9), (-3, 6), (-1, 5), (0, 1)
    )
    tip.shape(RUSSET, (0, -1), (-3, 0), (-5, 2), (-6, 7), (-3, 4), (-1, 3))
    tip.line(HONEY, (-4, 1), (-2, 0), (0, 0))
    tip.shape(GOLD, (-6, 7), (-5, 3), (-3, 3), (-3, 5))
    tip.dot(IVORY, -5, 4)


def limb(p, fore, near, lift, reach, bend, gap, hoof_y, hoof_x, scratch=0):
    """Resolve a bent fetlock between the rib cage and a planted split hoof."""
    base = p.at((12 if near else 17) if fore else (-5 if near else 1), 3)
    bx, by = base
    fx = round(hoof_x + reach)
    fy = round(hoof_y - lift)
    knee = (
        round(mix(bx, fx, 0.33) + (3 if not fore else -2) + bend),
        round(mix(by, fy, 0.34) + gap),
    )
    hock = (
        round(mix(bx, fx, 0.65) + (-2 if not fore else 0) + bend),
        round(mix(by, fy, 0.67) + gap),
    )
    ankle = (fx - 1, fy - 3)
    if scratch:
        knee = blend(knee, (bx + 5, by + 6), scratch)
        hock = blend(hock, (bx + 6, by + 11), scratch)
        ankle = blend(ankle, (fx - 2, fy + 3), scratch)
    pts = base, knee, hock, ankle
    q = Marks(p.pen)

    def bone(a, b, r, s, c):
        ux, uy = b[0] - a[0], b[1] - a[1]
        size = max(1, hypot(ux, uy))
        nx, ny = uy / size, -ux / size

        def edge(j, k):
            return j[0] + nx * k, j[1] + ny * k

        q.shape(c, edge(a, -r), edge(a, r), edge(b, s), edge(b, -s))

    colors = (RIM, BROWN, HONEY, GOLD) if near else (INK, DEEP, RUSSET, BRASS)
    width = [4 if fore else 5, 3, 2, 2]
    for j in range(3):
        a, b = pts[j : j + 2]
        bone(a, b, width[j], width[j + 1], INK)
    for a, r in zip(pts, width):
        q.patch(INK, a[0] - r + 1, a[1] - r + 1, 2 * r - 1, 2 * r - 1)
    for j in range(3):
        a, b = pts[j : j + 2]
        bone(a, b, width[j] - 1, width[j + 1] - 1, colors[0])
        q.line(colors[1], a, b, width=2 if j == 0 else 1)
        if j == 0:
            q.line(colors[2], (a[0] + 1, a[1] - 2), (b[0] + 1, b[1] - 1), width=2)
        if j == 2:
            q.line(colors[2], (a[0] + 1, a[1]), (b[0] + 1, b[1]))
            q.dot(colors[3], a[0] + 1, a[1] + 1)
    toe = Marks(p.pen, (fx, fy), -1.5 * scratch)
    toe.shape(INK, (-3, 0), (-3, -3), (-1, -4), (1, -3), (3, -1), (3, 0))
    toe.shape(HOOF, (-2, -1), (-2, -3), (0, -3), (1, -1))
    if near:
        toe.line(BRASS, (-1, -3), (1, -2))
        toe.dot("#a98a6e", -1, -2)
    if near and not fore:
        # Blend the upper haunch into the jacket. Carry the darker seam along
        # the leading edge instead of letting a black joint cross the coat.
        q.shape(
            BROWN,
            (bx - 4, by - 3),
            (bx + 1, by - 5),
            (bx + 4, by - 4),
            (bx + 5, by - 2),
            (bx + 3, by + 3),
            (bx - 4, by + 1),
        )
        q.line(GINGER, (bx - 3, by - 4), (bx + 1, by - 4), (bx + 3, by - 3))
        q.line(HONEY, (bx - 2, by - 4), (bx, by - 5))
        q.line(OAT, (bx - 2, by - 3), (bx, by - 3))
        q.dot(IVORY, bx - 1, by - 4)
        q.dot(GOLD, bx + 3, by - 2)
        q.dot(HONEY, bx - 4, by - 1)
        q.shape(
            RUSSET,
            (bx - 4, by - 1),
            (bx + 1, by - 3),
            (bx + 4, by - 1),
            (knee[0] + 2, knee[1]),
            (knee[0] - 3, knee[1]),
        )
        q.line(BROWN, (bx - 3, by), (bx + 1, by - 2), (knee[0] + 1, knee[1]), width=2)
        q.line(GINGER, (bx + 1, by - 3), (bx + 3, by - 2), (knee[0] + 2, knee[1] - 2))
        q.line(HONEY, (bx, by - 2), (bx + 2, by - 2))
        q.dot(GOLD, bx - 2, by - 1)


def clover(p, anchor, sway, size):
    """Tiny, three-lobed burst of leaflets with a pink blossom."""
    x, y = anchor
    for a, b in [(-4, -3), (4, -2), (-1, -6)]:
        u = x + a * size + sway
        v = y + b * size
        p.line(MOSS, (x, y), (u, v))
        if size < 0.4:
            continue
        leaf = Marks(p.pen, (u, v))
        leaf.shape("#223428", (-3, 0), (-2, -2), (2, -2), (3, 0), (0, 3))
        leaf.patch(REED, -2, -1, 5, 2)
        leaf.line(LEAF, (-1, -1), (1, -1), (0, 1))
        leaf.dot(LEMON, -2, -1)
    if size > 0.72:
        petal = Marks(p.pen, (x + 3 + sway, y - 7))
        petal.patch("#8d3941", -2, -1, 5, 3)
        petal.patch("#ee6860", -1, -2, 3, 3)
        petal.line("#ffcf9d", (-1, -2), (0, -2))


def bird(p, flap, look):
    # Perching reed warbler, scaled to the cattails.
    p.line(INK, (-1, 0), (-1, -3), (2, -3), (2, 0))
    p.shape(
        INK,
        (-6, -5),
        (-11, -9),
        (-9, -10),
        (-3, -8),
        (0, -9),
        (1, -12),
        (5, -12),
        (7, -10),
        (7, -8),
        (10, -7),
        (6, -6),
        (5, -3),
        (3, -1),
        (-2, -1),
    )
    p.line("#4784a3", (-9, -9), (-4, -6))
    p.shape(
        "#226177",
        (-5, -6),
        (-1, -8),
        (2, -10),
        (4, -11),
        (6, -8),
        (5, -5),
        (3, -2),
        (-2, -3),
    )
    p.shape("#68b6c6", (-5, -6), (-1, -8), (2, -8), (-2, -5))
    p.line("#40839b", (-4, -5), (-1, -4), (1, -6))
    p.shape(HONEY, (0, -4), (3, -7), (5, -6), (4, -3), (2, -2))
    p.line(IVORY, (-1, -3), (2, -2), (3, -3))
    p.line(IVORY, (3, -7), (5, -7))
    p.shape("#3c90ae", (0, -8), (2, -11), (5, -11), (6, -9), (4, -8))
    p.line("#aee2e5", (1, -10), (4, -11))
    p.dot(INK, 5, -9)
    p.dot(IVORY, 4, -10)
    p.line(GOLD, (7, -8), (8, -7))
    if look > 0.5:
        p.dot(INK, 5, -8)
        p.dot(GOLD, 6, -7)
    if abs(flap) > 0.12:
        tip = round(-7 - 7 * flap)
        p.shape(INK, (1, -6), (-7, tip), (-8, tip - 2), (-4, tip - 2), (0, -8))
        p.line("#72ced5", (-6, tip - 1), (-3, tip), (0, -7), width=2)
        p.line("#4784a3", (-7, tip), (-3, round(tip * 0.6 - 2)), (-1, -6))


def fawn(p, step):
    """A calf facing left. The first two seed stalks are still folding open."""
    for i in (0, 1):
        x = 4 + i * 9
        pace = round(step * (1 if i else -1))
        p.line(INK, (x, -9), (x + pace, -4), (x + pace * 2, -1), width=3)
        p.line(BROWN, (x, -8), (x + pace, -4), (x + pace * 2, -3))
        p.dot(INK, x + pace * 2 - 2, -1)
    p.shape(
        INK,
        (-1, -10),
        (0, -15),
        (5, -17),
        (12, -17),
        (16, -14),
        (17, -12),
        (15, -7),
        (12, -5),
        (4, -5),
    )
    p.shape(
        RUSSET,
        (1, -11),
        (3, -15),
        (9, -16),
        (13, -15),
        (15, -13),
        (14, -8),
        (11, -7),
        (4, -6),
    )
    p.shape(GINGER, (2, -13), (6, -16), (11, -16), (15, -13), (14, -10), (5, -9))
    p.shape(HONEY, (6, -15), (11, -15), (14, -13), (11, -12), (9, -13), (6, -10))
    p.line(OAT, (9, -13), (10, -13))
    p.dot(IVORY, 12, -11)
    p.dot(IVORY, 7, -12)
    for j in [9, 12]:
        p.line(INK, (j, -15), (j + 1, -21 + j % 3), width=3)
        p.line(REED, (j, -15), (j + 1, -19 + (j % 3)))
        p.dot(LEMON, j + 1, -20 + j % 3)
    p.shape(
        INK,
        (6, -17),
        (9, -20),
        (10, -20),
        (9, -15),
        (7, -13),
        (5, -8),
        (-2, -7),
        (-6, -10),
        (-6, -14),
        (-3, -18),
        (-4, -21),
        (-1, -20),
        (0, -18),
        (3, -19),
    )
    p.shape(
        GINGER,
        (6, -16),
        (9, -19),
        (8, -16),
        (6, -15),
        (5, -10),
        (-2, -9),
        (-5, -12),
        (-2, -17),
        (3, -18),
    )
    p.line(GOLD, (-2, -16), (1, -17), (4, -17))
    p.shape(INK, (-1, -13), (1, -14), (2, -12), (1, -11), (-1, -11))
    p.dot(IVORY, 0, -13)
    p.patch(INK, -7, -12, 7, 4)
    p.patch(GOLD, -6, -12, 6, 3)
    p.line(IVORY, (-6, -12), (-3, -12))
    p.patch(RIM, -7, -11, 2, 2)
    p.dot(PINK, -6, -11)
    p.line(BROWN, (4, -14), (6, -13))
    p.line(OAT, (3, -12), (4, -12))


def vole(p, hop):
    p.line(RIM, (-4, -1), (-7, 0), (-11, -2), (-14, -1))
    p.line(PINK, (-6, -1), (-10, -2))
    p.shape(INK, (-6, -1), (-4, -5), (0, -6), (4, -5), (7, -2), (5, 0), (-4, 0))
    p.shape("#804458", (-5, -2), (-2, -5), (2, -5), (5, -2), (0, -1))
    p.line("#be7060", (-3, -4), (1, -5), (2, -4))
    p.patch(INK, 0, -7, 4, 3)
    p.patch(PINK, 1, -6, 2, 2)
    p.dot(INK, 4, -3)
    p.line("#efaf7c", (3, -2), (5, -2))
    p.dot("#ff9d8a", 7, -2)
    p.dot(INK, -4 + hop, 1)
    p.dot(INK, 3 - hop, 1)


def draw(index, t):
    """Place all parts in a 96x96 drawing at time t in [0,1]."""
    image = Image.new("RGBA", (96, 96))
    pen = ImageDraw.Draw(image)
    ground = Marks(pen)
    cycle = sin(pi * t) ** 2

    def hold(a, b, c, d):
        return ease(t, a, b) - ease(t, c, d)

    # Timing follows the original actions at 12 frames per second.
    dx = dy = pitch = breast = look = head_tilt = tail = kick = hop = doze = 0
    scratch = fly = land = peck = visit = stretch = shake = chew = bow = 0
    breathing = sin(4 * pi * t) * cycle
    sway = 1.1 * breathing
    flick = 0.31 * breathing
    eyes = hold(0.66, 0.69, 0.72, 0.76)
    jaw = 0
    if index == 0:
        bow = hold(0.035, 0.30, 0.47, 0.63)
        snag = hold(0.25, 0.35, 0.43, 0.52)
        pull = arc(t, 0.49, 0.74)
        pitch = 0.30 * bow - 0.09 * pull
        dx = 3 * bow - 2 * pull
        dy = 1.5 * bow
        breast = 3.8 * bow
        head_tilt = 0.46 * bow - 0.19 * pull
        look = 4.6 * bow - 4 * pull
        sway += 3 * pull - 3 * bow
        chew = hold(0.54, 0.62, 0.88, 0.98)
        jaw = snag * 0.27 + 0.36 * chew * (0.52 + 0.48 * sin(52 * t))
        tail = 0.3 * pull
    elif index == 1:
        scratch = hold(0.06, 0.28, 0.72, 0.93)
        rub = sin(14 * pi * t) * scratch
        pitch = -0.22 * scratch
        dx = -2 * scratch
        dy = 11 * scratch
        breast = -2.4 * scratch
        look = 1.55 * scratch + 1.5 * rub
        head_tilt = 0.18 * rub - 0.15 * scratch
        sway += 3 * rub
        flick += 0.9 * rub
        tail = 0.50 * scratch
        eyes = scratch
    elif index == 2:
        tail = hold(0.22, 0.43, 0.57, 0.80)
        fly = hold(0.065, 0.15, 0.68, 0.88)
        flick += fly * sin(13 * pi * t)
        kick = arc(t, 0.5, 0.72)
        breast = 2 * kick
        look = -kick * 2
        pitch = -0.08 * kick
        dx = tail * 2
        head_tilt = -0.22 * tail
    elif index == 3:
        peck = hold(0.2, 0.34, 0.67, 0.8)
        land = arc(t, 0.275, 0.42) - 0.42 * arc(t, 0.66, 0.82)
        pitch = -0.13 * peck
        breast = -1.4 * peck
        look = -2.75 * peck + land
        head_tilt = -0.21 * peck
        sway += 2.5 * land
        flick += 0.8 * peck
        eyes = arc(t, 0.27, 0.38)
    elif index == 4:
        hop = arc(t, 0.226, 0.706)
        launch = hold(0.05, 0.18, 0.20, 0.27)
        land = hold(0.63, 0.726, 0.75, 0.90)
        dx = 7 * hop - 2 * launch + 2 * land
        dy = 5 * launch + 8 * land - 16 * hop
        pitch = -0.2 * arc(t, 0.16, 0.45) + 0.22 * arc(t, 0.46, 0.75)
        head_tilt = -0.22 * arc(t, 0.14, 0.50) + 0.23 * arc(t, 0.52, 0.82)
        look = 3 * (land + launch) - 2 * hop
        sway += -3.4 * hop + 4 * land
        flick += -hop
        tail = 0.80 * hop
        eyes = land
    elif index == 5:
        doze = hold(0.03, 0.35, 0.735, 0.97)
        dy = 14.8 * doze + 0.68 * breathing
        dx = -1.5 * doze
        pitch = 0.05 * doze
        look = 2.3 * doze + 0.8 * breathing
        breast = -2 * doze
        head_tilt = 0.11 * doze
        eyes = hold(0.19, 0.32, 0.76, 0.845)
        flick -= 0.9 * doze
        sway -= 2 * doze
    elif index == 6:
        shake = hold(0.1, 0.235, 0.566, 0.765)
        dx = 1.9 * shake * sin(t * 42)
        dy = 2 * shake * sin(t * 42 - 1.3)
        breast = 2.5 * shake * cos(t * 42)
        head_tilt = 0.16 * shake * sin(t * 42 - 1.5)
        sway += 6 * shake * sin(42 * t - 1.1)
        look = -4 * shake
        eyes = shake
        flick += shake * cos(t * 42 - 1.1)
        tail = shake * 0.48
    elif index == 7:
        kick = hold(0.24, 0.4, 0.645, 0.825)
        startle = arc(t, 0.21, 0.48)
        bow = hold(0.43, 0.59, 0.745, 0.93)
        dx = -3 * kick
        pitch = -0.12 * startle + 0.13 * bow
        breast = -1 * kick
        head_tilt = 0.55 * bow - 0.19 * startle
        look = 5 * bow - 4 * startle
        flick += kick * 0.9
        sway -= 4 * kick
        eyes = 0
        tail = kick * 0.7
    elif index == 8:
        visit = hold(0.14, 0.39, 0.685, 0.87)
        pitch = 0.22 * visit
        dx = -4 * visit
        look = 6 * visit + visit * sin(25 * t)
        head_tilt = 0.26 * visit
        eyes = hold(0.41, 0.49, 0.61, 0.77)
        flick -= 0.45 * visit
        tail = 0.24 * visit
    else:
        stretch = hold(0.015, 0.27, 0.644, 0.89)
        pitch = 0.475 * stretch
        dx = -3 * stretch
        dy = 2 * stretch
        breast = 3 * stretch
        head_tilt = -0.24 * stretch
        eyes = stretch
        jaw = arc(t, 0.25, 0.70) * 0.85
        sway += -2.5 * stretch
        tail = 0.65 * stretch
        flick -= 0.9 * stretch

    back = Marks(pen, (39 + dx, 48 + dy), pitch)
    neck = back.at(16, 0)
    head = Marks(pen, (neck[0] + breast, neck[1] + look + 1.2 * breathing), head_tilt)
    nose = head.at(13, 7)
    # A soft two-step contact shadow and four small hoof marks.
    for gap, alpha in [(0, 66), (5, 82), (11, 100)]:
        w = 22 - gap - round(7 * hop) + round(stretch * 5)
        x = 44 + round(dx * 0.8 + stretch * 4)
        pen.ellipse(
            (x - w, 73 + gap // 3, x + w, 80 - gap // 4),
            fill=(25, 21, 36, alpha - round(40 * hop)),
        )

    if index == 0:
        sprout = hold(0.015, 0.13, 0.505, 0.565)
        if sprout:
            leaf = blend((78, 78), (76, 70), sprout)
            tip = blend(leaf, nose, hold(0.22, 0.31, 0.49, 0.57))
            ground.line(MOSS, (76, 78), tip, width=3)
            ground.line(LEAF, (75, 77), (tip[0] - 1, tip[1]))
            clover(ground, tip, sprout * 2, sprout)

    if index == 8 and 0.01 < t < 0.99:
        # A very small nose reaches up to meet the adult's. The calf walks
        # in and back out through the screen of rushes at the edge.
        walk = hold(0.108, 0.405, 0.675, 0.91)
        cx = round(98 - 27 * walk)
        touch = hold(0.37, 0.46, 0.64, 0.72)
        cx = round(mix(cx, nose[0] + 8, touch))
        cy = (
            78
            - round((1 - visit) * 1.6 * abs(sin(36 * t)))
            - round(visit * 1.2 * cos(25 * t))
        )
        cy = round(mix(cy, nose[1] + 11, touch))
        cw = round(8 * walk)
        pen.ellipse((cx + 6 - cw, 76, cx + 6 + cw, 79), fill=(24, 20, 36, 81))
        fawn(Marks(pen, (cx, cy)), (1 - visit) * sin(36 * t))
        # The crossing sits behind the central blade. Keep the rest clear.
        pen.rectangle((91, 50, 95, 87), fill=(0, 0, 0, 0))
        fringe = hold(0.01, 0.136, 0.865, 0.985)
        brush = sin(24 * t)
        for j, (x, lean, height) in enumerate(
            [
                (91, 2, 16),
                (90, -1, 25),
                (92, 1, 11),
                (89, -4, 14),
                (89, -6, 9),
                (90, -1, 10),
            ]
        ):
            top = 79 - round(fringe * height)
            tip = min(93, x + round((lean + brush) * fringe))
            mid = (tip + 2 * x) // 3
            midy = (top + 77) // 2
            ground.shape(
                MOSS,
                (x - 1, 79),
                (mid - 1, midy),
                (tip - 1, top),
                (tip + 1, top + 2),
                (mid + 1, midy),
                (x + 2, 79),
            )
            ground.line(REED, (x, 77), (mid, midy), (tip, top + 1))
            ground.line(LEAF, (tip, top + 1), (mid, midy))
            ground.dot(LEMON, tip, top + 2)
            if j == 1:
                ground.patch(MOSS, tip - 1, top - 1, 3, 6)
                ground.line(GOLD, (tip, top), (tip, top + 3))
                ground.dot(IVORY, tip, top)
        ground.line(MOSS, (86, 79), (92, 79))

    def leg(fore, near=True):
        if fore:
            xx = 51 if near else 58
            reach = (18 if near else 16) * stretch
            lift = 9 * hop
            if index == 7:
                lift += 12 * kick if near else 0
                reach -= 7 * kick if near else 0
            if index == 4:
                reach += dx - (5 if near else -2) * hop
        else:
            xx = 31 if near else 39
            lift = 5 * kick if index == 2 and near else 0
            reach = -1.25 * lift
            if index == 4:
                reach = dx + (-8 if near else -3) * hop
                lift += 5 * hop
        lift += 16 * hop
        bend = (1 if fore else -1) * (hop * 3 + doze * 3 + max(0, dy) * 0.19)
        gap = -(max(0, dy) * 0.08) + hop
        hoof_y = 77 if near else 72
        if fore:
            gap = gap + stretch * 3.5
            reach += doze * 5
        if near and not fore and index == 1:
            reach = (head.x - 2 - xx) * scratch
            lift = (hoof_y - head.y - 5) * scratch + 4.5 * sin(
                14 * pi * t - 0.6
            ) * scratch
        limb(
            back,
            fore,
            near,
            lift,
            reach,
            bend,
            gap,
            hoof_y,
            xx,
            scratch if near and not fore else 0,
        )

    leg(True, False)
    leg(False, False)
    tuft_tail(back, tail, (sin(34 * t) * tail if index == 2 else 0.38 * breathing))
    trunk(back)
    leg(True)
    if not scratch:
        leg(False)
    if doze > 0.50 or scratch > 0.50:
        x, y = back.at(-6, 9)
        # The lower haunch bears the sleeping animal's weight.
        ground.shape(
            INK,
            (x - 3, y - 3),
            (x + 4, y - 1),
            (x + 7, 76),
            (x + 5, 78),
            (x - 1, 78),
            (x - 4, 75),
        )
        ground.shape(
            DEEP,
            (x - 3, y - 2),
            (x + 4, y - 2),
            (x + 6, 75),
            (x + 4, 76),
            (x, 77),
            (x - 3, 74),
        )
        ground.line(RUSSET, (x - 3, y - 2), (x - 1, 74), (x + 3, 75))
    perch = cattails(back, sway, max(0, land))
    face(head, eyes, flick, jaw, -1 * peck)
    if scratch:
        leg(False)
        if scratch > 0.70:
            # Lift the near hoof clear of the cheek, and let a speck of
            # chaff break away on the downstroke.
            z = (t * 7 + 0.16) % 1
            if z < 0.72:
                x, y = head.at(-6 - z * 6, 3 + 9 * z)
                ground.line(HONEY, (x, y), (x + 1, y - 1))
                ground.dot(OAT, x - 1, y + 1)
    if index == 0 and 0.5 < t < 0.913:
        length = 1 - ease(t, 0.585, 0.914)
        pos = head.at(12, 8 + round(jaw * 3))
        herbs = (
            pos[0] + round(10 * length),
            pos[1] + round(5 * length + 1.1 * sin(t * 42)),
        )
        ground.line(MOSS, pos, herbs, width=2)
        ground.line(LEAF, pos, herbs)
        clover(ground, herbs, 2 * length, length)

    if index == 4:
        # A couple of kicked-up grains. They separate at push-off and
        # reappear beneath the two front hooves only at contact.
        for when, x, sgn in [(0.22, 31, -1), (0.70, 54, 1)]:
            for j in range(5):
                r = (t - when - j * 0.01) / 0.16
                if 0 < r < 1:
                    a = x + sgn * r * (5 + j * 3)
                    b = 77 - arc(r, 0, 1) * (2 + j % 3 * 2)
                    ground.dot("#8d6638", a, b)
                    ground.dot("#f5c961", a + 1, b)
    if index == 2 and 0.04 < t < 0.94:
        z = ease(t, 0.055, 0.47)
        fly_x = 7 + z * 25 + 4 * sin(t * 32) - ease(t, 0.45, 0.62) * 18
        fly_y = 13 + z * 24 + 4 * cos(t * 42) - ease(t, 0.60, 0.95) * 25
        wing = 1 + round(sin(59 * t))
        bug = Marks(pen, (fly_x, fly_y))
        bug.patch(INK, -2, -1, 5, 3)
        bug.line("#c1eae0", (-1, -2), (-3, -2 - wing), width=2)
        bug.line("#defff7", (0, -2), (1, -2 - wing), width=2)
        bug.dot(GOLD, 1, 0)
    elif index == 3 and 0.025 < t < 0.94:
        approach = ease(t, 0.025, 0.285)
        away = ease(t, 0.69, 0.94)
        bx = round(mix(12, perch[0], approach) + 42 * away)
        by = round(mix(19, perch[1], approach) - 4 * away - 2 * arc(t, 0.685, 0.786))
        wing = sin(t * 56) * (1 - hold(0.275, 0.34, 0.66, 0.76))
        bird(Marks(pen, (bx, by)), wing, arc(t, 0.39, 0.63))
    elif index == 6:
        for i in range(16):
            u = (t - 0.16 - i * 0.023) / 0.49
            if not 0 < u < 1:
                continue
            tip = 38 + (i % 4 - 1.5) * 4
            direction = 1 if i % 2 == 0 else -1
            k = arc(u, 0, 1)
            px = tip + direction * (6 + i % 6 * 3) * u + 3 * sin(7 * u + i)
            py = 26 - k * (14 + i % 4 * 3) + 48 * u * u * u
            seed = Marks(pen, (px, py))
            seed.dot(BROWN, 0, 1)
            seed.line(GOLD, (0, 0), (direction, -1))
            seed.line(IVORY, (direction, -2), (direction * 2, -2 + round(sin(17 * u))))
    elif index == 7 and 0.085 < t < 0.90:
        u = ease(t, 0.085, 0.90)
        m = sin(54 * t)
        vx = 16 + 71 * u
        vy = 78 - round(2 * abs(m))
        vole(Marks(pen, (vx, vy)), round(m))

    return image
