"""Idle stories for the brood frog, the dwarf caiman and the sima gecko.

Landmarks are in each native sprite's own coordinates. The 8 px margin is
for reach, never counted in the creature's footprint. Positive y is down.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw

BEHAVIORS = {
    "GinFrog": [
        "Gnat Catch",
        "Brood Scramble",
        "Throat Drums",
        "Eye Wash",
        "Spring and Land",
        "Sleepy Pile",
        "Flick a Leech",
        "Midge Cloud",
        "Dew Drop",
        "Side Shuffle",
    ],
    "Riverwarden": [
        "Basking Gape",
        "Eyes above Water",
        "Silver Catch",
        "Little Passenger",
        "Tail Sweep",
        "Shake the Weed",
        "Belly Roll",
        "Carry the Young",
        "Bubble Trail",
        "Lily Blind",
    ],
    "PrickleBrowGecko": [
        "Polish an Eye",
        "Nest Salute",
        "Shed Skin",
        "Tail Lure",
        "Beetle Stalk",
        "Sand Rub",
        "Push-up Display",
        "Tuck and Sleep",
        "Scratch an Itch",
        "Nest Litter",
    ],
}

INK = "#1e201c"
PINK, LIP = "#f28976", "#972e47"
GOLD, LIGHT = "#ffcf65", "#fff3c0"
WET, GLINT = "#65c4b7", "#c6f5d9"
MOSS, LIME, LEAF = "#416430", "#bef165", "#83ab39"
tau = 2 * pi


def unit(t):
    return min(1, max(0, t))


def ease(t, a, b):
    p = unit((t - a) / (b - a))
    return p * p * (3 - 2 * p)


def hold(t, a, b, c, d):
    return ease(t, a, b) * ease(t, d, c)


def arch(t):
    return 4 * unit(t) * (1 - unit(t))


def xy(x, y):
    return 8 + round(x), 8 + round(y)


class Pen:
    def __init__(self):
        self.im = Image.new("RGBA", (32, 32))
        self.d = ImageDraw.Draw(self.im)

    def dot(self, x, y, c):
        self.d.point(xy(x, y), fill=c)

    def line(self, col, *points):
        self.d.line([xy(*p) for p in points], fill=col)

    def oval(self, x, y, rx, ry, c, edge=None):
        x, y = xy(x, y)
        rx, ry = round(rx), round(ry)
        self.d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=c, outline=edge)

    def stamp(self, tile, x, y):
        self.im.alpha_composite(tile, xy(x, y))

    def piece(self, src, bounds, x=0, y=0):
        self.stamp(src.crop(bounds), bounds[0] + x, bounds[1] + y)


def bug(p, x, y, t):
    p.line(INK, (x - 1, y), (x + 1, y))
    p.dot(x, y, GOLD)
    if int(t * 35) % 2:
        p.dot(x - 1, y - 1, LIGHT)
        p.dot(x + 1, y - 1, LIGHT)
    else:
        p.dot(x, y - 1, GLINT)


def flecks(p, t, x, y, w, h, colors, n=7):
    for i in range(n):
        z = (t - i * 0.032) / (0.72 + (i % 3) * 0.07)
        if 0 < z < 1:
            px = x + w * z * (1 if i % 2 else -1) * (0.45 + (i * 3 % 7) * 0.11)
            py = y - h * arch(z) * (0.52 + (i * 7 % 5) * 0.12)
            p.dot(px, py, colors[i % len(colors)])


def tongue(p, x, y, u, v, bow=0):
    middle = ((x + u) / 2, (y + v) / 2 + bow)
    p.line(LIP, (x, y + 1), (middle[0], middle[1] + 1), (u, v + 1))
    p.line(PINK, (x, y), middle, (u, v))
    p.dot(u, v, LIGHT)


def froglet(p, x, y, closed=False, jump=False):
    p.oval(x, y, 2, 1, "#90ac64", INK)
    for s in (-1, 1):
        p.dot(x + s, y - 1, INK)
        if not closed:
            p.dot(x + s, y - 2, GOLD)
        p.dot(x + 2 * s, y + 1 + jump, INK)
    p.dot(x, y, LIGHT)


def frog_rig(p, b, x=0, y=0, lean=0, lift=0, blink=0, leg=0, steps=None, left=0, right=0):
    # Work from the planted toes up to independently moving eyes.
    x, y = round(x), round(y)
    u, v = x + round(lean), y + round(lift)
    copse = b.getpixel((3, 3))[3] > 0
    knee = 13 if copse else 12
    spread = round(leg)
    lx, rx = steps if steps is not None else (x - spread, x + spread)
    feet = ((0, 6, left, round(lx), 3), (9, 16, right, round(rx), 12))
    for lo, hi, raise_foot, foot, hip in feet:
        if foot != x or round(raise_foot):
            cx = hip + x
            cy = y + knee
            ex = hip + foot
            ey = cy + 1 - raise_foot
            p.line(INK, (cx, cy - 2), (ex, ey))
            p.line(b.getpixel((5, 7)), (cx, cy - 1), (ex, ey))
        if steps is None or not round(raise_foot):
            p.piece(b, (lo, knee, hi, 16), foot, y - raise_foot)
    # Keep the arch of the chest continuous as the head telescopes up.
    p.piece(b, (6, knee, 9, 16), x, y)
    for j in range(knee - 1, 7 + v - y, -1):
        a = (knee - 1 - j) / max(1, knee - 9 - v + y)
        row = knee - 1 - round(a * (knee - 9))
        p.piece(b, (0, row, 16, row + 1), x + (u - x) * a, j - row + y)
    p.piece(b, (0, 3, 16, 8), u, v)
    for s in [-1, 1]:
        a = (4 if s < 0 else 10) if copse else (5 if s < 0 else 11)
        if blink == 2 or blink == s:
            if copse:
                p.line("#e4aa62", (a - 1 + u, 5 + v), (a + 1 + u, 5 + v))
                p.line(INK, (a - 1 + u, 6 + v), (a + 1 + u, 6 + v))
            else:
                # Fold the raised eye into a pale lid above a dark crease.
                p.d.rectangle(
                    [xy(a - 2 + u, 4 + v), xy(a + 1 + u, 4 + v)], fill=(0, 0, 0, 0)
                )
                p.line(INK, (a - 2 + u, 5 + v), (a + 1 + u, 5 + v))
                p.line("#a4b496", (a - 1 + u, 5 + v), (a + u, 5 + v))
                p.line(INK, (a - 2 + u, 6 + v), (a + 1 + u, 6 + v))
        elif abs(lean) > 0.35:
            p.dot(a + u - (1 if lean < 0 else 0), 5 + v, GLINT)
    if steps is not None:
        # Keep the swinging foot visible in front of the belly.
        for lo, hi, raise_foot, foot, _ in feet:
            if round(raise_foot):
                p.piece(b, (lo, knee, hi, 16), foot, y - raise_foot)
    return 7 + u, (9 if copse else 8) + v


def shuffle_x(t):
    return -5 * hold(t, 0.09, 0.35, 0.56, 0.88)


def frog(p, b, i, t):
    def pose(**kw):
        return frog_rig(p, b, **kw)

    if i == 0:
        aim = hold(t, 0.03, 0.32, 0.62, 0.8)
        reach = hold(t, 0.38, 0.46, 0.49, 0.61)
        x, y = pose(lean=-2 * aim, lift=-aim - 2 * reach, blink=2 * (0.64 < t < 0.76))
        u, v = -8 + 13 * ease(t, 0, 0.44), 2 - 5 * ease(t, 0.04, 0.44) + sin(27 * t)
        if reach:
            tip = x + (u - x) * reach, y + (v - y) * reach
            tongue(p, x, y, *tip, 1 - reach)
            # The gnat flies freely until contact. Only the withdrawal carries it.
            if t >= 0.49:
                u, v = tip
        if 0 < t < 0.61:
            bug(p, u, v, t)
        if 0.61 < t < 0.83:
            p.oval(7, 10, 3, 1, "#f0edd3")
    elif i == 1:
        # A straggler misses the first landing and takes a second run at it.
        out = hold(t, 0.14, 0.39, 0.66, 0.91)
        pose(
            lean=2 * out,
            lift=out - arch((t - 0.66) / 0.22),
            blink=2 * (0.85 < t < 0.94),
        )
        if 0.032 < t < 0.968:
            z = hold(t, 0.03, 0.12, 0.89, 0.97)
            h = arch((t - 0.14) / 0.25) + arch((t - 0.66) / 0.25)
            froglet(
                p,
                8 + 10 * out,
                7 + 12 * out - 5 * z - 10 * h - 3 * arch((t - 0.44) / 0.15),
                jump=h > 0.4,
            )
    elif i == 2:
        air = hold(t, 0.02, 0.26, 0.66, 0.96)
        swell = air * (0.77 + 0.23 * cos(t * tau * 4))
        shut = 0.52 < t < 0.75
        x, lip = pose(lift=-2 * air, blink=2 * shut)
        if swell > 0.08:
            # Use the actual mouth on the native and Marsh bodies.
            # Grow down from the lip, stopping at the planted toe line.
            if not b.getpixel((3, 3))[3] and not shut and air > 0.33:
                for eye in (4, 10):
                    p.dot(eye, lip - 3, "#d6dec8")
            p.line(INK, (x - 3, lip), (x + 3, lip))
            depth = 1 + round(7 * swell)
            span = 1 + round(3 * swell)
            if depth <= 3:
                p.line("#edcf7d", (x - span, lip + 1), (x + span, lip + 1))
                return
            for row in range(1, depth + 1):
                y = lip + row
                r = min(span, 1 + row, depth - row + 2)
                p.line(INK, (x - r, y), (x + r, y))
                if row == depth:
                    break
                p.line("#b09a62", (x - r + 1, y), (x + r - 1, y))
                if row + 1 < depth:
                    p.line("#edcf7d", (x - r + 1, y), (x + max(0, r - 2), y))
                    if r >= 2 and 2 <= row <= 4:
                        p.line("#ffeaac", (x - r + 1, y), (x - 1, y))
            if depth >= 5:
                p.dot(x - 2, lip + 3, LIGHT)
    elif i == 3:
        for s, j in [(-1, 0.02), (1, 0.45)]:
            if j + 0.025 < t < j + 0.465:
                swipe = hold(t, j, j + 0.15, j + 0.27, j + 0.48)
                pose(lean=s * swipe, blink=s * (swipe > 0.76), lift=swipe)
                a, bx = 7.5 + s * 5, 7.5 + s * (5 - 3 * ease(t, j + 0.16, j + 0.34))
                by = 12 - 6 * swipe
                elbow = round(a) + s * (2 + round(2 * swipe))
                p.line(INK, (a, 12), (elbow, 10), (bx, by))
                wrist = b.getpixel((3, 7)) if b.getpixel((3, 3))[3] else "#a4b496"
                p.line(wrist, (round(a) - s, 12), (elbow - s, 10), (round(bx) - s, by))
                p.oval(bx, by, 2, 1, wrist, INK)
                for finger in [-1, 1]:
                    p.dot(bx + finger, by - 1, "#d6dec8")
                return
        pose()
    elif i == 4:
        jump = unit((t - 0.25) / 0.4)
        h = arch(jump)
        crouch = hold(t, 0.04, 0.17, 0.23, 0.31) + hold(t, 0.6, 0.68, 0.72, 0.91)
        tuck = arch((jump - 0.44) / 0.51)
        # Wind up low, kick back, draw the legs up for the landing.
        pose(
            y=-8 * h,
            lift=2 * crouch - 2 * h,
            leg=2 * crouch + 3 * h,
            left=-3 * h + 4 * tuck,
            right=-3 * h + 4 * tuck,
            blink=2 * (crouch > 0.55),
        )
        if h > 0.3:
            for side in (-1, 1):
                root = (7 + 5 * side, 10 - 8 * h)
                end = (7 + 10 * side, 13 - 11 * h - 3 * tuck)
                p.line(INK, root, end)
                p.line(b.getpixel((5, 7)), (root[0], root[1] - 1), (end[0], end[1] - 1))
                p.dot(end[0] + side, end[1], INK)
                p.dot(end[0] + side, end[1] - 2, INK)
        flecks(p, (t - 0.64) / 0.33, 8, 15, 13, 7, (GLINT, WET))
    elif i == 5:
        sleep = hold(t, 0.16, 0.38, 0.7, 0.87)
        pose(lift=2 * sleep, blink=2 * (sleep > 0.6))
        for j in range(3):
            z = hold(t, j * 0.09, j * 0.09 + 0.13, 0.8 - j * 0.08, 0.96 - j * 0.08)
            if z > 0.1:
                # Emerge at the outer edge of the head, not through the eyes.
                x = 3 + j * 4
                y = (
                    6
                    + round(2 * sleep)
                    - 3 * z
                    - 2 * arch(z)
                    + 0.62 * sin(j + 20 * t)
                    - 2 * (j == 1)
                )
                froglet(p, x, y, sleep > 0.78)
                if sleep > 0.78:
                    p.dot(x - 1, y, "#d6dec8")
                    p.dot(x, y + 1, "#90ac64")
    elif i == 6:
        vx = hold(t, 0.05, 0.3, 0.43, 0.66)
        kick = hold(t, 0.42, 0.48, 0.56, 0.76)
        pose(
            lean=2 * kick - 1 * vx,
            lift=-2 * kick,
            left=5 * kick,
            leg=2 * kick,
            blink=2 * (kick > 0.76),
        )
        if 0.04 < t < 0.7:
            u = unit((t - 0.46) / 0.22)
            x, y = -8 + 10 * vx, 14 - 4 * kick - 6 * arch(u)
            p.line("#341638", (x, y), (x - 2, y - 1 - sin(48 * t)), (x - 4, y))
            p.line("#b05168", (x - 1, y - 1), (x - 3, y - 1 - sin(48 * t)))
            # Give the wet back a short, connected rim against the dark mire.
            p.line("#ffb098", (x - 1, y - 1), (x - 2, y - 1 - sin(48 * t)))
        flecks(p, (t - 0.49) / 0.33, 1, 11, 6, 4, (WET, GLINT), 4)
    elif i == 7:
        shake = hold(t, 0.39, 0.46, 0.67, 0.78)
        pose(lean=2.35 * shake * sin(t * 64), lift=-shake, blink=2 * (shake > 0.22))
        for j in range(5):
            z = unit((t - j * 0.034) / 0.83)
            if 0 < z < 1:
                u, v = (
                    7 + (5 + 17 * (1 - arch(z))) * sin(j * 2 + z * 13),
                    -7 + 10 * arch(z) + 3 * sin(j + z * 17),
                )
                bug(p, u, v, t + 0.06 * j)
        flecks(p, (t - 0.51) / 0.35, 7, 7, 11, 7, (GLINT, WET))
    elif i == 8:
        tip = hold(t, 0.1, 0.29, 0.66, 0.85)
        blink = 1 * (0.32 < t < 0.48)
        x, y = pose(lean=tip, lift=1.5 * arch((t - 0.28) / 0.18) - tip, blink=blink)
        if 0 < t < 0.72:
            u = unit((t - 0.33) / 0.39)
            dx, dy = 12 + 7 * u, -6 + 10 * unit(t / 0.33) ** 2 + 9 * u - 8 * arch(u)
            z = hold(t, 0.45, 0.56, 0.59, 0.72)
            if z:
                if t >= 0.56:
                    dx, dy = x + 11 * z, y - 6 * z
                tongue(
                    p, x, y, x + (dx - x) * min(1, z * 2), y + (dy - y) * min(1, z * 2)
                )
            p.oval(dx, dy, 1, 2 if t < 0.32 else 1, WET, "#28728b")
            p.dot(dx, dy - 1, GLINT)
        flecks(p, (t - 0.33) / 0.23, 12, 4, 7, 4, (WET, GLINT), 4)
    else:
        run = hold(t, 0.01, 0.09, 0.32, 0.42) - hold(t, 0.48, 0.56, 0.87, 0.98)
        s = sin(t * tau * 4) * run
        # Keep each toe pad fixed between lifts, including the pause at -5.
        f = t * 35
        left = -3 * ease(f, 1, 5) - 2 * ease(f, 8, 13)
        left += 4 * ease(f, 22, 27) + ease(f, 30, 34)
        right = -5 * ease(f, 4, 9) + 2 * ease(f, 18, 22) + 3 * ease(f, 26, 31)
        pose(
            x=shuffle_x(t),
            lean=-2 * run,
            lift=-abs(s),
            steps=(left, right),
            left=3 * max(0, s),
            right=3 * max(0, -s),
            blink=-1 * (0.43 < t < 0.51),
        )


def warden_rig(p, b, x=0, y=0, lift=0, jaw=0, blink=False, step=0):
    """An articulated jaw and upper snout turn on the same hinge."""
    x, y = round(x), round(y)
    j, h = round(jaw), round(lift)
    if not j and not h:
        p.piece(b, (0, 8, 16, 14), x, y)
        eye = (x + 2, y + 10)
    else:
        p.piece(b, (6, 8, 16, 14), x, y)

        # Preserve silhouette length when the mouth opens by swinging the
        # teeth about the hinge rather than stretching the head vertically.
        def bone(angle):
            c, s = cos(angle), sin(angle)

            def at(n, v):
                return x + 6 + round((n - 6) * c - v * s), y + 12 + round(
                    (n - 6) * s + v * c
                )

            return at

        upper = bone(min(0.89, h * 0.135 + j * 0.073))
        lower = bone(h * 0.135 - j * 0.058)

        def solid(colour, *pts):
            p.d.polygon([xy(*a) for a in pts], fill=colour)

        if j:
            solid("#6d2435", upper(1, 0), upper(6, 0), lower(0, 0))
            p.line(PINK, lower(0, 0), lower(4, 0))
        solid("#96966e", lower(0, 0), lower(6, 0), lower(7, 1), lower(1, 1))
        p.line(INK, lower(0, 0), lower(1, 1), lower(4, 1))
        if j >= 4:
            p.line(LIGHT, lower(2, -1), lower(2, 0))
            p.dot(*lower(3, -1), PINK)

        # Eye ridge anchors the slant of the snout. Native 1px teeth.
        solid(
            INK,
            upper(0, 0),
            upper(0, -1),
            upper(2, -3),
            upper(3, -3),
            upper(4, -2),
            upper(6, -1),
            upper(7, 0),
        )
        p.line("#344632", upper(1, -1), upper(6, -1))
        p.dot(*upper(3, -2), "#526846")
        eye = upper(2, -2)
        for a in range(1, 4):
            p.dot(*upper(a, 0), LIGHT)
        if j >= 4:
            p.dot(*upper(1, 1), LIGHT)
            p.dot(*upper(3, 1), LIGHT)
    p.dot(*eye, INK if blink else "#ffc75a")
    for a, sign in ((3, 1), (10, -1)):
        s = sign * round(step)
        if s:
            p.line(INK, (x + a + 1, y + 13), (x + a + 1 + s, y + 14))
        p.piece(b, (a, 14, a + 4, 16), x + s, y)
    return eye


def wake(p, x, y, t, width):
    # A broken narrow highlight reads against the bank as well as water.
    for s in (-1, 1):
        offset = round(width)
        p.line("#296866", (x + s * (offset - 3), y), (x + s * (offset + 1), y))
        p.line(WET, (x + s * (offset - 4), y - 1), (x + s * offset, y - 1))
        p.dot(x + s * (offset - 1 + round(sin(t * 23))), y - 1, GLINT)
        if width > 7:
            p.dot(x + s * (offset + 2), y + 1, WET)
            p.dot(x + s * (offset - 5), y, GLINT)


def fish(p, x, y, t):
    p.oval(x, y, 3, 1, "#7acdda", "#143944")
    p.dot(x + 1, y, INK)
    p.dot(x, y - 1, GLINT)
    p.dot(x - 1, y - 2, "#2aa7b4")
    p.dot(x - 1, y, LIGHT)
    for k in [-1, 1]:
        p.line("#f4905b", (x - 3, y), (x - 4, y + k + sin(44 * t)))


def wagtail(p, x, y, t, flying):
    p.line(INK, (x - 1, y), (x - 1, y + 2))
    p.line(INK, (x + 1, y), (x + 1, y + 2))
    p.line(INK, (x + 1, y), (x + 4, y - 1 + sin(31 * t)))
    p.oval(x, y, 2, 1, LIGHT, INK)
    p.oval(x - 1, y - 2, 1, 1, "#fc9959", INK)
    p.dot(x - 1, y - 2, LIGHT)
    p.dot(x - 3, y - 2, GOLD)
    wing = sin(t * 43) * 3 if flying else 0
    p.line(INK, (x, y), (x + 3, y - 1 + wing))
    p.line("#8895ad", (x, y - 1), (x + 2, y - 2 + wing))


def basking_jaw(p, b, opening, blink=False, carry=0):
    # Keep the plated back and planted feet. The lower jaw fans down from
    # the cheek, marked by a pale edge below a darker tongue. A hatchling
    # rides on this same ledge, never crossing the parent's brow.
    up, down = round(2.4 * opening + carry), round(3.4 * opening - carry)
    if not (up or down):
        warden_rig(p, b, blink=blink)
        return
    p.piece(b, (6, 8, 16, 14))
    p.piece(b, (3, 14, 16, 16))
    tip = -round(2 * opening)
    roof = 12 - up
    chin = 12 + down
    # The hinge never travels. Keep the outer third of each lip broad
    # instead of turning both jaws into a pointed beak.
    for a in range(tip, 7):
        span = min(1, (6 - a) / 6)
        top = 12 - round(up * span)
        low = 12 + round(down * span)
        if a > tip:
            p.line("#8d3240", (a, top), (a, low))
        p.line(INK, (a, top - 2), (a, top))
        p.dot(a, top - 1, "#526846")
        p.dot(a, top, "#9fa26f" if a < 4 else "#72734a")
        p.dot(a, low + 1, INK)
        p.dot(a, low, LIGHT if a < 2 else "#bbab79")
        if low - top > 2 and a > tip + 1:
            p.dot(a, low - 1, PINK)
    p.dot(tip, roof - 1, INK)
    p.dot(tip + 1, roof - 2, "#9caa77")
    p.dot(tip, roof - 2, INK)
    ex, ey = 3, roof - 2
    p.line(INK, (ex - 2, ey), (ex - 1, ey - 1), (ex + 1, ey - 1), (ex + 2, ey + 1))
    # Back the eye with cheek through the high lift.
    p.line("#526846", (ex - 1, ey), (ex - 1, ey + 1), (ex + 2, ey + 1))
    p.dot(ex, ey, "#857d55" if blink else GOLD)
    p.dot(ex + 1, ey, "#526846")
    if opening > 0.42:
        p.line(LIGHT, (tip + 1, roof), (tip + 1, roof + 1))
        p.dot(tip + 3, roof, "#fff3c0")
        p.dot(tip, chin - 1, "#cfc28b")
        p.dot(tip + 1, chin, "#fff8db")


def surface_watch(p, b, t, depth):
    # The animal still occupies its cell. The eye, nostril and three scutes
    # break the surface even when the rest is hidden by the waterline.
    drop = round(4 * depth)
    warden_rig(p, b, y=drop)
    if depth:
        p.d.rectangle((0, 23, 31, 31), fill=(0, 0, 0, 0))
        if drop >= 2:
            # Keep a continuous bridge between the nostril and raised eye.
            # Only the plate tips break the water behind it.
            y = 12
            p.line(INK, (-2, y + 2), (-2, y), (0, y), (1, y + 1))
            p.line(INK, (0, y + 1), (2, y - 2), (4, y - 2), (6, y))
            p.line("#97a55b", (2, y - 1), (4, y - 1))
            p.line(INK, (1, y), (4, y))
            p.line("#a6ad6b", (-1, y + 1), (5, y + 1), (6, y + 2))
            p.dot(-1, y, "#dcc581")
            p.line("#e1dab1", (-1, y + 2), (2, y + 2))
            p.dot(2, y, LIGHT)
            p.dot(3, y, "#eca934")
            for x in (8, 10, 12):
                p.dot(x, 8 + drop, "#b7bf84")
                p.dot(x, 9 + drop, "#788752")
                p.dot(x + 1, 10 + drop, "#526846")
        ripple = round(2 * depth + sin(15 * t))
        for x in (-3 - ripple, 14 + ripple):
            p.line("#69b2a1", (x, 15), (x + 2, 15))
            p.dot(x + 1, 16, "#387875")
        p.line("#33796c", (4, 15), (6, 15))
        if 0.35 < t < 0.59:
            p.dot(1 - 6 * ease(t, 0.35, 0.59), 16, "#72aead")
    flecks(p, (t - 0.68) / 0.28, 8, 15, 11, 5, (GLINT, WET))


def carry_young(p, b, t):
    # A slow, voluntary approach and an unbroken sight of the small head
    # distinguish this from the snap and swallow of Silver Catch.
    gap = hold(t, 0.24, 0.41, 0.79, 0.93)
    lift = hold(t, 0.47, 0.58, 0.69, 0.8)
    basking_jaw(p, b, gap, blink=0.74 < t < 0.82, carry=2 * lift)
    if not 0.04 < t < 0.97:
        return
    enter = ease(t, 0.04, 0.4)
    leave = ease(t, 0.76, 0.97)
    x = round(-8 + 4 * enter + lift - 6 * leave)
    y = round(16 - 3 * enter - 2 * lift + 3 * leave + 0.6 * sin(31 * t) * (1 - gap))
    # Turn outwards and settle on the lower jaw. Keep the little head
    # beyond the teeth through the lift, with its own dark chin.
    if 0.31 < t < 0.39:
        p.oval(x, y - 1, 2, 2, "#91b168", INK)
        p.dot(x - 1, y - 1, GOLD)
        p.dot(x + 1, y - 1, GOLD)
        p.line(LIGHT, (x - 1, y), (x + 1, y))
        return
    sign = 1 if t < 0.31 else -1
    tail = x - 4 * sign
    p.line(INK, (tail - sign, y - 1 + sin(32 * t)), (tail, y), (x + 2 * sign, y))
    p.line("#a2b658", (x - 3 * sign, y), (x + sign, y))
    p.line(INK, (x - 3 * sign, y - 1), (x + sign, y - 1))
    p.line(INK, (x - sign, y - 2), (x + sign, y - 2))
    p.dot(x - 2 * sign, y - 2, "#abc673")
    p.dot(x - 3 * sign, y - 1, "#b0c562")
    p.dot(x, y - 1, GOLD)
    p.line("#d7e48a", (x + sign, y), (x + 2 * sign, y))
    p.line(INK, (x + 2 * sign, y + 1), (x - 2 * sign, y + 1))
    p.dot(x - 2 * sign, y + 2, INK)
    p.dot(x, y + 2, INK)


def caiman(p, b, i, t):
    def pose(**kw):
        return warden_rig(p, b, **kw)

    if i == 0:
        gasp = hold(t, 0.06, 0.38, 0.66, 0.91)
        stretch = hold(t, 0.50, 0.57, 0.66, 0.74)
        basking_jaw(p, b, gasp + 0.07 * stretch, blink=0.52 < t < 0.65)
        if 0.4 < t < 0.72:
            # One thread pulls away from the tooth, clear of the lower jaw.
            drop = ease(t, 0.59, 0.72)
            if not drop:
                p.line(WET, (-2, 11), (-3, 12 + sin(13 * t)))
            p.dot(-3, 12 + sin(13 * t) + 6 * drop, GLINT)
    elif i == 1:
        surface_watch(p, b, t, hold(t, 0.04, 0.26, 0.63, 0.93))
    elif i == 2:
        coil = hold(t, 0.06, 0.19, 0.32, 0.4)
        catch = hold(t, 0.32, 0.43, 0.56, 0.87)
        raise_chin = hold(t, 0.32, 0.44, 0.6, 0.75)
        gape = hold(t, 0.31, 0.4, 0.425, 0.49)
        _, y = pose(
            x=coil - 4 * catch,
            lift=4 * raise_chin - coil,
            jaw=gape * 7,
            blink=0.45 < t < 0.56,
            step=sin(22 * t) * catch,
        )
        flecks(p, (t - 0.19) / 0.33, -4, 15, 5, 7, (WET, GLINT), 5)
        if 0.145 < t < 0.55:
            z = unit((t - 0.15) / 0.31)
            u = -8 + 6 * z + ease(t, 0.48, 0.55) * 2
            # Descend to the lip instead of crossing the brow. The leading
            # half passes behind the jaws before only the fork remains.
            v = 16 - 9 * z - 6 * arch(z) + 5 * ease(z, 0.49, 0.845) - 2 * ease(z, 0.845, 1)
            if t < 0.46:
                catch_layer = Pen()
                fish(catch_layer, u, v, t)
                end = 8 + round(1 - 3 * ease(t, 0.38, 0.45))
                p.im.alpha_composite(catch_layer.im.crop((0, 0, end, 32)))
            else:
                # The last visible bit is the fork of the tail.
                for s in [-1, 1]:
                    p.line("#f4905b", (u - 1, y + 2), (u - 4, y + s * 2 + 2))
        if 0.61 < t < 0.89:
            p.oval(4, 12, 2, round(arch((t - 0.61) / 0.28) * 2), "#96966e")
    elif i == 3:
        tip = hold(t, 0.52, 0.62, 0.74, 0.95)
        pose(
            lift=-tip + 3 * arch((t - 0.68) / 0.17),
            blink=0.27 < t < 0.43 or 0.56 < t < 0.67,
        )
        enter = unit(t / 0.23)
        hop = unit((t - 0.36) / 0.19)
        leave = unit((t - 0.68) / 0.31)
        x = 20 - 10 * enter - 8 * hop - 6 * leave
        y = -7 + 13 * enter - 4 * arch(hop) + hop + tip - 13 * leave
        if 0.03 < t < 0.96:
            wagtail(p, x, y, t, 0 < enter < 1 or 0 < leave < 1)
    elif i == 4:
        z = hold(t, 0.02, 0.31, 0.66, 0.89)
        lash = sin((t - 0.18) * tau * 2) * z
        if z:
            # Bent tail behind the back. The tip follows the base by a beat.
            for n in range(17):
                q = n / 16
                dx = 13 + 7 * z * sin(pi * q * 0.78)
                dy = 12 - q * z * 5 + q * q * 8 * sin(13 * t - 2 * q)
                if z < 0.8:
                    dy = 12 + (dy - 12) * z
                if q < 0.48:
                    p.oval(dx, dy, 2, 2, "#526846", INK)
                else:
                    p.oval(dx, dy, 1, 1, "#96966e", INK)
                if n % 3 == 0:
                    p.dot(dx, dy - 1, "#96966e")
                if q >= 0.45 and z > 0.4:
                    p.line("#c5c58a", previous, (dx, dy))
                previous = (dx, dy)
            if z > 0.5:
                p.dot(dx, dy, LIGHT)
        pose(x=-z, lift=lash * 2, blink=lash < -0.72)
        flecks(p, (t - 0.4) / 0.46, 17, 14, 6, 8, (WET, GLINT))
    elif i == 5:
        shake = hold(t, 0.35, 0.42, 0.64, 0.74)
        x, y = pose(
            x=2 * shake * sin(62 * t),
            lift=hold(t, 0.1, 0.22, 0.66, 0.85) * 2 + shake * 2 * sin(52 * t),
            blink=shake > 0.4,
        )
        z = unit((t - 0.08) / 0.2)
        fling = unit((t - 0.55) / 0.37)
        if 0.08 < t < 0.92:
            u = x - 10 + 10 * z + 21 * fling
            v = y - 1 - 8 * arch(fling)
            for k in range(2):
                p.line(
                    MOSS,
                    (u - 1, v),
                    (u + 3 + k, v + 1),
                    (u + 5 + k + 2 * sin(32 * t), v + 6),
                )
            p.oval(u, v - 1, 3, 1, LEAF, MOSS)
            p.line(LIME, (u - 2, v - 1), (u + 1, v - 1))
            p.dot(u + 4 + 2 * sin(32 * t), v + 5, LIME)
        flecks(p, (t - 0.58) / 0.32, 5, 7, 10, 5, (WET, LEAF, LIME))
    elif i == 6:
        # Roll across the long axis, revealing a pale segmented belly.
        z = unit((t - 0.1) / 0.79)
        angle = tau * z
        up = (1 - cos(angle)) * 0.5
        if up < 0.16:
            pose(lift=9 * up, step=sin(angle) * 2)
        else:
            cy = 12 - round(2 * up)
            x = round(2 * sin(angle))
            # Two pairs of folded elbows and a trailing taper keep the
            # inverted silhouette distinct from a six-legged beetle.
            p.line(INK, (x + 13, cy - 1), (x + 17, cy), (x + 20, cy + sin(angle) * 2))
            p.line("#526846", (x + 13, cy), (x + 17, cy))
            p.line(INK, (x + 13, cy + 1), (x + 17, cy + 1))
            for a in (5, 12):
                for s in (-1, 1):
                    u = x + a + sin(32 * t + a)
                    v = cy + s * (2 + 3 * up)
                    toe = -1 if a == 5 else 1
                    elbow = (u - toe, v - s)
                    p.line(INK, (x + a, cy), elbow, (u, v), (u + 2 * toe, v))
                    p.dot(u, v - s, "#526846")
            p.oval(9 + x, cy, 6, 3, "#526846", INK)
            p.oval(3 + x, cy, 4, 2, "#96966e", INK)
            p.dot(1 + x, cy, INK)
            p.line(LIGHT, (x, cy - 1), (x + 3, cy - 1))
            p.oval(9 + x, cy + 2 * sin(angle), 5, 2, "#b7b284", "#96966e")
            for a in [6, 9, 12]:
                p.line(
                    "#878560",
                    (x + a, cy - 1 + 2 * sin(angle)),
                    (x + a, cy + 1 + 2 * sin(angle)),
                )
        if 0.1 < t < 0.93:
            wake(p, 7, 16, t, 7 + 3 * up)
        flecks(p, (t - 0.19) / 0.34, 10, 15, 13, 10, (WET, GLINT))
        flecks(p, (t - 0.67) / 0.31, 6, 15, 12, 8, (WET, GLINT))
    elif i == 7:
        carry_young(p, b, t)
    elif i == 8:
        breath = hold(t, 0.03, 0.19, 0.64, 0.89)
        pose(lift=-2 * breath + sin(41 * t) * breath, blink=breath > 0.8)
        if breath:
            wake(p, 4, 16, t, 5 + 2 * breath + sin(t * 28))
        for j in range(4):
            z = (t - j * 0.14 - 0.07) / 0.46
            if 0 < z < 0.85:
                u = 1 + 1.5 * sin(8 * z + j) - z * 3
                v = 10 - 13 * z
                size = 1 + int(j % 2 and z > 0.26)
                p.oval(u, v, size, size, None, WET)
                p.dot(u, v - size, GLINT)
            elif 0.85 <= z < 1:
                flecks(p, (z - 0.85) / 0.15, -2, -1, 4, 3, (GLINT, WET), 4)
    else:
        advance = hold(t, 0.1, 0.31, 0.64, 0.89)
        flip = hold(t, 0.55, 0.66, 0.69, 0.82)
        _, y = pose(x=-advance, lift=4 * flip - 2 * advance, blink=0.31 < t < 0.56)
        if 0.01 < t < 0.93:
            u = -11 + 14 * ease(t, 0.01, 0.36) + 25 * ease(t, 0.53, 0.95)
            v = y - 1 - 7 * arch((t - 0.53) / 0.4)
            p.oval(u, v, 5, 2, LEAF, MOSS)
            p.line(LIME, (u - 3, v), (u, v), (u + 2, v + 1))
            p.oval(u + 1, v - 2, 2, 1, "#f187a0", "#843c49")
            p.dot(u + 1, v - 3, LIGHT)
            p.dot(u + 1, v - 2, GOLD)
        flecks(p, (t - 0.57) / 0.32, 3, 10, 11, 5, (WET, GLINT))


NAVY, BLUE, SKY = "#25334d", "#3a5071", "#697e92"
AMBER = "#da8d3f"


def gecko_rig(
    p, b, x=0, y=0, reach=0, lift=0, tail=0, brace=0, foot=0, blink=False, spines=0
):
    x, y = round(x), round(y)
    # The tail swings about a fixed hip. The breast and raised head can
    # stretch forward while the hind foot keeps its grip on the ground.
    u, v = round(reach), round(lift)
    if abs(tail) > 0.5:
        lobe = Pen()
        lobe.piece(b, (0, 2, 6, 11))
        p.stamp(lobe.im.rotate(tail, center=(13.5, 17.5)), x - 8, y - 8)
        p.oval(x + 5, y + 9, 2, 1, NAVY, INK)
    else:
        p.piece(b, (0, 2, 6, 11), x, y)
    # Splayed feet stay under the moving elbows. Leave the front and
    # rear legs free to fold towards opposite sides of the chest.
    fore, back = round(brace), round(foot)
    if back:
        p.line(INK, (x + 6, y + 10), (x + 4 + back, y + 12))
        p.line(BLUE, (x + 6, y + 10), (x + 5 + back, y + 12))
    p.piece(b, (0, 11, 9, 15), x + back, y)
    if fore or u or v:
        p.line(INK, (x + 11 + u, y + 10 - v), (x + 12 + fore, y + 12))
        p.line(BLUE, (x + 12 + u, y + 10 - v), (x + 13 + fore, y + 12))
        p.line(INK, (x + 13 + u, y + 10 - v), (x + 14 + fore, y + 12))
    p.piece(b, (9, 11, 16, 15), x + fore, y)
    # The skull is three pixels lower at rest. Telescope the shoulder
    # up for the display, folding it under the jaw on a crouch.
    v = max(-2, v)
    for row in range(10, 8 - v, -1):
        strength = (10 - row) / max(1, 1 + v)
        source = 10 - round(strength)
        p.piece(b, (6, source, 16, source + 1), x + u * strength, y + row - source)
    if v < 0:
        p.oval(x + 7, y + 10, 3, 1, BLUE)
    p.piece(b, (6, 0, 16, 9), x + u, y - v)
    ex, ey = x + 11 + u, y + 7 - v
    if blink:
        p.line(INK, (ex - 1, ey), (ex + 1, ey))
    if spines > 0.15:
        for side in (-1, 1):
            a = ex + side
            dx = side * spines * 2
            top = ey - 2 - (5 if side < 0 else 4) * spines
            p.line(INK, (a - 1, ey - 2), (a + dx, top), (a + 1, ey - 2))
            p.line(SKY, (a, ey - 2), (a + dx, top + 1))
            p.dot(a + dx, top, GOLD)
    return ex, ey


def fan(p, x, y, size):
    for j in range(5):
        a = x - 1 + j
        extent = round((2, 4, 5, 5, 3)[j] * size)
        if extent > 0:
            p.line("#b34a29" if j % 2 else AMBER, (a, y), (a + extent // 2, y + extent))
            p.dot(a + extent // 2, y + extent, GOLD)


def gecko(p, b, i, t):
    def pose(**kw):
        return gecko_rig(p, b, **kw)

    if i == 0:
        # Lick in an arc, first up along the cheek, then across the eye.
        for s in [0.07, 0.49]:
            if s < t < s + 0.41:
                phase = unit((t - s) / 0.41)
                z = hold(phase, 0.03, 0.28, 0.77, 0.98)
                x, y = pose(lift=1.5 * z, reach=-z, tail=13 * z)
                if z:
                    curl = ease(phase, 0.28, 0.7)
                    tip = (x + 2 + z * (4 - 7 * curl), y + 2 - 4 * z)
                    p.line(LIP, (x + 2, y + 2), (x + 3 + 3 * z, y + 1), tip)
                    p.line(PINK, (x + 1, y + 2), (x + 2 + 3 * z, y + 1), tip)
                    p.dot(*tip, LIGHT)
                return
        pose()
    elif i == 1:
        # Show the crown, first high, then lowered over the eye.
        set_foot = hold(t, 0.01, 0.14, 0.8, 0.99)
        rise = hold(t, 0.16, 0.27, 0.47, 0.8)
        fan_out = hold(t, 0.09, 0.23, 0.67, 0.87)
        x, y = pose(
            reach=2 * set_foot,
            lift=3 * rise - 1.5 * set_foot,
            tail=34 * set_foot + 12 * sin(36 * t) * rise,
            spines=fan_out,
            foot=-set_foot,
            brace=2 * set_foot,
        )
        fan(p, x, y + 2, fan_out * 0.65)
    elif i == 2:
        curl = hold(t, 0.03, 0.22, 0.48, 0.74)
        stretch = hold(t, 0.37, 0.54, 0.67, 0.92)
        pose(
            reach=3 * stretch - 1.5 * curl,
            lift=2 * stretch - curl,
            brace=stretch,
            tail=38 * curl - 12 * stretch,
            blink=0.3 < t < 0.57,
        )
        if 0.04 < t < 0.88:
            # Pale parchment cracks away from the nape, caught on the
            # prickles until the forward jerk. The slough peels in strips.
            u = unit((t - 0.05) / 0.35)
            w = unit((t - 0.39) / 0.49)
            for k in range(8):
                z = unit(w * 1.5 - k * 0.069)
                if k / 9 > u or z >= 0.94:
                    continue
                xx = 11 - k - 17 * z
                yy = 5 + k * 0.75 - 7 * arch(z) + z * 6 + 1.1 * sin(29 * z + 0.6 * k)
                p.line("#98aea5", (xx, yy), (xx + 1, yy + 2))
                p.dot(xx, yy, "#e1dcc1")
                if 0.07 < z < 0.87:
                    p.dot(xx + 2, yy + 4 + 3 * z, LIGHT)
    elif i == 3:
        # Keep the hip planted. The narrow hooked tip follows the heavy
        # base by one frame, then a small visitor tracks the last flick.
        z = hold(t, 0.02, 0.19, 0.68, 0.95)
        flick = sin(28 * t)
        follow = sin(28 * t - 0.8)
        if z < 0.25:
            pose(tail=(58 + 32 * flick) * z)
        else:
            # Draw behind the torso, replacing only the original tail cutout.
            body = b.copy()
            body.paste((0, 0, 0, 0), (0, 2, 6, 11))
            root = (5, 9)
            bend = (2 - 2 * z, 7 + z)
            curl = (2 - z * (5 + 0.35 * flick), 5 + z * (0.5 + flick))
            hook = (2 - z * (4 + 0.5 * flick), 3 + 1.5 * z * flick)
            end = (2 - z * (1.5 - 1.1 * follow), 2 + z * (1.8 * flick - 1))
            path = [root, (3, 9), bend, curl, hook, end]
            for u, v in path[:3]:
                p.oval(u, v, 2, 2, INK)
            for dx, dy in ((-1, 0), (1, 0), (0, 1), (0, -1)):
                p.line(INK, *((u + dx, v + dy) for u, v in path))
            p.line(NAVY, *((u, v + 1) for u, v in path[:4]))
            p.line(BLUE, *path)
            p.line(SKY, *((u, v - 1) for u, v in path[:3]))
            p.line(SKY, curl, hook, end)
            p.line(GLINT, (end[0] - 1, end[1] + 1), end)
            gecko_rig(p, body, lift=-1.5 * z, reach=-z, brace=2 * z)
        if 0.03 < t < 0.93:
            s = hold(t, 0.04, 0.42, 0.64, 0.94)
            drift = sin(28 * t - 1.6)
            x = -7 + (5 + drift) * s
            y = -2 + (drift - 3) * s
            p.line(INK, (x, y), (x + 1, y))
            p.dot(x + 1, y, AMBER)
            p.dot(x + int(t * 35) % 2, y - 1, GLINT)
    elif i == 4:
        coil = hold(t, 0.05, 0.28, 0.39, 0.49)
        snap = hold(t, 0.39, 0.5, 0.58, 0.76)
        leap = arch((t - 0.39) / 0.15)
        x, y = pose(
            x=5 * snap,
            y=-3 * leap,
            reach=2 * snap - coil,
            lift=-3 * coil - 3 * snap + 2 * arch((t - 0.68) / 0.23),
            brace=snap + leap,
            tail=60 * coil + 36 * snap,
            foot=-2 * leap,
        )
        if 0.06 < t < 0.61:
            q = unit((t - 0.07) / 0.42)
            xx = 25 - 7 * q + sin(24 * t)
            yy = 14 - round(sin(60 * t) * 0.62) - 5 * ease(t, 0.43, 0.56)
            p.oval(xx, yy, 2, 1, "#ce4c2b", INK)
            p.dot(xx, yy, GOLD)
            p.dot(xx - 2, yy - 2, INK)
            p.dot(xx + 1, yy + 2, INK)
            if t > 0.47:
                tongue(p, x + 2, y + 2, xx, yy)
        flecks(p, (t - 0.5) / 0.32, 17, 14, 6, 3, ("#d58c4c", GOLD, "#785441"), 4)
    elif i == 5:
        # Rub one flank down into the grit. The tail wriggles first, then
        # a push of the hind feet sends a fan of grains over the neck.
        sand = hold(t, 0.04, 0.21, 0.73, 0.96)
        tremor = sin(49 * t) * sand
        pose(
            y=1.3 * sand,
            reach=2 * sand + tremor,
            lift=-3 * sand + tremor,
            brace=3 * sand,
            foot=-sand + tremor,
            tail=59 * sand + 21 * tremor,
            blink=sand > 0.75,
        )
        for a in [0.14, 0.31, 0.5, 0.65]:
            flecks(
                p, (t - a) / 0.33, 6, 15, 14, 10, ("#ce9550", "#976a47", "#f8d578"), 9
            )
    elif i == 6:
        display = hold(t, 0.05, 0.24, 0.69, 0.96)
        high = display * (0.5 + 0.5 * cos(t * tau * 3))
        x, y = pose(
            lift=5 * high - display,
            reach=display,
            brace=2 * display,
            tail=22 * display - 9 * high,
            foot=-display,
        )
        fan(p, x, y + 2, 0.75 * display + 0.55 * high)
    elif i == 7:
        tired = hold(t, 0.04, 0.38, 0.72, 0.98)
        angle = hold(t, 0.16, 0.44, 0.7, 0.96)
        pose(
            lift=-3 * tired,
            reach=-tired,
            brace=-2 * tired,
            tail=85 * angle,
            blink=tired > 0.8 or 0.14 < t < 0.2,
        )
        if angle:
            # From behind the hip the tip coils round in front of the toes.
            for j in range(round(20 * angle)):
                a = j * 2.8 / 19
                dx = 5 - 6 * cos(a)
                dy = 9 + 5 * sin(a)
                p.oval(dx, dy, 2 if j < 12 else 1, 1, NAVY, INK)
                if j % 2 == 0:
                    p.dot(dx, dy, BLUE)
            if angle > 0.86:
                p.dot(dx, dy, SKY)
    elif i == 8:
        h = hold(t, 0.1, 0.31, 0.71, 0.89)
        beat = sin(t * tau * 5) * h
        pose(lift=2 * h + beat, reach=-h, blink=h > 0.8, tail=32 * h)
        if h:
            elbow = (4 - 2 * h, 12 - 4 * h)
            hand = (5 + 4 * h + beat, 13 - 7 * h + beat)
            for off, col in [(-1, INK), (1, INK), (0, BLUE)]:
                p.line(
                    col,
                    (6, 11 + off),
                    (elbow[0], elbow[1] + off),
                    (hand[0], hand[1] + off),
                )
            for d in range(3):
                p.dot(hand[0] + 1, hand[1] + d - 1, SKY if d == 1 else GOLD)
        flecks(p, (t - 0.55) / 0.34, 8, 6, 6, 5, (GOLD, AMBER), 3)
    else:
        work = hold(t, 0.04, 0.19, 0.69, 0.94)
        kick = work * (0.5 + 0.5 * sin(t * tau * 3))
        pose(
            lift=-2 * work, reach=2 * kick, foot=-4 * kick, brace=work, tail=-13 * work
        )
        for start in [0.03, 0.36, 0.635]:
            z = (t - start) / 0.30
            if 0 < z < 1:
                u, v = 2 - 13 * z, 14 - 5 * arch(z)
                p.line("#452c28", (u - 2, v - 1), (u, v), (u + 2, v + 1))
                p.oval(u, v, 1, 1, "#91552f", "#492d20")
                p.line("#d99b49", (u - 1, v - 1), (u + 1, v))
                flecks(p, z, 3, 14, 7, 3, ("#b68146", "#70462d", "#975430"), 4)


def draw(species, index, t, body):
    p = Pen()
    if t <= 0 or t >= 1:
        p.stamp(body, 0, 0)
    else:
        {"GinFrog": frog, "Riverwarden": caiman, "PrickleBrowGecko": gecko}[species](
            p, body, index, t
        )
    return p.im
