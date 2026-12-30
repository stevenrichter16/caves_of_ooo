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
    "tail": (10, (5, "kat"), (5, "kcat"), (5, "kcat"), (4, "kcat"), (4, "cat"), (0, "fccakk")),
    "hind_far": (9, (2, "ckk"), (1, "kaakk"), (1, "ak.ak")),
    "fore_far": (9, (9, "ktak"), (10, "ktak"), (12, "ka"), (13, "ak")),
    "hind_near": (10, (5, "kak"), (6, "kak"), (7, "kak"), (7, "kak"), (7, "ak"), (7, "ack")),
    "fore_near": (9, (9, "kak"), (9, "kak"), (10, "ak"), (10, "ak"), (10, "kak"), (11, "caak")),
    "waist": (8, (4, "kkkak"), (3, "kccaaak"), (4, "aaattk"), (4, "attk")),
    "shoulder": (7, (7, "kkcaak"), (6, "cccaaak"), (6, "aaatkk"), (7, "ttk")),
    "bib": (8, (10, "ttkkk"), (10, "kssmb"), (10, "kbk")),
    "head": (4, (9, "kkk"), (9, "kccaaak"), (8, "kaakekak"), (9, "caataak"), (9, "attkkk")),
    "spine_far": (3, (9, "f"), (10, "cc")),
    "spine_near": (5, (6, "f"), (7, "cc"), (9, "c")),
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


# Roll the base toward the far toes before turning up the pale point.
# The low arc clears the heel at (1, 11) and the planted pad at (8, 15).
UNFURL = (
    PARTS["tail"],
    (10, (4, "katk"), (4, "kcatk"), (4, "kcatk"), (3, "kcatk"), (1, "kccat"), (-1, "fcakk")),
    (10, (4, "katk"), (4, "kcatk"), (3, "kcatk"), (2, "kcatk"), (0, "kccatk"), (-2, "fcakk")),
    (10, (4, "katk"), (4, "kcatk"), (3, "kcatk"), (1, "kkcatk"), (-3, "fcccaaatk"),
     (0, "kkktk")),
    (10, (4, "katk"), (4, "kcatk"), (3, "kcatk"), (-4, "fc..kkccatk"), (-3, "kccaaaatk"),
     (-2, "kkktkk")),
    (10, (4, "katk"), (4, "kcatk"), (-5, "f.......kcatk"), (-5, "kc..kkkccatk"),
     (-4, "kcccaatttk"), (-3, "kkttkkk")),
    (10, (4, "katk"), (-5, "f........kcatk"), (-5, "kc......kcatk"), (-4, "kckkkkccatk"),
     (-3, "kcaaaatttk"), (-2, "kttttkk")),
)
LURE_BEND = (10, (4, "katk"), (4, "kcatk"), (-3, "ck....kcatk"), (-3, "kcakkkcat"),
             (-2, "kccaaatk"), (-1, "kttttkk"))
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


# Elbows turn beneath the shoulder, keeping the last two digits anchored.
BRACE = (9, (8, "kak"), (9, "kak"), (9, "ktak"), (9, "ktak"), (10, "ka"), (10, "kcaak"))
REACH = (9, (9, "kaak"), (10, "ktak"), (10, "kak"), (10, "kak"), (11, "ak"), (11, "kcak"))
FOLDED = (9, (8, "ktk"), (8, "kak"), (9, "ak"))
FANS = (
    PARTS["bib"],
    (8, (10, "ttkkk"), (10, "ksssmk"), (10, "ksmmbk"), (11, "kmbk")),
    (8, (10, "ttkkk"), (10, "ksssmk"), (10, "kssmmk"), (11, "ksmbk"), (12, "kbk")),
    (8, (10, "ttkkk"), (10, "ksssmk"), (10, "kssmmk"), (11, "ksmbk"),
     (11, "ksmbk"), (12, "kbk")),
    (8, (10, "ttkkk"), (10, "ksssmk"), (10, "kssmmk"), (10, "kssmmk"),
     (11, "ksmmbk"), (11, "ksmbk"), (12, "kmbk")),
)


