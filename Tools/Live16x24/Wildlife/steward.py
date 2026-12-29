"""Sima-Steward. Coordinates start at upper left of the 16×16 resting body.

The lip is a landmark on each head drawing. Paint the fruit, seed and
fork from that landmark so a change of pitch cannot leave them behind.
The room above and below the body belongs to this cell. Nothing crosses
its east or west boundary, even when two birds perform different idles.
"""

PALETTE = {
    "k": "151419", "t": "371e2b", "b": "532639", "r": "943d24", "a": "c7763f",
    "p": "e5ad69", "m": "f1dfb2", "s": "fff8d4", "e": "fff96c",
}


# A head is an eye location, closed profile, open jaw patch, and the point
# inside the hook. Turn the whole drawing about the eye to look behind.
# Keep the cinnamon cap, dark socket and clear air under the hooked bill.
HEADS = {
    "front": ((4, 3), (
        "..kkkkk",
        ".karrark",
        "kbbkkkbbk",
        "kkekpkekk",
        "kbksmpkbk",
        ".kkmpkkk",
        "...pk",
    ), (3, 5, ("kk", "pk")), (3, 6)),
    "pour": ((6, 3), (
        ".....kkkkk",
        "....karrbbk",
        "...kbkkkrbk",
        "..kmpkekrbk",
        ".ksmppktbbk",
        "ksmppkrbbk",
        "kpakkbrbbk",
        "kkk..kpabk",
        "k",
    ), (3, 5, ("kkk", ".pak", "..kk")), (2, 6)),
    "level": ((6, 3), (
        ".....kkkkk",
        "....kaarrbk",
        "..kmmkkkkbk",
        ".ksmpkekrbk",
        "ksmppkktbbk",
        "kppkkkbbbk",
        "kpk..krbbk",
        "kk...kpabk",
    ), (2, 4, ("kkk", "..pk", ".kk")), (2, 5)),
    "tip": ((6, 3), (
        ".....kkkkk",
        "....karrbbk",
        "...kbkkkrbk",
        "..kmpkekbbk",
        ".ksmpkktbbk",
        ".kmppkrbbk",
        ".kpkkkrabk",
        ".kk..kpbk",
    ), (3, 5, ("kkk", ".pak", ".kk")), (3, 6)),
    "drop": ((5, 3), (
        "...kkkkk",
        "..kaarrbk",
        "..kbkkkrbk",
        ".kppkekrbk",
        ".ksmkkkmpk",
        ".kmpbkmbk",
        ".kpkk",
        ".kk",
    ), (3, 5, ("kk", ".pk", ".k")), (3, 7)),
    "peck": ((4, 3), (
        "..kkkkk",
        ".kaarrbk",
        ".kbkkkrbk",
        ".kbkekrbk",
        "kppkkkmpk",
        "ksmpkbmk",
        "kmpkk",
        "kp.k",
        ".k",
    ), (3, 5, ("kk", ".pk", ".pk", ".k")), (3, 8)),
    "lift": ((6, 3), (
        "....kkkkk",
        "..kkkarrbk",
        ".ksmpkkkrbk",
        "ksmppkekbbk",
        "kpakkkkbrbk",
        "kk..kkrbbk",
        "k....kpabk",
    ), (2, 4, ("kkk", ".ppk", ".kk")), (2, 4)),
    "call": ((5, 3), (
        ".kk.kkkk",
        "ksspkarrk",
        "kpmmkkkrbk",
        "k.kkkekbbk",
        "...kakkmpk",
        "...kpmmbk",
        "....kkkk",
    ), (1, 3, (".kk", "pak", ".kk")), (1, 3)),
}


def curve(f, *keys):
    """Integer inbetweens. Repeat a value at both ends of a hold."""
    i, a = keys[0]
    if f <= i:
        return a
    for j, b in keys[1:]:
        if f <= j:
            return round(a + (b - a) * (f - i) / (j - i))
        i, a = j, b
    return a


