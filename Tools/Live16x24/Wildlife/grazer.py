"""Reedback. Articulated shoulders, muzzle, ears, ridge and four independent feet.
Both existing costumes are choreographed facing right, then the small one is
flipped back to its original facing. Native pixels, origin at top left.
"""

from math import cos, pi, sin

from PIL import Image, ImageDraw
from regional import INK, rgba

BEHAVIORS = {
    "ReedbackGrazer": [
        "Clover Tug",
        "Scratch the Cheek",
        "Swat a Fly",
        "The Passenger",
        "Spring Heel",
        "Fold for a Nap",
        "Seed Shower",
        "A Vole Underfoot",
        "Nose to Nose",
        "Foreleg Stretch",
    ]
}


def ease(t, a, b):
    u = min(1, max(0, (t - a) / (b - a)))
    return u * u * (3 - 2 * u)


def arc(t, a, b):
    v = max(0, min(1, (t - a) / (b - a)))
    return 4 * v * (1 - v)


def layers(dusk):
    # PeatWorksPalette.Field.ReedBack, split at the joints before composing.
    hide, fur, straw, shade, mid, gold, pale, reed = (
        (0x804945, 0xB6714B, 0xEAB969, 0x352331, 0xB87B5D, 0xE8A56D, 0xFFD07B, 0x33735A)
        if dusk
        else (
            0x9B4D2D,
            0xD4833D,
            0xFFDC8D,
            0x52292B,
            0xC38A49,
            0xE5AD63,
            0xF7D384,
            0x92A04C,
        )
    )
    pieces = [Image.new("RGBA", (16, 24)) for _ in range(6)]
    torso, ridge, head, ear, feet, tail = pieces

    def box(x, y, w, h, c):
        pic.paste(rgba(c), (x, y, x + w, y + h))

    def row(x, y, w, c=INK):
        box(x, y, w, 1, c)

    def dot(x, y, c=INK):
        row(x, y, 1, c)

    pic = feet
    for x in (2, 5, 8, 11):
        y = 21 if x in (2, 8) else 19
        box(x - 1, 15, 2, y - 14, INK)
        box(x, 16, 1, y - 16, fur if y == 21 else shade)
        dot(x + 1, y)
    pic = torso
    row(3, 7, 6)
    row(2, 8, 8)
    box(1, 9, 10, 7, INK)
    row(2, 16, 9)
    row(6, 17, 4)
    row(3, 8, 6, hide)
    box(2, 9, 8, 6, hide)
    row(4, 15, 6, shade)
    row(3, 10, 6, fur)
    row(2, 11, 6, fur)
    row(2, 12, 4, fur)
    dot(3, 12, straw)
    dot(5, 11, straw)
    dot(6, 13, mid)
    dot(2, 14, gold)
    pic = tail
    row(0, 10, 2)
    dot(0, 11, hide)
    dot(0, 12)
    pic = ridge
    for a, top in [(3, 6), (5, 4), (7, 3), (9, 6)]:
        for j in range(top, 10):
            x = a - (9 - j) // 3
            if a == 3 and j < 8:
                x -= 1
            dot(x - 1, j)
            dot(x, j, INK if j == top else straw if j == top + 1 else reed)
    # The short blade sweeps over the rump, below the bird’s perch.
    dot(2, 5)
    dot(2, 6)
    dot(3, 7)
    dot(3, 6, straw)
    dot(4, 7, reed)
    pic = head
    row(8, 9, 6)
    box(8, 10, 6, 6, INK)
    row(7, 11, 8)
    box(9, 10, 4, 5, fur)
    row(10, 10, 3, straw)
    row(8, 14, 2, hide)
    dot(9, 9)
    dot(13, 9, gold)
    box(11, 13, 5, 4, INK)
    row(10, 13, 4, pale)
    row(11, 14, 4, gold)
    dot(13, 15, shade)
    dot(11, 15, straw)
    dot(11, 12)
    dot(12, 12)
    dot(11, 11)
    dot(12, 11, 0xFFFFDF)
    pic = ear
    box(7, 7, 2, 3, INK)
    dot(8, 8, fur)
    row(12, 8, 2)
    dot(14, 7)
    return pieces


