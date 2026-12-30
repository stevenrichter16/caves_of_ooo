"""Choreography for flying wildlife and the giant spider, in native pixels.

The moth retains its Environment tile. Each forewing articulates
at its own shoulder. Local drawing coordinates use the original 16 px square,
with another 8 px of air on every side for wings, visitors and strands.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw

import bodies
import roost
from orchard import spider

# The original upstroke supplies the hinges and eyes for the existing
# flight sequences. Only the two standing holds use the new drawing.
_BAT_FLIGHT = bodies.paint(roost.BODY)

BEHAVIORS = {
    "GroveLanternMoth": [
        "Three Light Bars",
        "Shed Lantern Dust",
        "Spore Chase",
        "Sip of Dew",
        "Comb the Feelers",
        "Falling Leaf",
        "Lantern Fold",
        "Courtship Spiral",
        "Crosswind",
        "False Eyes",
    ],
    "CaveBat": [
        "Echo Sweep",
        "Ear Scratch",
        "Roost Inversion",
        "Midge Catch",
        "Wing Blanket",
        "Yawn",
        "Barrel Roll",
        "Cave Drip",
        "Air Brake",
        "Check for Mites",
    ],
    "GiantSpider": [
        "Spinning Wheel",
        "Silk Drop",
        "Snagged Foot",
        "Tremor Test",
        "Bundle a Fly",
        "Carry the Brood",
        "Brush the Eyes",
        "Warning Arch",
        "Balloon Silk",
        "Nursery Net",
    ],
}

TAU = 2 * pi
INK = (25, 29, 28)
MILK = (255, 253, 197)
MINT = (154, 236, 183)
GOLD = (251, 184, 78)
SILK = (178, 198, 213)
SILVER = (155, 147, 179)
SMOKE = (77, 72, 95)
EMBED = (136, 117, 85)
LEAF = (114, 184, 89)


def ease(t, start, end):
    u = max(0, min(1, (t - start) / (end - start)))
    return u * u * (3 - 2 * u)


def hold(t, start, peak, release, stop):
    return ease(t, start, peak) * ease(t, stop, release)


def blend(a, b, u):
    return tuple(round(x + (y - x) * u) for x, y in zip(a, b))


class Paper:
    """Drawing planes for the appendages, body, and bits moving around it."""

    def __init__(self):
        self.im = Image.new("RGBA", (32, 32))
        self.pen = ImageDraw.Draw(self.im)

    def dot(self, x, y, color):
        self.pen.point((round(x) + 8, round(y) + 8), color)

    def line(self, color, *points, width=1):
        self.pen.line([(round(x) + 8, round(y) + 8) for x, y in points], color, width)

    def inset(self, plane, dx=0, dy=0, angle=0):
        im = plane.im
        if angle:
            im = im.rotate(angle, center=(16, 14))
        self.im.alpha_composite(im, (round(dx), round(dy)))

    def glint(self, x, y, size=1):
        if size > 0:
            color = MINT if size < 0.5 else MILK
            if size > 0.8:
                self.line(MINT, (x - 1, y), (x + 1, y))
                self.line(GOLD, (x, y - 1), (x, y + 1))
            self.dot(x, y, color)

    def fly(self, x, y, t):
        self.line(INK, (x - 1, y), (x + 1, y))
        self.dot(x, y + 1, EMBED)
        self.dot(x - 1, y - 1 - (round(36 * t) % 2), MILK)
        self.dot(x + 1, y - 1 - (round(36 * t) % 2), SILK)


def lantern_body():
    """Native spread-wing rest frame for the regional lantern-moth renderer.

    Mirrors FlatPixelGrovelandsMaterialsCatalog.PaintWings, hover frame zero.
    Unity row 12 in the 24 px tile maps to row 7 in the centred 16 px crop.
    """
    body = Image.new("RGBA", (16, 16))
    edge, vein, soft, lamp, honey = 0x22192E, 0x684575, 0x9C779A, 0xFFF8B7, 0xF8C255
    for direction in (-1, 1):

        def dot(u, v, c, direction=direction):
            x = 7 - u if direction < 0 else 8 + u
            body.putpixel((x, 7 - v), (c >> 16, (c >> 8) & 255, c & 255, 255))

        for u in range(1, 8):
            top = 2 + (u + 1) // 2 - (u == 7)
            bottom = 0 if u == 7 else -2 if u >= 5 else -3
            for v in range(bottom, top + 1):
                rim = v in (bottom, top) or u == 7
                dot(
                    u,
                    v,
                    edge
                    if rim
                    else honey
                    if v == top - 1
                    else soft
                    if v >= 1
                    else vein,
                )
            if u >= 2 and u < 7:
                dot(u, top - 2, lamp)
                dot(u, (u - 1) // 3, 0xFFDC7A)
                dot(u, bottom + 1, lamp if u < 4 else honey)
        for h in range(-3, 4):
            dot(0, h, edge)
        dot(0, -2, vein)
        dot(0, 0, 0xC77235)
        dot(0, 1, honey)
        dot(1, 2, edge)
        dot(1, 3, edge)
        dot(2, 4, edge)
        dot(3, 5, lamp)
    return body


def flight(body, bat, reach, lift, tilt=0, bank=0, fold=0, flash=0, marks=0, active=1):
    """Rasterize articulated wings by walking back from each destination
    column. The elbow leads, with a separate height for the flexible tip.
    Preserve the dark edge even when the membrane is nearly edge-on.
    """
    out = Paper()
    for side in (-1, 1):
        n = max(1, round(7 * (reach + side * bank)))
        tip = lift + side * tilt
        prev = None
        for i in range(n - 1, -1, -1):
            r = (i + 1) / n
            x = (8 if side > 0 else 7) + (i + 1) * side
            sx = (8 if side > 0 else 7) + max(1, round(7 * r)) * side
            elbow = sin(r * pi)
            delta = -tip * r + fold * elbow - abs(tip) * 0.28 * elbow
            strip = []
            for sy in range(16):
                c = body.getpixel((sx, sy))
                if not c[3]:
                    continue
                if bat and c[0] == 46 and active > 0:
                    # The taut rim catches the pale cave light.
                    c = blend(
                        c, SILVER, active * (0.14 + 0.26 * elbow if sy == 5 else 0.07)
                    )
                if not bat and c[0] > 120 and flash:
                    band = 0.5 + 0.5 * cos(TAU * (3 * r - flash))
                    c = blend(
                        c,
                        MILK if band > 0.5 else MINT,
                        min(1, flash * 3) * (0.47 + 0.52 * band),
                    )
                strip.append((sy + round(delta), c))
            if not strip:
                continue
            top, bottom = strip[0][0], strip[-1][0]
            if prev:
                u, v = prev
                # Bridge leading/trailing rims across steeply angled tips.
                if top > u + 1:
                    out.line(INK, (x, u + 1), (x, top))
                if bottom < v - 1:
                    out.line(INK, (x, bottom), (x, v - 1))
            for y, color in strip:
                out.dot(x, y, color)
            prev = (top, bottom)
        if marks > 0.15:
            x = (8 if side > 0 else 7) + side * round(n * 0.60)
            y = 5 - tip * 0.6 - abs(tip) * 0.26
            if marks > 0.5:
                out.line(INK, (x - 1, y), (x + 1, y), width=2)
                out.line(INK, (x, y - 1), (x, y + 2), width=2)
                out.line(GOLD, (x, y - 1), (x, y + 1))
                out.line(GOLD, (x - 1, y), (x + 1, y))
            out.dot(x, y, INK)
            if marks > 0.8:
                out.dot(x - 1, y - 1, MILK)
    for x in (7, 8):
        for y in range(16):
            c = body.getpixel((x, y))
            if c[3]:
                out.dot(x, y, c)
    return out


def moth(index, t, body):
    scene = Paper()
    a = hold(t, 0, 0.15, 0.85, 1)
    b = hold(t, 0.16, 0.36, 0.66, 0.92)
    x = y = angle = tilt = bank = fold = flash = marks = 0
    reach = 1
    lift = 0
    wave = t * TAU
    if index == 0:  # Each transverse vein lights in succession.
        y = -a * (1 + sin(2 * wave))
        lift = a * 1.7 * sin(2 * wave)
        flash = a * t * 3
        feel = hold(t, 0.08, 0.21, 0.74, 0.96)
        curl = ease(-y, 0.4, 1.6) * feel
        for s in (-1, 1):
            if feel > 0.15:
                end = (7.5 + s * (3 + feel * 1.6), y + 1 - (4 - curl) * feel)
                # The regional spread-wing head starts one pixel lower.
                # Tuck the stem under it before painting the wing plane.
                scene.line(INK, (7.5 + s, y + 3), (7.5 + s, y + 2), end)
                scene.glint(*end, max(0.35, 0.65 + sin(3 * wave) * 0.35))
    elif index == 1:  # Dust falls in discrete showers after each shake.
        shake = hold(t, 0.08, 0.17, 0.46, 0.59)
        # The downstroke is stronger. Recenter as the wings spread.
        stroke = sin(7 * wave)
        lift = shake * (4 * stroke - 2 * max(0, stroke) ** 4)
        reach = 1 - 0.43 * shake * abs(stroke)
        y = -3 * hold(t, 0, 0.22, 0.55, 0.88)
        x = shake * cos(7 * wave) * 1.5 * abs(stroke)
        for i in range(22):
            p = (t - 0.12 - 0.016 * i) / 0.49
            if 0 < p < 1:
                s = 1 - 2 * (i % 2)
                drift = 0.9 if i % 6 == 5 else 1.8
                px = 7.5 + s * (2 + i % 6 + drift * sin(6 * p + i))
                py = 5 + 15 * p + 0.7 * sin(10 * p + i) - 1.25 * p**6
                scene.dot(px, py, (GOLD, MINT, MILK)[i % 3] if p < 0.74 else EMBED)
    elif index == 2:  # Cut across the spore's path, overshoot, turn back.

        def trail(u):
            drop = 5 * ease(u, 0.19, 0)
            return 13 - 13 * u, 1.5 + 3.5 * sin(1.45 * TAU * u + 1) - drop

        sx, sy = trail(t)
        scene.glint(sx, sy, a * (0.76 + 0.23 * cos(4 * wave)))
        if a > 0.5:
            scene.dot(sx + 1, sy - 1, EMBED)
            scene.dot(sx + 2, sy - 2, MINT)
        x = 2 * hold(t, 0.04, 0.24, 0.3, 0.48) - 2 * hold(t, 0.52, 0.7, 0.75, 0.96)
        beat = sin(6 * wave)
        bank = -x / 7 * (1 - abs(beat))
        y = a * (1.6 - 2 * sin(wave * 1.6 - 1.7))
        tilt = a * 2 * sin(wave)
        angle = a * (-27 * cos(wave))
        lift = a * 3 * beat
        reach = 1 - a * (0.19 + 0.27 * abs(beat))
    elif index == 3:
        # A falling bead catches on the uncoiling mouthpart.
        tongue = hold(t, 0.09, 0.33, 0.56, 0.76)
        y = -2 * a + 2 * b
        lift = a * (1.8 + sin(4 * wave))
        # Tuck the right wing until the drop has cleared it.
        tuck = 0.28 * hold(t, 0, 0.085, 0.19, 0.3)
        reach = 1 - 0.24 * b - tuck
        bank = -tuck
        if 0.02 < t < 0.64:
            sx = 14 - 4 * ease(t, 0.38, 0.64)
            sy = min(15, -2 + 17 * ease(t, 0.02, 0.39)) - 4 * ease(t, 0.52, 0.68)
            scene.line((100, 168, 193), (sx, sy - 2), (sx, sy + 1))
            scene.line(SILK, (sx - 1, sy), (sx + 1, sy))
            scene.dot(sx, sy - 1, MILK)
    elif index == 4:
        reach = 1 - 0.46 * a
        y = 2 * a
        lift = 0.8 * a
        tilt = 3 * a * sin(2 * wave)
        for s in (-1, 1):
            cycle = 0.5 + 0.5 * sin(2 * wave + s * pi / 2)
            end = (7.5 + s * (6 - 5 * cycle), y - 4 + 2 * cycle)
            if a > 0.3:
                scene.line(INK, (7.5 + s, y + 2), end)
                scene.dot(*end, GOLD)
    elif index == 5:
        # Slow, asymmetric seesaw, two quick wingbeats to climb home.
        y = -4 * hold(t, 0, 0.16, 0.22, 0.65) + 6 * hold(t, 0.28, 0.72, 0.76, 0.93)
        x = 2.2 * hold(t, 0, 0.15, 0.85, 0.96) * sin(1.72 * wave + 0.17)
        angle = 36 * a * cos(1.72 * wave)
        lift = -a * 1.5 + 4 * sin(6 * wave) * hold(t, 0.69, 0.76, 0.89, 1)
        bank = -x / 15
        reach = 1 - 0.26 * a
    elif index == 6:
        reach = 1 - 0.78 * b
        lift = -3.7 * b
        fold = b * 2.3
        y = 4 * b
        flash = b * (1 + 0.5 * cos(3 * wave))
        if b > 0.8:
            for i in range(7):
                angle0 = i * 2.4 + wave
                scene.glint(
                    7.5 + 6 * cos(angle0),
                    y + 5 + 7 * sin(angle0),
                    0.48 + 0.25 * sin(i + 3 * wave),
                )
    elif index == 7:
        # Dip beneath the visitor on its far arc. Fold both wings
        # inward at the east turn as the visitor passes in front.
        beat = cos(5 * wave)
        x = 2 * a * cos(wave)
        bank = -x / 6 * (1 - 0.5 * abs(beat))
        x -= hold(t, 0.45, 0.49, 0.51, 0.55)
        y = (6 + sin(wave)) * hold(t, 0, 0.11, 0.46, 0.55)
        y -= 1.4 * hold(t, 0.47, 0.54, 0.81, 0.98)
        angle = a * 23 * sin(wave)
        lift = a * 3 * beat
        reach = 1 - 0.42 * a * abs(beat)
        vx = 7.5 - 3 * cos(wave) + 1.5 * hold(t, 0.43, 0.49, 0.51, 0.57)
        vy = 1 + 13 * ease(sin(wave), 0.42, -0.42) - sin(wave)
        vy += (2 if t > 0.5 else -2) * (1 - a)
        # Keep a pixel of air between the dancers through the east turn.
        # Each wing spans seven units. Reducing reach and bank equally
        # draws only the right tip inward, clear of adjacent moths.
        frame = round(t * 35)
        if 16 <= frame <= 19:
            tuck = (1, 3, 3, 1)[frame - 16] / 14
            reach -= tuck
            bank -= tuck
        if frame == 2:
            vy -= 1
        elif frame in (15, 16):
            y += 1
        elif frame == 17:
            vy += 1
        elif frame in (19, 20):
            y -= 1
            vy += 1
        elif frame in (25, 26, 33):
            vy += 1
        if t <= 0.5:
            visitor(scene, vx, vy, wave, a, body)
    elif index == 8:
        gust = hold(t, 0.1, 0.29, 0.44, 0.68)
        recover = hold(t, 0.53, 0.7, 0.78, 0.91)
        x = 3.5 * gust - 2 * recover
        y = 1.5 * a * cos(wave * 2) + 3.5 * gust
        lift = 2 * sin(5 * wave) * a
        tilt = -3.4 * gust
        reach = 1 - 0.35 * gust - 0.15 * recover
        bank = -0.33 * gust + 0.14 * recover
        angle = -22 * gust
        for i in range(6):
            u = (t - 0.04 - 0.074 * i) / 0.25
            if 0 < u < 1:
                px = 2 + 13 * u
                py = -2 + (i * 7) % 20 + sin(pi * u)
                scene.line((195, 210, 155, 188), (px - 2, py), (px, py))
                scene.dot(px, py - 1, LEAF)
    else:
        marks = hold(t, 0.22, 0.31, 0.7, 0.78)
        lift = 3 * marks - 3 * hold(t, 0.06, 0.15, 0.19, 0.29)
        # Flare to the native span, keeping the eye spots on the membrane.
        reach = 1 - 0.55 * hold(t, 0, 0.15, 0.2, 0.33)
        y = 3 * a - 4 * marks
        tilt = marks * 1.6 * sin(wave * 3)
    wing = flight(body, False, reach, lift, tilt, bank, fold, flash, marks, a)
    if index == 0 and 0.04 < t < 0.97:
        # bars follow the articulated membrane
        for s in (-1, 1):
            for r in (2, 4, 6):
                off = r / 7
                v = 5 - round(lift * off)
                q = 7.5 + s * (0.5 + r)
                phase = 0.5 + 0.5 * cos(wave * 2 - r)
                wing.line(MILK if phase > 0.6 else MINT, (q, v - 1), (q - s, v + 1))
    elif index == 3 and tongue > 0.12:
        p = 7 + 8 * tongue
        wing.line(
            INK, (7, 6), (8, p - 2), (11, p), (14 - 4 * ease(t, 0.36, 0.61), p - 1)
        )
        wing.dot(9, p - 1, EMBED)
    elif index == 4 and a > 0.3:
        for s in (-1, 1):
            cycle = 0.5 + 0.5 * sin(2 * wave + s * pi / 2)
            q = (7.5 + s * (5 - 4 * cycle), -2 + 3 * cycle)
            wing.line(INK, (7.5 + s, 5), (7.5 + s * 5, 3), q)
            wing.dot(*q, MILK)
            if cycle > 0.65:
                wing.dot(q[0] + 3 * s, q[1] - 1, GOLD)
    elif index == 6 and b > 0.7:
        wing.line(MILK, (7, 4), (7, 8))
        wing.dot(8, 5, MINT)
    scene.inset(wing, x, y, angle)
    if index == 7 and t > 0.5:
        visitor(scene, vx, vy, wave, a, body)
    return scene.im


def visitor(scene, x, y, phase, arrival, body):
    # Smaller of the pair banks almost edge-on at entry and departure.
    if arrival < 0.1:
        return
    reach = 1 + round(arrival * (2.3 + cos(5 * phase)))
    accent = body.getpixel((3, 5))
    if not accent[3]:
        accent = MINT
    for s in (-1, 1):
        for i in range(1, reach + 1):
            v = i / reach * 2.25 * sin(5 * phase)
            q, h = x + s * i, y + v
            end = i == reach
            scene.line(INK, (q, h - 2), (q, h + 1 + int(not end)))
            if not end:
                scene.line(accent, (q, h - 1), (q, h + 1))
                scene.dot(q, h - 1, MILK)
                if i == 2:
                    scene.dot(q, h, GOLD)
    scene.line(INK, (x, y - 1), (x, y + 2))
    scene.dot(x, y, GOLD)


def bat(index, t, body):
    scene = Paper()
    frame = round(35 * t)
    active = hold(t, 0, 0.16, 0.83, 1)
    bend = hold(t, 0.1, 0.32, 0.66, 0.9)
    wave = t * TAU
    x = y = angle = tip = tilt = bank = fold = ears = 0
    reach = 1.0
    eyes = True
    droplets = []
    if index == 0:
        # Both ears turn toward the return. The second call is shorter.
        for start in (0.075, 0.45):
            u = (t - start) / 0.40
            if 0 < u < 1:
                r = 3 + 12 * u
                v = 6 + r - 2 * u**3
                spread = min(7, 0.74 * r)
                c = [(174, 168, 206, 211), (122, 117, 153, 193), (107, 109, 140, 141)][
                    int(u * 3)
                ]
                scene.line(
                    c,
                    (7 - spread, v - 0.32 * r),
                    (7 - 0.27 * r, v),
                    (8 + 0.27 * r, v),
                    (8 + spread, v - 0.32 * r),
                )
                if 0.3 < u < 0.78:
                    scene.line(
                        (200, 201, 214, 169),
                        (7 - 0.29 * r, v - 2),
                        (8 + 0.29 * r, v - 2),
                    )
        ears = active * (0.7 + 0.3 * sin(2 * wave))
        y = -2 * active
        tip = 2 * sin(4 * wave) * active
        reach -= 0.27 * active * abs(sin(4 * wave))
        tilt = 1.8 * active * sin(wave)
    elif index == 1:
        scratch = hold(t, 0.17, 0.28, 0.66, 0.8)
        tilt = -3 * scratch
        x = -2 * scratch
        bank = -0.23 * scratch
        reach -= 0.29 * scratch
        tip = -1 * active
        ears = active
        angle = 17 * scratch
        eyes = not (0.32 < t < 0.68)
    elif index == 2:
        if 10 <= frame <= 26:
            return roost.hanging(frame)
        turn = hold(t, 0.13, 0.32, 0.69, 0.88)
        angle = 180 * turn
        y = -3.5 * hold(t, 0, 0.16, 0.78, 0.94) + 2.5 * turn
        reach -= 0.14 * active + 0.25 * turn
        fold = bend
        tip = 3 * sin(5 * wave) * active * (1 - turn) - 2 * turn
        ears = active
    elif index == 3:
        target = hold(t, 0.22, 0.40, 0.42, 0.62)
        x = -3 * hold(t, 0, 0.17, 0.24, 0.36) + 3 * target
        y = (
            -3 * hold(t, 0.04, 0.21, 0.24, 0.34)
            + 5 * target
            - 1.5 * hold(t, 0.48, 0.67, 0.72, 0.91)
        )
        tip = 4 * sin(4 * wave) * active - 2 * target
        reach -= 0.4 * active * abs(sin(4 * wave))
        angle = 18 * active * sin(2 * wave)
        ears = active * 0.7
        if t < 0.36:
            # The insect zigzags beneath the nearer wing, then meets the mouth.
            u = t / 0.43
            bite = ease(t, 0.315, 0.34)
            scene.fly(
                13 - 2 * u + 1.5 * sin(2 * TAU * u) - bite,
                15 - 5 * u + 2 * cos(3 * pi * u) - bite,
                t,
            )
        if 0.49 < t < 0.77:
            for i in range(3):
                h = (t - 0.42) / 0.35
                scene.dot(
                    11 + (i - 1) * 4 * h,
                    12 + 7 * h + sin(h * 6 + i),
                    (SILK, MILK, SMOKE)[i],
                )
    elif index == 4:
        cover = hold(t, 0.07, 0.37, 0.66, 0.85)
        reach -= 0.83 * cover
        tip = -3 * active
        fold = 1.5 * cover
        y = 4 * cover
        angle = 5 * cover * sin(2 * wave)
        ears = active
        eyes = not (0.36 < t < 0.65)
    elif index == 5:
        gape = hold(t, 0.15, 0.42, 0.57, 0.76)
        tip = -1.2 * active + 6 * gape
        tilt = 0.95 * active * sin(wave)
        reach += 0.33 * gape - 0.34 * hold(t, 0.62, 0.76, 0.8, 0.95)
        y = 2 * active - 3 * gape
        ears = active
        eyes = not (0.38 < t < 0.67)
    elif index == 6:
        # Keep both wings extended. The near rim tracks the turn
        # through both vertical passes and the inverted broadside.
        angle = (
            0, -3, -8, -13, -16, -15, -10, 0, 12, 26, 40, 56, 73,
            90, 107, 125, 143, 161, 180, 199, 218, 236, 253, 270,
            288, 306, 323, 339, 353, 364, 372, 376, 373, 367, 362, 360,
        )[frame]
        x = 2 * sin(angle * pi / 180) ** 5
        y = -bend
    elif index == 7:
        # Water is shed in two stages. First one ear bends, then both wing
        # tips flick the remainder clear.
        wet = hold(t, 0.23, 0.31, 0.55, 0.77)
        y = 3 * hold(t, 0.19, 0.29, 0.39, 0.68)
        x = max(-3, -3 * hold(t, 0.24, 0.39, 0.43, 0.57) + 1.3 * sin(7 * wave) * wet)
        angle = -20 * hold(t, 0.24, 0.31, 0.4, 0.49) + 11 * sin(wave * 6) * wet
        tip = -3 * wet + 3 * wet * sin(5 * wave)
        reach -= 0.3 * wet
        ears = active * (1 - wet)
        eyes = not (0.24 < t < 0.47)
        if 0.01 < t < 0.27:
            h = -2 + 8 * (t / 0.27) ** 2
            scene.line((116, 183, 220), (8, h - 2), (8, h))
            scene.dot(9, h, MILK)
        for i in range(14):
            s = 1 - i % 2 * 2
            splash = (t - 0.245 - (i // 6) * 0.18) / 0.30
            if 0 < splash < 1:
                v = 6 - 4 * splash * (1 - splash) * (6 - i % 4) + splash * 6
                if i >= 12:
                    # The near drops roll over the opening membrane and off its tip.
                    q = 7.5 + s * min(7.5, 4.5 + 5 * splash)
                    droplets.append((q, v, SILK if s == 1 else (109, 185, 210)))
                else:
                    radius = 2 + 4 * splash if i < 6 else 3.5 + 3 * splash
                    q = 7.5 + s * radius + (i % 3) - 1
                    scene.dot(q, v, (SILK, (109, 185, 210), MILK)[i % 3])
    elif index == 8:
        climb = hold(t, 0, 0.2, 0.28, 0.41)
        dive = hold(t, 0.25, 0.42, 0.52, 0.82)
        spread = hold(t, 0.35, 0.45, 0.61, 0.77)
        tip = (
            2.8 * climb * sin(4 * wave)
            + 4.6 * spread
            - 5 * hold(t, 0.16, 0.27, 0.32, 0.43)
        )
        reach = 1 - 0.68 * hold(t, 0.13, 0.25, 0.35, 0.43) + 0.43 * spread
        tilt = 2 * sin(3 * wave) * active
        ears = active
        y = max(-4, -5 * climb + 6 * dive - 2 * hold(t, 0.63, 0.8, 0.86, 1))
        x = 3 * active * sin(wave * 1.2)
        if 0.42 < t < 0.72:
            u = (t - 0.42) / 0.30
            for s in (-1, 1):
                scene.line(
                    (152, 169, 165, 176),
                    (7.5 + 3.5 * s, 17 + 2 * u),
                    (7.5 + 5.5 * s, 17 + u),
                    (7.5 + 7.5 * s, 15),
                )
                scene.dot(7.5 + (2.5 + 4 * u) * s, 19 - 4 * sin(u * pi), EMBED)
    else:
        fold = 2 * bend
        tip = -2 * bend
        bank = 0.37 * bend
        reach = 1 - 0.49 * bend
        tilt = 3 * bend
        ears = active
        angle = 15 * bend
        y = 1.8 * active
        eyes = t < 0.29 or t > 0.75

    # Fold the nearer wing into lateral moves. The roll keeps both
    # membranes extended and travels farthest when they are vertical.
    if index != 6:
        x = round(x)
        span = 6 if index in (1, 7) and abs(x) >= 2 else 7
        left = min(7 * (reach - bank), span + x)
        right = min(7 * (reach + bank), span - x)
        reach, bank = (right + left) / 14, (right - left) / 14
    wing = Paper()
    roost.membranes(wing, _BAT_FLIGHT, reach, tip, tilt, bank, fold, ears)
    if index == 7 and wet > 0.55:
        # The bead folds the near ear forward before the shake.
        wing.im.putpixel((18, 8), (0, 0, 0, 0))
        wing.dot(11, 2, roost.COLORS["#"])
        wing.dot(10, 2, roost.COLORS["p"])
    if index == 0 and active > 0.35:
        wing.line(INK, (7, 6), (8, 6))
        if 0.07 < t < 0.2 or 0.44 < t < 0.54:
            wing.line((164, 64, 79), (7, 7), (8, 7))
    elif index == 1 and scratch > 0.1:
        claw = (9 + 3 * scratch, 9 - 7 * scratch + 1.75 * sin(6 * wave) * scratch)
        wing.line(INK, (8, 9), (13, 8), claw, width=2)
        wing.line((120, 111, 130), (9, 9), (13, 8), claw)
        wing.dot(claw[0] - 1, claw[1], MILK)
        wing.dot(claw[0] - 2, claw[1] + 1, SILVER)
    elif index == 2 and turn > 0.3:
        for s in (-1, 1):
            ankle = 7 if s < 0 else 8
            wing.line(
                INK, (ankle, 9), (ankle + s, 11), (ankle + s, 12), (ankle + s - 1, 12)
            )
            wing.dot(ankle + s, 11, SMOKE)
    elif index == 4 and cover > 0.15:
        for s in (-1, 1):
            free = 7.5 + s * round(7 - 8.5 * cover)
            wing.line(INK, (7.5 + s * 2, 6), (free, 10), (7.5 + s, 12), width=3)
            wing.line(SMOKE, (7.5 + s * 2, 6), (free, 10), (7.5 + s, 12))
            wing.dot(free, 10, SILVER)
    elif index == 5 and gape > 0.05:
        depth = 5 + 5 * gape
        wing.line(INK, (7, 5), (7, depth), width=4)
        wing.line((125, 55, 72), (7, 6), (7, max(5, depth - 1)), width=2)
        if gape > 0.5:
            for q in (6, 9):
                wing.dot(q, 6, MILK)
            wing.line((205, 102, 98), (7, depth - 1), (8, depth - 1))
    elif index == 9 and bend > 0.1:
        # A fold of membrane pulled to the muzzle. A louse comes loose.
        wrist = (4 + 2 * bend, 8 - bend * (2 + cos(4 * wave)))
        wing.line(INK, (5, 9), wrist, (7, 6), width=3)
        wing.line(SILVER, (5, 9), wrist, (7, 6))
        wing.dot(6, 6, (180, 91, 100))
        if 0.57 < t < 0.91:
            u = (t - 0.57) / 0.34
            wing.dot(5 - 3 * u, 7 + 13 * u * u, INK)
            wing.dot(4 - 3 * u, 7 + 13 * u * u, GOLD)

    if angle:
        wing.im = wing.im.rotate(angle, center=(16, 14))
    a = angle * pi / 180
    c, s = cos(a), sin(a)

    def rotate(u, v):
        return round(15.5 + u * c + v * s), round(13.5 - u * s + v * c)

    if eyes:
        # Paint the eyes after raster rotation so neither point can skip
        # or double when the head passes through a diagonal.
        for u in (-1.5, 1.5):
            px, py = rotate(u, -1.5)
            wing.im.putpixel((px, py), roost.COLORS["a"])
            wing.im.putpixel((px + round(s), py + round(c)), roost.COLORS["r"])
    if index == 6 and active > 0.2:
        edge = blend(roost.COLORS["s"], (224, 214, 244), active)
        rim = [
            rotate(-6.5, -1.5), rotate(-5.5, -1.5),
            rotate(-4.5, -0.5), rotate(-3.5, 0.5),
        ]
        ImageDraw.Draw(wing.im).line(rim, edge)
    scene.inset(wing, x, y)
    for drop in droplets:
        scene.dot(*drop)
    return scene.im


def draw(species, index, t, body):
    if t <= 0 or t >= 1:
        neutral = Image.new("RGBA", (32, 32))
        neutral.paste(body, (8, 8))
        return neutral
    return {"GroveLanternMoth": moth, "CaveBat": bat, "GiantSpider": spider}[species](
        index, t, body
    )
