"""The brittle hound on a salt flat. Coordinates in the 16 px square, y down.

Each cel starts with its (x, y) and a row per scanline. Dots let the layer
underneath show through. The resting sprite comes from the same parts as
the posed animal. Ink outside the square may use only the vertical margin.
"""

PALETTE = {
    "k": "171821", "d": "353445", "t": "525464", "a": "71798c",
    "b": "afb9c3", "c": "d4e2de", "w": "fffdf1", "e": "69f1fe",
    "m": "822f42", "p": "f69981", "g": "ffb25a", "r": "bd542a",
}
COLORS = {k: "#" + v for k, v in PALETTE.items()}


def pixels(cel):
    x, y, *rows = cel
    for v, row in enumerate(rows, y):
        for u, key in enumerate(row, x):
            if key != ".":
                yield u, v, key


def stamp(p, cel, x=0, y=0, reverse=False):
    for u, v, key in pixels(cel):
        p[x - u if reverse else x + u, y + v] = key


# The toes stay on rows 13 and 14 as the shoulders and haunches fold.
HIND = {
    -1: (1, 9, ".kbkk", ".kbkk", ".ktkk", "kk.tk", "kb..kk", "kk"),
    0: (1, 10, ".kbkk", ".ktkk", "kk.tk", "kb..kk", "kk"),
    1: (1, 11, ".kbkk", "ktatk", "kb..kk", "kk"),
    2: (1, 12, ".kbbkk", "kbatkk", "kkk"),
    3: (1, 12, ".kcbak", ".kbabkk", ".kkkk"),
}
FORE = {
    -1: (7, 9, "kkbk", ".kbkk", ".kb.tk", ".ka.tk", ".kb.kk", ".kk"),
    0: (7, 10, "kkbk", ".kbkk", ".ka.tk", ".kb.kk", ".kk"),
    1: (7, 11, "kkbkk", ".ka.tk", ".kb.kk", ".kk"),
    2: (7, 12, "kkbatk", ".kb.kk", ".kk"),
    3: (7, 13, "kkbatk", ".kk"),
}
RIBS = (2, 6, "...kkkcck", "..kwccbcck", "kwwbbttcwk", "kcattktbck")

# Root at the sacrum. Fold the white hook down when sitting and flick it
# above the haunches in the bow.
TAIL = {
    -4: (1, 7, "wk", "kak", ".kkk"),
    -3: (1, 6, "wk", "ka", "kkk", ".kk"),
    -2: (1, 5, "kw", "ka", "kkk", ".kk"),
    -1: (1, 4, ".kw", "kc", "ka", "kkk", ".kk"),
    0: (1, 3, ".kk", "kwk", "ka", "kk", ".kk"),
    1: (1, 2, "..kk", ".kwk", "ka", "ka", "kk", ".kk"),
    2: (1, 1, "...wk", "..kc", ".ka", ".ka", ".kt", ".kk", "..kk"),
    3: (2, 0, "..wk", ".kck", "ka", "kt", "ka", "kt", ".kk", "..k"),
}
# Head drawings pivot at the visible eye. Rotation on this grid would
# sample the nose or eye twice and drop the single dark line of the jaw.
LEVEL = (-3, -4, "k...k", "kk.kk", "kpkwk", "kbktkk", "wckekcwk", "cbdtcbkk", "ttcwkkk")
PRICK = (-3, -4, "k..k", "kkkkk", "kpkwkk", "kbktkk.k", "wckekcwk", "cbdtcbck", "ttcwkkk")
LIFT = (-4, -4, "...k...kk", ".kkkk.kck", ".kpkckcck", "..bktcabk", ".wckekck", ".ccbtkk", "..tcwk")
TILT = (-4, -4, "......kk", "....kkck", "kk.kccbk", "kpkwktck", ".kbkekkk", ".wcbtcck", "..atwkk")
HUSH = (-5, -5, "........kk", ".......kwk", "......kcbk", ".k...kwbk", "kpk.kwbtk", "kbwkwekck", ".kwcbtck", "..katbwk")
CRACK = (-5, -5, "........kk", ".......kwk", "......kcbk", ".k...kwbk", "kpk.kwbtk.k", "kbwkwekmck", ".kwcbtbck", "..katbwk")
CALL = (-5, -5, "........kk", ".......kwk", "......kcbk", ".k...kwbk", "kpk.kwbtk", "kbwkwekmmkk", ".kwcbtmcck", "..katbwkk")
DIP = (-3, -4, "....k", "kk.kk", "kpkwkk", ".bktck", "wckektk", "ccdtcbck", "ttcwkcwk", ".kkkbckk", "....kkk")
STOOP = (-3, -4, "....k", "kk.kk", "kpkwkk", ".bktck", "wckektk", "ccdtcbck", "ttcwkcwk", ".kkkcbkk", "....kbkk", ".....kk")
HALF = (-4, -4, "k....k", "kk..kk", "kpkwckk", ".bktbak", ".wkekek", ".cbdbcwk", "..twckkk", "...kkk")
FACE = (-4, -4, ".k.....k", ".kk...kk", ".kpkwkpk", ".kaktbak", ".kekckek", ".kbcwcbk", "..kckck", "...kkk")


