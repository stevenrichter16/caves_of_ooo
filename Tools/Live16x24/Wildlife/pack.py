"""Small performances for two hunters and an oilbird, in source sprite coordinates."""

from math import cos, pi, sin, tau

from PIL import Image, ImageDraw

BEHAVIORS = {
    "Furrowstalker": [
        "Mouse in the row",
        "The last gnat",
        "Cricket pounce",
        "Long stretch",
        "Wind the scent",
        "Dig for grubs",
        "Dust bath",
        "Tail for a pillow",
        "Wash behind the ears",
        "Chase the tip",
    ],
    "BrittleHound": [
        "Salt pan howl",
        "Shed the crust",
        "Hind foot itch",
        "Play bow",
        "Double back",
        "Catch the sun",
        "Heat pant",
        "Pick out a splinter",
        "Scorpion sidestep",
        "Hollow in the salt",
    ],
    "SimaSteward": [
        "Map the dark",
        "Scatter seeds",
        "Hover check",
        "Head under wing",
        "Loose feather",
        "Oil the flight feathers",
        "Crack a fruit",
        "Follow the lantern",
        "Tuck a twig",
        "Courtship steps",
    ],
}


def ramp(t, a, b):
    k = min(1, max(0, (t - a) / (b - a)))
    return k * k * (3 - 2 * k)


def hold(t, a, b, c, d):
    return ramp(t, a, b) * (1 - ramp(t, c, d))


def arch(t, a, b):
    k = min(1, max(0, (t - a) / (b - a)))
    return 4 * k * (1 - k)


def hit(t, *beats, width=0.09):
    return max(arch(t, x - width, x + width) for x in beats)


def waves(t, n, offset=0):
    return sin(t * tau * n + offset)


def blend(a, b, t):
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def point(p):
    return round(p[0]) + 8, round(p[1]) + 8


def segment(a, b, k, bend):
    return blend(a, b, k)[0], blend(a, b, k)[1] + bend * 4 * k * (1 - k)


def turn(p, pivot, angle):
    dx, dy = p[0] - pivot[0], p[1] - pivot[1]
    return pivot[0] + dx * cos(angle) - dy * sin(angle), pivot[1] + dx * sin(
        angle
    ) + dy * cos(angle)


class Stage:
    """Draw with integer dots. All positions are in the unpadded 16 x 16 frame."""

    def __init__(self):
        self.im = Image.new("RGBA", (32, 32))
        self.pen = ImageDraw.Draw(self.im)

    def dot(self, p, c):
        self.pen.point(point(p), c)

    def path(self, pts, c):
        self.pen.line([point(p) for p in pts], c)

    def disc(self, p, rx, ry, c):
        x, y = point(p)
        self.pen.ellipse((x - rx, y - ry, x + rx, y + ry), c)

    def joint(self, pts, edge, color):
        for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            self.path([(x + dx, y + dy) for x, y in pts], edge)
        self.path(pts, color)

    def part(self, layer, pivot, to, angle=0, mirror=False):
        """Nearest sampling about a named joint, including a horizontal head turn."""
        x, y = point(to)
        source_x, source_y = point(pivot)
        a, b = cos(angle), sin(angle)
        sign = -1 if mirror else 1
        transform = (
            a * sign,
            b * sign,
            source_x + 0.5 - sign * (a * (x + 0.5) + b * (y + 0.5)),
            -b,
            a,
            source_y + 0.5 + b * (x + 0.5) - a * (y + 0.5),
        )
        self.im.alpha_composite(
            layer.transform((32, 32), Image.Transform.AFFINE, transform)
        )

    def seal(self, edge, floor):
        """Restore one-pixel contours lost to rotation or a stretched joint."""
        pixels = self.im.load()
        box = self.im.getbbox()
        for v in range(max(1, box[1]), min(31, box[3], floor + 8)):
            for u in range(max(1, box[0]), min(31, box[2])):
                if pixels[u, v][0] > 32:
                    for a, b in ((u - 1, v), (u + 1, v), (u, v - 1), (u, v + 1)):
                        if not pixels[a, b][3]:
                            self.dot((a - 8, b - 8), edge)


def cut(body, test):
    layer = Image.new("RGBA", (32, 32))
    for y in range(16):
        for x in range(16):
            if test(x, y):
                layer.putpixel((x + 8, y + 8), body.getpixel((x, y)))
    return layer


def flecks(s, t, beats, p, colors, distance=-1, count=6, duration=0.28):
    """Material kicked out of the coat, soil or feathers, one ballistic arc per grain."""
    for beat in beats:
        for i in range(count):
            k = (t - beat - 0.016 * (i % 3)) / duration
            if 0 < k < 1:
                x = p[0] + k * (4 + i % 6) * distance
                y = p[1] + k * (16 - p[1]) - 4 * k * (1 - k) * (2 + (3 * i) % 5)
                s.dot((x, y), colors[i % len(colors)])


def insect(s, t, x, y, color):
    s.path([(x - 1, y), (x + 1, y)], "#28202c")
    s.dot((x, y), color)
    if int(t * 29) % 2 == 0:
        s.dot((x - 1, y - 1), "#ffefbd")
        s.dot((x + 1, y - 1), "#ffefbd")


STALKER_COLORS = {
    "k": "#161b18", "d": "#802a23", "r": "#c44925", "a": "#974a29",
    "h": "#ffc976", "q": "#ded2b4", "e": "#fff0c2", "p": "#f0c850",
    "o": "#ef762e", "b": "#705834", "t": "#463424", "m": "#d49042",
}


def stalker_brush(s, root, raised, angle, pose):
    """Fold the brush about the hip. Keep the pale tip clear of the
    neighboring cell when the haunch draws back for a pounce.
    """
    x, y = root[0] - 5, root[1] - 8
    # Both the short hop and the open crouch turn the tip above the hock.
    if angle >= 4.5:
        x = max(1, x + 1)
        y += 2 if raised > 3.5 else 3
        rows = ("..kk", ".kqk", "kqqk", "kork", ".krk", "..krk", "..kdk", "...kk")
    elif pose.get("gather"):
        # Open the lower contour as the rear toes leave the ground.
        x = max(1, x)
        y += 3 if raised >= 2.5 else 4
        rows = ("kk", "kqqk", "kqork", ".krrk", "..kdrk", "...kk")
    elif pose.get("look_back", 0) > 0.33:
        # Keep the rolling tip visible beyond the reversed muzzle.
        x -= 2
        y += 6 - round(raised / 2)
        rows = ("kk", "kqqk", "kqorrkk", ".kkrrork", "...kkddk", ".....kk")
    elif raised < -2.7:
        x -= 1
        y += 8
        rows = ("...kkk", ".kkrrrk", "krorkk", "kqqk", "kkk", "k")
    elif raised < -1.3:
        y += 6
        rows = ("..kk", "kkrok", "kqorrk", "kqqrk", ".kkk")
    elif raised < -0.4:
        y += 5
        rows = ("kk", "kqqk", "kqrkk", "krork", ".kdrk", "..kk")
    elif raised < 1.2:
        y += 4
        rows = (".kk", "kqqk", "kqrk", "krork", "kdrrk", ".kdrk", "..kk")
    elif raised < 3:
        y += 3
        rows = (".k", "kqk", "kqqk", "kqrk", "krork", ".krrk", "..kdk", "...kk")
    else:
        y += 1 if raised > 4 else 2
        curl = round(angle) if pose.get("stretch") else 0
        top = (
            ("kk", "kqqk", "kqrk"), (".kk", "kqqk", "kqok"), ("..kk", ".kqk", "kqqk"),
        )[curl + 1]
        rows = (*top, "krork", "krork", ".krdk", ".kdrk", "..kdk", "...kk")
    for v, row in enumerate(rows, y):
        for u, tone in enumerate(row, x):
            if tone != ".":
                s.dot((u, v), STALKER_COLORS[tone])


