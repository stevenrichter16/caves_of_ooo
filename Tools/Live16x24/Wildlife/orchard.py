"""Orchard spider. Head down, spinnerets up, legs numbered from the rear.

Each point belongs to the 16 x 16 resting square. A stance can use four
more rows above and below it. Keep the thread and its working leg together.
"""

from math import pi, sin

from PIL import Image, ImageDraw

PALETTE = {
    "k": "171420",
    "b": "433044",
    "d": "2f5c35",
    "g": "579843",
    "m": "99cf50",
    "c": "c5eb78",
    "s": "aace82",
    "f": "ffefbf",
    "e": "ff6035",
    "u": "942234",
    "r": "752843",
    "t": "2d1622",
}
ICE = (230, 250, 246, 245)
TWIST = (149, 183, 192, 205)
WISP = (124, 145, 158, 150)
GOLD = "#f9bc65"
ABDOMEN = ("..kkkk..", ".kmcmmk.", ".kcmgmk.", "dgmggmgd", "kgggmggk", "kggdgddk", "kddggddk")
MASK = ("kbbbbk", "kekkek", "krttrk", "kfkkfk")
HAUNCH = ((2, 3), (2, 6), (2, 9), (3, 11))
FEET = ((0, 5), (0, 8), (0, 12), (2, 14))
# The inner dark pixels lie under the back and face. The far leg is
# painted first on each side. Its pale joint stays visible at rest.
FOLDED = (
    (2, (2, "k"), (1, "kgs"), (0, "kk.kdd"), (0, "k...dd"), (5, "d")),
    (6, (2, "gmdd"), (1, "dk.dd"), (0, "k..dkd")),
    (9, (2, "gmkd"), (1, "kd.kk"), (0, "k"), (0, "k")),
    (10, (4, "dk"), (3, "g.k"), (3, "dkk"), (2, "kd"), (2, "k")),
)


def sheet():
    return Image.new("RGBA", (32, 32))


def dot(im, p, c):
    im.putpixel((8 + round(p[0]), 8 + round(p[1])), rgb(c))


def rgb(c):
    if isinstance(c, tuple):
        return c if len(c) == 4 else (*c, 255)
    return (*bytes.fromhex(PALETTE.get(c, c).lstrip("#")), 255)


def line(im, c, *points, width=1):
    ImageDraw.Draw(im).line(
        [(8 + round(x), 8 + round(y)) for x, y in points], fill=rgb(c), width=width
    )


def block(im, x, y, rows):
    for j, row in enumerate(rows):
        for i, key in enumerate(row):
            if key != ".":
                dot(im, (x + i, y + j), key)


def other(p, sign):
    return (p[0] if sign < 0 else 15 - p[0]), p[1]


def draw_leg(im, sign, j, hip, bend, toe):
    x, y = bend
    line(im, "k", hip, bend, toe)
    if abs(hip[0] - x) > 1:
        line(im, "d", (hip[0], hip[1] + 1), (x - sign, y + 1))
    dot(im, (x - sign, y), "d")
    dot(im, (x, y), "m" if j in (0, 2) else "g")
    dot(im, (x, y - 1), "k")