def stamp(canvas, x, y, rows, sign=1):
    for v, run in enumerate(rows, y):
        for u, color in enumerate(run):
            if color != ".":
                canvas[x + sign * u, v] = color


def face(canvas, eye, pitch, jaw, right, shut):
    (u, v), profile, (a, b, patch), (x, y) = HEADS[pitch]
    d = -1 if right else 1
    ox, oy = eye[0] - d * u, eye[1] - v
    stamp(canvas, ox, oy, profile, d)
    if jaw:
        stamp(canvas, ox + d * a, oy + b, patch, d)
    if shut:
        if pitch == "front":
            canvas[eye[0] - 2, eye[1]] = "b"
            canvas[eye[0] + 2, eye[1]] = "b"
        else:
            canvas[eye] = "b"
    return ox + d * x, oy + y


KEEL = (
    "..kkkkk",
    "..krbbbbk",
    "..kpaarrbk",
    ".kmpabrrbk",
    ".kparbrbbk",
    ".krbbbbkk",
    "..kkkkkkk",
)
FOLDED = (7, 6, (
    ".kk",
    "kraarkk",
    "kraapbkkk",
    "bkrarrbak",
    "bkrbbkk..",
    "bkttbrrbk",
    "kkk.kkkkk",
))
STRAIGHT = (7, 6, (
    ".kk",
    "kraarkkkk",
    "kraaaprbk",
    "bkrarrkk",
    "bkrbbrbbk",
    "bktbkkakk",
    "kkk..kk",
))
COCKED = (7, 6, (
    ".kk..kkkk",
    "krarkkrak",
    "kraapakk.",
    "bkrarbbkk",
    "bkrbbkrbk",
    "bktbbkkkk",
    "kkk",
))
HIGH = (7, 4, (
    ".......kk",
    ".....kkmk",
    ".kkkkapak",
    "krarammk",
    "kraarrk",
    "bkrabk",
    "bkbbk",
    "bkkk",
    "kkk",
))


def toes(canvas, x, y, shift=(0, 0), raised=(0, 0)):
    for i, (ankle, leg) in enumerate(((6, ("ka", "kp", "kmmk")), (10, ("ka", "kp", "kpk")))):
        u, v = x + ankle + shift[i], y + 13 + raised[i]
        stamp(canvas, u, v, leg[:2])
        stamp(canvas, u - 2 + i, v + 2, leg[2:])


def pose(canvas, *, eye=(6, 4), pitch="level", right=False, jaw=False, shut=False,
         wing=FOLDED, keel=KEEL, rise=0, shift=0, fly=0, foot=(0, 0), raised=(0, 0)):
    toes(canvas, shift, fly, foot, raised)
    y = fly + rise
    stamp(canvas, 3 + shift, 6 + y, keel)
    if wing:
        stamp(canvas, wing[0] + shift, wing[1] + y, wing[2])
    # The keel stays over the toes while the throat lengthens or folds.
    hx, hy = eye
    for j in range(hy + 1, y + 7):
        u = curve(j, (hy + 1, hx), (y + 7, 6 + shift + int(keel != KEEL)))
        stamp(canvas, u - 1, j, ("ktbbk",))
    return face(canvas, eye, pitch, jaw, right, shut)


def rest():
    canvas = {}
    pose(canvas)
    return PALETTE, tuple(
        "".join(canvas.get((x, y), ".") for x in range(16)) for y in range(16)
    )


BODY = rest()


PROPS = {
    "h": "fff6bd", "l": "d6e873", "j": "ddd658", "d": "81732a", "n": "18131a",
    "o": "f67323", "f": "ffcf64", "g": "892319", "z": "ffef9b",
    "i": "fffcc5", "v": "ffd35b", "w": "b0844f",
    "y": "92983d", "c": "f5ca7c", "x": "341b1f",
    "q": "ffde90", "u": "d2ab66",
}
INK = {key: "#" + color for key, color in (PALETTE | PROPS).items()}