def stalker_chin(s, face, f, compact=False):
    """Keep the pale lower edge above the planted wrist and past the toes."""
    ink, pale = STALKER_COLORS["k"], STALKER_COLORS["q"]
    if 7 <= f <= 10:
        # The rounded head rotation carries a tooth over the wrist in the squat.
        # Cut a dark row beneath the muzzle. The forepaw stays at x11–12.
        end = 13 if compact or f < 9 else 14
        if compact:
            s.dot((12, 11), STALKER_COLORS["e"])
            s.dot((13, 11), ink)
        elif f in (7, 10):
            x = 10 if f == 7 else 12
            s.dot((x, 11), STALKER_COLORS["o"])
            s.dot((x + 1, 11), STALKER_COLORS["e"])
            s.dot((x + 2, 11), ink)
        s.path([(12, 12), (end - 1, 12)], STALKER_COLORS["e"])
        s.dot((end, 12), pale)
        s.dot((end + 1, 12), ink)
        s.path([(10, 13), (end, 13)], ink)
        s.dot((end + 1, 13), (0, 0, 0, 0))
        s.path([(10, 14), (13, 14)], ink)
        s.dot((11, 14), STALKER_COLORS["m"])
        s.dot((12, 14), STALKER_COLORS["b"])
        s.dot((14, 14), (0, 0, 0, 0))
    elif (f in (19, 20) if compact else 20 <= f <= 24):
        x, y = map(round, face(11, 8))
        s.dot((x + 3, y + 2), STALKER_COLORS["e"])
        s.dot((x + 4, y + 2), pale)
        s.path([(x + 2, y + 3), (x + 4, y + 3)], ink)
        if f != 20:
            # Leave one clear pixel as the cricket passes above the nose.
            s.dot((x + 5, y + 2), ink)


def quadruped(s, body, dog, t, **pose):
    """Pin the toes independently of shoulders and pelvis. The long neck joins
    two rotating head plates, so a downward bite never rotates planted feet.
    """
    x = round(pose.get("x", 0))
    y = round(pose.get("y", 0))
    fore, hind = round(pose.get("fore", 0)), round(pose.get("hind", 0))
    nod = pose.get("nod", 0)
    if abs(nod) < 0.04:
        nod = 0
    blink = pose.get("blink", False)
    swivel = pose.get("look_back", 0)
    front_on = 0.34 < swivel < 0.69
    mirror = swivel >= 0.69
    raised = pose.get("tip", 0)
    angle = pose.get("swing", 0)
    gape = round(pose.get("jaw", 0))
    foot_y = 14 if dog else 15
    pelvis, shoulder = (5, 10) if dog else (5, 11), (10, 10) if dog else (12, 11)
    tail = 3 if dog else 5
    anchor = (10, 7) if dog else (9, 9)
    body_fill, border, shade, light = (
        (
            body.getpixel((6, 10)),
            body.getpixel((4, 14)),
            body.getpixel((4, 12)),
            "#ffffff",
        )
        if dog
        else (
            body.getpixel((8, 10)),
            body.getpixel((4, 13)),
            body.getpixel((5, 12)),
            "#ded2b4",
        )
    )

    def head(u, v):
        if dog:
            return u >= (9 if v <= 6 else 10 if v == 7 else 11) and v <= 8
        # Include the folded ear in the roll, leaving the hip on the body.
        if v <= 5:
            return u >= 6
        if v <= 8:
            return u >= 7
        return v <= 11 and u >= (8, 9, 11)[v - 9]

    def tail_part(u, v):
        if dog:
            return u <= 3 and v < 8 or u == 2 and v == 8
        return u < 4 and v <= 11 or u == 4 and v <= 7

    def body_delta(u):
        k = min(1, max(0, (u - pelvis[0]) / (shoulder[0] - pelvis[0])))
        return round(hind + (fore - hind) * k)

    # Feet may move about the ground origin. The shoulder and hip carry the body.
    for i, (r, z) in enumerate((pelvis, shoulder)):
        dx, dy = map(round, pose.get("front" if i else "rear", (0, 0)))
        h = fore if i else hind
        if h or dx or dy:
            knee = (
                x + r + dx * 0.42 + (-1 if i else 1) * abs(dy) * 0.35,
                y + z + (foot_y - z + h + dy) * 0.5,
            )
            toe = (x + r + dx, y + foot_y + dy)
            s.joint([(r + x, z + y + h), knee, (toe[0], toe[1] - 1)], border, shade)
            if dog:
                s.path(
                    [
                        (r + x - 1, z + y + h),
                        (knee[0] - 1, knee[1]),
                        (toe[0] - 1, toe[1] - 1),
                    ],
                    shade,
                )
            s.path([toe, (toe[0] + 1, toe[1])], border)
            s.dot((toe[0], toe[1] - 1), body_fill)
        else:
            legs = cut(body, lambda u, v, front=bool(i): v >= 12 and ((u > 7) == front))
            s.part(legs, (0, 0), (x, y))

    root = (x + tail, y + 8 + hind)
    if abs(raised) < 0.12 and abs(angle) < 0.12:
        s.part(cut(body, tail_part), (0, 0), (x, y + hind))
    else:
        rx, ry = root
        if dog:
            pts = [
                (rx + 1, ry + 1),
                (rx - 1, ry),
                (rx - 2 + angle, ry - 2 - raised * 0.5),
                (rx - 1 + angle, ry - 3 - raised),
                (rx + 1 + angle, ry - 3 - raised),
            ]
            s.joint(pts, border, shade)
            s.dot(pts[-1], light)
        else:
            stalker_brush(s, root, raised, angle, pose)

    hx = x + anchor[0] + round(pose.get("reach", 0))
    hy = y + anchor[1] + fore + round(pose.get("lift", 0))
    if mirror:
        hx -= 1
    moved = hx != x + anchor[0] or hy != y + anchor[1] + fore or nod or mirror
    if moved:
        base = (x + 8, y + pelvis[1] + body_delta(8))
        s.joint([base, (hx, hy + 1)], border, body_fill)
        s.path([(base[0] + 1, base[1]), (hx + 1, hy + 1)], body_fill)
        if dog:
            s.path([(base[0] - 1, base[1]), (hx - 1, hy + 1)], shade)
        s.disc((hx, hy + 1), 2, 1, body_fill)
    for u in range(16):
        for v in range(12):
            c = body.getpixel((u, v))
            if c[3] and not head(u, v) and not tail_part(u, v):
                s.dot((x + u, y + v + body_delta(u)), c)
    if pose.get("stretch", 0) > 0.4:
        # Keep the weight over the planted rear paw while the shoulder drops.
        s.disc((6, 9 + hind), 3, 3, border)
        s.disc((6, 9 + hind), 2, 2, "#c44925")
        s.path([(4, 9 + hind), (5, 8 + hind), (6, 8 + hind)], "#ffc976")
        s.path([(5, 11 + hind), (7, 11 + hind)], "#802a23")
    if front_on:
        # A single foreshortened drawing bridges the two opposing profiles.
        # Ears and cheek marks stay on their respective sides as the nose crosses.
        s.disc((hx, hy - 1), 3, 3, border)
        s.disc((hx, hy - 1), 2, 2, body_fill if dog else "#463424")
        for d in (-1, 1):
            if dog:
                s.path([(hx + 2 * d, hy - 2), (hx + 2 * d, hy - 4)], border)
                s.dot((hx + d, hy - 2), light)
            s.dot((hx + 2 * d, hy - 1), "#82dce6" if dog else "#f0c850")
        s.path([(hx - 1, hy), (hx + 1, hy)], body_fill)
        s.path([(hx - 1, hy + 1), (hx + 1, hy + 1)], light)
        s.dot((hx, hy), border)
        return None
    if dog:
        s.part(cut(body, head), anchor, (hx, hy), nod, mirror)
    else:
        # Paint the iris once at the rotated landmark below. Nearest sampling
        # can duplicate the gold dot or leave it visible through the shut lid.
        mask = cut(body, lambda u, v: head(u, v) and (not gape or v < 10))
        mask.putpixel(point((11, 8)), body.getpixel((10, 8)))
        s.part(mask, anchor, (hx, hy), nod, mirror)

    def face(u, v):
        return turn(
            (hx + (-1 if mirror else 1) * (u - anchor[0]), hy + v - anchor[1]),
            (hx, hy),
            nod,
        )

    if gape:
        if dog:
            s.joint([face(12, 8), face(14, 8 + gape)], border, shade)
            s.path([face(12, 8), face(14, 7 + gape)], "#893e48")
            s.path([face(13, 7), face(15, 7)], body_fill)
            s.dot(face(14, 8), light)
            s.dot(face(16, 7), border)
        else:
            s.path([face(10, 10), face(14, 10)], border)
            s.joint([face(10, 10), face(13, 10 + gape)], border, light)
            s.dot(face(13, 10), "#8c402b")
            s.dot(face(14, 10), light)

    eye = face(13, 6) if dog else face(11, 8)
    s.dot(eye, border if blink else "#82dce6" if dog else "#f0c850")
    if blink:
        s.dot((eye[0] - 1, eye[1]), border)
    if moved or fore or hind or gape:
        s.seal(border, y + foot_y)
    return face