def body(im, x=0, y=0, h=0, legs=None, air=None, fore=False):
    legs = legs or {}
    for side in (-1, 1):
        for j in range(4):
            if (side, j) in legs:
                continue
            if air is None:
                start, *cel = FOLDED[j]
                for dy, (offset, run) in enumerate(cel):
                    for dx, pigment in enumerate(run, offset):
                        if pigment != ".":
                            dot(im, other((dx, start + dy), side), pigment)
                if x or y:
                    hx = 6 if side < 0 else 9
                    line(im, "d", (hx, 6 + j), (hx + x, 6 + y + j))
                continue
            hip = (x + (6 if side < 0 else 9), y + 6 + j)
            vx, vy = other(HAUNCH[j], side)
            ax, ay = other(FEET[j], side)
            bend = (vx + x - side * air, vy + y)
            toe = (ax + x - side * air, ay + y + (0, 1, -1, -2)[j] * air)
            draw_leg(im, side, j, hip, bend, toe)
    for (side, j), (bend, toe) in legs.items():
        hip = (x + (6 if side < 0 else 9), y + 6 + j)
        draw_leg(im, side, j, hip, bend, toe)
    block(im, 8 - len(ABDOMEN[0]) // 2 + x + h, 1 + y, ABDOMEN)
    block(im, 5 + x, 8 + y, MASK)
    if fore:
        for (side, j), (bend, toe) in legs.items():
            if j == 3:
                hip = (x + (5 if side < 0 else 10), y + 9)
                draw_leg(im, side, j, hip, bend, toe)
    return im


def rest():
    im = body(sheet())
    inverse = {rgb(k): k for k in PALETTE}
    inverse[(0, 0, 0, 0)] = "."
    assert im.getchannel("A").getbbox()[0] >= 8 and im.getchannel("A").getbbox()[2] <= 24
    return PALETTE, tuple(
        "".join(inverse[im.getpixel((8 + x, 8 + y))] for x in range(16)) for y in range(16)
    )


BODY = rest()


def mix(a, b, t):
    return a + (b - a) * t


def path(f, *stops):
    """Each key is (pose, x, y, ...). Snap once after linear interpolation."""
    if f <= stops[0][0]:
        return stops[0][1:]
    for (start, *p), (end, *q) in zip(stops, stops[1:]):
        if f <= end:
            t = (f - start) / (end - start)
            return tuple(round(mix(u, v, t)) for u, v in zip(p, q))
    return stops[-1][1:]


def fade(c, v):
    return (*c[:3], max(0, min(255, round(c[3] * v))))


def leg(legs, side, j, knee, toe):
    legs[side, j] = (knee, toe)


def wheel(f):
    im = sheet()
    if f < 2 or f >= 34:
        return body(im)
    # Keep the six walking feet planted while a pair claims the high space.
    x, y, h = path(
        f, (1, 0, 0, 0), (5, 1, 1, 0), (9, 1, 2, 0),
        (12, 2, 2, 0), (15, 2, 2, 1), (18, 1, 2, 0),
        (20, 2, 2, 1), (23, 2, 2, 0), (25, 2, 2, 0),
        (27, 1, 2, 0), (31, 1, 0, -1), (34, 0, 0, 0),
    )
    # Settle into the six planted legs as the far rim lifts.
    y += path(f, (6, 0), (11, 1), (29, 1), (31, 0))[0]
    legs = {}
    root = (7 + x + h, y + 1)
    hub = (6, 0)
    rim = ((7, 5), (2, 4), (0, -1), (5, -4), (11, -4), (15, 1), (12, 5), (7, 5))
    inner = ((7, 2), (4, 2), (3, 0), (5, -2), (9, -1), (11, 0), (10, 2), (7, 2))

    def close(p):
        t = min(1, (f - 3) / 6, (33 - f) / 6)
        return tuple(round(mix(v, u, max(0, t))) for u, v in zip(p, root))

    outer = [close(p) for p in rim]
    small = [close(p) for p in inner]
    q = close(hub)
    a = path(f, (1, 0, 5), (4, 4, 3), (6, *outer[1]), (9, *outer[2]), (11, *outer[3]),
             (14, *outer[4]), (17, *outer[5]), (19, *small[4]), (22, *small[3]),
             (24, *small[2]), (26, *small[1]), (30, 3, 3), (33, 0, 5))
    b = path(f, (1, 15, 5), (5, 12, 3), (8, *outer[6]), (11, *outer[5]), (14, *outer[6]),
             (17, *small[6]), (19, *small[5]), (22, *small[6]), (25, *small[0]),
             (28, 11, 5), (32, 15, 6), (34, 15, 5))
    if 4 <= f <= 31:
        u = min(1, (f - 3) / 3, (32 - f) / 5)
        bridge = fade(TWIST, u)
        white = fade(ICE, u)
        complete = min(5, max(0, (f - 4) // 2))
        # A thin inner return recedes before the rim folds in.
        thread = fade(WISP, min(u, max(0, (28 - f) / 3)))
        for j in range(1, complete + 1):
            if j % 2 or f < 28:
                line(im, bridge if j % 2 else fade(ICE, min(u, (28 - f) / 3)), outer[j], q)
        if 8 <= f < 28:
            line(im, bridge, outer[6], q)
        if f >= 9:
            line(im, bridge, *outer[:complete + 1])
        if f >= 12:
            line(im, bridge, *outer[4 : min(8, 6 + (f - 12) // 2)])
        if 17 <= f < 28:
            for j in range(5 - (f - 17) // 2, 6, 2):
                line(im, thread, small[j], small[j + 1])
        line(im, white, q, root)
        if f < 16:
            line(im, white, a, q)
        if f < 12:
            line(im, bridge, b, q)
    leg(legs, -1, 0, (3, max(1, a[1] + 3)), a)
    leg(legs, 1, 0, (13, max(1, b[1] + 2)), b)
    body(im, x, y, h, legs)
    for s, j in legs:
        k, p = legs[s, j]
        line(im, "m", k, ((k[0] + p[0]) / 2, (k[1] + p[1]) / 2))
        if 7 <= f <= 28:
            dot(im, (p[0], p[1] + 1), "k")
        dot(im, p, "f")
    return im


def drop(f):
    # Reel in, take up the slack, drop and climb with alternating grips.
    im = sheet()
    if not 1 < f < 34:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (4, 0, -3),
        (8, 0, -3),
        (11, -1, 0),
        (14, 2, 4),
        (16, 1, 5),
        (19, -2, 4),
        (21, -2, 4),
        (24, 0, 2),
        (27, 1, 1),
        (29, 0, 0),
        (31, 0, 0),
        (34, 0, 0),
    )
    legs = {}
    if 3 <= f <= 32:
        line(im, fade(TWIST, min(1, (33 - f) / 3)), (8, -4), (8 + x, y + 2))
        for s in (-1, 1):
            (h,) = path(f, (3, -2), (7, -3), (12, y), (16, 2), (21, 0), (31, -3))
            px = round(8 + x * (h + 4) / max(1, y + 6))
            toe = (
                px + (s > 0),
                min(y + 1, max(-4, h + round(1.4 * sin(8 * pi * f / 35 + s * pi / 2)))),
            )
            if f >= 29:
                # Release one leg before the other and spread the feet
                # over four beats instead of snapping back from the grip.
                toe = path(
                    f,
                    (29, 8 + (s > 0), -3),
                    (30, 8 + 2 * s, -2 + (s < 0)),
                    (31, 8 + 4 * s, int(s < 0)),
                    (32, 8 + 6 * s, 3),
                )
            leg(legs, s, 0, (7 + x + 4 * s, y + 2), toe)
    air = None if f >= 32 else 2 if abs(x) == 2 else 1
    return body(im, x, y, legs=legs, air=air)


def snag(f):
    # Trap one front foot. Pull twice, then recoil as the loop flies free.
    im = sheet()
    if f < 2 or f >= 34:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (5, 0, 0),
        (10, -2, -2),
        (12, -2, -2),
        (15, 0, 0),
        (18, -2, -2),
        (20, -2, -2),
        (24, 0, 0),
        (26, 2, 1),
        (28, 2, 1),
        (34, 0, 0),
    )
    p = path(
        f,
        (1, 13, 14),
        (5, 12, 16),
        (7, 12, 15),
        (10, 10, 12),
        (12, 10, 12),
        (15, 12, 16),
        (19, 10, 11),
        (20, 10, 11),
        (23, 11, 14),
        (25, 14, 10),
        (28, 14, 11),
        (34, 13, 14),
    )
    legs = {}
    leg(legs, 1, 3, (13 + x, 10 + y), p)
    if f < 24:
        line(im, TWIST, (11, 17), (14, 16), p, (10, 16), (12, 17))
        line(im, ICE, (11, 16), p)
        dot(im, (12, 17), "f")
    elif f < 31:
        # Released silk recoils toward the ground, away from the toes.
        u = f - 24
        line(im, fade(TWIST, 1 - u / 7), (11 - u, 14 + u // 2), (12 - u, 17), (14 - u, 16))
    body(im, x, y, legs=legs)
    line(im, "g", legs[1, 3][0], p)
    if 4 <= f <= 23:
        px, py = p
        line(im, TWIST, (px - 1, py), (px - 1, py + 2), (px + 1, py + 2), (px + 1, py))
        dot(im, (px, py + 1), "k")
        dot(im, (px, py + 2), ICE)
    dot(im, p, "m")
    return im


def pluck(f):
    im = sheet()
    if f < 2 or f >= 34:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (8, 1, 0),
        (12, 2, -1),
        (17, 2, 0),
        (20, 1, -1),
        (25, 2, 0),
        (29, 1, 0),
        (34, 0, 0),
    )
    p = path(
        f,
        (1, 0, 8),
        (5, 3, 5),
        (8, 1, 3),
        (11, 4, 6),
        (13, 2, 4),
        (16, 1, 4),
        (19, 4, 6),
        (21, 2, 4),
        (23, 1, 4),
        (26, 4, 6),
        (28, 1, 4),
        (34, 0, 8),
    )
    q = (0, -3)
    r = (0, 16)
    end = (6 + x, 8 + y)
    c = min((f - 1) / 5, (34 - f) / 4, 1)
    line(im, fade(TWIST, c), q, p, r)
    line(im, fade(ICE, c), p, end)
    for start in (11, 19, 26):
        if start < f <= start + 5:
            t = (f - start) / 5
            for edge in (q, r):
                dot(im, (mix(p[0], edge[0], t), mix(p[1], edge[1], t)), "f")
    legs = {}
    leg(legs, -1, 1, (5, 6 + y), p)
    leg(legs, -1, 0, (4, 2 + y), (2, 2))
    body(im, x, y, legs=legs)
    dot(im, p, "m")
    return im


def bundle(f):
    # The warm fly arcs from left to right. Roll it between the hind
    # feet, crimp one end and pull the parcel behind the abdomen.
    im = sheet()
    if f < 2 or f > 32:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (7, 0, 1),
        (12, 1, 3),
        (19, 1, 3),
        (23, 1, 3),
        (26, 1, 2),
        (30, 0, 1),
        (34, 0, 0),
    )
    q, h = path(
        f,
        (2, 2, 2),
        (5, 3, -2),
        (7, 6, -1),
        (9, 10, -2),
        (11, 9, -1),
        (12, 8, 0),
        (15, 6, 0),
        (17, 8, -1),
        (19, 6, 0),
        (21, 8, -1),
        (23, 6, 0),
        (27, 7, 0),
        (29, 9, 3),
        (31, 8, 7),
    )
    legs = {}
    if 5 <= f <= 31:
        for s in (-1, 1):
            bend = other((3, 3), s)
            if f < 11:
                tip = path(f, (4, *other((0, 5), s)), (9, 7 + s * 4, -1), (11, 8 + s * 2, 1))
            elif f < 30:
                tip = (q + s * (2 + (f // 2) % 2), h + s * (1 if f // 2 % 2 else -1))
            else:
                tip = path(f, (29, 9 + 2 * s, 3), (32, *other((0, 5), s)))
            leg(legs, s, 0, bend, tip)

    def fly():
        if f < 19:
            block(im, q - 1, h - 1, (".u.", "kek", "kkk", ".k."))
            # A dark, warm prey body and paired membranous wings remain
            # distinct from the cold band of silk that follows them.
            flap = f % 2
            dot(im, (q, h + 1), GOLD)
            for side in (-1, 1):
                line(im, ICE, (q + side, h - 1), (q + 2 * side, h - 1 - flap))
                dot(im, (q + 2 * side, h - flap), "s")
                if 6 <= f <= 15:
                    dot(im, (q + 3 * side, h - 1 - flap), "f")
        else:
            block(im, q - 2, h - 3, ("..k..", ".kkk.", "kkbkk", "kkbkk", "kkbkk", ".kkk.", "..k.."))
        for m in range(min(5, (f - 10) // 2)):
            v = (0, 1, -1, 2, -2)[m]
            u = 1 if abs(v) < 2 else 0
            line(
                im,
                (175, 203, 201, 255) if m % 2 else "f",
                (q - u, h + v),
                (q + u, h + v - int(m == 1)),
            )
            dot(im, (q, h + v), "f" if v in (-1, 0) else (158, 186, 191))
        if f >= 19:
            line(im, "f", (q - 1, h + 1), (q + 1, h))
            dot(im, (q - 1, h - 1), "f")
        if 12 <= f < 28:
            line(im, TWIST, legs[-1 if f // 2 % 2 else 1, 0][1], (q, h))

    if 28 <= f <= 31:
        fly()
    body(im, x, y, legs=legs)
    if f < 28:
        fly()
    if 8 <= f < 29:
        for _, tip in legs.values():
            dot(im, tip, "m")
    return im


def brood(f):
    # The young scramble up alternate sides. Their little backs rise
    # together as the adult takes the load, then they spread out again.
    im = sheet()
    if f < 2 or f > 33:
        return body(im)
    y, h = path(
        f, (1, 0, 0), (5, 1, 0), (9, 2, 1), (13, 2, 0),
        (16, 3, -1), (20, 2, 0), (24, 1, 1), (29, 1, 0), (34, 0, 0),
    )
    body(im, 0, y, h)
    young = (
        (2, 20, 1, 10, 5),
        (4, 23, -1, 5, 5),
        (7, 25, -1, 7, 1),
    )
    for start, release, s, x, z in young:
        if not start <= f < release + 8:
            continue
        run = (2 if s < 0 else 13, 16)
        q, r = path(
            f,
            (start, *run),
            (start + 3, 7 + s * 5, 10),
            (start + 5, x + 2 * s, 7),
            (start + 7, x + h, z + y),
            (release, x + h, z + y),
            (release + 3, 7 + s * 5, 8),
            (release + 6, 7 + s * 5, 13),
            (release + 8, *run),
        )
        if 8 + y <= r <= 11 + y and 5 <= q <= 10:
            q = 12 if s > 0 else 3
        # Keep a pair of pointed limbs visible around each pale back.
        block(im, q - 2, r - 1, ("k.f.k", ".kfc.", "k.kkk"))
        if (f + start) % 2 and (f < start + 7 or f > release):
            dot(im, (q - s * 2, r), "s")
    return im


def wash(f):
    im = sheet()
    if not 2 <= f <= 32:
        return body(im)
    y, h = path(
        f,
        (1, 0, 0),
        (7, 1, -1),
        (12, 1, 0),
        (15, 1, 1),
        (20, 2, -1),
        (25, 1, 0),
        (30, 1, 1),
        (34, 0, 0),
    )
    legs = {}
    for s in (-1, 1):
        near = (6 if s == -1 else 9, 9 + y)
        p = path(
            f,
            (1, *other((2, 14), s)),
            (5, *other((4, 12), s)),
            (8, *near), (9, *near),
            (11, *other((3, 11), s)),
            (14, *other((4, 13), s)),
            (18, *near), (19, *near),
            (21, *other((3, 11), s)),
            (24, *other((4, 13), s)),
            (28, *near), (29, *near),
            (30, *other((3, 11), s)),
            (34, *other((2, 14), s)),
        )
        if s == 1:
            p = path(
                f,
                (1, *other((2, 14), s)),
                (5, 12, 11),
                (9, 12, 13),
                (13, *near), (14, *near),
                (16, 12, 11),
                (19, 11, 13),
                (23, *near), (24, *near),
                (27, 12, 11),
                (30, 11, 13),
                (34, 13, 14),
            )
        leg(legs, s, 3, other((3, 12 + y), s), p)
    body(im, 0, y, h, legs, fore=True)
    for bend, p in legs.values():
        line(im, "m", bend, p)
        dot(im, p, "f")
        dot(im, (p[0], p[1] + 1), "m")
    return im


def arch(f):
    im = sheet()
    if not 2 <= f <= 33:
        return body(im)
    y, h = path(
        f,
        (1, 0, 0),
        (4, 2, 0),
        (6, 1, 0),
        (10, -2, 0),
        (13, -2, -1),
        (17, -2, 1),
        (21, -2, -1),
        (24, -2, 1),
        (26, 0, 1),
        (28, 1, 0),
        (34, 0, 0),
    )
    legs = {}
    if 4 <= f < 30:
        for s in (-1, 1):
            q = other((2, 4), s)[0]
            beat = round(sin((f + 2 * s) * 0.78))
            knee = other((2, 5 + y), s)
            tip = path(
                f,
                (4, *other((0, 12), s)),
                (6, *other((0, 10), s)),
                (10, q, -2 + beat),
                (23, q, -2 + beat),
                (26, *other((0, 8), s)),
                (30, *other((0, 12), s)),
            )
            leg(legs, s, 2, knee, tip)
            leg(
                legs,
                s,
                3,
                other((2, 11 + y), s),
                path(
                    f,
                    (4, *other((2, 14), s)),
                    (6, *other((1, 12), s)),
                    (10, *other((0, 4 + beat), s)),
                    (23, *other((0, 4 + beat), s)),
                    (31, *other((2, 14), s)),
                ),
            )
    body(im, 0, y, h, legs)
    if 8 <= f < 27:
        block(im, 5, y + 10, ("krurrk", "kkuukk", "kfkkfk", ".f..f."))
        for knee, toe in legs.values():
            dot(im, toe, "s")
            dot(im, (toe[0], toe[1] + 1), "g")
    return im


def balloon(f):
    # Three windswept filaments lift the feet. The toes fold toward
    # the belly during the rising part and open before touchdown.
    im = sheet()
    if f < 2 or f > 32:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (5, 1, 2),
        (8, 2, 3),
        (10, 1, 2),
        (14, -1, 0),
        (17, -2, -1),
        (20, -1, -1),
        (24, 2, -1),
        (27, 1, 1),
        (30, -1, 0),
        (34, 0, 0),
    )
    tucked = (2 if abs(x) == 2 or 14 <= f <= 20 else 1) if 8 <= f <= 25 else None
    if tucked is None:
        x = round(x / 2)
    root = (8 + x, y + 1)
    for dx, dy, c in ((-5, 0, ICE), (-2, 1, TWIST), (4, 1, TWIST)):
        q, r = path(
            f,
            (1, 7, 2),
            (5, 6, 0),
            (8, 5, -3),
            (11, 7, -4),
            (14, 9, -4),
            (17, 9, -4),
            (20, 8, -4),
            (24, 5, -4),
            (27, 5, -2),
            (30, 8, -1),
            (33, 8, 1),
        )
        vx = q + dx
        u = min((f - 1) / 6, (33 - f) / 6, 1)
        point = (mix(root[0], vx, u), mix(root[1], r + dy, u))
        line(
            im,
            fade(c, u),
            root,
            (mix(root[0], vx, u * 0.65) + sin(f * 0.4), mix(root[1], r, u * 0.34)),
            point,
        )
    return body(im, x, y, air=tucked)


def nursery(f):
    # Rearward shift lets the front feet work under the fangs. The
    # inner hammock sags under a clutch before the eggs are gathered.
    im = sheet()
    if f < 2 or f > 33:
        return body(im)
    x, y = path(
        f,
        (1, 0, 0),
        (6, 0, -2),
        (11, 1, -2),
        (15, -1, -2),
        (19, 0, -2),
        (22, 1, -2),
        (25, -1, -2),
        (30, 1, -1),
        (34, 0, 0),
    )
    l = path(
        f,
        (1, 2, 14),
        (5, 1, 11),
        (9, 1, 10),
        (13, 0, 11),
        (16, 1, 10),
        (22, 0, 11),
        (26, 1, 10),
        (31, 2, 12),
        (34, 2, 14),
    )
    r = path(
        f,
        (1, 13, 14),
        (6, 14, 10),
        (12, 15, 11),
        (15, 14, 10),
        (19, 15, 11),
        (24, 14, 10),
        (30, 14, 12),
        (34, 13, 14),
    )
    legs = {(-1, 3): ((3, 10), l), (1, 3): ((12, 10), r)}
    height = path(f, (1, 13), (8, 16), (17, 19), (24, 19), (29, 17), (34, 13))[0]
    u = min((f - 1) / 6, (34 - f) / 6, 1)
    for i in range(2):
        line(
            im,
            fade(WISP if i else TWIST, u),
            l, (2, height - i - 2), (6, height - i),
            (10, height - i), (13, height - i - 2), r,
        )
    # Cluster rounded eggs like fruit in a sling. The second layer
    # settles in the gaps when the first three have pulled it down.
    for k, (tx, ty) in enumerate(((4, 3), (11, 3), (8, 2), (6, 6), (10, 6))):
        start = 4 + 2 * k
        release = 22 + k
        if f <= start or f >= release + 6:
            continue
        h = min((f - start) / 5, 1, (release + 6 - f) / 6)
        px = round(mix(x + 7, tx, h))
        py = round(mix(6, height - ty, h))
        block(im, px - 1, py - 1, (".fk", "ffc", "fck"))
    body(im, x, y, legs=legs)
    dot(im, l, "s")
    dot(im, r, "s")
    return im


ACTIONS = (wheel, drop, snag, pluck, bundle, brood, wash, arch, balloon, nursery)


def spider(index, t, body):
    # End poses share BODY with the ordinary sprite. The layers articulate
    # around the same six supporting feet when a pair works the thread.
    return ACTIONS[index](round(t * 35))

# Angular orchard-gold knees leave air above the ivory fangs. The
# left foreleg drops below the other foot at rest.
STAND = (
    {
        "k": "171420", "b": "433044", "d": "2f5c35", "g": "579843",
        "m": "99cf50", "c": "c5eb78", "s": "aace82", "f": "ffefbf",
        "e": "ff6035", "u": "942234", "r": "752843", "t": "2d1622",
        "a": "e77838", "h": "ffce6e",
    },
    (
        "................",
        "......kkkk......",
        "..gk.kcmmmk.kg..",
        ".s.k.kmmggk.k.s.",
        "k...kmmgggdk...k",
        "....kdgggddk....",
        ".hak.kdggdk.kah.",
        "k...k.kkkk.k...k",
        ".....krbbrk.....",
        "....brekkerb....",
        "..arbkuttukbra..",
        ".h..kffkkffk..h.",
        "k...g.f..f.g...k",
        ".k.k........k.k.",
        "...k............",
        "................",
    ),
)