def paint(stage, canvas):
    for (x, y), key in canvas.items():
        assert 0 <= x < 16 and -4 <= y < 20, (x, y, key)
        stage.dot((x, y), INK[key])


def listen(c, f):
    # Three clicks in different directions. The gaps in the echo open out
    # by one pixel each way, while the source of the next click breathes in.
    beats = (7, 15, 24)
    x = curve(f, (1, 6), (6, 9), (8, 9), (11, 8), (14, 9), (16, 9), (19, 8),
              (23, 9), (26, 9), (32, 6))
    y = curve(f, (1, 4), (5, 3), (7, 1), (9, 1), (12, 3), (14, 2), (17, 2),
              (20, 4), (23, 1), (26, 1), (31, 3), (33, 4))
    clicking = any(beat - 1 <= f <= beat + 1 for beat in beats)
    if clicking:
        x = 10
    pitch = "call" if clicking else "lift" if y < 4 else "level"
    wing = COCKED if 9 <= f <= 13 or 17 <= f <= 22 else STRAIGHT if 5 <= f <= 28 else FOLDED
    pose(c, eye=(x, y), pitch=pitch, jaw=clicking, wing=wing)
    for beat, row in zip(beats, (1, 2, 1)):
        k = f - beat
        if 1 <= k <= 6:
            u = max(1, 5 - k)
            v = row - int(row > 1 and k >= 4)
            gap = 1 + int(k >= 3)
            color = "qqquuw"[k - 1]
            for dot in ((u, v), (u, v - 1), (u + 1, v - gap - 1), (u + 1, v + gap)):
                if dot not in c:
                    c[dot] = color


TUCKED_KEEL = (
    "...kkkk",
    "...karrbk",
    "...kmpaarbk",
    "...kpaabrk",
    "...kparrbk",
    "...krbbbkk",
    "...kkkkkk",
)


BRACED = (8, 6, (
    ".kk",
    "krarkkkk",
    "kraparbk",
    "bkrarkk",
    "bkrbbrbk",
    "bktbbkkk",
    "kkk",
))


def seed(c, x, y, age, fade):
    # Roll from the cut face onto the dark side.
    if fade == 1:
        shape = ("d",)
    elif fade == 2:
        shape = ("dd",)
    elif fade == 3:
        shape = ("ld", "nn")
    elif age < 1:
        shape = ("hn", "hj", "nn")
    elif age <= 2:
        shape = ("hh", "nl", ".n")
    elif age == 3:
        shape = (".h", "hj", "nn")
    else:
        shape = ("hh", "nj", ".n")
    stamp(c, x - 1, y, shape)


def scatter(c, f):
    # First a wide flick from the open bill. Settle back into full profile,
    # then tip a second husk towards the near toes on a much steeper arc.
    x = curve(f, (2, 6), (5, 8), (6, 9), (9, 9), (13, 6), (16, 6),
              (20, 10), (22, 10), (26, 7), (28, 6))
    y = curve(f, (4, 4), (5, 5), (6, 5), (7, 4), (8, 2), (9, 1),
              (10, 1), (11, 2), (13, 4), (18, 4), (19, 5), (20, 5),
              (21, 4), (22, 2), (23, 2), (26, 4))
    pitch = "lift" if y < 4 else "pour" if y > 4 else "level"
    jaw = 5 <= f <= 8 or 19 <= f <= 22
    loading = 5 <= f <= 10 or 19 <= f <= 25
    wing = BRACED if loading else FOLDED
    lip = pose(c, eye=(x, y), pitch=pitch, jaw=jaw, wing=wing,
               keel=TUCKED_KEEL if loading else KEEL)
    for release, land, end, path in (
        (7, (1, 12), 34, ((4, 7), (3, 6), (2, 6), (1, 7), (1, 9), (1, 12), (1, 11))),
        (21, (2, 17), 35, ((4, 7), (4, 8), (4, 10), (4, 12), (3, 16), (2, 17), (2, 16))),
    ):
        age = f - release
        if age < -2 or f >= end:
            continue
        if age <= 0:
            point = lip
        elif age <= len(path):
            point = path[age - 1]
        else:
            point = land
        seed(c, *point, age, end - f)


