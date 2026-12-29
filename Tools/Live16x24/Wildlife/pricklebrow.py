"""Pricklebrow idles. The gecko faces up and right in all 36-pose clips.

Parts include the roots hidden by the next layer. Coordinates are in the
16 x 16 body. Pen adds the 8 px margin. A cel holds the first y, then one
(x, paint) run per row. A dot leaves the layer underneath untouched.
"""

from math import cos, pi, sin

PALETTE = {
    "k": "151522", "t": "292760", "a": "4149bb", "c": "8ba8fc", "f": "dedbed",
    "b": "b74719", "m": "ff9b2e", "s": "ffce41", "e": "fffec1",
}
INK, SHADE, BLUE, SKY, TIP, RUST, AMBER, SUN, EYE = (
    "#" + PALETTE[k] for k in "ktacfbmse"
)
LIP, PINK, GLEAM = "#972e47", "#f28976", "#fff3c0"

# Draw from the ground up. Rest and all posed parts share this drawing.
PARTS = {
    "tail": (10, (5, "katak"), (5, "ktcatk"), (6, "kcatk"), (5, "kcatk"),
             (3, "kcatk"), (0, "fcakk")),
    "hind_far": (6, (2, "c"), (1, "katakk"), (1, "ak..ak")),
    "fore_far": (2, (3, "kk"), (2, "kcakk"), (2, "ak.kak"), (5, "kack"), (6, "ktk")),
    "hind_near": (10, (7, "kkk"), (8, "katcak"), (11, ".ak"), (12, "ack")),
    "fore_near": (6, (8, "kaak"), (9, "ktakk"), (10, "kkacc"), (13, "ak")),
    "waist": (7, (4, "kcatk"), (4, "caatk"), (4, "kaatk"), (4, "ktcatk"), (5, "ktcatk")),
    "shoulder": (4, (7, "kack"), (5, "kcaaatk"), (4, "kcaattk"), (4, "kcatkk"), (5, "aatk")),
    # Keep a notch ahead of the bib under the projecting lower jaw.
    "bib": (4, (10, "kkkkk"), (9, "tkbk"), (9, "kssbk"), (9, "kmbk")),
    "head": (1, (10, "kkkk"), (8, "kaackakk"), (8, "kaakekak"), (7, "kcaatacck"), (8, "at.kkkk")),
    "spine_far": (0, (9, "f"), (10, "ck"), (11, "c")),
    "spine_near": (1, (6, "f"), (7, "cc"), (9, "c")),
}


def pixels(cel):
    y, *rows = cel
    for v, (x, row) in enumerate(rows, y):
        for u, key in enumerate(row, x):
            if key != ".":
                yield u, v, key


def rest():
    rows = [["."] * 16 for _ in range(16)]
    for cel in PARTS.values():
        for x, y, key in pixels(cel):
            rows[y][x] = key
    return PALETTE, tuple("".join(row) for row in rows)


BODY = rest()


def paint(p, cel, x, y):
    for u, v, key in pixels(cel):
        p.dot(x + u, y + v, "#" + PALETTE[key])


def ease(t, a, b):
    z = min(1, max(0, (t - a) / (b - a)))
    return z * z * (3 - 2 * z)


def hold(t, a, b, c, d):
    return ease(t, a, b) * ease(t, d, c)