def cricket(s, t):
    """A scouting hop, a pause on bent hind legs, then a clean escape."""
    f = round(35 * t)
    if not 3 <= f <= 26:
        return
    # Scout along the furrow toward the strike. Stay ahead of the muzzle
    # and under the reaching paw until the existing escape on beat 19.
    x = 19 + round(arch(f, 4, 15))
    y = 14 - round(2 * arch(t, 0.13, 0.31))
    if f >= 17:
        # Turn away from the descending toes, open the wing at the apex.
        x, y = (
            (19, 14), (20, 14), (22, 9), (21, 6), (20, 3),
            (19, 2), (19, 2), (20, 3), (21, 5), (23, 8),
        )[f - 17]
    ink, green, wing = "#191f26", "#d7f557", "#f5ffd3"
    if f in (19, 20):
        # Pull the hind legs under the abdomen to clear the paw and snout.
        s.path([(x, y - 2), (x + 1, y), (x, y + 1)], ink)
        s.path([(x - 1, y), (x - 1, y - 1), (x, y - 2)], ink)
        s.path([(x, y + 1), (x, y - 1)], green)
        s.dot((x, y - 1), wing)
        return
    s.path([(x - 2, y), (x - 1, y - 1), (x + 1, y - 1), (x + 2, y)], ink)
    s.path([(x - 1, y + 1), (x + 2, y + 1)], ink)
    s.path([(x - 1, y), (x + 1, y)], green)
    s.dot((x + 1, y - 2), ink)
    s.dot((x - 2, y - (1 if 11 <= f <= 13 else 2)), ink)
    if f < 19:
        # Light the leading end. Keep a solid green back between wingbeats.
        s.dot((x + 1, y), wing)
        s.dot((x, y - 1), green)
        s.dot((x - 1, y - 2), ink)
        if f in (3, 4, 10, 11, 15, 16):
            s.dot((x - 1, y - 1), wing)
    else:
        s.dot((x - 1, y), wing)
        s.dot((x, y - 1), wing)
        s.dot((x - 1, y - 2), green)


# The rump sits first. The red brush then rolls from the hock under the jaw.
# Draw in the rest palette, 16 × 16, with the toe line at y = 15.
NAP_FACE = (
    "...k", "k..kk", "kkkhk", "khrhk", "krhkkk",
    "krhhakk", "khkkkek", "khqeeeek", ".tkkkkkk",
)
NAP_BODY = (
    "...kkk", "..khhrrkk", ".khrrrdrrkk", ".krrrdardrkk",
    ".krdddrdkatkk", ".kdrdddtkttkk", ".kddkttkkddk", "..kkk..kkktk",
)
NAP_BRUSH = (
    # One new turn of the tail per drawing. The bright tip is the leading edge.
    (0, 10, (".kk", "khrk", "krrk", "kdk", "kk")),
    (0, 10, (".kk", "khrk", "krrk", "kdrk", ".khk", "..k")),
    (0, 11, ("kkk", "krrk", "kdrhk", "kdrmhk", ".kkkk")),
    (0, 11, ("kkk", "krdkkk", "krrhhhk", ".kddrrmhk", "..kkkkkk")),
    (0, 11, ("khrk", "krdkkkkkk", "krrhhrrrmmhk", ".kddrrrrrdk", "..kkkkkkkk")),
    (0, 11, ("khrk", "krdkkkktkkqqkk", "krrhhhhrrrmhhhk", ".kddrrrrrrddkk", "..kkkkkkkkkk")),
)