def little_layers(body):
    original = body.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    parts = [Image.new("RGBA", (16, 24)) for _ in range(6)]
    for y in range(24):
        for x in range(16):
            i = (
                4
                if y >= 18
                else 5
                if x == 0
                else 1
                if y < 12 and x <= 10
                else 3
                if y < 12
                else 2
                if x >= 10 and y <= 16
                else 0
            )
            parts[i].putpixel((x, y), original.getpixel((x, y)))
    return parts


def calf_visit(f, ink, lip):
    """The calf steps out from behind the adult, turns in place and nuzzles it."""
    # Left edge and floor. Keep a clear column at the sheet boundary.
    arrival = ((15, 22), (17, 22), (19, 23), (21, 23), (22, 24), (23, 24), (23, 25))
    exit_step = ((23, 25), (23, 24), (21, 23), (19, 23), (17, 22), (15, 22))
    if f < 11:
        x, floor = arrival[f - 4]
    elif f > 25:
        x, floor = exit_step[f - 26]
    else:
        x, floor = 23, 26
    calf = Image.new("RGBA", (8, 12))
    pen = ImageDraw.Draw(calf)
    colors = {"#": ink, "a": 0xFFB952, "m": 0xFFEFB2, "r": 0x92A04C, "v": 0xBC6132}

    def pixels(left, top, rows):
        for dy, row in enumerate(rows):
            for dx, p in enumerate(row):
                if p != ".":
                    pen.point((left + dx, top + dy), fill=rgba(colors[p]))

    # Alternate the short steps. Both hooves hold while only the nose follows the nod.
    stride = f <= 8 or f >= 28
    fore = (4 if f % 2 else 2) if stride else 3
    rear = fore + 3
    toe = 9 - (stride and f % 2)
    pen.line([(3, 6), (fore, toe), (fore - 1, toe)], fill=rgba(ink))
    pen.line([(6, 6), (rear, 8 - (stride and f % 2 == 0))], fill=rgba(ink))
    pixels(3, 0, (".##..", ".#m#.", ".#r##", "#aaa#", "#vvv#", "#vvv#", "####."))
    if f in (9, 10):
        pixels(1, 1, ("#...#", "#####", "#aaa#", "##a##", "#mmm#", ".###."))
    else:
        reach = 1 if f in (11, 25, 26) else 0
        nod = lip - 22 if 12 <= f <= 24 else 0
        pixels(reach, 1 + nod, (".#..", ".###", "#aaa", "#a#v", "mma#", "###."))
    if f <= 8:
        calf = calf.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    layer = Image.new("RGBA", (32, 32))
    layer.paste(calf, (x, floor - 9))
    return layer