def animal(*, hip=0, shoulder=0, tail=0, head=LEVEL, eye=None, blink=False,
           reverse=False, rear=None, front=None, hook=None, ribs=RIBS):
    p = {}
    stamp(p, HIND[hip] if rear is None else rear)
    stamp(p, FORE[shoulder] if front is None else front)
    stamp(p, TAIL[tail] if hook is None else hook, 0, hip)
    ex, ey = eye if eye is not None else (10, 6 + shoulder)
    # The breast stays over the front leg. Unfold a broad ruff to the poll.
    for v in range(ey + 1, 8 + shoulder):
        f = (v - ey - 1) / max(1, 7 + shoulder - ey)
        left = 6 if reverse else round((ex - 3) * (1 - f) + 6 * f)
        for u, k in enumerate("kwbtck", left):
            p[u, v] = k
    for x, y, k in pixels(ribs):
        t = min(1, max(0, (x - 4) / 5))
        p[x, y + round(hip + (shoulder - hip) * t)] = k
    if hip == 3:
        p[5, 9] = p[4, 10] = "k"
    stamp(p, head, ex, ey, reverse)
    if blink:
        for where, k in p.items():
            if k == "e":
                p[where] = "k"
    return p


def rest():
    p = animal()
    return PALETTE, tuple("".join(p.get((x, y), ".") for x in range(16)) for y in range(16))


BODY = rest()


def paint(s, p, dx=0, dy=0):
    for (x, y), k in p.items():
        s.dot((x + dx, y + dy), COLORS[k])


def at(j, keys):
    """Hold a drawing until the next authored frame number at 12 Hz."""
    return next(key[1:] for key in reversed(keys) if j >= key[0])


def settle(j):
    # Sitting and unfolding. Keep the white hook away from the tucked heel.
    return at(j, ((0, 0, 0), (2, 0, -1), (3, 1, -1), (4, 1, -2), (5, 2, -2),
                  (6, 3, -2), (12, 3, -3), (20, 3, -2), (23, 3, -3),
                  (29, 3, -2), (30, 2, -2), (31, 1, -2), (32, 1, -1),
                  (33, 0, -1), (34, 0, 0)))


# No rings or travelling signal. Two short puffs break just past the lip.
VAPOR = (
    ((15, 1),),
    ((15, 0),),
    ((15, -1),),
    ((15, -2),),
    ((15, -3),),
    ((15, -4),),
    ((14, -4),),
)