def stalker_nap(s, body, t):
    f = round(t * 35)
    # The chin waits for the tip on the way in and lifts before it on waking.
    phase = min(f - 4, 32 - f, 8)

    def paint(x, y, rows):
        for j, row in enumerate(rows, y):
            for i, tone in enumerate(row, x):
                if tone != ".":
                    s.dot((i, j), STALKER_COLORS[tone])

    if phase <= 0:
        s.im.paste(body, (8, 8))
        return
    if phase == 1:
        # Fold the hip first. Lower the tip in two steps as both paws hold.
        s.im.paste(body.crop((6, 0, 16, 16)), (14, 8))
        paint(0, 6, ("kk", "kqqkkkr", "kqorrhd", "kdrorrd", ".kkdrdd",
                     "...kkdr", "....kbk", "...kkkt", "...km..", "....kk"))
        return
    if phase == 2:
        paint(0, 7, ("....kk", ".kkkhrr", "kqqorrd", "kqrdddr", "kkkkkrd",
                     "....kdr", "...kkbk", "...kmkk", "....kk"))
        s.im.paste(body.crop((6, 0, 16, 12)), (14, 9))
        paint(9, 13, ("kmk", ".kmk", "..kk"))
        return
    paint(0, 7, NAP_BODY)
    if phase < 5:
        paint(3, 13, ("kdk", "kmk", ".kk"))
        paint(9, 12, ("kkmk", ".kmk", ".kmk", "..kk"))
    elif phase < 7:
        paint(10, 12, ("kkmk", ".kmk", "..kmhk", "...kkk"))
    elif phase == 7:
        paint(10, 12, ("kttk", ".kmhk", ".kkk"))
    if 15 <= f <= 18 or 23 <= f <= 25:
        paint(1, 6, ("..kkk", ".khhrrk", ".hrrrdk"))
    paint(*NAP_BRUSH[phase - 3])
    if f in (14, 15, 16, 23, 24):
        paint(12, 13, ("hhek", "mkk"))
    y = 3 if phase < 8 else 4
    face = list(NAP_FACE)
    if phase < 6:
        face[6] = "khkpkek"
    if f in (15, 16, 23):
        face[:2] = ("....k", "k..kk")
    if f in (16, 17, 24):
        face[2] = "khkhk"
    paint(7, y, face)