# Five wing drawings. The inner feathers close in on the upstroke.
FAN = (
    (0, ("k", "km.k", "kpakp", ".karak", ".krrabk", "..krmbk",
         "..karrbk", "...kbrrk", "....kkbk")),
    (2, ("kk", "kmpk", ".krapk", "kpraark", ".kkramk", "..kbbrrk",
         "...kabbk", "....kkk")),
    (5, ("..kkk", "kmpaakk", "kmaarrbk", ".krbmrak", "kpkkrbk", "..kkbk")),
    (7, ("...kkkk", "..kapark", ".krmarbk", "kprrrbk", "kmbbbk", "kkamk", ".pk.k")),
    (8, ("....kkk", "...karbk", "..karabk", ".krrmbk", ".kprbbk", ".kmrbk",
         ".kkmpk", "..k.k")),
)
BREAST = (
    ".kkkkkk",
    "kmpmpabk",
    "kmppaarbk",
    "kpaarrrbk",
    ".karrbbk",
    ".kbbtbk",
    "..kkkk",
)


def flight(c, y, fan, eye, pitch, *, right=False, tucked=True, jaw=False):
    for d, origin in ((1, 0), (-1, 15)):
        row, runs = FAN[fan]
        stamp(c, origin, row + y, runs, d)
    if tucked:
        stamp(c, 5, 12 + y, ("kpk.kak", "kp..ka", "kk..kk"))
    else:
        toes(c, 0, y)
    stamp(c, 4, 6 + y, BREAST)
    face(c, (eye[0], y + eye[1]), pitch, jaw, right, False)


def hover(c, f):
    # Press into the toes. The feet draw up only after leaving the ground.
    # Three downstrokes carry the bird. The fourth breaks the fall.
    if f < 6 or f > 28:
        sink = int(f in (4, 5, 29, 30))
        wing = COCKED if f in (4, 30) else STRAIGHT if f in (3, 5, 29, 31) else FOLDED
        pose(c, eye=(6, 4 + sink), rise=sink, wing=wing)
        return
    fan = (3, 2, 1, 0, 0, 1, 3, 4, 3, 2, 0, 0, 1, 3, 4, 3, 2, 0, 0, 1, 3, 4, 3)[f - 6]
    y = curve(f, (6, 0), (8, -1), (10, -2), (12, -5), (13, -6), (16, -4),
              (17, -4), (19, -6), (20, -6), (23, -4), (24, -4), (27, -2), (28, 0))
    x = curve(f, (6, 6), (11, 7), (15, 8), (19, 7), (25, 8), (28, 6))
    flight(c, y, fan, (x, 5), "tip", tucked=8 <= f <= 26)


# The coverts climb over the beak for sleep. The warmer crescent of
# the folded crown stays visible above the row of pale primary spots.
SHELTER = (6, 5, (
    "..kkkk",
    ".kaarrkk",
    "krarrrpmk",
    "kbaprrabkk",
    ".krbaabmpk",
    ".kbbrbbrk",
    "..ktbbkk",
    "...kkk",
))
WRAP = (6, 5, (
    "..kkkkk",
    ".kaparrkk",
    "krraarraak",
    "kbpmbrrpmk",
    ".krarbaabk",
    ".kbrbrbkkk",
    "..ktbbkk",
    "...kkk",
))


