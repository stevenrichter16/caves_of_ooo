"""Idle stories for the brood frog, the dwarf caiman and the sima gecko.

Landmarks are in each native sprite's own coordinates. The 8 px margin is
for reach, never counted in the creature's footprint. Positive y is down.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw

from pricklebrow import gecko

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


def frog_rig(
    p, b, x=0, y=0, lean=0, lift=0, blink=0, leg=0, steps=None,
    left=0, right=0, airborne=False,
):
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
            if airborne:
                # Catch the same light as the pads on the shin and knee.
                side = -1 if hip == 3 else 1
                shin = "#ffe694" if copse else "#d6dec8"
                p.line(INK, (cx + side, cy - 2), (ex + side, ey))
                p.line(shin, (cx, cy - 1), (ex, ey))
                p.dot(ex - side, ey - 1, b.getpixel((6, 9)))
            else:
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
        # Intercept off the left cheek, clear of the two raised eyes.
        u, v = -6 + 3 * ease(t, 0, 0.44), 2 - 4 * ease(t, 0.04, 0.44) + sin(27 * t)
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
            airborne=h > 0.3,
            left=-3 * h + 4 * tuck,
            right=-3 * h + 4 * tuck,
            blink=2 * (crouch > 0.55),
        )
        if h > 0.3:
            for side in (-1, 1):
                root = (7 + 5 * side, 10 - 8 * h)
                end = (7 + 10 * side, 13 - 11 * h - 3 * tuck)
                elbow = (root[0] + 2 * side, root[1] + 2 - h - 3 * tuck)
                p.line(INK, root, elbow, end)
                p.line("#8eac82", (root[0], root[1] - 1),
                       (elbow[0], elbow[1] - 1), (end[0], end[1] - 1))
                p.dot(end[0] + side, end[1], INK)
                p.dot(end[0] + side, end[1] - 2, INK)
                p.dot(end[0], end[1] - 1, "#eee5bc")
        flecks(p, (t - 0.64) / 0.33, 8, 15, 13, 7, (GLINT, WET))
    elif i == 5:
        sleep = hold(t, 0.16, 0.38, 0.7, 0.87)
        pose(lift=2 * sleep, blink=2 * (sleep > 0.6))
        # The common frog loses a pixel of height as its lids fold. Keep the
        # resting toes on the painted brow throughout the blink.
        brow = p.im.getbbox()[1] - 8
        perch = max(2 + round(2 * sleep), brow - 2)
        for j in range(3):
            z = hold(t, j * 0.09, j * 0.09 + 0.13, 0.8 - j * 0.08, 0.96 - j * 0.08)
            if z > 0.1:
                # Outboard knees make room for three distinct faces above
                # the adult's closed lids. The last arrival settles between.
                side = (-1, 1, 0)[j]
                x = 7 + side * (5 + (1 - z) * 4)
                y = perch - (j == 2)
                y += (1 - z) * 4 - arch(z) * 4
                sleeping = 0.32 + j * 0.06 < t < 0.77 - j * 0.055
                froglet(p, x, y, sleeping)
                p.line("#91c36c", (x - 1, y), (x + 1, y))
                p.dot(x, y + 1, "#e1eb9d")
                for foot in (-1, 1):
                    p.dot(x + 2 * foot, y - 2, INK)
                    p.dot(x + foot, y - 2, "#c4d88f" if sleeping else GOLD)
                    p.dot(x + 2 * foot, y, "#649156")
                    p.dot(x + 2 * foot, y + 1, INK)
                    p.dot(x + foot, y + 1, "#c3c87c")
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
            # Catch on the rebound. Hold that point for one beat before
            # drawing the drop straight back along the tongue.
            contact = 19 / 35
            u = unit((min(t, contact) - 0.33) / 0.39)
            dx, dy = 12 + 7 * u, -6 + 10 * unit(t / 0.33) ** 2 + 9 * u - 8 * arch(u)
            z = hold(t, 0.45, 0.56, 0.59, 0.72)
            if z:
                if t >= contact:
                    dx, dy = x + (dx - x) * z, y + (dy - y) * z
                reach = 1 if t >= contact else min(1, z * 2)
                tongue(p, x, y, x + (dx - x) * reach, y + (dy - y) * reach)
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
    """Keep the raised eye over the hinge, a full snout behind the nostril."""
    x, y = round(x), round(y)
    j, h = round(jaw), round(lift)
    # Back and folded tail. The ankle slivers belong to the feet.
    p.piece(b, (7, 0, 16, 14), x, y)
    if not j and not h:
        p.piece(b, (0, 0, 7, 14), x, y)
        p.piece(b, (1, 14, 3, 15), x, y)
        eye = (x + 7, y + 7)
    else:
        # Remove the resting iris before the moving one is placed.
        p.line("#243235", (x + 7, y + 7), (x + 8, y + 7))

        def bone(angle):
            c, s = cos(angle), sin(angle)

            def at(n, v):
                return x + 7 + round((n - 7) * c - v * s), y + 11 + round(
                    (n - 7) * s + v * c
                )

            return at

        upper = bone(min(0.82, h * 0.12 + j * 0.058))
        lower = bone(h * 0.12 - j * 0.064)

        def solid(colour, *pts):
            p.d.polygon([xy(*a) for a in pts], fill=colour)

        # Back the open jaws with a dark palate and put the tongue inside.
        solid("#6d2435" if j else INK, upper(1, 0), upper(7, 0), lower(6, 2), lower(0, 2))
        solid(INK, lower(0, 2), lower(7, 1), lower(7, 3), lower(1, 3))
        p.line("#c0f0cc", lower(0, 2), lower(3, 2), lower(6, 2))
        if j:
            p.line(PINK, lower(1, 1), lower(4, 1))
            p.dot(*lower(1, 1), LIGHT)

        # The bite rotates around the cheek. Keep the brow anchored to
        # the armoured back while the tip of the muzzle makes its arc.
        solid(
            INK, upper(0, 0), upper(0, -2), upper(1, -3),
            upper(3, -2), (x + 6, y + 6), (x + 8, y + 8),
            (x + 8, y + 11), upper(6, 1),
        )
        p.line("#bedfa2", upper(1, -1), upper(4, -1), upper(6, -1))
        p.dot(*upper(1, -2), "#fffbc4")
        eye = (x + 7, y + 7 - round(0.35 * h))
        p.dot(eye[0] - 1, eye[1] - 1, "#c0f0cc")
        p.line("#afdcbb", (x + 5, y + 9), (x + 8, y + 9))
        for a in (1, 3, 5):
            p.dot(*upper(a, 0), "#fff4b3")
        if j > 3:
            p.dot(*upper(1, 1), LIGHT)
    p.dot(*eye, INK if blink else "#ffffef")
    p.dot(eye[0] + 1, eye[1], INK if blink else "#ffda50")
    for a, width, sign in ((3, 5, 1), (9, 5, -1)):
        s = sign * round(step)
        if s:
            p.line(INK, (x + a + 1, y + 13), (x + a + 1 + s, y + 14))
        p.piece(b, (a, 14, a + width, 16), x + s, y)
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
    p.oval(x - 1, y - 2, 1, 1, LIGHT, INK)
    p.dot(x - 3, y - 2, GOLD)
    wing = sin(t * 43) * 3 if flying else 0
    p.line(INK, (x, y), (x + 3, y - 1 + wing))
    # Reeds behind the perch fragment isolated light pixels. Keep the
    # breast together under the rusty chin as the wing changes angle.
    p.dot(x - 1, y - 1, "#e5773c")
    p.line(LIGHT, (x - 1, y), (x, y))
    p.line("#afc9d6", (x, y - 1), (x + 2, y - 2 + wing))


def basking_jaw(p, b, opening, blink=False):
    # A voluntary gape hinges slowly below a steady brow. The lower jaw
    # stays broad against the water. Only Silver Catch closes with force.
    up, down = round(2.4 * opening), round(3.4 * opening)
    if not (up or down):
        warden_rig(p, b, blink=blink)
        return
    p.piece(b, (7, 0, 16, 14))
    p.piece(b, (3, 14, 16, 16))
    tip = -round(3 * opening)
    roof = 11 - up
    chin = 13 + down
    # The tooth hangs in the open air. A notch under it keeps the wet
    # palate inside the jaw even when the animal blinks.
    for a in range(tip, 8):
        span = min(1, (7 - a) / 7)
        top = 11 - round(up * span)
        low = 13 + round(down * span)
        if a > tip + 2 or (a > tip and low - top < 4):
            p.line("#982c4e", (a, top), (a, low))
        elif a == tip + 2:
            p.line("#6d1e3b", (a, top), (a, low))
            if low - top > 4:
                p.dot(a, top + 2, (0, 0, 0, 0))
                p.dot(a, top + 3, (0, 0, 0, 0))
        p.line(INK, (a, top - 2), (a, top))
        p.dot(a, top - 1, "#fffab8" if a < 5 else "#86bea4")
        if a < 5 and a not in (tip, tip + 2):
            p.dot(a, top - 2, "#9cc6a1")
        p.dot(a, low + 1, INK)
        p.dot(a, low, "#ffe9ac" if a < 3 else "#86bea4")
        if low - top > 2 and a > tip + 1:
            p.dot(a, low - 1, "#ffa574")
    p.dot(tip + 1, roof - 3, INK)
    p.dot(tip, roof - 1, INK)
    p.dot(tip + 1, roof - 2, "#c0f0cc")
    p.dot(tip, roof - 2, INK)
    # Fill the near cheek between the mouth and the first dorsal plate.
    p.line(INK, (5, 8), (6, 6), (8, 6), (9, 8))
    p.piece(b, (5, 4, 10, 8))
    p.line("#12161a", (6, 8), (8, 8))
    p.dot(7, 7, INK if blink else "#ffffef")
    p.dot(8, 7, INK if blink else "#ffda50")
    p.line(LIGHT, (tip + 1, roof), (tip + 1, roof + 1))
    p.dot(tip + 3, roof, "#fff4b3")
    p.dot(tip + 5, roof + round(up * 0.3), "#fff4b3")
    if opening > 0.42:
        p.dot(tip, chin - 1, "#cfc28b")
        p.dot(tip + 1, chin, "#fff8db")
        p.dot(tip + 3, chin - 1, "#fff4b3")
        p.dot(tip + 3, roof + 1, "#fff4bf")


def surface_watch(p, b, t, depth):
    # The eye, bridge and two plate tips stay on the surface throughout.
    drop = round(9 * depth)
    warden_rig(p, b, y=drop)
    if depth:
        p.d.rectangle((0, 23, 31, 31), fill=(0, 0, 0, 0))
        if drop >= 3:
            y = min(11, 7 + drop)
            p.line(INK, (0, y + 2), (0, y), (2, y), (3, y + 1))
            p.line(INK, (2, y + 1), (5, y - 1), (8, y - 2), (9, y))
            p.line("#c0f0cc", (5, y - 1), (7, y - 2), (9, y - 1))
            p.line("#2d4737", (6, y - 1), (8, y - 1))
            p.line(INK, (2, y), (8, y))
            # Leave a dark notch between the gold iris and the nose.
            p.line("#ecffcd", (1, y + 1), (4, y + 1))
            p.line(INK, (5, y + 1), (6, y + 1))
            p.line("#d2e1a4", (7, y + 1), (9, y + 2))
            p.dot(1, y, "#f2ebb2")
            p.dot(2, y, INK)
            p.line("#284645", (1, y + 2), (7, y + 2))
            if 5 <= drop <= 7:
                # Mask the descending iris, including the last step before
                # the water cuts the rest of the face off at row 15.
                p.line("#284645", (7, 7 + drop), (8, 7 + drop))
            elif drop >= 8:
                # At full depth the descending brow shines through on
                # the last wet row, directly beneath the watching eye.
                p.line("#284645", (6, 14), (8, 14))
            p.dot(7, y, "#ffffef")
            p.dot(8, y, "#ffda50")
            p.line("#eead39", (7, y + 1), (8, y + 1))
            for x in (10, 13):
                p.dot(x, min(12, 4 + drop), "#c9e5b6")
                p.dot(x, min(13, 5 + drop), "#788752")
                p.dot(x - 1, min(14, 6 + drop), "#526846")
        ripple = round(2 * depth + sin(15 * t))
        for x in (-3 - ripple, 14 + ripple):
            p.line("#69b2a1", (x, 15), (x + 2, 15))
            p.dot(x + 1, 16, "#387875")
        p.line("#33796c", (4, 15), (6, 15))
        if 0.35 < t < 0.59:
            p.dot(1 - 6 * ease(t, 0.35, 0.59), 16, "#72aead")
    flecks(p, (t - 0.68) / 0.28, 8, 15, 11, 5, (GLINT, WET))


# The hatchling echoes the adult's gold eye and tooth row. The small
# feet take short steps while the tail follows in a slower arc.
YOUNG = (
    ".....kk..k",
    "....khvkkhk",
    "....kQFkhrrk",
    ".kk.kktrcbkk",
    "kvsvvhcrrkk",
    "kLkLkmrbkk",
    ".kssskk..k",
)
YOUNG_COLORS = {
    "t": "#19434a", "k": "#111a23", "r": "#9ac956", "s": "#fcf9aa",
    "b": "#24433e", "h": "#aadd9b", "c": "#bcda87", "v": "#fffcd8",
    "F": "#ffb428", "Q": "#ffffef", "L": "#ffe5a0", "m": "#8a2834",
}


def carry_young(p, b, t):
    # Hold the mouth closed. The young approaches from the tail side,
    # rides behind the brow, then takes two steps off over the snout.
    j = round(35 * t)
    dip = hold(j, 2, 7, 9, 13)
    glide = hold(j, 9, 18, 24, 34)
    rise = hold(j, 10, 15, 21, 26)
    # One shared bob after both feet touch. Keep the jaw near its bank.
    bob = hold(j, 15, 17, 18, 20)
    dx, dy = -round(glide), round(2 * dip - rise + bob)
    warden_rig(p, b, x=dx, y=dy, step=sin(21 * t) * glide * 0.6, blink=9 <= j <= 11)

    mount = ease(j, 1, 10)
    step = ease(j, 20, 25)
    # The air paths clear the next eye in a row of resting adults.
    jump = ease(j, 25, 33)
    x = dx + round(29 - 22 * mount - 2 * step - 23 * jump)
    y = dy + round(
        5 - 4 * arch(mount)
        + 3 * step - 3 * arch(step)
        + 2 * jump - 8.5 * arch(jump**0.8)
    )
    paw = 0 if 10 <= j <= 19 else round(sin(56 * t))
    p.line(INK, (x + 4, y - 2), (x + 6, y - 2), (x + 7, y - 3 + sin(0.75 * j)))
    p.line("#c2e87a", (x + 2, y - 3), (x + 5, y - 3), (x + 7, y - 4 + sin(0.75 * j)))
    p.line(INK, (x - 1, y - 1), (x - 1 + paw, y), (x - 2 + paw, y))
    p.line(INK, (x + 3, y - 1), (x + 3 - paw, y), (x + 2 - paw, y))
    for u in (x - 1 + paw, x + 3 - paw):
        p.dot(u, y, "#f1e385")
    for v, row in enumerate(YOUNG, y - 7):
        for u, key in enumerate(row, x - 5):
            if key != ".":
                p.dot(u, v, YOUNG_COLORS[key])


def rolling_flank(p, b, up, swing):
    # A foreleg leads the turn. The jaw and two dorsal plates keep the
    # animal identifiable while the first strip of pale belly comes up.
    n = 0 if up < 0.12 else 1 if up < 0.23 else 2
    sign = 1 if swing > 0 else -1
    x = round(swing * 2)
    y = 11
    p.line(INK, (12 + x, y), (16 + x, y - 1), (16 + x + n * 2, y + sign * n))
    p.line("#526846", (12 + x, y + 1), (16 + x, y))
    p.line(INK, (12 + x, y + 2), (16 + x, y + 1))
    p.oval(10 + x, y, 6, 3, "#284645", INK)
    p.piece(b, (9, 2 + n, 16, 11), x, n + 1)
    p.piece(b, (0, 5, 10, 15), x, y - 11)
    if n == 2:
        # Fold the last tooth into the chin before the muzzle turns under.
        p.line("#243235", (7 + x, y - 4), (8 + x, y - 4))
        p.line("#96966e", (1 + x, y + 1), (6 + x, y + 1))
        p.line(LIGHT, (1 + x, y), (4 + x, y))
        if up > 0.29:
            p.line("#243235", (6 + x, y - 5), (9 + x, y - 5))
    for hip, dx in ((6, -1), (12, 1)):
        u = hip + x
        v = y + sign * 4
        p.line(INK, (u, y), (u - dx, v), (u + dx, v), (u + 2 * dx, v))
        p.dot(u, v - sign, "#86bea4")
    for k in range(n + 1):
        h = y + sign * (2 - k)
        p.line("#b7b284", (x + 6, h), (x + 12, h))
        for a in (6, 9, 12):
            p.dot(x + a, h, "#878560")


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
                p.line(WET, (-3, 10), (-4, 11 + sin(13 * t)))
            p.dot(-4, 11 + sin(13 * t) + 7 * drop, GLINT)
    elif i == 1:
        surface_watch(p, b, t, hold(t, 0.04, 0.26, 0.63, 0.93))
    elif i == 2:
        coil = hold(t, 0.06, 0.19, 0.32, 0.4)
        catch = hold(t, 0.32, 0.43, 0.56, 0.87)
        raise_chin = hold(t, 0.32, 0.44, 0.6, 0.75)
        gape = hold(t, 0.31, 0.4, 0.425, 0.49)
        _, y = pose(
            x=-4 * catch,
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
            # The bulge travels from below the jaw toward the shoulder.
            swallow = (t - 0.61) / 0.28
            u = 4 + 4 * swallow - 4 * catch
            v = 13 - 2 * raise_chin
            p.oval(u, v, 2, round(arch(swallow)), "#7a8851", INK)
            p.line("#b3b880", (u - 1, v), (u + 1, v))
    elif i == 3:
        tip = hold(t, 0.52, 0.62, 0.74, 0.95)
        pose(
            lift=-tip + 3 * arch((t - 0.68) / 0.17),
            blink=0.27 < t < 0.43 or 0.56 < t < 0.67,
        )
        enter = unit(t / 0.23)
        hop = unit((t - 0.36) / 0.19)
        leave = unit((t - 0.68) / 0.31)
        x = 20 - 10 * enter - 5 * hop - 6 * leave
        y = -5 + 7 * enter - 4 * arch(hop) + 3 * hop + tip - 10 * leave
        if 0.03 < t < 0.96:
            wagtail(p, x, y, t, 0 < enter < 1 or 0 < leave < 1)
    elif i == 4:
        z = hold(t, 0.02, 0.31, 0.66, 0.89)
        lash = sin((t - 0.18) * tau * 2) * z
        if z:
            # Bent tail behind the back. The tip follows the base by a beat.
            spine = []
            for n in range(17):
                q = n / 16
                dx = 13 + 7 * z * sin(pi * q * 0.78)
                dy = 12 - q * z * 5 + q * q * 8 * sin(13 * t - 2 * q)
                if z < 0.8:
                    dy = 12 + (dy - 12) * z
                spine.append((dx, dy))
                width = 2 if n < 8 else 1
                p.oval(dx, dy, width, width, INK)
            # Outline the whole arc first. Otherwise the next plate
            # blacks out the scales linking the hip to the pale tip.
            for dx, dy in spine[:6]:
                p.oval(dx, dy, 1, 1, "#4c7267")
            p.line("#8cb6a9", *spine[:11])
            dx, dy = spine[4]
            p.dot(dx, dy - 1, "#afdcbb")
            p.line("#e5e5ac" if z > 0.4 else "#96966e", *spine[10:])
            if z > 0.5:
                p.dot(*spine[-1], LIGHT)
        # Unfold the high tip when the broad tail arcs out behind the hip.
        tucked = b.copy()
        if z > 0:
            tucked.paste((0, 0, 0, 0), (12, 0, 16, round(7 * z)))
        warden_rig(p, tucked, x=-z, lift=lash * 2, blink=lash < -0.72)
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
            u = x - 14 + 13 * z + 20 * fling
            v = y - 1 - 7 * arch(fling)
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
        # Ease into a quick roll. Retain the jaw and flex the paired
        # fore and hind feet as the belly passes through the light.
        z = unit((t - 0.14) / 0.71)
        angle = tau * (z - 0.04 * sin(tau * z))
        up = (1 - cos(angle)) * 0.5
        if up < 0.06:
            pose(step=sin(angle) * 2)
        elif up < 0.35:
            rolling_flank(p, b, up, sin(angle))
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
                    p.line("#66855b", (u - toe, v - 2 * s), (u, v), (u + toe, v))
                    p.dot(u + 2 * toe, v, "#c8d89f")
            p.oval(9 + x, cy, 6, 3, "#284645", INK)
            p.oval(3 + x, cy, 4, 2, "#627752", INK)
            p.line("#c0f0cc", (x, cy - 1), (x + 5, cy - 1))
            p.line(INK, (x, cy), (x + 4, cy))
            for tooth in (1, 3):
                p.dot(x + tooth, cy, LIGHT)
            p.line("#c0f0cc", (x, cy + 1), (x + 3, cy + 1))
            p.oval(9 + x, cy + 2 * sin(angle), 4, 2, "#c8c199", "#96966e")
            for a in [7, 10, 12]:
                p.line(
                    "#878560",
                    (x + a, cy - 1 + 2 * sin(angle)),
                    (x + a, cy + 1 + 2 * sin(angle)),
                )
            if up < 0.86:
                # Retain the near eye until the brow disappears underneath.
                side = -1 if angle < pi else 1
                p.line("#243235", (5 + x, cy + side), (8 + x, cy + 2 * side))
                p.dot(6 + x, cy + side, "#ffffef")
                p.dot(7 + x, cy + side, "#ffda50")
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


def draw(species, index, t, body):
    p = Pen()
    if t <= 0 or t >= 1:
        p.stamp(body, 0, 0)
    else:
        {"GinFrog": frog, "Riverwarden": caiman, "PrickleBrowGecko": gecko}[species](
            p, body, index, t
        )
    return p.im