def stalker(s, body, i, t):
    active = hold(t, 0.02, 0.21, 0.79, 0.98)
    dirt = ["#663d27", "#aa6737", "#dfac58"]
    pose = {}
    if i == 0:  # A mouse doubles back under the hunter's chin.
        creep = hold(t, 0.07, 0.3, 0.64, 0.83)
        snap = arch(t, 0.58, 0.77)
        pose.update(
            fore=2 * creep,
            hind=creep,
            reach=3 * creep - 3 * snap,
            lift=-4 * snap,
            nod=0.23 * creep - 0.4 * snap,
            tip=active * (3 + 2 * waves(t, 4)),
            front=(2 * creep, -snap),
        )
    elif i == 1:
        jerk = hit(t, 0.31, 0.58, 0.78, width=0.075)
        pose.update(
            nod=active * (-0.38 + 0.24 * waves(t, 3)) - 0.35 * jerk,
            lift=-active - 2 * jerk,
            jaw=2 * jerk,
            tip=-2 * active,
            fore=-jerk,
            reach=jerk,
        )
    elif i == 2:
        brace = hit(t, 0.24, 0.65, width=0.12)
        flight = arch(t, 0.28, 0.605)
        # Stage the paw contacts in ground space. Reach beyond the jaw,
        # plant the front toes a beat early, then step back one foot at a time.
        # Coil the brush early. Lead with the nose so the first strong
        # sideways movement is the strike toward the cricket.
        x = round(4 * hold(t, 0.27, 0.50, 0.68, 0.96) - 2 * arch(t, 0.13, 0.36))
        y = round(-6 * flight)
        reach = hold(t, 0.28, 0.46, 0.78, 0.91)
        # Keep tracking the escaping cricket, so the muzzle lifts clear
        # of the outstretched wrist as the shoulder takes the weight.
        look = hold(t, 0.49, 0.58, 0.68, 0.80)
        plant = min(-y, 2 * arch(t, 0.51, 0.62))
        fore_x = round(11 + 6 * reach + 3 * arch(t, 0.28, 0.57))
        fore_y = round(15 + y + plant - 2 * arch(t, 0.78, 0.91))
        rear_x = round(4 + 4 * hold(t, 0.40, 0.61, 0.69, 0.80) - 2 * flight)
        # Leave daylight between the trailing toes and the rising brush.
        # The two shapes otherwise join into a second pointed profile.
        rear_y = round(15 + y - flight - 2 * arch(t, 0.68, 0.80))
        stepping = 0.12 < t < 0.91
        pose.update(
            x=x,
            y=y,
            hind=2 * brace,
            fore=2 * brace - flight,
            nod=0.25 * brace + 0.34 * flight - 0.28 * look,
            lift=-look,
            front=(fore_x - x - 12, fore_y - y - 15) if stepping else (0, 0),
            rear=(rear_x - x - 5, rear_y - y - 15) if stepping else (0, 0),
            gather=True,
            tip=4 * brace + 2 * flight + max(0, -x),
            swing=5.6 * hold(t, 0.04, 0.17, 0.29, 0.54) + arch(t, 0.46, 0.65),
            reach=flight + 1.8 * arch(t, 0.19, 0.35),
        )
    elif i == 3:
        stretch = hold(t, 0.07, 0.34, 0.69, 0.92)
        yawn = arch(t, 0.19, 0.77)
        pose.update(
            hind=-stretch,
            fore=2 * stretch,
            tip=6 * stretch,
            swing=waves(t, 2) * active,
            reach=2 * stretch,
            front=(5 * stretch, 0),
            stretch=stretch,
            lift=-2.4 * stretch,
            nod=-0.28 * yawn,
            jaw=3 * yawn,
            blink=yawn > 0.5,
        )
    elif i == 4:
        lock = hold(t, 0.2, 0.32, 0.72, 0.87)
        sniff = hit(t, 0.14, 0.59, 0.72, width=0.065)
        pose.update(
            front=(2 * lock, -4 * lock),
            fore=-lock,
            reach=2 * lock + sniff,
            tip=active * (1 + sin(9 * t)),
            nod=-0.26 * lock - 0.23 * sniff,
            lift=-2 * lock - sniff,
        )
    elif i == 5:
        dig = hold(t, 0.12, 0.24, 0.6, 0.67)
        sneeze = hit(t, 0.77)
        pose.update(
            hind=-active,
            fore=dig,
            nod=0.46 * dig - 0.37 * sneeze,
            lift=2 * dig - 2 * sneeze,
            tip=active * (4 + waves(t, 5)),
            blink=sneeze > 0.6,
            front=(dig * (2 + 3 * waves(t, 7)), -dig * (1 + waves(t, 7, pi / 2))),
        )
    elif i == 6:
        # Roll about the long axis. Tuck both feet beside the belly, then
        # expose the paler underside and scissor the legs above the dust.
        roll = hold(t, 0.06, 0.37, 0.64, 0.93)
        side = sin(pi * roll)
        roll_over = roll > 0.5
        tumbling = Stage()
        flail = waves(t, 5) * roll
        if roll_over:
            # Fold both ears against the crown so the body rolls on its back.
            body = body.copy()
            body.paste((0, 0, 0, 0), (6, 2, 12, 6))
            body.paste("#161b18", (6, 4, 8, 6))
            body.putpixel((7, 5), (255, 201, 118, 255))
            body.putpixel((8, 5), (22, 27, 24, 255))
        quadruped(
            tumbling,
            body,
            False,
            t,
            fore=2 * side,
            hind=2 * side,
            front=(2 * flail + side, -side),
            rear=(-3 * flail - side, -side),
            blink=roll > 0.45,
            # Fold the brush clear of the floor while the back bears weight.
            tip=-2 * roll + 2 * flail - (0.8 if roll_over else 0),
            nod=0.15 * roll * waves(t, 3),
        )
        if roll_over:
            tumbling.im = tumbling.im.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        # Keep the lowest solid pixel resting on the ground through the
        # weight transfer, including the moment the back takes the weight.
        drop = 24 - tumbling.im.getbbox()[3]
        s.part(tumbling.im, (8, 11), (8 - flail, 11 + drop))
        if roll > 0.41:
            x = 8 - round(flail)
            s.path([(x - 2, 11), (x, 12), (x + 2, 11)], "#ded2b4")
            s.dot((x, 13), "#705834")
        flecks(s, t, [0.15, 0.34, 0.54, 0.66], (5, 14), dirt, duration=0.25)
        flecks(s, t, [0.21, 0.48, 0.62], (10, 14), dirt, 1)
        return
    elif i == 7:
        stalker_nap(s, body, t)
        return
    elif i == 8:
        swipe = hit(t, 0.32, 0.56, 0.78, width=0.11)
        pose.update(
            hind=2 * active,
            tip=-4 * active,
            lift=active,
            nod=0.6 * active - 0.7 * swipe,
            front=(active, -active * 2),
            blink=swipe > 0.53,
        )
    elif i == 9:
        spin = hold(t, 0.16, 0.32, 0.73, 0.88)
        nip = hit(t, 0.43, 0.67)
        pose.update(
            look_back=spin,
            reach=-spin * 2 - nip,
            lift=-spin - 2 * nip,
            tip=active * (2 + waves(t, 4, 0.7) * 3),
            swing=active * (1 + waves(t, 4)),
            jaw=2 * nip,
            fore=-nip,
            hind=nip,
            nod=0.3 * nip,
            front=(-spin * 2, 0),
        )
    face = quadruped(s, body, False, t, **pose)
    if i == 0:
        k = ramp(t, 0.06, 0.48)
        x = 26 - 9 * k + 12 * ramp(t, 0.58, 0.86)
        y = 14 + waves(t, 7) * 0.55
        sign = -1 if t < 0.58 else 1
        s.path([(x - sign, y), (x - 3 * sign, y + 1), (x - 4 * sign, y)], "#613a2a")
        s.disc((x, y), 2, 1, "#312535")
        s.dot((x, y), "#a7795a")
        s.dot((x - sign, y - 1), "#f89a86")
        s.dot((x + sign, y), "#ffffbd")
    elif i == 1:
        if round(jerk):
            # Carry the ochre foreleg through the elbow when the neck lifts.
            s.path([(9, 9), (10, 10), (11, 10), (12, 11), (12, 13)], "#d49042")
        x = 25 - 11 * hold(t, 0.02, 0.26, 0.81, 0.97) + 2 * waves(t, 3)
        y = 4 + 2 * waves(t, 4) - 12 * ramp(t, 0.76, 0.96)
        insect(s, t, x, y, "#fdcf4b")
    elif i == 2:
        stalker_chin(s, face, round(t * 35))
        if 0.19 < t < 0.30:
            # Squatting joint outlines must stop short of the planted toes.
            s.dot((3, 15), (0, 0, 0, 0))
            s.dot((10, 15), (0, 0, 0, 0))
        if reach > 0.18:
            s.path([(fore_x + 1, fore_y - 2), (fore_x + 2, fore_y - 1)], "#161b18")
            s.path([(fore_x, fore_y - 1), (fore_x + 1, fore_y - 1)], "#d8b26a")
        cricket(s, t)
    elif i == 3 and stretch > 0.4:
        # The lit wrist ends just above the original toe line.
        x = 12 + round(5 * stretch)
        s.path([(12, 13), (14, 14), (x, 14)], "#d49042")
    elif i == 5:
        flecks(s, t, [0.22, 0.36, 0.5], (11, 14), dirt, -1.5)
        flecks(s, t, [0.71], face(15, 10), dirt, 0.9, 4, 0.19)
    elif i == 8:
        if active > 0.28:
            # Fold the wrist against the dark cheek. Keep the two ochre toes
            # over the ear and the cream jaw visible through all three swipes.
            x, y = map(round, blend((13, 13), face(8, 5), swipe))
            elbow = blend((12, 12), (9, 11), swipe)
            wrist = blend((13, 13), (10, 8), swipe)
            s.joint([elbow, wrist, (x, y)], "#161b18", "#b15b27")
            s.path([(x, y), (x + 1, y)], "#ffc151")
        flecks(s, t, [0.55], face(11, 6), dirt, 1, 3)