# The hip stays at (6, 10). The heel of the bend rolls left first. The
# tapered tip follows it along the ground, then flexes beyond the far toes.
UNFURL = (
    PARTS["tail"],
    (11, (5, "ktcatk"), (6, "kcatk"), (4, "kccatk"), (2, "kcaatk"), (-1, "fcakk")),
    (11, (5, "ktcatk"), (5, "kcaatk"), (3, "kccatk"), (1, "kcaatk"), (-2, "fcakk")),
    (11, (5, "ktcatk"), (4, "kcaatk"), (1, "kkccaatk"), (-3, "fcccaaakk"), (0, "kkk")),
    (11, (4, "ktcatk"), (3, "kccatk"), (-4, "fc...kccaatk"), (-3, "kccaaaatk"), (-2, "kkktkk")),
    (11, (4, "ktcatk"), (-5, "f......kkccatk"), (-5, "kc..kkccaaatk"),
     (-4, "kcccaaattk"), (-3, "kkttkk")),
    (11, (-5, "f........ktcatk"), (-5, "kc..kkkcccatk"),
     (-4, "kcccaacaatk"), (-3, "ktttttkk")),
)
# Each exposed tip starts at x <= -3. A separate pale point marks the end.
LURE_BEND = (11, (4, "ktcatk"), (-3, "ckkkcckccatk"),
             (-3, "kcaaaacaatk"), (-2, "ktttttkk"))
TIPS = (
    (10, (-6, "f"), (-6, "kcak"), (-5, "kcc")),
    (9, (-6, "f"), (-6, "ck"), (-6, "kca"), (-5, "kac")),
    (8, (-5, "f"), (-5, "ck"), (-5, "ca"), (-5, "kca"), (-4, "ka")),
    (7, (-4, "f"), (-5, "kc"), (-5, "ca"), (-5, "ca"), (-5, "kca"), (-4, "ka")),
    (7, (-3, "f"), (-5, "kc"), (-5, "ca"), (-5, "ca"), (-5, "kca"), (-4, "ka")),
)


def tail(p, x, y, bend):
    if bend < len(UNFURL):
        paint(p, UNFURL[bend], x, y)
    else:
        paint(p, LURE_BEND, x, y)
        paint(p, TIPS[bend - len(UNFURL)], x, y)


# In sleep the tail slides under the lowered cheek, from left to right.
# The point steps at most two pixels on the way in and out of the curl.
TUCK = (
    PARTS["tail"],
    (11, (5, "ktcatk"), (6, "kcatk"), (5, "kcatk"), (4, "kcatk"), (2, "fcakk")),
    (11, (5, "ktcatk"), (6, "kcatk"), (5, "kcatk"), (4, "kcatk"), (4, "cak"), (4, "f")),
    (11, (4, "ktcaak"), (4, "kcaatk"), (3, "kcatk"), (3, "kcatk"), (4, "kca"), (5, "cf")),
    (11, (4, "ktcaak"), (3, "kcaatk"), (2, "kcatk"), (3, "kcatk"), (4, "kcakk"), (5, "kccf")),
    (11, (4, "ktcaak"), (3, "kcaatk"), (2, "kcatk"), (2, "kcatk"), (3, "kccaakk"), (5, "kaccaf")),
    (11, (4, "ktcaak"), (2, "kkcaatk"), (2, "kcatk"), (2, "kcatk"),
     (3, "kccaaakk.f"), (5, "ktaaacc")),
    (11, (4, "ktcaak"), (2, "kkcaatk"), (2, "kcatk"), (2, "kcatk......f"),
     (3, "kccaaacccck"), (5, "kttkkk")),
)

# Crouching elbows fold clear of the swept brow. Keep the far pad at (2,4).
FOLDED = (2, (2, "kk"), (1, "kcak"), (2, "ak.kk"), (5, "kack"), (6, "ktk"))
FANS = (
    PARTS["bib"],
    (4, (10, "kkkkk"), (9, "tsssmk"), (9, "tsmmbk"), (9, "kmmmbk"), (10, "kbk")),
    (4, (10, "kkkkk"), (9, "tsssmk"), (9, "tssmmk"), (9, "ksmmbk"),
     (10, "kmbbk"), (11, "kbk")),
    (4, (10, "kkkkk"), (9, "tsssmk"), (9, "tssmmk"), (9, "kssmmk"),
     (10, "ksmbmk"), (10, "kmmbbk"), (11, "kbmk")),
    (4, (10, "kkkkk"), (9, "tsssmk"), (9, "tssmmk"), (9, "kssmmk"),
     (10, "ksmmbk"), (10, "ksmbmk"), (11, "kmmbk"), (12, "kbmk")),
)


