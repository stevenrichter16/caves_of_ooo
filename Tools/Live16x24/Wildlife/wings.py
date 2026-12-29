"""Choreography for flying wildlife and the giant spider, in native pixels.

Body art comes from the three Environment tiles. Each forewing articulates
at its own shoulder. Local drawing coordinates use the original 16 px square,
with another 8 px of air on every side for wings, visitors and strands.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw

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
        for s in (-1, 1):
            if feel > 0.15:
                end = (7.5 + s * (3 + feel * 1.6), y + 1 - 4 * feel)
                scene.line(INK, (7.5 + s, y + 2), end)
                scene.glint(*end, max(0.35, 0.65 + sin(3 * wave) * 0.35))
    elif index == 1:  # Dust falls in discrete showers after each shake.
        shake = hold(t, 0.08, 0.17, 0.46, 0.59)
        lift = 4 * shake * sin(7 * wave)
        reach = 1 - 0.43 * shake * abs(sin(7 * wave))
        y = -3 * hold(t, 0, 0.22, 0.55, 0.88)
        x = shake * cos(7 * wave)
        for i in range(22):
            p = (t - 0.12 - 0.016 * i) / 0.49
            if 0 < p < 1:
                s = 1 - 2 * (i % 2)
                px = 7.5 + s * (2 + i % 6 + 1.8 * sin(6 * p + i))
                py = 5 + 15 * p + 0.7 * sin(10 * p + i)
                scene.dot(px, py, (GOLD, MINT, MILK)[i % 3] if p < 0.74 else EMBED)
    elif index == 2:  # Cut across the spore's path, overshoot, turn back.

        def trail(u):
            return 20 - 25 * u, 1 + 4 * sin(1.45 * TAU * u + 1)

        sx, sy = trail(t)
        scene.glint(sx, sy, a * (0.76 + 0.23 * cos(4 * wave)))
        if a > 0.5:
            scene.dot(sx + 1, sy - 1, EMBED)
            scene.dot(sx + 2, sy - 2, MINT)
        x = 4 * hold(t, 0.04, 0.24, 0.3, 0.48) - 4 * hold(t, 0.45, 0.7, 0.75, 0.96)
        y = a * (-0.75 - 2.35 * sin(wave * 1.6 - 1.7))
        tilt = a * 2 * sin(wave)
        angle = a * (-27 * cos(wave))
        lift = a * 3 * sin(6 * wave)
        reach = 1 - 0.46 * a * abs(sin(6 * wave))
    elif index == 3:
        # A falling bead catches on the uncoiling mouthpart.
        tongue = hold(t, 0.09, 0.33, 0.56, 0.76)
        y = -2 * a + 2 * b
        lift = a * (1.8 + sin(4 * wave))
        reach = 1 - 0.24 * b
        if 0.02 < t < 0.64:
            sx = 16 - 6 * ease(t, 0.30, 0.64)
            sy = min(15, -5 + 20 * ease(t, 0.02, 0.39)) - 4 * ease(t, 0.52, 0.68)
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
        y = -5 * hold(t, 0, 0.16, 0.22, 0.65) + 7 * hold(t, 0.28, 0.72, 0.76, 0.93)
        x = 5 * a * sin(1.72 * wave)
        angle = 36 * a * cos(1.72 * wave)
        lift = -a * 1.5 + 4 * sin(6 * wave) * hold(t, 0.69, 0.76, 0.89, 1)
        bank = 0.23 * a * sin(wave)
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
        # The visitor circles behind the far wing, then passes in front.
        x = 3.5 * a * cos(wave)
        y = 3 * a * sin(wave)
        angle = a * 23 * sin(wave)
        lift = a * 3 * cos(5 * wave)
        reach = 1 - 0.42 * a * abs(cos(5 * wave))
        vx = 7.5 - 9 * cos(wave) - 1.25 * (1 - a)
        vy = 6 - 9 * sin(wave) + 2 * (1 - a)
        if t <= 0.5:
            visitor(scene, vx, vy, wave, a, body)
    elif index == 8:
        gust = hold(t, 0.1, 0.29, 0.44, 0.68)
        x = 6 * gust - 3 * hold(t, 0.53, 0.7, 0.78, 0.91)
        y = 1.5 * a * cos(wave * 2)
        lift = 2 * sin(5 * wave) * a
        tilt = -3.4 * gust
        reach = 1 - 0.35 * gust
        bank = -0.33 * gust
        angle = -22 * gust
        for i in range(6):
            u = (t - 0.04 - 0.074 * i) / 0.25
            if 0 < u < 1:
                px = -6 + 28 * u
                py = -2 + (i * 7) % 20 + sin(pi * u)
                scene.line((195, 210, 155, 188), (max(px - 3, -6), py), (px, py))
                scene.dot(px, py - 1, LEAF)
    else:
        marks = hold(t, 0.22, 0.31, 0.7, 0.78)
        lift = 3 * marks - 3 * hold(t, 0.06, 0.15, 0.19, 0.29)
        reach = 1 - 0.55 * hold(t, 0, 0.15, 0.2, 0.33) + 0.23 * marks
        y = 3 * a - 5 * marks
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
            INK, (7, 6), (8, p - 2), (11, p), (15 - 5 * ease(t, 0.36, 0.61), p - 1)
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
    active = hold(t, 0, 0.16, 0.83, 1)
    bend = hold(t, 0.1, 0.32, 0.66, 0.9)
    wave = t * TAU
    x = y = angle = tip = tilt = bank = fold = ears = 0
    reach = 1.0
    eyes = True
    if index == 0:
        # Both ears turn toward the return. The second call is shorter.
        for start in (0.075, 0.45):
            u = (t - start) / 0.40
            if 0 < u < 1:
                r = 3 + 12 * u
                v = 6 + r
                c = [(174, 168, 206, 211), (122, 117, 153, 193), (107, 109, 140, 141)][
                    int(u * 3)
                ]
                scene.line(
                    c,
                    (7 - 0.74 * r, v - 0.32 * r),
                    (7 - 0.27 * r, v),
                    (8 + 0.27 * r, v),
                    (8 + 0.74 * r, v - 0.32 * r),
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
        turn = hold(t, 0.13, 0.32, 0.69, 0.88)
        angle = 180 * turn + 10 * turn * sin(3 * wave)
        y = -5 * hold(t, 0, 0.19, 0.78, 0.94)
        reach -= 0.76 * hold(t, 0.18, 0.37, 0.65, 0.82)
        fold = bend
        tip = 3 * sin(5 * wave) * active * (1 - turn) - 2 * turn
        ears = active
        eyes = 0.45 > t or t > 0.68
    elif index == 3:
        target = hold(t, 0.22, 0.40, 0.42, 0.62)
        x = -3 * hold(t, 0, 0.17, 0.24, 0.36) + 4 * target
        y = (
            -3 * hold(t, 0.04, 0.21, 0.24, 0.34)
            + 5 * target
            - 1.5 * hold(t, 0.48, 0.67, 0.72, 0.91)
        )
        tip = 4 * sin(4 * wave) * active - 2 * target
        reach -= 0.4 * active * abs(sin(4 * wave))
        angle = 18 * active * sin(2 * wave)
        ears = active * 0.7
        if t < 0.43:
            u = t / 0.43
            scene.fly(
                20 - 9 * u + 2 * sin(2 * TAU * u), 15 - 5 * u + 2 * cos(3 * pi * u), t
            )
        if 0.42 < t < 0.77:
            for i in range(3):
                h = (t - 0.42) / 0.35
                scene.dot(
                    11 + (i - 1) * 5 * h,
                    11 + 8 * h + sin(h * 6 + i),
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
        # Inside wing tucks before the roll, outside wing opens to stop it.
        rotation = ease(t, 0.21, 0.79)
        angle = (
            360 * rotation
            - 25 * hold(t, 0.01, 0.17, 0.19, 0.34)
            + 18 * hold(t, 0.66, 0.78, 0.79, 0.94)
        )
        x = 4 * active * sin(wave)
        y = -3 * bend
        tip = 3.5 * active * sin(wave * 3)
        tilt = 2 * bend
        bank = -0.3 * bend * cos(wave)
        reach -= 0.36 * bend
        ears = active * 0.65
    elif index == 7:
        # Water is shed in two stages. First one ear bends, then both wing
        # tips flick the remainder clear.
        wet = hold(t, 0.23, 0.31, 0.55, 0.77)
        y = 3 * hold(t, 0.19, 0.29, 0.39, 0.68)
        x = -3 * hold(t, 0.24, 0.39, 0.43, 0.57) + 1.3 * sin(7 * wave) * wet
        angle = -20 * hold(t, 0.24, 0.31, 0.4, 0.49) + 11 * sin(wave * 6) * wet
        tip = -3 * wet + 3 * wet * sin(5 * wave)
        reach -= 0.3 * wet
        ears = active * (1 - wet)
        eyes = not (0.24 < t < 0.47)
        if 0.01 < t < 0.27:
            h = -5 + 11 * (t / 0.27) ** 2
            scene.line((116, 183, 220), (8, h - 2), (8, h))
            scene.dot(9, h, MILK)
        for i in range(14):
            s = 1 - i % 2 * 2
            splash = (t - 0.245 - (i // 6) * 0.18) / 0.30
            if 0 < splash < 1:
                v = 6 - 4 * splash * (1 - splash) * (6 - i % 4) + splash * 6
                q = 8 + s * (2 + 7 * splash) + (i % 3) - 2
                if i >= 6:
                    q += s * 3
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
        y = -5 * climb + 6 * dive - 2 * hold(t, 0.63, 0.8, 0.86, 1)
        x = 3 * active * sin(wave * 1.2)
        if 0.42 < t < 0.72:
            u = (t - 0.42) / 0.30
            for s in (-1, 1):
                scene.line(
                    (152, 169, 165, 176),
                    (8 + 8 * s, 18 + 3 * u),
                    (8 + 12 * s, 18 + 2 * u),
                    (8 + 14 * s, 16),
                )
                scene.dot(8 + (6 + 6 * u) * s, 19 - 4 * sin(u * pi), EMBED)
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

    wing = flight(body, True, reach, tip, tilt, bank, fold, 0, 0, active)
    if ears > 0.22:
        for s in (-1, 1):
            tx = (7 if s < 0 else 8) + s * round(1 + ears)
            ty = round(4 - ears * 3.9)
            wing.line(INK, (7.5 + s, 5), (tx, ty), (tx, 4))
            wing.line(INK, (tx - s, ty + 1), (tx - s, 4))
            wing.line((158, 112, 130), (tx, ty + 1), (tx - s, ty + 2))
    if active > 0.2:
        wing.line(INK, (6, 4), (9, 4))
        wing.line((99, 94, 111), (7, 5), (8, 5))
        if eyes:
            wing.dot(6, 4, (238, 91, 58))
            wing.dot(9, 4, (205, 66, 46))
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
    elif index == 2 and turn > 0.35:
        for s in (-1, 1):
            wing.line(SMOKE, (7.5 + s, 9), (7.5 + s * 2, 12), (7.5 + s, 13))
            wing.dot(7.5 + s, 13, SILVER)
    elif index == 4 and cover > 0.15:
        for s in (-1, 1):
            free = 7.5 + s * round(7 - 8.5 * cover)
            wing.line(INK, (7.5 + s * 2, 6), (free, 10), (7.5 + s, 12), width=3)
            wing.line(SMOKE, (7.5 + s * 2, 6), (free, 10), (7.5 + s, 12))
            wing.dot(free, 10, SILVER)
    elif index == 5 and gape > 0.05:
        depth = 5 + 5 * gape
        wing.line(INK, (7, 5), (7, depth), width=4)
        wing.line((125, 55, 72), (7, 6), (7, depth - 1), width=2)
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
    scene.inset(wing, x, y, angle)
    return scene.im


def spider(index, t, body):
    scene = Paper()
    front = Paper()
    a = hold(t, 0, 0.18, 0.84, 1)
    b = hold(t, 0.1, 0.27, 0.71, 0.94)
    wave = t * TAU
    x = y = arch = reach = angle = 0
    legs = {}
    silk = (164, 191, 200, 188)
    thread = (189, 205, 222, 225)
    if index == 0:
        # The spinneret follows the new cross-threads around a small orb.
        center = (8, 7)
        r = 12
        for k in range(8):
            phi = k * pi / 4
            grown = hold(
                t, k * 0.035, k * 0.035 + 0.12, 0.72 + k * 0.012, 0.86 + k * 0.018
            )
            if grown > 0.1:
                scene.line(
                    silk, center, (8 + cos(phi) * r * grown, 7 + sin(phi) * r * grown)
                )
        for k in range(16):
            offset = k * 0.026
            if 0.19 + offset < t < 0.77 + offset * 0.42:
                phi = k * pi / 4
                d = r - 2 - (k // 8) * 4
                scene.line(
                    thread,
                    (8 + d * cos(phi), 7 + d * sin(phi)),
                    (8 + d * cos(phi + 0.78), 7 + d * sin(phi + 0.78)),
                )
        x = 2.45 * b * cos(wave * 1.7)
        y = 2.8 * b * sin(wave * 1.7)
        angle = -b * 27 * sin(2 * wave)
        reach = a
    elif index == 1:
        # Reverse the thread to winch the body back up, hand over hand.
        climb = hold(t, 0, 0.12, 0.23, 0.34)
        drop = hold(t, 0.18, 0.4, 0.53, 0.91)
        y = -4 * climb + 5 * drop
        x = drop * 3 * sin(wave * 2)
        reach = -hold(t, 0.21, 0.36, 0.43, 0.51)
        angle = -14 * drop * cos(wave * 2)
        if a > 0.05:
            scene.line(thread, (8, -7), (7.5 + x, 6 + y))
            for s in (-1, 1):
                grip = 2 * sin(4 * wave + s * 1.5)
                legs[s, 0] = (7.5 + s, 1 - grip)
    elif index == 2:
        # A foot tangles in a stubborn loop of silk on the ground.
        pull = hold(t, 0.12, 0.29, 0.34, 0.44) + hold(t, 0.41, 0.52, 0.56, 0.68)
        x = -2 * pull + 2 * hold(t, 0.65, 0.76, 0.8, 0.97)
        y = -1.7 * pull
        angle = 4 * pull
        reach = 0.8 * a
        if a > 0.1:
            leg = (16 + 4 * pull, 12 - 5 * pull)
            legs[1, 3] = leg
            if t < 0.68:
                scene.line(
                    thread,
                    (18, 13),
                    (17, 14),
                    (18 + x + 4 * pull, 13),
                    (x + leg[0], y + leg[1]),
                    (19, 12),
                )
                scene.dot(18, 13, MILK)
            elif t < 0.87:
                u = (t - 0.68) * 5
                scene.line(silk, (17 + 5 * u, 12 - 7 * u), (19 + 3 * u, 13 - 4 * u))
    elif index == 3:
        tap = 2 * sin(4 * wave) * b
        x = -2 * b
        y = -0.8 * b
        angle = 10 * b
        if a > 0.1:
            pluck = a * 3 + tap
            scene.line(silk, (-7, -2), (-2, 3 + pluck), (-6, 17))
            scene.line(thread, (-2, 3 + pluck), (7 + x, 8 + y))
            legs[-1, 0] = (-2 - x, 3 + pluck - y)
            for j in (0, 1):
                z = (4 * t - j * 0.6) % 1
                if b > 0.5:
                    scene.dot(
                        -2 - 4 * z, (3 + pluck) * (1 - z) + (-2 if j else 17) * z, MILK
                    )
    elif index == 4:
        # Fly crosses in front and is drawn between the forelegs.
        spool = hold(t, 0.24, 0.52, 0.65, 0.84)
        y = -2 * b
        arch = 0.6 * a
        if t < 0.35:
            u = t / 0.35
            front.fly(-6 + 14 * u, 4 - 5 * sin(u * pi), t)
        elif t < 0.88:
            q = 7.5 + 2 * sin(wave * 4)
            h = 1 + 2 * sin(wave * 2)
            u = ease(t, 0.35, 0.69)
            if t > 0.74:
                q = 8 + (t - 0.74) * 76
                h = 1 - (t - 0.74) * 44
            front.fly(q, h, t)
            for s in (-1, 1):
                legs[s, 0] = (q + s * (2 + cos(5 * wave)), h - y + 1)
            if u > 0.55:
                front.line(INK, (q, h - 2), (q, h + 2), width=5)
            for i in range(round(6 * u)):
                d = (i + 1) // 2 * (1 if i % 2 else -1)
                front.line(
                    (139, 158, 183) if i % 2 else SILK,
                    (q - 2, h + d),
                    (q + 2, h + d - 1),
                )
                front.dot(q - 1, h + d, MILK)
        reach = spool
    elif index == 5:
        # Spiderlings run up and over the abdomen. A straggler doubles back.
        y = 2 * b
        x = a * sin(2 * wave)
        arch = -0.43 * a
        for k in range(5):
            s = -1 if k % 2 else 1
            first = 0.025 + k * 0.062
            release = 0.5 + k * 0.059
            u = hold(t, first, first + 0.24, release, release + 0.22)
            if u > 0:
                q = 7.5 + s * (13 * (1 - u) + 2 * (k % 3 - 1) * u)
                h = 14 + sin(5 * wave + k) - (8 + k % 2) * u
                if k == 4:
                    h += 5 * hold(t, 0.44, 0.53, 0.56, 0.67)
                front.line(INK, (q - 1, h), (q + 1, h))
                front.dot(q, h - 1, (208, 236, 114))
                front.dot(q, h, (130, 184, 68))
                front.dot(q + s, h + 1, INK)
                front.dot(q - s, h - 1, INK)
    elif index == 6:
        arch = -0.26 * b
        reach = -0.5 * b
        y = 2 * b
        angle = 11 * b * sin(2 * wave)
        for s in (-1, 1):
            brush = 0.5 + 0.5 * sin(3 * wave + s * pi / 2)
            if a > 0.18:
                legs[s, 0] = (7.5 + s * (1 + 3 * brush), 6 + brush)
                legs[s, 1] = (7.5 + s * 4, 6 - 4 * brush)
                if 0.23 < t < 0.82 and brush > 0.5:
                    front.dot(7.5 + s * (4 + 2 * brush), y + 4 - 3 * brush, GOLD)
    elif index == 7:
        rise = hold(t, 0.12, 0.28, 0.68, 0.79)
        arch = -hold(t, 0, 0.1, 0.12, 0.26) + 1.25 * rise
        reach = 1.12 * rise
        angle = 9 * rise * sin(wave * 2)
        if rise > 0.1:
            for s in (-1, 1):
                legs[s, 0] = (7.5 + s * 8, -1 + 1.2 * sin(wave * 3 + s))
                legs[s, 1] = (7.5 + s * 10, 4 + 1.2 * sin(wave * 3 + s))
    elif index == 8:
        lift = hold(t, 0.19, 0.44, 0.6, 0.79)
        x = a * 4 * sin(1.3 * wave)
        angle = -24 * lift * cos(1.3 * wave)
        y = -6 * lift
        reach = -lift
        if a > 0.1:
            for i in (-1, 0, 1):
                u = hold(t, 0.04 + i * 0.025, 0.28, 0.55 + i * 0.025, 0.9)
                scene.line(
                    thread if i == 0 else silk,
                    (7.5 + x, 7 + y),
                    (7.5 + x + 4 * sin(wave + i) * u, 6 + y - 5 * u),
                    (7.5 + x + 6 * u * cos(1.3 * wave) + i * 4 * u, 5 + y - u * 6),
                )
    elif index == 9:
        # Bright eggs pass from underneath the belly into a temporary hammock.
        x = 3 * b * sin(wave * 1.35)
        arch = 0.64 * a
        y = -1.8 * a
        if a > 0.1:
            for i in range(3):
                scene.line(
                    silk,
                    (7.5 - 12 * a, 10 - i),
                    (4, 16 - i),
                    (11, 16 - i),
                    (7.5 + 12 * a, 10 - i),
                )
            for k in range(6):
                u = hold(
                    t,
                    0.1 + 0.05 * k,
                    0.22 + 0.05 * k,
                    0.64 + k * 0.026,
                    0.81 + k * 0.03,
                )
                if u > 0.02:
                    q = 7.5 + (k % 3 - 1) * 3 * u + x * (1 - u)
                    h = 7 + (5 + 2 * (k // 3)) * u
                    scene.line(INK, (q, h), (q, h + 1), width=3)
                    scene.line((211, 227, 156), (q, h), (q + 1, h))
                    scene.dot(q, h + 1, EMBED)
            for s in (-1, 1):
                legs[s, 3] = (7.5 + s * 6, 13 - y + 2 * cos(3 * wave + s))

    spider_body = Paper()
    dark = body.getpixel((4, 6))
    green = body.getpixel((2, 7))
    shell = body.getpixel((6, 8))
    # Foot placement is independent of the thorax. First and last pairs
    # plant closer than the middle pair. Tarsus tapers beyond the knee.
    joint = ((6, 2), (8, 5), (8, 9), (5, 11))
    foot = ((8, 2), (10, 7), (10, 12), (5, 15))

    def leg(s, i):
        dx, dy = joint[i]
        fx, fy = foot[i]
        step = sin((3 if index in (0, 2, 5) else 2) * wave + i * 2 + s)
        stride = 1 if index in (0, 2, 5) else 0.65
        rest = (7.5 + s * (fx + reach * 1.7), fy + step * stride * a)
        point = legs.get((s, i), rest)
        # Make the opening and closing silhouette match the small folded pose.
        stow = ((5, 6), (6, 7), (6, 10), (5, 12))[i]
        point = (
            7.5 + s * stow[0] * (1 - a) + (point[0] - 7.5) * a,
            stow[1] * (1 - a) + point[1] * a,
        )
        hip = (7.5 + s * 2, 6 + i - 3 * arch)
        knee = (7.5 + s * (dx + reach * 1.75), dy - arch * 1.8 + a * step)
        if (s, i) in legs:
            knee = (knee[0], (dy + point[1]) * 0.5 - 1)
        knee = (
            7.5 + s * (4 + i % 2) * (1 - a) + (knee[0] - 7.5) * a,
            (5 + i * 2) * (1 - a) + knee[1] * a,
        )
        spider_body.line(dark, hip, knee, point)
        spider_body.line(green, (hip[0], hip[1] + 1), (knee[0], knee[1] + 1))
        spider_body.dot(knee[0], knee[1] + 1, shell)
        if (s, i) in legs:
            spider_body.dot(point[0] - s, point[1], shell)

    for s in (-1, 1):
        for j in (0, 1, 2, 3):
            if j != 0 or index != 6:
                leg(s, j)
    # A single-pixel contour keeps the eyes legible against passing legs.
    for side in (-1, 1):
        spider_body.line(
            dark, (7.5 + side * 4, 6 - 3 * arch), (7.5 + side * 4, 9 - 3 * arch)
        )
    for i in range(4, 12):
        for j in range(4, 12):
            color = body.getpixel((i, j))
            if color[3] and color != green:
                spider_body.dot(i, j - 3 * arch, color)
    if index == 6:
        for s in (-1, 1):
            leg(s, 0)
    if index == 7 and rise > 0.24:
        for s in (-1, 1):
            spider_body.line(INK, (7.5 + s, 8 - 3 * arch), (7.5 + s * 2, 11 - 3 * arch))
            spider_body.dot(7.5 + 2 * s, 11 - 3 * arch, MILK)
    scene.inset(spider_body, x, y, angle)
    scene.inset(front)
    return scene.im


def draw(species, index, t, body):
    if t <= 0 or t >= 1:
        neutral = Image.new("RGBA", (32, 32))
        neutral.paste(body, (8, 8))
        return neutral
    return {"GroveLanternMoth": moth, "CaveBat": bat, "GiantSpider": spider}[species](
        index, t, body
    )