def hound(s, body, i, t):
    active = hold(t, 0.025, 0.19, 0.82, 0.975)
    salt = ["#fffbe8", "#75d5ed", "#aeb9c2"]
    pose = {}
    if i == 0:
        rise = hold(t, 0.16, 0.41, 0.68, 0.87)
        howl = hit(t, 0.44, 0.62, width=0.15)
        pose.update(
            hind=3 * active,
            fore=-rise,
            lift=-2 * rise,
            nod=-1.05 * rise,
            jaw=3 * howl,
            blink=howl > 0.6,
            tip=-3 * active,
            swing=waves(t, 2) * active,
        )
    elif i == 1:
        # The nose leads the shake. The salt breaks away as the wave reaches the ribs.
        shake = hold(t, 0.12, 0.24, 0.68, 0.81)
        pose.update(
            nod=0.54 * shake * waves(t, 7),
            reach=shake * waves(t, 7),
            lift=1.3 * shake * waves(t, 7, 1.7),
            blink=shake > 0.15,
            fore=1.3 * shake * waves(t, 7, -0.6),
            hind=shake * waves(t, 7, -2),
            tip=2 * shake * waves(t, 7, -3),
            swing=shake * waves(t, 7, -3.7),
        )
    elif i == 2:
        itch = hold(t, 0.16, 0.29, 0.69, 0.83)
        tap = (1 + waves(t, 5.9)) * itch * 0.5
        pose.update(
            hind=3 * active,
            fore=itch,
            tip=-3 * active,
            nod=0.5 * itch - 0.42 * tap,
            lift=-tap,
            blink=tap > 0.3,
            rear=(3 * itch, -2 * itch),
        )
    elif i == 3:
        bow = hold(t, 0.09, 0.27, 0.46, 0.64)
        bounce = arch(t, 0.55, 0.8)
        land = arch(t, 0.8, 0.92)
        pose.update(
            front=(4 * bow, -3 * bounce),
            fore=3 * bow - 2 * bounce + land,
            hind=-bow + land,
            tip=active * (1.5 + 2 * waves(t, 5)),
            swing=2 * active * waves(t, 5, 0.5),
            reach=2 * bow,
            lift=bow,
            nod=-0.3 * bow - 0.3 * bounce,
            jaw=1.2 * bow,
            rear=(0, -bounce),
            y=-2 * bounce,
        )
    elif i == 4:
        check = hold(t, 0.34, 0.42, 0.66, 0.77)
        sniff = hit(t, 0.24, 0.54, 0.76)
        pose.update(
            fore=2 * active,
            hind=check,
            lift=2 * active + sniff,
            reach=active - 4 * check,
            look_back=check,
            nod=(0.58 - check * 1.33) * active,
            tip=2 * active,
            swing=1.5 * active * waves(t, 3),
            front=(2 * active, 0),
        )
    elif i == 5:
        face_sun = hold(t, 0.13, 0.37, 0.66, 0.91)
        pose.update(
            fore=-face_sun,
            lift=-face_sun,
            tip=2 * active,
            swing=-face_sun,
            blink=face_sun > 0.72,
            nod=-0.55 * face_sun,
        )
    elif i == 6:
        pant = (0.5 + 0.5 * waves(t, 3.7)) * active
        pose.update(
            hind=3 * active,
            fore=2 * active + pant,
            lift=active,
            nod=-0.18 * active,
            jaw=active + pant,
            tip=-3 * active + waves(t, 2) * active,
            swing=-2 * active,
            front=(3 * active, 0),
            blink=pant > 0.77,
        )
    elif i == 7:
        inspect = hold(t, 0.06, 0.28, 0.66, 0.77)
        pull = arch(t, 0.58, 0.76)
        bite = hit(t, 0.31, 0.46, 0.59, width=0.068)
        pose.update(
            hind=2 * active,
            front=(3 * inspect, -3 * active - bite),
            fore=active,
            lift=inspect - 3 * pull - bite,
            nod=0.69 * inspect - 0.4 * pull + 0.15 * bite,
            jaw=inspect + bite,
            reach=-2 * inspect,
            tip=-2 * active,
            blink=bite > 0.7,
        )
    elif i == 8:
        # Lean out of reach, jump backwards, then lean in once the pincers pass.
        step = hold(t, 0.34, 0.5, 0.71, 0.94)
        leap = arch(t, 0.35, 0.59)
        caution = hold(t, 0.15, 0.28, 0.36, 0.45) + hold(t, 0.61, 0.75, 0.78, 0.89)
        pose.update(
            x=-4 * step,
            y=-5 * leap,
            hind=2 * caution,
            fore=leap,
            front=(2 * leap, -3 * leap - caution),
            rear=(-2 * leap, -leap),
            nod=0.54 * caution - 0.4 * leap,
            lift=2 * caution - 2 * leap,
            tip=3 * leap,
            swing=-2 * leap,
        )
    elif i == 9:
        scrape = hold(t, 0.05, 0.14, 0.38, 0.47)
        rest = hold(t, 0.38, 0.57, 0.8, 0.94)
        pose.update(
            fore=scrape + 3 * rest,
            hind=3 * rest,
            front=(scrape * (1 + 3 * waves(t, 6)) + 4 * rest, -scrape),
            lift=scrape + 2 * rest,
            tip=-2 * rest + scrape,
            reach=2 * rest,
            nod=0.75 * scrape + 0.13 * rest,
            blink=rest > 0.89,
        )
    face = quadruped(s, body, True, t, **pose)
    if i == 0:
        # Two short exhalations follow the muzzle, with different lengths.
        for j, a in enumerate([0.34, 0.54]):
            k = (t - a) / 0.265
            if 0 < k < 1:
                px, py = face(16, 8)
                for m in range(4 - j):
                    r = k * (5 - j + m)
                    s.dot(
                        (px + r * 0.7 + m, py - r + m % 2),
                        ["#c4e8d2", "#88b8c3", "#518694"][int(k * 3)],
                    )
    elif i == 1:
        for x, dt, direction in [(12, 0, 1), (8, 0.05, -0.65), (4, 0.1, -1)]:
            flecks(s, t, [0.19 + dt, 0.38 + dt, 0.55 + dt], (x, 6), salt, direction, 5)
    elif i == 2 and itch:
        p = blend((5, 13), face(10, 6), itch * (0.62 + 0.38 * tap))
        s.joint([(5, 13), (8, 12), p], "#1e201c", "#a9b8bd")
        s.dot(p, "#ffffff")
        flecks(s, t, [0.37, 0.58], (9, 4), salt, -0.7, 3, 0.19)
    elif i == 5:
        # Send a narrow caustic across occupied pixels. The refracted bands
        # break into a pair of tiny stars at the forehead and tail.
        x = round(24 - 34 * ramp(t, 0.13, 0.82))
        for v in range(-2, 15):
            for j, color in enumerate(["#77cbdb", "#fffef2", "#e9fcfe", "#c5adf8"]):
                u = x + j - v // 3
                if -8 <= u < 24:
                    old = s.im.getpixel(point((u, v)))
                    if old[3] and old[0] >= 100:
                        s.dot((u, v), color)
        for p, beat in [((12, 1), 0.39), ((6, 7), 0.51), ((2, 4), 0.61)]:
            radius = round(2 * arch(t, beat - 0.07, beat + 0.09))
            if radius:
                u, v = p
                s.path([(u - radius, v), (u + radius, v)], "#b9effb")
                s.path([(u, v - radius), (u, v + radius)], "#fffbd5")
    elif i == 6:
        if active > 0.51:
            tongue = face(15 + pant, 9 + active + 2 * pant)
            s.path([face(13, 8), face(15, 9), tongue], "#882e47")
            s.path([face(14, 8), face(16, 9), (tongue[0] + 1, tongue[1])], "#fc9783")
    elif i == 7:
        if 0.15 < t < 0.57:
            s.dot((13, 10 - bite), "#81f2ff")
            s.dot((14, 9 - bite), "#fffeea")
        elif 0.57 <= t < 0.7:
            s.dot(face(14, 9), "#81f2ff")
        elif 0.7 <= t < 0.93:
            k = (t - 0.7) / 0.23
            x, y = segment((15, 6), (22, 15), k, -5)
            s.path([(x, y), (x + 1, y + 1 if k > 0.45 else y - 1)], "#91ebfb")
            s.dot((x, y), "#ffffff")
    elif i == 8:
        x = 27 - 13 * ramp(t, 0.07, 0.5) + 14 * ramp(t, 0.54, 0.94)
        y = 14 + waves(t, 8) * 0.53
        d = -1 if t < 0.54 else 1
        s.disc((x, y), 2, 1, "#29222a")
        s.path([(x - d, y), (x - 2 * d, y - 2), (x - d, y - 3), (x, y - 2)], "#532728")
        s.path([(x, y), (x + d, y)], "#ffba64")
        s.dot((x + 2 * d, y - 1), "#e47640")
        s.dot((x - d, y - 3), "#edb055")
    elif i == 9:
        flecks(s, t, [0.1, 0.26, 0.38], (9, 14), salt, -1.3)
        flecks(s, t, [0.52], (14, 14), salt, 0.92, 4)