def sleep(c, f):
    y = curve(f, (3, 4), (6, 3), (8, 4), (10, 5), (13, 7), (24, 7),
              (27, 5), (29, 4), (30, 3), (33, 4))
    x = curve(f, (4, 6), (7, 8), (9, 9), (12, 8), (24, 8), (27, 9), (29, 8), (32, 6))
    turned = 9 <= f <= 27
    if 12 <= f <= 24:
        pitch = "drop"
    elif 10 <= f <= 26:
        pitch = "tip"
    elif f in (7, 8, 28, 29):
        pitch = "front"
    else:
        pitch = "level"
    wing = STRAIGHT if 6 <= f <= 30 else FOLDED
    shift = int(10 <= f <= 26)
    pose(c, eye=(x, y), pitch=pitch, right=turned, shut=11 <= f <= 26, rise=shift,
         wing=None if 11 <= f <= 25 else wing)
    if 11 <= f <= 25:
        u, v, runs = WRAP if 13 <= f <= 23 else SHELTER
        lift = int(f in (11, 25) or 15 <= f <= 18 or 22 <= f <= 23)
        stamp(c, u, v + lift, runs)
        if f in (11, 25):
            stamp(c, 11, 6, ("kmpk", ".kp"))


# Pull the vane away from the body. The second stroke passes the
# pale spot to reach the outermost primary.
SPREAD = (7, 7, (
    ".kkk",
    "kraakk",
    "krapmakk",
    "bkrarbrmk",
    "bkbrbbrrk",
    "kkkbkkkpk",
    "....k..kk",
))


def oil(c, f):
    if f < 7 or f >= 30:
        if f in (5, 6, 30, 31):
            pose(c, eye=(8, 4), pitch="front", wing=STRAIGHT)
        else:
            pose(c, eye=(7 if f in (4, 32) else 6, 4))
        return
    x = curve(f, (7, 8), (10, 9), (12, 10), (13, 11), (16, 8), (18, 8),
              (20, 10), (22, 11), (24, 8), (25, 8), (27, 10), (29, 8))
    y = curve(f, (7, 4), (8, 3), (10, 4), (11, 5), (13, 5), (15, 3),
              (18, 4), (19, 5), (22, 5), (24, 3), (26, 5), (27, 5), (29, 4))
    pitch = "drop" if x >= 9 else "tip"
    jaw = f in (10, 18, 25)
    wing = SPREAD if 18 <= f <= 23 else STRAIGHT if y <= 3 else FOLDED
    u, v = pose(c, eye=(x, y), pitch=pitch, right=True, jaw=jaw,
                wing=wing, shut=f in (13, 22))
    if y >= 5:
        # The shaft slides through the mandibles, with a line of air
        # between the crown and the shoulder as the head comes back up.
        stamp(c, u - 1, v, ("ap",))
        if 19 <= f <= 22:
            stamp(c, u, v + 1, ("rm",))


# The loose primary trails the turning quill by one sample in a crosswind.
VANES = (
    ("rmm", "bb"),
    (".am", "rb"),
    ("m", "p", "a", "b"),
    ("ma", ".rb"),
    ("mma", ".bb"),
    ("mma", "bb"),
    ("mm", "bb"),
)
MOLT = (
    (12, 4, 1), (12, 2, 1), (13, 0, 2), (11, -2, 3), (8, -3, 4),
    (6, -3, 4), (4, -2, 3), (3, -2, 3), (2, -1, 2), (1, 0, 2),
    (1, 1, 1), (1, 2, 1), (1, 4, 0), (1, 5, 0), (1, 6, 2),
    (1, 7, 2), (1, 8, 2), (1, 10, 2), (1, 12, 3), (1, 13, 5),
    (1, 14, 6), (1, 14, 6),
)

def feather(c, f):
    # Three wing shakes. One loose primary wheels over the crown and
    # rolls twice on the way down. Follow it with the eye until it lands.
    wing = FOLDED
    if f in (5, 6, 9, 10, 13):
        wing = HIGH
    elif 4 <= f <= 14:
        wing = COCKED
    elif f in (3, 15):
        wing = STRAIGHT
    x = curve(f, (0, 6), (10, 6), (13, 7), (18, 10), (20, 11), (24, 11), (26, 8), (30, 6))
    y = curve(f, (0, 4), (4, 4), (5, 5), (7, 4), (9, 5), (11, 4), (13, 5),
              (14, 5), (18, 3), (23, 4), (28, 6), (30, 6), (33, 4))
    pitch = "lift" if 18 <= f <= 21 else "tip" if 25 <= f <= 30 else "level"
    pose(c, eye=(x, y), pitch=pitch, wing=wing)
    if 10 <= f <= 31:
        u, v, k = MOLT[f - 10]
        stamp(c, u, v, VANES[k])
    elif f == 32:
        stamp(c, 1, 15, ("ap",))
    elif f == 33:
        stamp(c, 1, 15, ("rb",))