def draw(species, index, t, body, dusk=False, herd=False):
    regional = body is None
    torso, ridge, head, ear, feet, tail = (
        layers(dusk) if regional else little_layers(body)
    )
    im = Image.new("RGBA", (32, 32))
    pen = ImageDraw.Draw(im)
    ink = INK if regional else 0x342E25
    amber = 0xFFB952
    milk = 0xFFEFB2

    def line(c, *pts):
        pen.line([(round(a), round(b)) for a, b in pts], fill=rgba(c))

    def dot(x, y, c=INK):
        pen.point((round(x), round(y)), fill=rgba(c))

    def beat(a, b, c, d):
        return ease(t, a, b) - ease(t, c, d)

    def beat2(a, b, c, d):
        return beat(a, b, c, d) * sin(22 * t)

    nod = bow = lean = shift = fall = back = ears = lash = front = rear = lift = (
        chew
    ) = fold = 0
    blink = beat(0.67, 0.705, 0.72, 0.736)
    # Each action has its own preparation, contact and release.
    if index == 0:
        bow = beat(0.04, 0.29, 0.48, 0.64)
        nod = bow - 2 * arc(t, 0.53, 0.78)
        if herd:
            lean = (
                -beat(0.09, 0.23, 0.43, 0.51)
                - beat(0.33, 0.48, 0.53, 0.68)
                - arc(t, 0.5, 0.77)
            )
        else:
            lean = 2 * bow - beat(0.31, 0.44, 0.54, 0.65) - arc(t, 0.5, 0.77)
        chew = beat(0.56, 0.61, 0.87, 0.97)
    elif index == 1:
        fold = beat(0.05, 0.27, 0.74, 0.93)
        rear = fold * (0.9 + 0.1 * cos(42 * t))
        back = fold * sin(42 * t)
        fall = 2 * fold
        lean = -fold
        lash = fold * 0.8
        nod = fold
        blink = fold
        ears = back
    elif index == 2:
        ears = beat2(0.13, 0.25, 0.46, 0.7)
        lash = beat(0.29, 0.51, 0.53, 0.76)
        rear = arc(t, 0.48, 0.72) * 0.44
        lean = arc(t, 0.4, 0.61)
    elif index == 3:
        bird = beat(0.16, 0.31, 0.69, 0.79)
        back = arc(t, 0.29, 0.4) - arc(t, 0.68, 0.82)
        lean = -bird
        nod = -2 * bird
        ears = bird
    elif index == 4:
        fall = 2 * beat(0.05, 0.19, 0.20, 0.275) + 3 * beat(0.635, 0.73, 0.74, 0.88)
        lift = arc(t, 0.226, 0.706)
        shift = 3 * lift
        front = arc(t, 0.16, 0.58)
        rear = arc(t, 0.34, 0.73)
        nod = -2 * front + 2 * rear
        back = 1.4 * sin(t * 18) * lift
    elif index == 5:
        nap = beat(0.03, 0.37, 0.74, 0.975)
        fall = 4 * nap
        fold = nap
        nod = nap * (1.8 + 0.55 * sin(19 * t))
        blink = nap
        ears = -nap
    elif index == 6:
        shake = beat(0.10, 0.24, 0.57, 0.77)
        shift = 1.2 * shake * sin(42 * t)
        lean = 1.5 * shake * cos(42 * t)
        back = 2.9 * shake * sin(42 * t - 1)
        nod = -1.5 * shake
        ears = -shake
        blink = shake
    elif index == 7:
        front = beat(0.28, 0.41, 0.64, 0.8)
        lean = -2 * front
        nod = 3 * beat(0.39, 0.59, 0.76, 0.92) - 2 * arc(t, 0.26, 0.53)
        ears = front
        bow = beat(0.45, 0.6, 0.77, 0.89) * 0.52
    elif index == 8:
        visit = beat(0.16, 0.42, 0.68, 0.88)
        # The calf can leave between two samples of this nod. Let the
        # neck do the reaching, with the same planted stance either way.
        lean = -visit
        nod = visit * (3 + sin(28 * t))
        blink = visit
        bow = visit * 0.7
    else:
        bow = beat(0.02, 0.27, 0.64, 0.9)
        front = -bow
        nod = -1.8 * bow
        lean = 2 * bow
        blink = bow
        lash = bow * 0.75
        ears = -bow + beat2(0.2, 0.4, 0.57, 0.7)
        back = bow * 1.65
    x = 8 + round(shift)
    y = 4 + round(fall - 6 * lift)
    hx = x + round(lean)
    hy = y + round(nod + 3 * bow)
    if not regional:
        hy -= round(1.2 * bow)
    # Cast shadow stays on the ground through the spring.
    if regional:
        w = round(3 * lift)
        pen.line((9 + w, 25, 21 - w, 25), fill=rgba(ink, 125 - round(lift * 64)))
        pen.line((11 + w, 26, 19 - w, 26), fill=rgba(ink, 74 - round(lift * 48)))
    if index == 7 and 0.105 < t < 0.835:
        u = ease(t, 0.10, 0.85)
        # The thin tail uncurls on entry. Reserve one clear pixel at
        # either end and show the light flank below the dark hooves.
        vx = round(6 + 21 * u)
        vy = 27 - round(abs(sin(31 * t)))
        span = round(3 * ease(t, 0.11, 0.19))
        line(ink, (vx - 2 - span, vy - 1), (vx - 2, vy), (vx + 2, vy))
        line(0xBD6841, (vx - 1, vy - 1), (vx + 2, vy - 1))
        line(ink, (vx - 1, vy - 2), (vx + 1, vy - 2))
        line(0xF5C28A, (vx - 1, vy - 1), (vx, vy - 1))
        dot(vx + 2, vy - 1)
        dot(vx + 3, vy, 0xFCCB99)
    # Four knees fold separately. Keep the rear two planted when reaching.
    fore = round(bow * (4 if index == 9 else 2 if index == 0 else 3))
    for j in range(4):
        near = j % 2 == 0
        a = [2, 5, 8, 11][j] if regional else [2, 5, 10, 12][j]
        start = 15 if regional else 18
        end = (21 if near else 19) if regional else 20
        k = rear if j == 0 else front if j == 2 else lift * 0.68
        left, right = (
            [(1, 4), (4, 7), (7, 10), (10, 13)]
            if regional
            else [(2, 5), (5, 6), (9, 12), (12, 13)]
        )[j]
        if j == 0 and index == 1 and rear > 0.05:
            continue
        dx = round(
            k * (5 if j == 0 and index == 1 else -3 if j == 0 else -4 if j == 2 else 2)
        )
        dy = round(k * (7 if index == 1 else 4) if k > 0 else 0)
        if index == 9 and j >= 2:
            dx = round((6 if near else 5) * bow)
        base = y + end - round(fall) - dy
        upper = y + start + round(fore * max(0, (a - 3) / 8))
        if index == 6:
            # Let the shoulder shake to the knee. The shins stay over the planted hooves.
            knee = (start + end + 1) // 2
            im.alpha_composite(
                feet.crop((left, start, right, knee)), (x + left, y + start)
            )
            im.alpha_composite(
                feet.crop((left, knee, right, 22)), (8 + left, y + knee)
            )
        elif index == 0 or not (dy or dx or round(fall) or fore or fold > 0.2):
            # The nose works against the stem while all four hooves stay planted.
            im.alpha_composite(
                feet.crop((left, start, right, 22)), (x + left, y + start)
            )
        else:
            knee = (
                x
                + a
                + round(
                    dx * 0.35 + k * (1 if j == 0 else -1) + fold * (-2 if j < 2 else 2)
                )
            )
            foot = x + a + dx
            middle = min(25, round((upper + base) / 2))
            line(
                ink, (x + a, upper - 1), (knee, middle), (foot, base), (foot + 1, base)
            )
            if near and middle > upper:
                line(0xBD6C38, (x + a + 1, upper), (knee + 1, middle))

    def slope(col):
        return round(fore * max(0, (col - 3) / 8))

    if lash > 0.1:
        tip = x - round(4 * lash)
        line(
            ink,
            (x + 2, y + 11),
            (tip, y + 10 - round(3 * lash)),
            (tip - 1, y + 11 - round(4 * lash)),
        )
        dot(tip, y + 10 - round(3 * lash), amber)
    else:
        im.alpha_composite(tail, (x, y))
    for a in range(16):
        im.alpha_composite(torso.crop((a, 0, a + 1, 24)), (x + a, y + slope(a)))
    # Sway tips behind the shoulder; keep their roots attached.
    for b in range(12):
        dx = round(back * max(0, (10 - b) / 7))
        im.alpha_composite(ridge.crop((0, b, 16, b + 1)), (x + dx, y + b + round(bow)))
    if abs(lean) > 0.3 or abs(hy - y) > 1:
        line(
            0xA97542 if not regional else 0x9B4D2D,
            (x + 8, y + 14 + fore),
            (hx + 11, hy + 14),
        )
    im.alpha_composite(ear, (hx - round(ears), hy + round(abs(ears))))
    im.alpha_composite(head, (hx, hy))
    if blink > 0.64:
        if regional:
            line(0xD4833D, (hx + 11, hy + 11), (hx + 12, hy + 11))
        else:
            dot(hx + 13, hy + 14, 0xC59156)
    if index == 1 and rear > 0.05 and regional:
        # Bring the working hoof past the cheek above the weight-bearing shin.
        fur = 0xB6714B if dusk else 0xD4833D
        hip = (x + 2, y + 15)
        knee = (x + 2 + round(2 * rear), y + 19 - round(2 * rear))
        foot = (
            x + 2 + round(6 * fold),
            y + 21 - round((8.5 + 1.6 * sin(t * 39)) * fold),
        )
        if fold > 0.4:
            line(ink, (x + 8, 21), (x + 8, 25), (x + 9, 25))
            line(fur, (x + 8, 22), (x + 8, 24))
        for a, b in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            line(ink, *((u + a, v + b) for u, v in (hip, knee, foot)))
        line(fur, hip, knee)
        line(amber, knee, foot)
        dot(*foot, milk)
    elif index == 1 and rear > 0.05:
        # The near hind leg passes in front of the belly to reach the jaw.
        knee = (x + round(2 + 2 * rear), y + 19 - round(2 * rear))
        foot = (
            x + round(2 + 7 * rear),
            y + 21 - round((4.8 + 1.9 * sin(t * 39)) * fold),
        )
        for off in (-1, 0, 1):
            line(
                ink if off != 0 else 0xE59F5B,
                (x + 2 + off, y + 15),
                (knee[0] + off, knee[1]),
                (foot[0], foot[1] + off),
            )
        dot(foot[0] + 1, foot[1], ink)
        dot(foot[0], foot[1], ink)
    if index == 9 and bow > 0.24:
        # Stretch through the toes, then exhale through the nostrils.
        far = x + 8 + round(7 * bow)
        line(ink, (x + 7, y + 18), (x + 8, y + 21), (far, y + 21))
        line(0xC17D38, (x + 8, y + 19), (x + 9, y + 20), (far - 1, y + 20))
        dot(far + 1, y + 21)
        if 0.28 < t < 0.68:
            jaw = hy + 15 + round(3 * arc(t, 0.28, 0.68))
            line(ink, (hx + 11, hy + 15), (hx + 12, jaw), (hx + 15, jaw))
            if jaw > hy + 16:
                line(0xE78366, (hx + 12, jaw - 1), (hx + 14, jaw - 1))
    if index == 5 and 0.4 < t < 0.74:
        dot(hx + 14, hy + 14, 0xE6B454)
        line(ink, (hx + 10, hy + 12), (hx + 12, hy + 12))
    if herd and index == 0 and 0 < t < 0.56:
        # The narrow shoot opens below the lip. Fold inward on the bite.
        # Let the last bend draw taut just before the stalk breaks on 20.
        j = round(t * 35)
        catch = ease(j, 5, 9)
        tip = round(22 + (hx + 14 - 22) * catch)
        level = min(24, round(24 + (hy + 15 - 24) * catch))
        bend = round(1 - ease(t, 0.35, 0.49))
        mid = min(23, round((23 + tip) / 2) + bend)
        v = round((26 + level) / 2)
        line(ink, (23, 27), (mid, v + 1), (tip, level + 1))
        line(0x9BCA44, (23, 26), (mid, v), (tip, level))
        dot(tip, level, 0xE3F994)
        dot(tip + 1, level - 1, 0xD4EF74)
        if j <= 5:
            dot(22, 23, 0x7BAE46)
            dot(22, 22, 0xD4EF74)
            dot(23, 24, 0x9BCA44)
        else:
            dot(tip - 1, level - 1, 0x7BAE46)
            if j < 9:
                dot(tip - 1, level, 0xD4EF74)
                dot(min(23, tip + 2), level - 2, 0xE3F994)
                dot(tip - 1, level - 2, 0x9BCA44)
    elif index == 0 and 0 < t < 0.56:
        # The folded leaf catches on the lip. The bend straightens as the
        # muzzle pulls back, then the broken tip travels with the jaw.
        catch = ease(t, 0.12, 0.25)
        tip = round(27 + (hx + 15 - 27) * catch)
        level = round(25 - 5 * ease(t, 0, 0.14) + (hy + 15 - 20) * catch)
        bend = round(1 - ease(t, 0.35, 0.49))
        middle = (round((29 + tip) / 2), round((25 + level) / 2) + bend)
        line(0x23352B, (29, 26), (middle[0], middle[1] + 1), (tip, level + 1))
        line(0x9BCA44, (29, 25), middle, (tip, level))
        line(0xD4EF74, (tip, level), (tip + 1, level - 1))
        line(0x7BAE46, (tip + 1, level), (tip + 3, level - 1))
        dot(tip + 1, level - 2, 0x9BCA44)
        dot(tip + 2, level - 2, 0xE3F994)
        if t < 0.21:
            dot(tip - 1, level - 1, 0xD4EF74)
    if chew > 0.05:
        length = round(4 * (1 - ease(t, 0.61, 0.97)))
        m = hy + 15 + round(0.7 * sin(49 * t))
        line(ink, (hx + 12, m + 1), (hx + 15, m + 1))
        if herd:
            tip = hx + 14
            end = min(23, tip + round(0.5 * length))
            line(0x9BCA44, (tip, m), (end, m + length))
            if length > 1:
                dot(end - 1, m + length - 1, milk)
                dot(end, m + length, 0xD4EF74)
        else:
            line(0x9BCA44, (hx + 14, m), (hx + 15 + length, m + length // 2))
            if length > 1:
                dot(hx + 15 + length, m + length // 2 - 1, milk)
                dot(hx + 14 + length, m + length // 2, 0xD4EF74)
    if index == 2 and 2 <= round(t * 35) <= 30:
        f = round(t * 35)
        # Stay in the clear patch behind the reeds. Pass the tip of the
        # swinging tail, then double back above it as the hoof comes down.
        fx, fy = (
            (2, 5), (3, 6), (4, 7), (6, 8), (7, 8), (7, 7),
            (6, 7), (6, 8), (5, 8), (5, 8), (4, 9), (5, 8),
            (4, 8), (4, 8), (4, 9), (3, 10), (3, 10), (3, 8),
            (3, 6), (4, 6), (5, 5), (7, 6), (7, 6), (8, 7),
            (7, 7), (5, 6), (4, 6), (3, 6), (2, 5),
        )[f - 2]
        dot(fx, fy)
        dot(fx, fy - 1)
        span = 1 if f % 2 else 0
        dot(fx - 1, fy - 1 - span, 0xDFFFEE)
        dot(fx + 1, fy - 1 - span, 0xBEE3EC)
        dot(fx + 1, fy, INK)
    if index == 3 and 0.025 < t < 0.94:
        bx = round(3 + 9 * ease(t, 0.02, 0.30) + 17 * ease(t, 0.70, 0.94))
        by = round((7 if regional else 13) + back - 5 * (1 - bird) - arc(t, 0.27, 0.35))
        flap = 0 if bird > 0.95 else round(2 * sin(t * 51))
        if regional:
            # Skim above the reeds without cropping the beak or raised wing.
            by = max(5, by)
            flap = min(flap, by - 4)
        line(
            ink, (bx - 3, by - 3), (bx - 1, by - 1), (bx + 2, by - 1), (bx + 2, by - 3)
        )
        line(0x5186A5, (bx - 2, by - 2), (bx + 1, by - 2), (bx + 2, by - 4))
        dot(bx + 3, by - 3, amber)
        dot(bx + 1, by - 1, milk)
        dot(bx, by)
        dot(bx + 1, by)
        line(0x34576B, (bx, by - 2), (bx - 2, by - 2 - flap))
        dot(bx - 2, by - 3 - flap, 0x81D3C6)
    if index == 6:
        for j in range(11):
            u = (t - 0.19 - j * 0.027) / 0.49
            if 0 < u < 1:
                px = round(14 + (j % 4 - 1.5) * u * 8 + 2 * sin(u * 7 + j))
                py = round(
                    (7 if regional else 13) - sin(pi * u) * (4 + j % 3) + 14 * u * u
                )
                dot(px, py, 0x964422)
                dot(px + 1, py - 1, 0xFFDA82)
    if index == 8 and not herd:
        f = round(t * 35)
        if 4 <= f <= 31:
            lip = min(23, hy + 14) if regional else hy + 15
            im = Image.alpha_composite(calf_visit(f, ink, lip), im)
    return im if regional else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