def brow(p, x, y, height, folded):
    if height:
        # Flare both spines in the salute. The distant point leads.
        for u, v, a, b in ((11, 5, 9 + height, 2 - height), (9, 6, 6 - height, 4 - height)):
            p.line(INK, (x + u - 1, y + v), (x + a - 1, y + b))
            p.line(SKY, (x + u, y + v), (x + a, y + b))
            p.dot(x + a, y + b, TIP)
    else:
        paint(p, PARTS["spine_far"], x, y)
        if folded:
            paint(p, (4, (6, "f"), (7, "c"), (8, "c"), (9, "c")), x, y)
        else:
            paint(p, PARTS["spine_near"], x, y)


def bridge(p, start, end, colors):
    # Expose a little more of a joint when the two layers draw apart.
    x, y = start
    u, v = end
    for offset, color in enumerate(colors, -(len(colors) // 2)):
        p.line(color, (x + offset, y), (u + offset, v))


# The ankle cups the straw and sweeps it left. The toe rises clear
# as the straw turns and slides off the pad.
KICK = (
    (9, (2, "ckk"), (2, "aakk"), (1, "ak.ak")),
    (8, (0, "kk"), (0, "caackk"), (2, "aak")),
    (8, (-1, "kkk"), (-1, "caackk"), (1, "kaakk")),
    (7, (-2, "kk"), (-2, "aak"), (-2, "c.kackk"), (2, "aak")),
)


def pose(p, *, x=0, y=0, reach=0, lift=0, bend=0, blink=False, crown=0, fan=0,
         front=(0, 0), rear=(0, 0), arm=None, far=None, tail_cel=None,
         glance=False, kick=None, scratch=None):
    x, y = round(x), round(y)
    u, v = round(reach), -round(lift)
    hx, hy = x + u, y + v
    sx, sy = x + round(0.5 * u), y + min(0, round(0.5 * v))
    if tail_cel is not None:
        paint(p, tail_cel, x, y)
    else:
        tail(p, x, y, bend)
    paint(p, PARTS["hind_far"] if kick is None else KICK[kick], x, y)
    paint(p, far or PARTS["fore_far"], x, y)
    paint(p, PARTS["hind_near"], x + rear[0], y + rear[1])
    if not scratch:
        if arm is None:
            arm = REACH if u >= 2 else PARTS["fore_near"]
        if sy < y or sx > x:
            bridge(p, (sx + 9, sy + 9), (x + 10, y + 10), (INK, BLUE, INK))
        paint(p, arm, x + front[0], y + front[1])
    paint(p, PARTS["waist"], x, y)
    if sy < y or sx != x:
        bridge(p, (x + 6, y + 9), (sx + 7, sy + 8), (INK, SKY, BLUE, SHADE, INK))
    paint(p, PARTS["shoulder"], sx, sy)
    if scratch:
        # Raise the palm clear of the throat before reaching the cheek.
        raised, stroke, outward = scratch
        elbow = round(10 + 4 * raised), round(12 - 3 * raised)
        hand = (round(13 + raised + outward),
                round(14 * (1 - raised) + raised * (hy + 7 - stroke)))
        joint = ((sx + 9, sy + 9), (10, 11), elbow, hand)
        for dx, dy in ((1, 0), (0, 1)):
            p.line(INK, *((a + dx, b + dy) for a, b in joint))
        p.line(BLUE, *joint)
        p.line(SKY, (elbow[0] - 1, elbow[1] + 1), elbow)
    paint(p, FANS[fan], hx, hy)
    paint(p, PARTS["head"], hx, hy)
    brow(p, hx, hy, crown, v > 0 and u <= 0)
    if blink:
        p.dot(hx + 12, hy + 6, SHADE)
    if glance:
        # Follow the gnat with the pupil, without turning the skull.
        p.dot(hx + 12, hy + 6, INK)
        p.dot(hx + 11, hy + 6, EYE)
        p.dot(hx + 10, hy + 6, INK)
    if scratch:
        p.line(SKY, (hand[0], hand[1] + 1), hand)
        p.dot(hand[0] - 1, hand[1], TIP)
    return hx + 12, hy + 6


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
         fan=round(spread))


# Roll the back under the strip as the shoulders pull away. The crease
# travels to the far hip, freeing the last corner on pose 26.
PEEL = (
    (7, (6, "kk")),
    (6, (6, "kk"), (5, "kca")),
    (6, (5, "kk"), (5, "caa")),
    (5, (4, "kk"), (5, "ca"), (5, "aa")),
    (5, (3, "kk"), (3, "kca"), (4, "aat")),
    (5, (3, "kk"), (3, "kca"), (4, "aat")),
    (6, (2, "kk"), (3, "cat"), (3, "ka")),
    (7, (2, "kk"), (3, "ca")),
    (8, (3, "k")),
)


def shed(p, t):
    curl = hold(t, 0.03, 0.22, 0.48, 0.74)
    stretch = hold(t, 0.37, 0.54, 0.67, 0.92)
    x, y = pose(p, reach=3 * stretch - 1.5 * curl, lift=2 * stretch - curl,
                bend=round(4 * curl), blink=0.3 < t < 0.57)
    j = round(35 * t)
    if 18 <= j <= 26:
        paint(p, PEEL[j - 18], 0, 0)
    if 0.04 < t < 0.88:
        # A pale strip catches on the nape, then peels away on the jerk.
        for n in range(6):
            if n > 6 * ease(t, 0.04, 0.38):
                continue
            z = ease(t, 0.39 + 0.025 * n, 0.75 + 0.025 * n)
            if z < 1:
                u = round((x - 3 - n) * (1 - z) - 6 * z + z * (1 - z) ** 3)
                v = round((y + n) * (1 - z) + (9 + n) * z - 28 * z * (1 - z))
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
    # Brace without moving any of the four pads. The insect changes
    # direction two poses after the tail, keeping daylight between them.
    low = 4 <= j <= 28
    pose(p, lift=-int(low), arm=BRACE if low else None,
         glance=5 <= j <= 27, bend=LURE_BENDS[j])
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
    pose(p, lift=5 * high - spread, reach=spread,
         arm=(None, BRACE, REACH)[round(2 * spread)],
         bend=round(3 * spread - high), fan=round(spread + 3 * high))


# Slide the tail under the lowered cheek. The point advances at most
# two pixels per pose, behind the folded knee and in front of the chin.
TUCK = (
    PARTS["tail"],
    (10, (4, "katk"), (4, "kcatk"), (4, "kcatk"), (4, "kcatk"), (3, "kcatk"), (2, "fcakk")),
    (10, (4, "katk"), (4, "kcatk"), (4, "kcatk"), (3, "kcatk"), (3, "kcatk"),
     (4, "cak"), (4, "f")),
    (10, (4, "katk"), (4, "kcatk"), (3, "kcatk"), (3, "kcatk"), (3, "kcatk"),
     (4, "kca"), (5, "cf")),
    (10, (4, "katk"), (4, "kcatk"), (3, "kcatk"), (2, "kcatk"), (3, "kcatk"),
     (4, "kcakk"), (5, "kccf")),
    (10, (4, "katk"), (4, "kcatk"), (2, "kkcatk"), (2, "kcatk"), (2, "kcatk"),
     (3, "kccaakk"), (5, "kaccaf")),
    (10, (4, "katk"), (4, "kcatk"), (2, "kkcaatk"), (2, "kcatk"), (2, "kcatk"),
     (3, "kccaaakk.f"), (5, "ktaaacc")),
    (10, (4, "katk"), (4, "kcatk"), (2, "kkcaatk"), (2, "kcatk"), (2, "kcatk......f"),
     (3, "kccaaacccck"), (5, "kttkkk")),
)

# Bend the elbows and knees as the head sinks. Keep the far toes on
# their marks and fold the nearer ankle away from the pale tail tip.
SLEEP_FAR = (
    PARTS["fore_far"],
    (9, (9, "ktk"), (10, "kak"), (11, "ktaa")),
    (9, (9, "ktk"), (10, "kak"), (11, "kak")),
    (9, (8, "ktk"), (9, "kak"), (10, "ak")),
)
SLEEP_NEAR = (
    PARTS["fore_near"],
    (9, (9, "kak"), (10, "kak"), (10, "kak"), (11, "katk"), (12, "ack"), (13, "ak")),
    (10, (9, "kak"), (10, "kaak"), (12, "katk"), (13, "kak"), (14, "ak")),
    (10, (10, "kak"), (11, "kaak"), (13, "katk"), (14, "kak")),
    (11, (11, "kaak"), (13, "katk"), (14, "ack")),
)
KNEE = (
    PARTS["hind_near"],
    (10, (5, "kak"), (6, "kak"), (6, "kak"), (6, "kak"), (7, "ack")),
    (10, (5, "kak"), (6, "kak"), (6, "kak"), (6, "ak"), (6, "ack")),
    (10, (5, "kak"), (5, "kak"), (5, "kak"), (6, "ack")),
    (10, (4, "kak"), (4, "kak"), (5, "kaak"), (6, "ack")),
    (10, (4, "kak"), (4, "kak"), (5, "kaak"), (6, "kck")),
)


def sleep(p, t):
    j = round(35 * t)
    tired = hold(t, 0.04, 0.38, 0.72, 0.98)
    curl = max(0, min(j - 6, 33 - j, len(TUCK) - 1))
    drop = round(4 * tired)
    fold = round(3 * tired)
    rear = round(5 * tired)
    if not (drop or fold or rear or curl):
        pose(p)
        return
    paint(p, TUCK[curl], 0, 0)
    paint(p, PARTS["hind_far"], 0, 0)
    paint(p, SLEEP_FAR[fold], 0, 0)
    paint(p, KNEE[rear], 0, 0)
    paint(p, SLEEP_NEAR[drop], 0, 0)
    paint(p, PARTS["waist"], 0, 0)
    paint(p, PARTS["shoulder"], 0, round(drop / 2))
    bib = (8, (10, "ttkkk"), (10, "kssmb"), (10, "kmb")) if drop == 4 else PARTS["bib"]
    paint(p, bib, 0, drop)
    paint(p, PARTS["head"], 0, drop)
    if drop >= 2:
        # Lay both spines back along the sleeping head.
        paint(p, (3, (8, "f"), (9, "cc")), 0, drop)
        paint(p, (5, (5, "fc"), (7, "cc"), (9, "c")), 0, drop)
    else:
        brow(p, 0, drop, 0, True)
    if tired > 0.8 or 0.14 < t < 0.2:
        p.dot(12, 6 + drop, SHADE)
        if drop >= 3:
            p.line(SKY, (11, 5 + drop), (12, 5 + drop))


# Push off the rear toes. Fold the front wrist in flight and land on
# it first. Claw back under the throat while the rear pair catches up.
# Each row holds the front and rear offsets for poses 14 through 25.
STEP = (
    ((0, 1), (0, 1)), ((-1, -1), (-1, 1)), ((-1, -1), (-1, 1)),
    ((0, 0), (-1, 0)), ((1, 1), (0, 0)), ((1, 0), (0, 0)),
    ((1, 0), (0, 0)), ((1, 0), (0, 0)), ((0, -1), (1, 0)),
    ((-1, -1), (1, 0)), ((-1, 0), (1, -1)), ((-1, 0), (-1, -1)),
)
FLIGHT = (9, (9, "ktk"), (10, "kak"), (11, "kak"))
LAND = (9, (9, "ktk"), (10, "kak"), (11, "kak"), (13, "ac"))


def stalk(p, t):
    coil = hold(t, 0.05, 0.28, 0.39, 0.49)
    snap = hold(t, 0.39, 0.5, 0.58, 0.76)
    z = min(1, max(0, (t - 0.39) / 0.15))
    leap = 4 * z * (1 - z)
    swallow = hold(t, 0.67, 0.76, 0.82, 0.91)
    j = round(35 * t)
    front, rear = STEP[j - 14] if 14 <= j <= 25 else ((0, 0), (0, 0))
    x, y = pose(p, x=4 * snap, y=-3 * leap, reach=snap - coil,
                lift=-coil + snap + 2 * swallow, front=front, rear=rear,
                arm=BRACE if 6 <= j <= 14 else None,
                far=FLIGHT if 15 <= j <= 16 else LAND if 17 <= j <= 22 else None,
                bend=round(5 * coil + 3 * snap))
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


# Roll the wrist under the breast before pushing the cheek into the sand.
# Pull the back ankle clear of both the wrist and the line of grains.
RUB_ARM = (
    PARTS["fore_near"],
    (9, (8, "kak"), (9, "kak"), (9, "kak"), (9, "katkk"), (10, "kcaak"), (12, "ak")),
    (9, (8, "kak"), (8, "kak"), (9, "katk"), (9, "ktak"), (10, "kack"), (11, "ak")),
    (9, (7, "kak"), (8, "kak"), (8, "ktak"), (8, "ktak"), (9, "kack"), (10, "ak")),
    (9, (6, "kak"), (6, "kak"), (6, "kack"), (6, "ktak"), (7, "kacc"), (8, "kk")),
    (9, (6, "kak"), (5, "kack"), (4, "kack"), (4, "ktak"), (5, "kack"), (6, "kcck")),
)
RUB_ANKLE = (10, (3, "kack"), (2, "kactk"), (2, "ak.tk"))


def rub(p, t):
    j = round(t * 35)
    press = hold(j, 2, 8, 25, 33)
    rise = hold(j, 14, 16, 17, 19)
    x = RUB_DRAG[j]
    y = (round(7 * press) + 1) // 2 - round(3 * rise)
    shut = round(7 * press - 3 * rise) >= 6
    fold = round(5 * press)
    if not (fold or y):
        pose(p)
        return
    paint(p, PARTS["tail"], 0, 0)
    paint(p, PARTS["hind_far"], 0, 0)
    paint(p, SLEEP_FAR[round(3 * press)], 0, 0)
    if fold < 4:
        paint(p, KNEE[fold], -fold, 0)
    else:
        paint(p, RUB_ANKLE, 0, 0)
    paint(p, PARTS["waist"], 0, 0)
    paint(p, PARTS["shoulder"], round(x / 2), round(y / 2))
    paint(p, RUB_ARM[fold], 0, 0)
    bib = (8, (10, "ttkkk"), (9, "kssmb"), (9, "kkkk")) if shut else PARTS["bib"]
    paint(p, bib, x, y)
    paint(p, PARTS["head"], x, y)
    if y <= 2 and not shut:
        brow(p, x, y, 0, y > 0)
    else:
        # Fold the spines along the skull and close the eye on contact.
        paint(p, (1, (9, "f"), (10, "c"), (10, "ck"), (11, "c")), x, y)
        paint(p, (2, (6, "f"), (7, "c"), (8, "c"), (9, "c")), x, y)
        if shut:
            p.line(INK, (x + 11, y + 5), (x + 12, y + 5))
            p.line(SKY, (x + 11, y + 6), (x + 12, y + 6))
    scrub_sand(p, j - 9, False)
    scrub_sand(p, j - 20, True)


def scratch(p, t):
    h = hold(t, 0.1, 0.31, 0.71, 0.89)
    beat = sin(t * 10 * pi) * h
    # The pad moves against the cheek between nods. Its highlight touches
    # the brow while the eye is shut, then returns over the lip.
    outward = 8 * h * (1 - h) if t < 0.31 else 0
    hand = (h, h * cos(t * 10 * pi), outward) if h > 0.06 else None
    pose(p, lift=2 * h + beat, reach=-h, blink=h > 0.8,
         bend=round(3 * h), scratch=hand)
    if 0.55 < t < 0.89:
        for n in range(3):
            z = (t - 0.55 - n * 0.035) / 0.24
            if 0 < z < 1:
                p.dot(14 + z * (4 + n), 5 + 6 * z - 14 * z * (1 - z), AMBER)


def litter(p, t):
    work = hold(t, 0.04, 0.19, 0.69, 0.94)
    j = round(t * 35)
    # Each leaf touches the far hind pad before being tossed free.
    start = next((a for a in (1, 12, 22) if a <= j < a + 10), None)
    age = j - start if start is not None else -1
    kick = (0, 0, 1, 2, 3, 3, 2, 1, 0, 0)[age] if age >= 0 else 0
    pose(p, lift=-2 * work, reach=kick * 0.5, kick=kick if 0 <= age < 8 else None, bend=round(work))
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