# The bill closes on the fruit at f11. The same hand-drawn peck is used
# on the nest floor, where the bend happens sooner and the head stays low.
SCOOP = (
    (6, 4, "level"), (6, 5, "pour"), (5, 5, "tip"), (5, 6, "drop"),
    (5, 7, "drop"), (4, 7, "peck"), (4, 8, "peck"), (4, 9, "peck"),
)


def fruit(c, f):
    step = curve(f, (3, 0), (10, 7), (13, 7), (15, 4), (18, 0))
    x, y, pitch = SCOOP[step]
    if 19 <= f <= 30:
        x = curve(f, (19, 6), (21, 9), (23, 9), (24, 8), (26, 8), (30, 6))
        y = curve(f, (19, 3), (20, 2), (21, 3), (23, 3), (24, 1), (26, 1), (29, 3), (30, 4))
        pitch = "call" if 20 <= f <= 27 else "lift"
    wing = HIGH if step >= 5 else COCKED if step >= 3 else STRAIGHT if step else FOLDED
    lip = pose(c, eye=(x, y), pitch=pitch, jaw=9 <= f <= 11 or 19 <= f <= 24,
               shut=f in (12, 25), wing=wing, rise=int(step >= 4))
    if 4 <= f <= 24:
        if f <= 10:
            u = curve(f, (6, 2), (9, 3))
            v = curve(f, (4, 12), (6, 14), (7, 13), (8, 14))
        elif f <= 19 or f == 24:
            u, v = lip
        else:
            u, v = ((3, 2), (2, -1), (2, -2), (3, -2))[f - 20]
        stamp(c, u - 1, v - 1, (".f", "gog", ".g"))
    elif 25 <= f <= 30:
        # Two pieces of peel fall away from the bite, well below the bill.
        age = f - 25
        u = (4, 3, 2, 2, 2, 2)[age]
        v = (2, 3, 4, 6, 8, 11)[age]
        stamp(c, u - 1, v, ("fo" if age < 2 else "og" if age < 4 else "g",))
        if age < 5:
            c[2, v + 2] = "o" if age < 3 else "g"


LANTERN = (
    (1, 0), (2, -1), (2, -2), (3, -2), (4, -3), (5, -2), (6, -2),
    (7, -2), (8, -3), (8, -2), (9, -1), (10, -1), (11, -1), (12, -2),
    (12, -3), (13, -2), (13, -3), (13, -2), (13, -2), (13, -1), (13, -2),
    (13, -2),
)


def follow(c, f):
    # Look up. Pivot under the little visitor, then spring just too late.
    if 17 <= f <= 25:
        y = (0, -1, -2, -3, -3, -3, -2, -1, 0)[f - 17]
        fan = (1, 2, 3, 4, 4, 3, 2, 1, 2)[f - 17]
        flight(c, y, fan, (8 if f in (17, 18) else 9, 5), "level",
               right=True, tucked=19 <= f <= 23, jaw=20 <= f <= 22)
    else:
        x = curve(f, (5, 6), (10, 7), (13, 8), (26, 8), (28, 9), (30, 8), (33, 6))
        y = curve(f, (5, 4), (9, 3), (11, 4), (14, 4), (16, 5), (26, 5), (28, 3), (31, 4))
        if f in (13, 14, 15, 30, 31):
            pitch = "front"
        elif 8 <= f <= 12 or 27 <= f <= 29:
            pitch = "lift"
        else:
            pitch = "level"
        wing = COCKED if f in (15, 16, 26) else STRAIGHT if 12 <= f <= 28 else FOLDED
        pose(c, eye=(x, y), pitch=pitch, wing=wing, right=16 <= f <= 29, rise=int(y == 5))
    if 6 <= f <= 27:
        x, y = LANTERN[f - 6]
        if f % 2:
            c[x - 1, y - 1] = "z"
            c[x + 1, y - 1] = "v"
        c[x, y] = "i"
        c[x, y + 1] = "a"