def bird(s, body, t, **pose):
    """Each wing rotates from a different resting angle on the source art.
    Flex the primaries on the downstroke, with talons trailing under the keel.
    """
    edge, brown, buff = "#1e201c", "#804a2c", "#d2b478"
    x, y = round(pose.get("x", 0)), round(pose.get("y", 0))
    left, right = pose.get("left", 0), pose.get("right", 0)
    nod = pose.get("nod", 0)
    if abs(nod) < 0.045:
        nod = 0
    swivel = pose.get("back", 0)
    front_on = 0.31 < swivel < 0.69
    mirror = swivel >= 0.69
    tuck = pose.get("tuck", False)
    dx, dy = round(pose.get("reach", 0)), round(pose.get("lift", 0))
    bill = round(pose.get("bill", 0))
    hx, hy = x + 6 + dx, y + 6 + dy
    if mirror:
        hx += 2

    def head(u, v):
        return v <= 6 and u < 10

    def starboard(u, v):
        return not head(u, v) and u >= 10 and v < 11

    def port(u, v):
        return not head(u, v) and u <= 4

    def belly(u, v):
        return not (head(u, v) or starboard(u, v) or port(u, v)) and v < 14

    for n in [0, 1]:
        toe = pose.get("foot" if n == 0 else "other", (0, 0))
        tx, ty = x + 6 + 3 * n + toe[0], y + 15 + toe[1]
        s.path([(x + 7 + n, y + 13), (tx + 1 - 2 * n, ty - 1)], buff)
        s.dot((tx, ty), edge)

    def wing(test, pivot, tip, angle):
        # A thin, light feather projects from each active wing.
        sign = -1 if test is port else 1

        def project(p):
            u, v = turn(p, pivot, angle)
            return u + x, v + y

        if abs(angle) > 0.17 and not tuck:
            fan = min(1, (abs(angle) - 0.17) * 1.25)
            for j in range(3):
                a, b = (
                    tip[0] + sign * (2 - j * 0.55) * fan,
                    tip[1] + (j - 1) * fan * 1.8,
                )
                s.joint([project(pivot), project((a, b))], edge, "#583220")
                s.dot(project((a, b)), "#a8683e" if j != 1 else "#ece2c8")
        s.part(cut(body, test), pivot, (pivot[0] + x, pivot[1] + y), angle)

    def neck():
        if dx or dy or mirror or nod:
            s.joint([(x + 7, y + 8), (hx, hy)], edge, brown)
        if front_on:
            s.disc((hx + 1, hy - 2), 3, 2, edge)
            s.disc((hx + 1, hy - 2), 2, 2, brown)
            s.dot((hx - 1, hy - 2), edge)
            s.dot((hx + 3, hy - 2), edge)
            s.path([(hx + 1, hy - 1), (hx + 1, hy)], buff)
            return
        s.part(cut(body, head), (6, 6), (hx, hy), nod, mirror)
        if bill:
            s.path([beak(3, 5), beak(4, 5)], edge)
            s.path([beak(5, 5), beak(4, 5 + bill)], buff)
            s.dot(beak(4, 6 + bill), edge)

    def beak(u, v):
        return turn((hx + (-1 if mirror else 1) * (u - 6), hy + v - 6), (hx, hy), nod)

    if tuck:
        neck()
    wing(starboard, (10, 8), (14, 5), right)
    wing(port, (5, 8), (1, 10), left)
    s.part(cut(body, belly), (0, 0), (x, y))
    if not tuck:
        neck()
    else:
        # Leave the crown and closed bill peeking through the coverts.
        s.path([(x + 8, y + 8), (x + 9, y + 7), (x + 11, y + 7), (x + 12, y + 8)], edge)
        s.dot((x + 11, y + 8), buff)
        s.dot((x + 9, y + 8), edge)
    if nod or abs(left) > 0.1 or abs(right) > 0.1 or mirror:
        s.seal(edge, y + 13)
    return beak