def howl(s, j, breath=True):
    hip, tail = settle(j)
    shoulder, x, y, mouth = at(j, (
        (0, 0, 10, 6, LEVEL), (6, 1, 10, 7, LEVEL), (8, 0, 10, 6, PRICK),
        (9, 0, 10, 5, PRICK), (10, 0, 10, 4, LIFT), (11, 0, 10, 3, TILT),
        (12, -1, 9, 3, HUSH), (13, -1, 9, 2, CRACK), (14, -1, 9, 1, CALL),
        (18, -1, 9, 2, CRACK), (19, -1, 9, 2, HUSH), (20, -1, 9, 2, CRACK),
        (21, -1, 9, 1, CALL), (24, -1, 9, 2, CRACK), (25, -1, 9, 3, HUSH),
        (26, 0, 10, 3, TILT), (27, 0, 10, 4, LIFT), (28, 0, 10, 5, PRICK),
        (29, 0, 10, 6, LEVEL),
    ))
    p = animal(hip=hip, shoulder=shoulder, tail=tail, head=mouth, eye=(x, y),
               blink=j in (13, 14, 21, 22))
    if y <= 2:
        stamp(p, (6, y + 3, "kwbtck", "kwbacck", "kwabbck"))
    if mouth == CALL:
        stamp(p, (5, 7, "kkabcwk", "kcbtbckk", "kbttkbck"))
    if 11 <= j <= 26:
        # Sit the shoulders farther back and brace the front legs.
        stamp(p, (3, 5, "..kwc", "..kcb", ".ktwt", ".kcb", ".kbb", "kwct", "kcbk", "kakk", "kbabk"))
        stamp(p, (8, 9, "ktk", "kbktk", "kb.tk", "kb.tk", "kb.kk", "kk"))
    paint(s, p)
    if breath:
        for start, duration in ((13, 7), (20, 6)):
            n = j - start
            if 0 <= n < duration:
                for xy in VAPOR[n]:
                    s.dot(xy, ("#c4e8d2", "#88b8c3", "#688b94")[n * 3 // duration])


def double_back(s, j):
    # Dip, lift the nose, pass through three foreshortened drawings and
    # check over the near shoulder. The bent forepaw still points right.
    hip, shoulder, tail, x, y, head, reverse = at(j, (
        (0, 0, 0, 0, 10, 6, LEVEL, False), (2, 0, 0, 1, 10, 6, LEVEL, False),
        (3, 0, 0, 1, 10, 6, DIP, False), (4, 0, 1, 2, 10, 7, DIP, False),
        (5, 0, 1, 2, 10, 8, DIP, False), (6, 0, 2, 2, 10, 8, STOOP, False),
        (8, 0, 2, 1, 10, 8, STOOP, False), (10, 0, 2, 0, 10, 8, DIP, False),
        (11, 0, 1, 0, 10, 7, DIP, False), (12, 0, 1, -1, 10, 6, HALF, False),
        (13, 0, 0, -2, 9, 5, FACE, False), (14, 0, 0, -3, 8, 4, HALF, True),
        (15, 0, 0, -4, 7, 3, LEVEL, True), (16, 1, 0, -3, 6, 3, LEVEL, True),
        (18, 1, 0, -3, 6, 2, PRICK, True), (20, 1, 0, -2, 6, 3, PRICK, True),
        (21, 1, 0, -3, 6, 3, LEVEL, True), (23, 1, 0, -4, 7, 4, LEVEL, True),
        (24, 0, 0, -3, 8, 5, HALF, True), (25, 0, 1, -2, 9, 6, FACE, False),
        (26, 0, 1, -1, 10, 7, HALF, False), (27, 0, 2, 1, 10, 8, STOOP, False),
        (29, 0, 2, 1, 10, 8, DIP, False), (30, 0, 1, 1, 10, 7, DIP, False),
        (31, 0, 0, 2, 10, 6, DIP, False), (32, 0, 0, 1, 10, 6, LEVEL, False),
        (34, 0, 0, 0, 10, 6, LEVEL, False),
    ))
    paw = (7, 10, "kkbkk", ".kb.tk", ".ka.kakk", ".kb..kk", ".kk")
    p = animal(hip=hip, shoulder=shoulder, tail=tail, head=head, eye=(x, y),
               reverse=reverse, front=paw if 14 <= j <= 24 else None)
    paint(s, p)


# The little visitor comes up from a pinch of ground beside the paw.
# Its stinger, foreclaw and legs are distinct from the striped actor.
def scorpion(s, j):
    if not 6 <= j <= 29:
        return
    if j in (6, 29):
        s.dot((14, 17), COLORS["g"])
        s.dot((14, 18), COLORS["k"])
        return
    if j in (7, 28):
        cel = (12, 16, ".gk", "rkk")
    else:
        x, y = at(j, ((8, 11, 17), (12, 10, 17), (14, 10, 16), (15, 9, 15),
                      (16, 8, 15), (17, 7, 15), (19, 8, 15), (20, 9, 16),
                      (21, 10, 17), (25, 11, 17)))
        steps = ("..gk", "r.kk", "kgrk", "k.k.") if j // 2 % 2 else ("..kg", "rk.k", "kgrk", ".k.k")
        cel = (x, y - 2, *(steps if j < 19 else [row[::-1] for row in steps]))
    for u, v, k in pixels(cel):
        s.dot((u, v), COLORS[k])


# The forelegs lead the dodge. Fold the near hock under the rump, then
# put it down one beat before the far toes finish absorbing the landing.
ALARM = (-4, -4, "kk..k", ".kk.kk", ".kpkwk", "..bktkk", ".wckekcwk", ".cbdtcbkk", ".ttcwkkk")
TEST = (7, 11, "kkctk", ".kbcak", ".kb.kk", ".kk")
CURL = (7, 10, "kkbtkk", ".kbkckk", ".kakk", ".kb", ".kk")
REACH = (7, 10, "kkbtkk", ".kbakk", ".kb.tk", ".kk")
TUCK = (7, 10, ".kbkkk", ".ktbck", "..kkk")
LAND = (7, 11, "kkbak", ".kb.tk", ".kc.kk", ".kk")
KICK = (3, 10, "kakk", "ktkak", "kk.kk")
FOLD = (3, 10, "kbkk", "kakk", "kk")
BEND = (3, 11, "kctk", "katak", "kb.kk", "kk")
SINK = (3, 12, "kbakk", "katkk", "kk")
STEP = (2, 12, "kbakk", "katkk", "kk")


def sidestep(s, j, visitor=True):
    hip, sh, t, x, y, head, dx, dy, arm, leg = at(j, (
        (0, 0, 0, 0, 10, 6, LEVEL, 0, 0, None, None),
        (6, 0, 0, 0, 10, 6, PRICK, 0, 0, None, None),
        (7, 1, 0, 1, 10, 6, LEVEL, 0, 0, None, None),
        (8, 1, 1, 1, 10, 7, DIP, 0, 0, TEST, None),
        (9, 2, 1, 0, 9, 7, DIP, 0, 0, TEST, None),
        (11, 2, 1, -1, 9, 7, DIP, 0, 0, TEST, None),
        (12, 2, 1, -1, 9, 7, ALARM, 0, 0, TEST, None),
        (13, 2, 2, 0, 9, 8, ALARM, 0, 0, None, None),
        (14, 0, 0, 1, 10, 6, PRICK, 0, -1, CURL, None),
        (15, 0, 0, 2, 10, 5, PRICK, -1, -3, REACH, KICK),
        (16, 0, 0, 2, 10, 5, PRICK, -1, -5, TUCK, FOLD),
        (17, 0, 0, 2, 10, 6, PRICK, -2, -5, TUCK, FOLD),
        (18, 0, 0, 2, 10, 6, LEVEL, -2, -4, TUCK, KICK),
        (19, 0, 0, 1, 10, 7, DIP, -2, -2, REACH, KICK),
        (20, 0, 0, 1, 10, 7, DIP, -2, -1, CURL, KICK),
        (21, 2, 1, 1, 10, 7, DIP, -2, 0, LAND, SINK),
        (22, 1, 1, 0, 10, 7, LEVEL, -2, 0, LAND, BEND),
        (23, 1, 0, 0, 10, 6, LEVEL, -2, 0, CURL, BEND),
        (24, 1, 0, -1, 10, 6, DIP, -2, 0, CURL, BEND),
        (25, 1, 1, -1, 10, 7, DIP, -2, 0, TEST, BEND),
        (26, 2, 1, 0, 10, 7, DIP, -2, 0, TEST, SINK),
        (27, 2, 1, 1, 10, 7, DIP, -1, 0, REACH, STEP),
        (28, 1, 1, 1, 10, 7, DIP, -1, 0, LAND, (2, 11, "kbkk", "katk", "kb.kk", "kk")),
        (29, 1, 0, 1, 10, 6, LEVEL, 0, 0, None, None),
        (30, 0, 0, 1, 10, 6, PRICK, 0, 0, None, None),
        (31, 0, 0, 1, 10, 6, LEVEL, 0, 0, None, None),
        (32, 0, 0, 0, 10, 6, LEVEL, 0, 0, None, None),
    ))
    hook = None
    if dx == -2:
        hook = (3, 2, ".wk", "ka", "kt", "kt", "kk", ".kk") if dy else (2, 4, "..wk", ".kc", ".kt", ".kk")
    elif dx == -1 and j >= 27:
        hook = (2, 3, "..wk", ".kc", ".kt", ".kt", ".kk")
    # When he recoils the near flank turns edge-on. Leave a full pixel
    # between the hound and even the outstretched legs of a real scorpion.
    tuck = (3, 6, "..kkkcck", ".kwccbcck", "kwbbttcwk", "kattktbck")
    p = animal(hip=hip, shoulder=sh, tail=t, head=head, eye=(x, y),
               hook=hook, front=arm, rear=leg, ribs=tuck if dx == -2 else RIBS)
    paint(s, p, dx, dy)
    if visitor:
        scorpion(s, j)


def grain(s, j, start, span, x, y, end, height, hue=0, land=15):
    """One salt chip, a fixed ballistic arc and no persistent deposit."""
    f = j - start
    if 0 <= f < span:
        k = (f + 1) / span
        shade = ("#fffbe8", "#9fd9df", "#aeb9c2")[(hue + (k > 0.82)) % 3]
        s.dot((x + (end - x) * k, y + (land - y) * k - 4 * k * (1 - k) * height), shade)


def shed(s, j, dust=True):
    # Five frames to a shake. The delayed roll breaks crust from the poll,
    # spine and finally the haunch. The planted feet never turn with it.
    if 6 <= j < 28:
        h, sh, tail, head, x, y = (
            (0, 0, -1, DIP, 10, 6), (0, 1, -2, LEVEL, 10, 6),
            (1, 0, 1, PRICK, 9, 5), (0, -1, 2, LIFT, 9, 6),
            (-1, -1, 0, LEVEL, 10, 6),
        )[(j - 6) % 5]
        p = animal(hip=h, shoulder=sh, tail=tail, head=head, eye=(x, y), blink=True)
    else:
        p = animal(head=PRICK if j in (28, 29) else LEVEL)
    if dust:
        for beat in (7, 14, 20):
            for n in range(3):
                grain(s, j, beat + n, 8, 10 + n, 5, 14 - n % 2, 7 + n % 2, n)
                grain(s, j, beat + n + 1, 9, 6 - n, 7, 1 + n, 6 + n % 2, n)
                grain(s, j, beat + n + 3, 9, 3, 9, 1 + n, 3 + n % 2, 2 - n)
    paint(s, p)


SCRATCH = (
    (3, 11, "kk", "kak", "kbakk", "kkk"),
    (3, 10, "..kk", ".kck", "kcbk", "kbk", "kk"),
    (3, 8, "..kk", "..kwk", ".kckk", ".kbk", "kbbk", "ktk"),
    (3, 6, "...kk", "...kwk", "..kck", "..kbk", ".kak", ".kbk", "kbbk", "ktk"),
    (3, 4, "...kk", "...kwk", "..kcpk", "..kck", "..kbk", ".kak", ".kbk", "kbbk", "ktk"),
)
FOLD_EAR = (-4, -4, "......k", "kk...kk", ".kpkwwk", "..kbtkkk", ".wckekcwk", ".cbdtcbkk", ".ttcwkkk")


def itch(s, j, dust=True):
    hip, tail = settle(j)
    step, = at(j, ((0, -1), (6, 0), (7, 1), (8, 2), (9, 3), (10, 2), (12, 3),
                   (13, 4), (15, 3), (16, 2), (18, 3), (19, 4), (21, 3), (22, 2),
                   (24, 3), (25, 4), (26, 3), (27, 2), (28, 1), (29, 0), (30, -1)))
    shoulder = int(8 <= j <= 26)
    head = DIP if step == 2 else FOLD_EAR if step == 4 else LEVEL
    y = 6 + shoulder - int(step >= 3)
    p = animal(hip=hip, shoulder=shoulder, tail=tail, head=head, eye=(10, y), blink=step > 2)
    if step >= 0:
        stamp(p, SCRATCH[step])
    if dust:
        for beat in (13, 20):
            grain(s, j, beat, 6, 7, 5, 2, 6)
            grain(s, j, beat + 1, 6, 7, 5, 1, 4, 1)
            grain(s, j, beat + 2, 6, 7, 5, 4, 5, 2)
    paint(s, p)


SMILE = (-3, -4, "k...k", "kk.kk", "kpkwk", "kbktkk", "wckekcwk", "cbdtcbkk", "ttcwkmkk", "..kbcck", "...kkk")
MOUTH = (-3, -4, "k...k", "kk.kk", "kpkwk", "kbktkk", "wckekcwk", "cbdtcbkk", "ttcwkmmk", "..kbkmm", "...kcbk", "....kk")
GRIN = (-3, -4, "k..k", "kkkkk", "kpkwkk", "kbktkk.k", "wckekcwk", "cbdtcbck", "ttcwkmmk", "..kbcck", "...kkk")
SPREAD = (7, 12, "kkbtk", ".kbaabkk", "..kkbcbk", "....kkk")
BOW = (7, 12, "kbttbakk", ".kbkkcbk", "..kbcbbk", "...kkkk")
SKIP = (7, 10, "kkbtkk", ".kbttk", ".kckak", "..kk")
LEAP = (7, 9, "kbbkkk", ".ktbckk", "..kkabk", "....kk")
DELVE = (7, 10, "kkbatk", ".kbbatk", "..kk.kk")
REAR = (1, 10, ".kbkk", "kbtak", "kk.tk", "...kk")


def bow(s, j):
    tail, = at(j, (
        (0, 0), (2, 1), (4, 0), (5, -1), (6, 0), (7, 1), (8, 3), (10, 2),
        (11, 1), (12, 0), (14, 1), (15, 3), (17, 2), (18, 1), (19, 0),
        (21, 1), (22, 3), (24, 2), (25, 1), (26, 0), (28, 1), (29, 3), (31, 2),
        (32, 1), (34, 0),
    ))
    # Forepaws reach, chest drops. Hocks release after the wrists.
    hip, sh, head, y, lift, front, rear = at(j, (
        (0, 0, 0, LEVEL, 6, 0, None, None), (4, 0, 0, PRICK, 6, 0, None, None),
        (5, 0, 1, LEVEL, 7, 0, LAND, None), (6, 0, 1, SMILE, 8, 0, TEST, None),
        (7, -1, 2, SMILE, 9, 0, SPREAD, None), (8, -1, 3, GRIN, 9, 0, BOW, None),
        (13, -1, 3, SMILE, 9, 0, BOW, None), (15, -1, 3, GRIN, 9, 0, BOW, None),
        (18, -1, 2, GRIN, 9, 0, SPREAD, None), (20, 0, 0, PRICK, 6, -1, DELVE, None),
        (21, 0, -1, PRICK, 5, -1, LEAP, REAR), (22, 0, -1, LIFT, 5, -2, LEAP, REAR),
        (24, 0, -1, PRICK, 5, -2, LEAP, REAR), (26, 0, 0, LEVEL, 6, -1, SKIP, None),
        (27, 0, 0, LEVEL, 6, 0, REACH, None), (28, 1, 1, DIP, 7, 0, LAND, None),
        (30, 1, 1, LEVEL, 7, 0, None, None), (32, 0, 0, LEVEL, 6, 0, None, None),
    ))
    p = animal(hip=hip, shoulder=sh, tail=tail, head=head, eye=(10, y), rear=rear, front=front)
    paint(s, p, dy=lift)


def sun(s, j, shine=True):
    y, head = at(j, ((0, 6, LEVEL), (6, 6, PRICK), (8, 5, PRICK), (10, 4, LIFT),
                     (25, 5, LIFT), (27, 5, PRICK), (29, 6, PRICK), (31, 6, LEVEL)))
    tail, = at(j, ((0, 0), (2, 1), (5, 2), (31, 1), (34, 0)))
    p = animal(shoulder=-int(9 <= j <= 27), head=head, eye=(10, y), tail=tail, blink=11 <= j <= 26)
    paint(s, p)
    if shine:
        # Refraction travels along the occupied light planes. Keep the dark
        # seam, blink and muzzle contour out of the sweep.
        a = min(max((j / 35 - 0.13) / 0.69, 0), 1)
        edge = round(24 - 34 * a * a * (3 - 2 * a))
        for (x, y), k in p.items():
            band = x + y // 3 - edge
            if k in "abcw" and 0 <= band < 4:
                s.dot((x, y), ("#77cbdb", "#fffef2", "#e9fcfe", "#c5adf8")[band])
        for x, y, beat in ((10, 1, 14), (6, 7, 18), (4, 1, 21)):
            radius = 2 if beat == j else 1 if abs(beat - j) <= 2 else 0
            if radius:
                s.path([(x - radius, y), (x + radius, y)], "#b9effb")
                s.path([(x, y - radius), (x, y + radius)], "#fffbd5")


COOL = (7, 12, "kkbtk", ".kbbtk", ".kkcbkk")


def pant(s, j):
    hip, _ = settle(j)
    breath, = at(j, ((0, 0), (3, 1), (4, 2), (6, 3), (9, 4), (10, 5), (11, 6),
                     (13, 5), (15, 4), (16, 3), (18, 4), (19, 5), (20, 6), (22, 5),
                     (24, 4), (25, 3), (28, 4), (29, 5), (30, 6), (31, 4), (32, 2),
                     (33, 1), (34, 0)))
    tail, = at(j, ((0, 0), (2, -1), (5, -2), (8, -3), (10, -4), (17, -3),
                   (18, -2), (24, -3), (27, -4), (31, -3), (32, -2), (33, -1), (34, 0)))
    shoulder = min(2, breath) + int(breath >= 5)
    y = 6 + shoulder
    head = LEVEL if not breath else SMILE if breath < 5 else MOUTH
    p = animal(hip=hip, shoulder=shoulder, tail=tail, head=head, eye=(10, y),
               blink=breath == 6, front=COOL if breath >= 3 else None)
    if breath >= 2:
        stamp(p, (12, y + 3, "mpk", ".mp"))
    if breath >= 4:
        stamp(p, (13, y + 5, "mp"))
    if breath >= 5:
        stamp(p, (13, y + 6, "mk"))
    if breath == 6:
        stamp(p, (12, y + 6, "kpm"))
    paint(s, p)


# Fold the far wrist toward the incisors, keeping the near paw braced.
PAD = (
    (7, 11, "kkbkk", ".kb.tk", ".ka.kk", ".kk"),
    (7, 11, "kkbakk", ".kbktk", ".ka.kk", ".kk"),
    (7, 11, "kkbatk", ".kbkcbk", ".ka.kk", ".kk"),
    (7, 11, "kkbatck", ".kbkcbk", ".ka.kk", ".kk"),
    (7, 10, ".....ck", "kkbatck", ".kbkcbk", ".ka.kk", ".kk"),
)
GRAB = (-3, -4, "....k", "kk.kk", "kpkwkk", ".bktck", "wckektk", "ccdtcbck", "ttcwkcwkk", ".kkkbmkk", "....kkk")
PINCER = (-3, -4, "....k", "kk.kk", "kpkwkk", ".bktck", "wckektk", "ccdtcbck", "ttcwbkwkk", ".kkkbmkk", "....kbk")


def pick(s, j, splinter=True):
    hip, tail = at(j, ((0, 0, 0), (2, 0, -1), (3, 1, -1), (5, 2, -2),
                       (27, 2, -1), (31, 1, -1), (33, 0, -1), (34, 0, 0)))
    y, x, head, paw = at(j, (
        (0, 6, 10, LEVEL, -1), (3, 6, 10, LEVEL, -1), (4, 7, 10, LEVEL, 0),
        (5, 7, 10, DIP, 1), (6, 6, 9, DIP, 2), (7, 6, 9, DIP, 3),
        (8, 5, 8, GRAB, 4), (10, 6, 8, PINCER, 4), (13, 5, 8, GRAB, 4),
        (15, 6, 8, PINCER, 4), (18, 5, 8, GRAB, 4), (20, 6, 8, PINCER, 4),
        (22, 5, 8, PINCER, 3), (23, 4, 8, GRAB, 2), (24, 5, 8, SMILE, 2),
        (25, 5, 8, PRICK, 1), (26, 6, 8, LEVEL, 1), (28, 6, 8, DIP, 1),
        (30, 7, 8, DIP, 0), (31, 7, 9, DIP, 0), (32, 6, 10, LEVEL, -1),
    ))
    p = animal(hip=hip, shoulder=int(4 <= j < 32), tail=tail, head=head, eye=(x, y),
               front=PAD[paw] if paw >= 0 else None,
               blink=10 <= j <= 12 or 15 <= j <= 17 or 20 <= j <= 21)
    paint(s, p)
    if splinter and 6 <= j <= 32:
        # Three nips, pull free, flick. Let the fleck fall just past the
        # nose instead of carrying it out of the actor's cell.
        if j < 22:
            x, y = 13, 9
        elif j < 25:
            x, y = 13, 8 - (j - 22)
        else:
            x, y = ((14, 5), (14, 4), (14, 3), (14, 4), (14, 6), (14, 9),
                    (14, 12), (13, 15))[j - 25]
        s.dot((x - 1, y + (1 if j < 27 else -1)), "#69dbea")
        s.dot((x, y), "#fffbe8")


DIG = (
    (6, 11, ".kkbkk", "kabatk", "kbk.kk", ".kk"),
    (7, 11, "kkbkk", ".kabtk", "..kbck", "...kk"),
    (7, 11, "kkbkk", ".kabctk", "..kbbck", "....kk"),
    (7, 11, "kkbtk", ".kbckk", "..kaccbk", "...kkkk"),
    (7, 11, "kkbtk", ".kbtkk", ".kbccbkk", "..kkkk"),
)
LIE = (7, 12, "kkbck", ".kabbbck", "..kkkcbk", ".....kkk")
BED = (1, 11, ".kwcbak", ".kbbaaak", "ktaaakk", "kkkkk")


def burrow(s, j, dust=True):
    # Scrape toward the belly. Set the chin on the outstretched paws
    # and wake with an ear twitch before pushing the chest up.
    phase, = at(j, (
        (0, -1), (3, 0), (4, 1), (5, 2), (6, 3), (7, 4), (8, 0),
        (10, 1), (11, 2), (12, 3), (13, 4), (14, 0), (15, 1),
        (16, 2), (17, 3), (18, 4), (19, 5), (30, 4), (31, 3), (32, 1), (33, -1),
    ))
    hip, shoulder, tail, y, head = at(j, (
        (0, 0, 0, 0, 6, LEVEL), (3, 0, 0, 0, 6, DIP), (4, 0, 1, 1, 7, DIP),
        (6, 0, 1, 1, 7, STOOP), (8, 0, 1, 1, 7, DIP), (10, 0, 1, 1, 6, DIP),
        (12, 0, 1, 1, 7, STOOP), (14, 0, 1, 1, 7, DIP), (15, 0, 1, 0, 7, DIP),
        (16, 1, 1, -1, 8, LEVEL), (17, 2, 2, -2, 9, LEVEL), (18, 2, 2, -3, 10, LEVEL),
        (19, 3, 3, -4, 11, LEVEL), (27, 3, 3, -4, 11, PRICK), (29, 3, 3, -3, 10, PRICK),
        (30, 2, 2, -2, 9, LEVEL), (31, 1, 2, -1, 8, LEVEL), (32, 0, 1, 0, 7, LEVEL),
        (33, 0, 0, 0, 6, LEVEL),
    ))
    p = animal(hip=hip, shoulder=shoulder, tail=tail, head=head, eye=(10, y),
               front=DIG[phase] if 0 <= phase < 5 else LIE if phase == 5 else None,
               rear=BED if phase == 5 else None, blink=19 <= j <= 28)
    if dust:
        for beat in (4, 9, 13):
            for i in range(3):
                grain(s, j, beat + i, 6, 9 - i, 14, 1 + i, 2 + i % 2, i, 16)
        for i in range(3):
            grain(s, j, 18 + i, 5, 12, 14, 14 - i, 2, i, 16)
    paint(s, p)


IDLES = (howl, shed, itch, bow, double_back, sun, pant, pick, sidestep, burrow)


def hound(s, body, i, t):
    """pack.draw supplies the body at each seam. IDLES follows its manifest."""
    IDLES[i](s, round(t * 35))