def twig(c, f):
    # The forward claw lifts clear of the fork, then traps it against
    # the ground while two presses seat the loose end.
    step = curve(f, (1, 0), (8, 7), (10, 7), (14, 3), (17, 6), (18, 6), (20, 7),
                 (22, 5), (23, 5), (25, 7), (26, 7), (31, 0))
    x, y, pitch = SCOOP[step]
    if 6 <= f <= 27:
        x += curve(f, (6, 1), (14, 1), (17, 2), (26, 2), (27, 1))
    wing = HIGH if 7 <= f <= 11 else COCKED if step > 2 else STRAIGHT if step else FOLDED
    foot = -1 if 13 <= f <= 20 else 0
    lift = -1 if 12 <= f <= 16 or f == 21 else 0
    u, v = pose(c, eye=(x, y), pitch=pitch, wing=wing, rise=int(step >= 4),
                foot=(foot, 0), raised=(lift, 0), jaw=7 <= f <= 9 or f in (19, 24))
    if 4 <= f <= 26:
        if f < 8:
            u, v = 4, 14
        elif f >= 17:
            u = 5
            v = 14 if f in (19, 20, 25, 26) else 13
        stamp(c, u - 4, v - 2, ("..yc", ".ylx", ".xcccaa", "..xxxxx"))
        # Only the raised toes interrupt the fork. Don't repaint the
        # hidden ankles in front of a crouching breast.
        stamp(c, 4 + foot, 15 + lift, ("kmmk",))
    elif 27 <= f <= 29:
        stamp(c, f - 24, 14, ("acx", "xx"))
        stamp(c, 4, 15, ("kmmk",))


# Shortened to keep the far wing clear of the next dancing pair.
BOW = (7, 6, (
    ".kk",
    "krarkk",
    "kraamkk",
    "bkrrapm",
    "bkrbbkk",
    "bktbkk",
    "kkk",
))
PLUME = (7, 3, (
    ".....kk",
    "...kkmk",
    "..krapk",
    ".kaamk",
    "krark",
    "krarbbk",
    "bkrbbk",
    "bkbbk",
    "bktbk",
    "kkk",
))


def dance(c, f):
    if f < 4 or f > 31:
        pose(c, wing=STRAIGHT if f in (3, 32) else FOLDED)
        return
    # Transfer weight only in the air. Land on the leading claw.
    step, phase = divmod(f - 4, 7)
    points = (0, 2, -2, 2, 0)
    x = curve(phase, (1, points[step]), (5, points[step + 1]))
    y = (0, -1, -2, -3, -2, -1, 0)[phase]
    wing = PLUME if phase in (2, 3, 4) else BOW
    lift = -1 if phase in (2, 3, 4, 5) else 0
    feet = (lift, 0) if step % 2 == 0 else (0, lift)
    if step % 2:
        pitch = "tip" if phase in (4, 5, 6) else "front"
    else:
        pitch = "lift" if phase in (2, 3, 4) else "level"
    eye = max(6, x + (8 if pitch == "front" else 6)), y + 4 + int(phase == 0)
    pose(c, eye=eye, pitch=pitch, wing=wing, shift=x, fly=y, rise=int(phase == 0),
         raised=feet, jaw=phase == 3)


GESTURES = (listen, scatter, hover, sleep, feather, oil, fruit, follow, twig, dance)


def steward(stage, body, i, t):
    f = round(t * 35)
    if f in (0, 35):
        stage.im.paste(body, (8, 8))
        return
    c = {}
    GESTURES[i](c, f)
    paint(stage, c)