def brow(p, x, y, height, folded):
    if height:
        # Flare both spines in the salute. The distant point leads.
        for u, v, a, b in ((11, 2, 9 + height, -height - 1), (9, 3, 6 - height, 1 - height)):
            p.line(INK, (x + u - 1, y + v), (x + a - 1, y + b + 1))
            p.line(SKY, (x + u, y + v), (x + a, y + b))
            p.dot(x + a, y + b, TIP)
    else:
        paint(p, PARTS["spine_far"], x, y)
        if folded:
            paint(p, (-1, (6, "f"), (7, "c"), (8, "c"), (9, "c")), x, y)
        else:
            paint(p, PARTS["spine_near"], x, y)


def bridge(p, start, end, colors):
    # Expose a little more of a joint when the two layers draw apart.
    x, y = start
    u, v = end
    for offset, color in enumerate(colors, -(len(colors) // 2)):
        p.line(color, (x + offset, y), (u + offset, v))


def pose(p, *, x=0, y=0, reach=0, lift=0, bend=0, brace=0, blink=False,
         crown=0, fan=0, tuck=0, hind=0, kick=0, scratch=None, tail_cel=None):
    x, y = round(x), round(y)
    u, v = round(reach), -round(lift)
    hx, hy = x + u, y + v
    sx, sy = x + round(0.5 * u), y + round(0.5 * v)
    fore = x + round(brace)
    rear = x + round(hind)
    folded = v > 0 and u <= 0
    if tail_cel is not None:
        paint(p, tail_cel, x, y)
    elif tuck:
        paint(p, TUCK[tuck], x, y)
    else:
        tail(p, x, y, bend)
    if kick:
        # Far hind leg reaches away from the hip in the litter kicks.
        p.line(INK, (x + 5, y + 8), (x + 2, y + 6), (x + 1 - kick, y + 7))
        p.line(BLUE, (x + 5, y + 8), (x + 2, y + 7), (x + 1 - kick, y + 8))
        p.dot(x + 2, y + 6, SKY)
        p.dot(x + 1 - kick, y + 9, SKY)
    else:
        paint(p, PARTS["hind_far"], x, y)
    paint(p, FOLDED if folded else PARTS["fore_far"], x, y)
    paint(p, PARTS["hind_near"], rear, y)
    if not scratch:
        if (sx, sy) != (fore, y):
            bridge(p, (sx + 9, sy + 6), (fore + 11, y + 8), (INK, BLUE, INK))
        paint(p, PARTS["fore_near"], fore, y)
    paint(p, PARTS["waist"], x, y)
    if sy < y or sx != x:
        bridge(p, (x + 6, y + 8), (sx + 6, sy + 7), (INK, SKY, BLUE, SHADE, INK))
    paint(p, PARTS["shoulder"], sx, sy)
    if scratch:
        # The shoulder and elbow pass behind the bib. The raised pad passes
        # in front of the cheek on the way back toward the closed eye.
        raised, stroke = scratch
        elbow = round(12 + 2 * raised), round(8 - 2 * raised)
        hand = round(13 + raised), round(9 * (1 - raised) + raised * (hy + 4 - stroke))
        joint = ((9, 6), (11, 8), elbow, hand)
        for dx, dy in ((1, 0), (0, 1)):
            p.line(INK, *((a + dx, b + dy) for a, b in joint))
        p.line(BLUE, *joint)
        p.line(SKY, (elbow[0] - 1, elbow[1] + 1), elbow)
    paint(p, FANS[fan], hx, hy)
    paint(p, PARTS["head"], hx, hy)
    brow(p, hx, hy, crown, folded)
    if blink:
        p.dot(hx + 12, hy + 3, SHADE)
    if scratch:
        p.line(SKY, (hand[0], hand[1] + 1), hand)
        p.dot(hand[0] - 1, hand[1], TIP)
    return hx + 12, hy + 3


# Both licks leave the lip at eye + (2,1), fold across the eye for three
# pictures, then return under the cheek. The tongue never starts at the brow.
LICK = (
    ((3, 1), (3, 1)), ((4, 1), (4, 0)), ((4, 1), (5, -1)),
    ((5, 0), (5, -2)), ((5, -1), (4, -3)), ((4, -1), (2, -2)),
    ((4, -1), (1, -1)), ((3, -1), (0, 0)), ((3, 0), (-1, 0)),
    ((3, 0), (0, 0)), ((3, 1), (1, 1)), ((3, 1), (2, 1)),
)


def polish(p, t):
    for start in (0.07, 0.49):
        if start < t < start + 0.41:
            z = hold((t - start) / 0.41, 0.03, 0.28, 0.77, 0.98)
            x, y = pose(p, lift=1.5 * z, reach=-z, bend=round(2 * z))
            j = round(35 * t) - round(35 * start) - 1
            if 0 <= j < len(LICK):
                (bx, by), (u, v) = LICK[j]
                p.line(LIP, (x + 3, y + 1), (x + bx + 1, y + by), (x + u + 1, y + v))
                p.line(PINK, (x + 2, y + 1), (x + bx, y + by), (x + u, y + v))
                if u:
                    p.dot(x + u, y + v, GLEAM)
            return
    pose(p)


def salute(p, t):
    set_foot = hold(t, 0.01, 0.14, 0.8, 0.99)
    rise = hold(t, 0.16, 0.27, 0.47, 0.8)
    spread = hold(t, 0.09, 0.23, 0.67, 0.87)
    pose(p, reach=2 * set_foot, lift=3 * rise - 1.5 * set_foot,
         bend=round(3 * set_foot + sin(36 * t) * rise), crown=round(3 * spread),
         fan=round(spread), brace=2 * set_foot)


def shed(p, t):
    curl = hold(t, 0.03, 0.22, 0.48, 0.74)
    stretch = hold(t, 0.37, 0.54, 0.67, 0.92)
    x, y = pose(p, reach=3 * stretch - 1.5 * curl, lift=2 * stretch - curl,
                brace=stretch, bend=round(4 * curl), blink=0.3 < t < 0.57)
    if 0.04 < t < 0.88:
        # A pale strip catches on the nape, then peels away on the jerk.
        for n in range(6):
            if n > 6 * ease(t, 0.04, 0.38):
                continue
            z = ease(t, 0.39 + 0.025 * n, 0.75 + 0.025 * n)
            if z < 1:
                u = round((x - 3 - n) * (1 - z) - 6 * z)
                v = round((y + n) * (1 - z) + (9 + n) * z - 24 * z * (1 - z))
                p.line("#98aea5", (u, v), (u + 1, v + 1))
                p.dot(u, v, "#e1dcc1")


LURE_BENDS = (
    0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 10, 9, 8, 7, 7, 8,
    9, 10, 11, 10, 9, 8, 7, 8, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0,
)


# The insect banks away from the far forefoot on the last two bends.
APPROACH = ((3, -6), (2, -5), (0, -3), (-2, 0), (-3, 2), (-4, 4), (-4, 5), (-4, 5))
HOVER = ((-5, 5), (-5, 4), (-4, 3), (-3, 2), (-3, 1))
LEAVE = ((-4, 5), (-5, 4), (-3, 2), (-1, 0), (1, -2), (2, -4), (3, -5))


def lure(p, t):
    j = round(35 * t)
    z = hold(t, 0.02, 0.19, 0.68, 0.95)
    # Brace low with the muzzle looking forward. The insect changes
    # direction two poses after the tail, keeping daylight between them.
    pose(p, lift=-z, brace=z, bend=LURE_BENDS[j])
    if not 2 <= j <= 32:
        return
    if j < 10:
        x, y = APPROACH[j - 2]
    elif j < 26:
        x, y = HOVER[LURE_BENDS[j - 2] - 7]
    else:
        x, y = LEAVE[j - 26]
    p.line(INK, (x, y - 1), (x, y + 1))
    p.line(INK, (x - 1, y), (x + 1, y))
    p.dot(x, y, "#ffaf32")
    for side in (-1, 1):
        p.dot(x + side, y - 1, "#ebfffd")
        p.dot(x + 2 * side, y - 1 - j % 2, "#7ffaff")
        p.dot(x + 2 * side, y - j % 2, INK)
        if j % 2:
            p.dot(x + side, y - 2, "#a3f9ff")


def display(p, t):
    spread = hold(t, 0.05, 0.24, 0.69, 0.96)
    high = spread * (0.5 + 0.5 * cos(t * 6 * pi))
    pose(p, lift=5 * high - spread, reach=spread, brace=2 * spread,
         bend=round(3 * spread - high), fan=round(spread + 3 * high))


# The shoulders sink between bent elbows. The far hind foot stays at
# (1,8). The near knee folds in before the tip slips under the forefoot.
SLEEP_FAR = (
    PARTS["fore_far"],
    (3, (3, "kk"), (2, "kcakk"), (3, "ak.ak"), (5, "kack"), (6, "ktk")),
    (4, (4, "kk"), (3, "kcakk"), (3, "ak.ak"), (5, "kack")),
    (5, (5, "kk"), (4, "ackak"), (5, "kak"), (6, "kack")),
)
SLEEP_NEAR = (
    PARTS["fore_near"],
    (7, (9, "kaak"), (10, "ktakk"), (11, "kkacc"), (13, "ak")),
    (8, (9, "kaak"), (11, "kktak"), (12, "kkack"), (14, "ak")),
    (9, (10, "kaak"), (11, "kktak"), (12, "kkack"), (14, "kak")),
    (10, (10, "kaak"), (12, "ktak"), (13, "kack"), (14, "ack")),
)


def sleep(p, t):
    j = round(35 * t)
    tired = hold(t, 0.04, 0.38, 0.72, 0.98)
    curl = max(0, min(j - 6, 33 - j, len(TUCK) - 1))
    drop = round(7 * tired)
    if not drop:
        pose(p, tuck=curl)
        return
    fold = round(3 * tired)
    fore = round(4 * tired)
    paint(p, TUCK[curl], 0, 0)
    paint(p, PARTS["hind_far"], 0, 0)
    paint(p, SLEEP_FAR[fold], 0, 0)
    rear = round(5 * tired)
    paint(p, PARTS["hind_near"], -rear, 0)
    paint(p, SLEEP_NEAR[fore], 0, 0)
    paint(p, PARTS["waist"], -int(drop >= 4), 0)
    paint(p, PARTS["shoulder"], 0, fore)
    paint(p, PARTS["bib"], 0, drop)
    paint(p, PARTS["head"], 0, drop)
    if drop >= 4:
        # Lay both spines back along the sleeping head.
        paint(p, (0, (8, "f"), (9, "cc"), (11, "c")), 0, drop)
        paint(p, (1, (5, "fc"), (7, "cc"), (9, "c")), 0, drop)
    else:
        paint(p, PARTS["spine_far"], 0, drop)
        paint(p, (0, (6, "f"), (7, "c"), (8, "cc")), 0, drop)
    # The nearer toes turn out of the joint as the throat settles.
    if drop >= 6:
        paint(p, (12, (11, "ka"), (11, "kac")), -rear, 0)
    if tired > 0.8 or 0.14 < t < 0.2:
        p.dot(12, 3 + drop, SHADE)
        if drop >= 6:
            p.line(SKY, (11, 2 + drop), (12, 2 + drop))


def stalk(p, t):
    coil = hold(t, 0.05, 0.28, 0.39, 0.49)
    snap = hold(t, 0.39, 0.5, 0.58, 0.76)
    z = min(1, max(0, (t - 0.39) / 0.15))
    leap = 4 * z * (1 - z)
    swallow = hold(t, 0.67, 0.76, 0.82, 0.91)
    x, y = pose(p, x=4 * snap, y=-3 * leap, reach=snap - coil,
                lift=-2 * coil - 2 * snap + 2 * swallow, brace=snap + leap,
                bend=round(5 * coil + 3 * snap), hind=-2 * leap)
    j = round(35 * t)
    if 3 <= j <= 21:
        # A short run, a jump to escape, then a direct line to the lip.
        u = 21 - round(3 * ease(t, 0.07, 0.4)) + round(3 * ease(t, 0.4, 0.48))
        v = 13 - (j % 2) - round(5 * ease(t, 0.4, 0.5))
        if j >= 17:
            u, v = ((21, 7), (21, 7), (21, 7), (20, 6), (19, 6))[j - 17]
            p.line(LIP, (x + 2, y + 2), (u, v + 1))
            p.line(PINK, (x + 2, y + 1), (u, v))
        if j < 21:
            p.oval(u, v, 1, 1, "#ce4c2b", INK)
            p.dot(u, v, "#f48428")
            p.dot(u + 1, v + 1 - j % 2, INK)
        else:
            p.dot(u, v, "#f48428")


RUB_ARM = (
    PARTS["fore_near"],
    (7, (8, "katk"), (9, "katkk"), (10, "ktacc"), (13, "ak")),
    (8, (7, "kack"), (8, "katkk"), (9, "ktaac"), (11, "kck")),
    (9, (6, "kack"), (7, "katk"), (7, "ktak"), (8, "kacc"), (10, "ak")),
    (9, (6, "kack"), (6, "katk"), (6, "kack"), (6, "ktak"), (7, "kacc"), (8, "kk")),
    (9, (6, "kack"), (5, "kack"), (4, "kack"), (4, "ktak"), (5, "kack"), (6, "kcck")),
)
RUB_SWEEP = (11, (5, "ktcatk"), (4, "kcaatk"), (3, "kcatk"), (2, "kcatk"), (0, "fcakk"))


def scrub_sand(p, age, short):
    # Loose grains build in front of the cheek, scatter, then drop.
    if age < 0 or age >= (5 if short else 7):
        return
    q = (0, 2, 3, 5, 6)[age] if short else age
    start = 9 + int(short)
    edge = start + min(4, q)
    p.line("#704233", (edge - 3, 15), (edge + 1, 15))
    if q <= 4:
        p.dot(start, 15, "#ba7748")
        p.dot(edge - 1, 15, "#e1af79")
        p.dot(edge + 1, 14, "#dfab6b")
    if 1 <= q <= 5:
        x, y = ((12, 14), (13, 14), (14, 13), (15, 13), (15, 14))[q - 1]
        p.dot(x, y, "#f4da9d")
        p.dot(edge, 15, "#c68653")
    if 1 < q < 5:
        p.dot(15, 15, "#c58449")


# A three-pixel scrub on poses 9–12. Ease off and draw the head back
# above the ground, then press through two pixels on poses 20–22.
RUB_DRAG = (
    0, 0, 0, 0, -1, -2, -2, -3, -3, -3, -2, -1, 0, 0, 0, 0, 0, -1,
    -2, -3, -3, -2, -1, -1, -1, -1, -1, -1, 0, 0, 0, 0, 0, 0, 0, 0,
)


def rub(p, t):
    j = round(t * 35)
    press = hold(j, 2, 8, 25, 33)
    rise = hold(j, 14, 16, 17, 19)
    x = RUB_DRAG[j]
    y = round(7 * press - 3 * rise)
    fold = round(5 * press)
    if not (fold or y):
        pose(p)
        return
    paint(p, RUB_SWEEP if fold >= 3 else PARTS["tail"], 0, 0)
    paint(p, PARTS["hind_far"], 0, 0)
    paint(p, SLEEP_FAR[round(3 * press)], 0, 0)
    if fold < 4:
        paint(p, PARTS["hind_near"], -fold, 0)
    else:
        paint(p, (10, (3, "kack"), (2, "kactk"), (2, "ak.tk")), 0, 0)
    paint(p, PARTS["waist"], 0, 0)
    paint(p, PARTS["shoulder"], round(x / 2), min(3, round(y / 2)))
    paint(p, RUB_ARM[fold], 0, 0)
    paint(p, PARTS["bib"], x, y)
    paint(p, PARTS["head"], x, y)
    if y <= 4:
        brow(p, x, y, 0, y > 1)
    else:
        # Fold the spines along the skull and close the eye on contact.
        paint(p, (-2, (9, "f"), (10, "c"), (10, "ck"), (11, "c")), x, y)
        paint(p, (-1, (6, "f"), (7, "c"), (8, "c"), (9, "c")), x, y)
        if y >= 6:
            p.line(INK, (x + 11, y + 2), (x + 12, y + 2))
            p.line(SKY, (x + 11, y + 3), (x + 12, y + 3))
            p.line(INK, (x + 9, y + 7), (x + 12, y + 7))
    scrub_sand(p, j - 9, False)
    scrub_sand(p, j - 20, True)


def scratch(p, t):
    h = hold(t, 0.1, 0.31, 0.71, 0.89)
    beat = sin(t * 10 * pi) * h
    # The pad moves against the cheek between nods. Its highlight touches
    # the brow while the eye is shut, then returns over the lip.
    hand = (h, h * cos(t * 10 * pi)) if h > 0.06 else None
    pose(p, lift=2 * h + beat, reach=-h, blink=h > 0.8,
         bend=round(3 * h), scratch=hand)
    if 0.55 < t < 0.89:
        for n in range(3):
            z = (t - 0.55 - n * 0.035) / 0.24
            if 0 < z < 1:
                p.dot(14 + z * (4 + n), 2 + 6 * z - 14 * z * (1 - z), AMBER)


def litter(p, t):
    work = hold(t, 0.04, 0.19, 0.69, 0.94)
    j = round(t * 35)
    # Each leaf touches the far hind pad before being tossed free.
    start = next((a for a in (1, 12, 22) if a <= j < a + 10), None)
    age = j - start if start is not None else -1
    kick = (0, 0, 1, 2, 3, 3, 2, 1, 0, 0)[age] if age >= 0 else 0
    pose(p, lift=-2 * work, reach=kick * 0.5, kick=kick, brace=2 * work, bend=round(work))
    if age >= 0:
        u = (0, 0, -1, -2, -3, -4, -5, -5, -5, -6)[age]
        v = (9, 9, 9, 8, 8, 7, 7, 8, 10, 11)[age]
        # The straw edge turns over as it leaves the toes. Keep the throw
        # low enough to separate it from the upright tufts behind it.
        tilt = -1 if age < 4 else 1
        p.line("#38212b", (u - 1, v + tilt), (u, v + 1), (u + 1, v - tilt))
        p.dot(u - 1, v, "#e08739")
        p.line("#fff8bc", (u, v), (u + 1, v - tilt))
        if 4 <= age <= 8:
            p.dot(u + 2, v + 1, "#b68146")
            p.dot(u + 1, v + 3, "#70462d")


def gecko(p, body, i, t):
    # The sheet builder supplies BODY as a flattened image for the endpoints.
    # The intervening poses need its concealed joints, kept in PARTS above.
    (polish, salute, shed, lure, stalk, rub, display, sleep, scratch, litter)[i](p, t)