def steward(s, body, i, t):
    active = hold(t, 0.025, 0.22, 0.78, 0.975)
    pose = {}
    if i == 0:
        listen = hit(t, 0.195, 0.41, 0.68, width=0.087)
        pose.update(
            lift=-active,
            nod=active * (0.37 + 0.27 * waves(t, 2)),
            bill=2 * listen,
            reach=-listen,
            right=0.5 * active - 0.3 * listen,
            left=0.16 * listen,
        )
    elif i == 1:
        pump = hit(t, 0.3, 0.51, 0.67, width=0.08)
        pose.update(
            y=active,
            nod=-0.6 * active - 0.4 * pump,
            reach=-2 * active,
            lift=active + 2 * pump,
            bill=pump * 1.5,
            left=0.18 * active,
            right=0.4 * pump,
            foot=(0, -active),
            other=(0, -active),
        )
    elif i == 2:
        fly = hold(t, 0.17, 0.35, 0.63, 0.86)
        sweep = waves(t, 4.85)
        brace = hit(t, 0.14, 0.82)
        pose.update(
            y=brace - 6 * fly + fly * sweep,
            x=fly * 1.4 * waves(t, 2),
            left=active * (0.6 + 0.87 * sweep),
            right=active * (0.68 - 0.84 * sweep),
            foot=(fly, -brace),
            other=(fly, -brace),
            nod=-0.4 * fly,
        )
    elif i == 3:
        rest = hold(t, 0.16, 0.36, 0.73, 0.87)
        pose.update(
            back=rest,
            tuck=rest > 0.82,
            y=rest,
            reach=rest,
            lift=3 * rest,
            nod=rest,
            right=1.53 * rest + 0.17 * active * waves(t, 2),
            left=-0.58 * rest,
            foot=(0, -rest),
            other=(0, -rest),
        )
    elif i == 4:
        shake = hit(t, 0.16, 0.27, 0.38, width=0.08)
        watch = hold(t, 0.33, 0.48, 0.78, 0.89)
        pose.update(
            left=active * (1 + 0.66 * shake),
            right=0.32 * active,
            nod=-0.8 * watch,
            lift=watch - shake,
            reach=-watch,
        )
    elif i == 5:
        groom = hold(t, 0.1, 0.31, 0.67, 0.86)
        stroke = hit(t, 0.31, 0.55, 0.73, width=0.13)
        pose.update(
            back=groom,
            reach=2 * stroke,
            lift=2 * groom,
            bill=stroke,
            nod=groom * 0.41 - stroke * 0.57,
            left=-0.54 * active,
            right=0.6 * groom + 0.21 * stroke,
            other=(0, -groom),
        )
    elif i == 6:
        peck = hold(t, 0.18, 0.34, 0.4, 0.54)
        swallow = hit(t, 0.67)
        pose.update(
            y=2 * peck,
            lift=4 * peck - 2 * swallow,
            nod=-1.05 * peck + 0.8 * swallow,
            reach=-3 * peck,
            bill=1.5 * (peck + swallow),
            right=0.48 * active,
            left=1.35 * peck,
            foot=(0, -2 * peck),
            other=(0, -2 * peck),
        )
    elif i == 7:
        back = hold(t, 0.35, 0.48, 0.85, 0.94)
        lunge = arch(t, 0.46, 0.73)
        pose.update(
            back=back,
            lift=-lunge,
            reach=3 * lunge,
            x=3 * lunge,
            nod=active * (0.42 - 0.92 * back),
            y=-3 * lunge,
            right=lunge * 1.57,
            left=1.23 * lunge,
            bill=lunge,
        )
    elif i == 8:
        reach = hold(t, 0.045, 0.21, 0.31, 0.48)
        tuck = hold(t, 0.46, 0.53, 0.76, 0.89)
        press = hit(t, 0.57, 0.71)
        pose.update(
            y=2 * active,
            lift=3 * active + press,
            reach=-4 * reach + tuck + press,
            foot=(-2 * tuck, -2 * active),
            other=(0, -2 * active),
            nod=-1.1 * active - 0.4 * tuck,
            bill=reach + press,
            right=0.68 * reach,
            left=1.12 * active,
        )
    elif i == 9:
        hop = hit(t, 0.2, 0.39, 0.6, 0.79, width=0.082)
        side = active * waves(t, 2, -0.62)
        pose.update(
            x=3 * side,
            y=-3 * hop,
            left=0.55 * active + side,
            right=0.4 * active + side,
            lift=-hop,
            nod=0.45 * side,
            foot=(side * 2, -hop),
            other=(side, -0.6 * hop),
            bill=hop,
        )

    if i == 8 and t > 0.32:
        # The carried twig bends around the foot and its ends slip into the nest.
        tuck_in = ramp(t, 0.41, 0.57)
        end = 4 + tuck_in * 7
        if t < 0.82:
            s.path([(end, 13), (end - 3, 15), (end - 7, 14)], "#5a2e20")
            s.dot((end - 4, 14), "#d9ab66")

    beak = bird(s, body, t, **pose)
    if i == 0:
        for a in [0.21, 0.43, 0.69]:
            k = (t - a) / 0.24
            if 0 < k < 1:
                px, py = beak(2, 5)
                u, v = px - 8 * k, py - 3 * k
                for d in [-1, 0, 1]:
                    s.dot(
                        (u + abs(d), v + d * (1 + 2 * k)),
                        "#ffd479" if k < 0.5 else "#ba9959",
                    )
    elif i == 1:
        for n, dt in enumerate([0.3, 0.51, 0.68]):
            k = (t - dt) / 0.285
            if 0 < k < 1:
                x, y = segment((0.3, 11), (-3 - n, 15), k, -3)
                if k > 0.72:
                    x -= 2 * (k - 0.72)
                    y -= arch(k, 0.72, 1)
                s.path([(x, y), (x + 1, y)], "#672d16")
                s.dot((x, y - 1), "#dfb02a")
    elif i == 4:
        k = (t - 0.26) / 0.665
        if 0 < k < 1:
            x, y = segment((0, 4), (-9, 14), k, 1)
            x += 2 * waves(k, 2)
            p = turn((x + 3, y - 2), (x, y), waves(k, 2))
            s.joint([(x, y), p], "#79452f", "#dbbc87")
            s.dot(p, "#fff2c7")
    elif i == 6:
        if 0.03 < t < 0.71:
            if t < 0.33:
                x, y = segment((-11, 10), (0, 15), ramp(t, 0.03, 0.32), -2)
            elif t < 0.52:
                x, y = beak(2, 4)
            else:
                x, y = segment((2, 4), (3, 2), ramp(t, 0.52, 0.71), -6)
            s.disc((x, y), 1, 1, "#832e22")
            s.dot((x, y - 1), "#efbe3f")
            s.dot((x, y), "#e46528")
        flecks(s, t, [0.71], (4, 2), ["#e6922a", "#f8e76c"], -1, 3, 0.22)
    elif i == 7:
        x = -12 + 41 * ramp(t, 0.03, 0.96)
        y = -1 + waves(t, 3) * 1.85
        if int(27 * t) % 2 or waves(t, 2) > 0.2:
            s.dot((x - 1, y - 1), "#ffe785")
            s.dot((x + 1, y - 1), "#ffd655")
        s.dot((x, y), "#fbffca")
        s.dot((x, y + 1), "#c78421")
    elif i == 8 and t < 0.47:
        if t < 0.23:
            x, y = segment((-12, 15), (0, 15), ramp(t, 0.04, 0.23), 0)
        else:
            x, y = beak(3, 4)
        s.path([(x - 3, y - 2), (x - 2, y), (x + 3, y + 1)], "#6b381d")
        s.path([(x - 2, y - 1), (x, y - 1)], "#d99f55")
        s.dot((x - 3, y - 3), "#a3ae43")
    elif i == 8 and t <= 0.8:
        # Alternating presses tighten the fork over the supporting twig.
        x = 4 + 3 * ramp(t, 0.47, 0.8)
        y = 13 + press
        s.path([(x - 3, y - 2), (x, y), (x + 2, y + 1)], "#512d1e")
        s.path([(x - 3, y - 3), (x, y - 1)], "#eeb568")
        s.dot((x - 4, y - 3), "#b3cb47")


def draw(species, index, t, body):
    stage = Stage()
    if t <= 0 or t >= 1:
        stage.im.paste(body, (8, 8))
    else:
        {"Furrowstalker": stalker, "BrittleHound": hound, "SimaSteward": steward}[
            species
        ](stage, body, index, t)
    return stage.im
