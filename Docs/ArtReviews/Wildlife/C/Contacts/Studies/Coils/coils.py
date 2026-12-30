"""W11 and W12. West-facing contact drawings, 32-pixel sheet coordinates.

The turn is part of a bite. Each resident keeps its own resting orientation
and its native ink table. Only solid body pixels are copied into combat.
"""
from PIL import Image, ImageOps


# Ink coordinates in the unreflected 16 x 24 resident. A separate sampling
# of the east-bank adder preserves the night page's blue scales and warm lip.
_INKS = {
    "grass": dict(b=(13, 14), c=(9, 13), d=(10, 11), e=(12, 13)),
    "bank": dict(k=(9, 6), w=(7, 8), h=(11, 8), o=(10, 13), m=(9, 7),
                 l=(13, 7), g=(12, 7), s=(12, 9), c=(9, 10), r=(6, 11)),
    "stone": dict(k=(6, 7), w=(6, 8), h=(7, 8), c=(8, 8), a=(10, 8),
                  r=(6, 9), t=(8, 9), b=(9, 9), o=(11, 9), f=(0, 11)),
    "bands": dict(k=(8, 8), o=(8, 9), y=(10, 9), r=(11, 9), g=(8, 10),
                  f=(10, 10), b=(7, 11), t=(10, 11), e=(7, 12)),
}
_FORM = {"Viper": "grass", "Viper-Field": "bank", "Viper-Field-Night": "bank",
         "SariSnake": "stone", "SariSnake-Field": "bands"}


def _inks(form, body):
    return {c: body.getpixel((x+8, y+4)) for c, (x, y) in _INKS[form].items()}


def _paint(image, inks, x, y, rows):
    for v, row in enumerate(rows.split("/"), y):
        for u, key in enumerate(row, x):
            if key != ".":
                assert 0 < u < 31 and 0 < v < 31, (u, v, row)
                image.putpixel((u, v), inks[key])


# Profiles hang from the upper jaw. Leave a clear mouth between the tip
# of the fang and the lower lip. The pit stays behind the contact edge.
_GRASS = {
    "catch": ".....ddd/...dddecc/..cccbbcc/.ee..bbc/ee..cbc/e.ddcc",
    "lift": "ddd/decc/.edcb/.bccc/..cdcc/....cc",
    "clamp": ".....ddd/...dddecc/..cccbbcc/.ebbbcbc/ecddcc",
    "clear": "..ddd/ddcecc/ccccc/.ebbc/.ddc",
    "shut": ".ddd/ccddd/ceccc/bcccc",
    "front": ".ddd/ddccc/ecbce/.ccc",
    "rise": ".ccc/cdddc/e.cecb/.e.bcc/..ddcb/...cc",
    "fall": "....dd/..dcecc/.dcccb/cc.b.c/e..dc/..dc",
}
_BANK = {
    "catch": ".......kkk/.....kkmmlg/....kglkhgg/..khhwkggs/.ww...krc/ww....krc/w....kchh/..khhck/...kkk",
    "lift": ".kkk/khmlkk/kwhgmlk/.wkrkhgk/..khrggsk/..khccgrk/...khcglk/....kkk",
    "clamp": ".......kkk/.....kkmmlg/....kglkhgg/..khhwkggs/.wwkkrrsc/wkhhhhck/...kkkk",
    "clear": "...kkkkk/.kkmmglk/kgllkhggk/khhkkgssk/.kwkrcck/..khcck/...kkk",
    "shut": "...kkkkk/.kkmmmglk/kwglkhggk/khhkggslk/.kkccslk",
    "front": "..kkkkk/.klmmmlk/kghkgkhgk/ksggwggsk/.kchhhck/..kkkkk",
    "rise": ".kkk/kmglkk/khhgmlk/kwkghggk/.wkrggslk/...krcslk/..khhcck/...kkk",
    "fall": ".....kkk/...kkmmlk/..klkhggk/.khhkgslk/khwkrgck/kw.krcsk/...khck/..khhk/...kk",
}
_STONE = {
    "catch": ".......kkkk/.....kkwhcca/....kakrktbc/...kckhrktcc/..kohkbbcoa/.ww...ktcb/ww....ktck/w....khck/..kwhhhk/...kkkk",
    "lift": ".kkkk/khhcckk/kwcwhcak/.wkhrktaak/..khrkbck/..kttbcoak/..khhbock/...kwhck/....kkk",
    "clamp": ".......kkkk/.....kkwhcca/....kakrktbc/...kckhrktcc/..kohkbbcoa/.wwkttttcb/wkwwhhck/..kkkkk",
    "clear": "....kkkkk/..kkwhccak/.kakrktbck/kckhrktcck/kohkbbcoak/.kwkttck/..kwhhk/...kkk",
    "shut": ".....kkkkk/...kkwhcc/..kakrktb/.kckhrktcck/kohkbbcoak/.kwwhhckk/..kkkkk",
    "front": "...kkkkk/.kkwhccaakk/kacbkakbcak/khrkccckrhk/.krbakatrk/..khkbkhk/...khhhk/....kkk",
    "rise": ".kkkk/khhcckk/kowhhcak/kwkkrktaak/.w.khrkbck/..kttbcoak/..khhbbak/...kwhck/....kkk",
    "fall": "......kkkk/....kkwhcck/...kakrktbk/..kckhrktck/.kchkbboak/kohkwktck/kwk..khck/.w..kwhk/...khhk/....kk",
}
_BANDS = {
    "catch": ".......kkk/.....kkryoo/....kofrgrr/..kfffkbob/.ff...ktro/ff....kbok/f....kffk/..kfffgk/...kkk",
    "lift": ".kkk/kgorkk/kforoyk/.fkftyrk/..kttorok/..kffobk/...kffgk/....kkk",
    "clamp": ".......kkk/.....kkryoo/....kofrgrr/..kfffkbob/.ffktttrok/fkfffgok/..kkkkk",
    "clear": "...kkkk/.kkryook/kofrgrrk/kffktbok/.kfktrok/..kffgk/...kkk",
    "shut": "..kkkk/.kryook/kkofrgrk/ktttbobk/.kfffrek/...kkggk",
    "front": "..kkkk/.kyooork/kftggtfk/kttgottk/.kofbok/..kggk",
    "rise": ".kkk/kogrkk/kforeok/kfkofyrk/.fktborok/..kttbbk/..kfffgk/...kkk",
    "fall": ".....kkk/...kkryok/..kofrgrk/.kffktbok/kffktrok/kf..kbok/....kfk/..kffgk/...kkk",
}
_HEAD = {"grass": _GRASS, "bank": _BANK, "stone": _STONE, "bands": _BANDS}


def _support(form, body):
    if form in ("grass", "bands"):
        body = ImageOps.mirror(body)
    image = Image.new("RGBA", body.size)
    # Rebuild from the opaque layers. Embedded dawn and dusk shadows
    # belong to the field sprite and would otherwise travel with a strike.
    top = {"grass": 21, "bank": 18, "stone": 22, "bands": 21}[form]
    for y in range(top, 27):
        for x in range(8, 24):
            if form == "bank" and y < 20 and x >= 18:
                continue
            c = body.getpixel((x, y))
            if c[3] == 255:
                image.putpixel((x, y), c)
    return image


# Each path is drawn from the jaw hinge into the supporting loop. The
# underside faces the inside of the bent neck, then turns under the jaw.
def _spine(points):
    line = []
    for (x, y), (u, v) in zip(points, points[1:]):
        steps = max(abs(u-x), abs(v-y))
        for j in range(steps):
            line.append((x+round((u-x)*j/steps), y+round((v-y)*j/steps)))
    line.append(points[-1])
    return line


def _throat(image, inks, form, points):
    line = _spine(points)
    if form == "grass":
        for x, y in line:
            _paint(image, inks, x, y, "c/b")
        for (x, y), (u, v) in zip(line, line[1:]):
            if y != v:
                _paint(image, inks, x+1, y, "c/c")
            if u < x:
                _paint(image, inks, u, y, "c")
            if u > x and v > y:
                _paint(image, inks, x, y+1, "c")
        for x, y in line:
            _paint(image, inks, x, y, "d")
        return
    ground = {}
    for i, (x, y) in enumerate(line):
        for dx in range(-2, 3):
            for dy in range(-2, 3):
                if abs(dx) + abs(dy) <= 2:
                    u, v = x+dx, y+dy
                    d = dx*dx + dy*dy
                    if (u, v) not in ground or d < ground[u, v][0]:
                        ground[u, v] = (d, i)
    for (x, y), (_, i) in ground.items():
        if any(p not in ground for p in ((x-1, y), (x+1, y), (x, y-1), (x, y+1))):
            c = "k"
        else:
            p, q = line[max(i-1, 0)], line[min(i+1, len(line)-1)]
            dx, dy = q[0]-p[0], q[1]-p[1]
            depth = (y-line[i][1])*dx - (x-line[i][0])*dy
            if form == "bank":
                c = ("mmllgg"[i % 6] if depth < 0 else
                     "gggggg"[i % 6] if depth == 0 else "hhhcoo"[i % 6])
            elif form == "stone":
                c = ("cccaaa"[i % 6] if depth < 0 else
                     "bbbtbb"[i % 6] if depth == 0 else "hhhooc"[i % 6])
            else:
                c = ("oorrrr"[i % 6] if depth < 0 else
                     "rrroob"[i % 6] if depth == 0 else "ffggff"[i % 6])
        _paint(image, inks, x, y, c)


# (jaw, leftmost point, jaw line, upper neck bend, lower neck bend).
# The contact beat is immediate. On a miss both fangs fold clear of the
# neighboring cell. The front view bridges a bite opposite the rest pose.
_VIPER = (
    # A fast hook peels away high. The loose S reforms over the belly.
    (("catch", 3, 16, (14, 13), (19, 15)),
     ("clamp", 3, 17, (14, 14), (19, 16)),
     ("clear", 9, 13, (17, 11), (20, 13)),
     ("shut", 12, 11, (19, 12), (18, 16)),
     ("catch", 9, 14, (17, 12), (20, 15)),
     ("clamp", 10, 14, (17, 12), (19, 15)),
     ("clear", 11, 12, (18, 11), (19, 14))),
    # A low cast scrapes past the leading loop. The next fold rolls back.
    (("fall", 3, 18, (14, 15), (19, 17)),
     ("clamp", 3, 18, (14, 16), (19, 18)),
     ("clear", 9, 17, (17, 15), (20, 17)),
     ("shut", 10, 15, (18, 14), (19, 17)),
     ("fall", 9, 17, (16, 14), (19, 16)),
     ("clamp", 10, 17, (17, 15), (19, 16)),
     ("clear", 11, 15, (18, 14), (20, 16))),
    # A straight thrust buckles behind the crown and winds down.
    (("rise", 3, 15, (13, 16), (18, 16)),
     ("clamp", 3, 16, (14, 15), (19, 15)),
     ("clear", 9, 16, (17, 16), (20, 14)),
     ("shut", 13, 16, (19, 15), (20, 17)),
     ("rise", 9, 15, (17, 16), (19, 17)),
     ("clamp", 9, 14, (17, 14), (20, 15)),
     ("clear", 12, 15, (18, 15), (20, 16))),
)
_SARI = (
    # In a horizontal clamp, the jaw comes up to the cap. The head settles
    # a pixel lower as the near coil takes the load again.
    (("catch", 3, 16, (15, 14), (19, 15)),
     ("clamp", 3, 17, (15, 15), (19, 16)),
     ("clear", 9, 16, (20, 15), (21, 17)),
     ("shut", 10, 17, (19, 15), (20, 18)),
     ("catch", 9, 15, (20, 14), (21, 17)),
     ("clamp", 10, 16, (20, 15), (21, 17)),
     ("clear", 10, 17, (21, 15), (21, 18))),
    # The rear arch rolls a low, pitched bite down into the litter.
    (("fall", 3, 18, (15, 12), (19, 13)),
     ("clamp", 3, 19, (16, 14), (20, 15)),
     ("clear", 8, 19, (20, 13), (21, 15)),
     ("shut", 11, 17, (21, 13), (21, 16)),
     ("fall", 9, 19, (20, 13), (21, 16)),
     ("clamp", 9, 19, (20, 15), (21, 16)),
     ("clear", 10, 18, (20, 15), (21, 17))),
    # The jaw rises from a low shelf and hooks back over the shoulder.
    (("rise", 3, 15, (13, 18), (17, 18)),
     ("clamp", 3, 16, (14, 17), (18, 18)),
     ("clear", 9, 12, (19, 13), (20, 17)),
     ("shut", 11, 13, (21, 14), (20, 18)),
     ("rise", 9, 16, (18, 19), (19, 19)),
     ("clamp", 9, 15, (19, 17), (20, 19)),
     ("clear", 10, 13, (20, 15), (20, 18))),
)

# The tapered outside corner clears the occupied cell on each side. For a
# diagonal, plant the rear loop four rows opposite the contact offset so
# the lip can reach the boot or hood while the belly stays on the bank.
_UP = {
    "grass": "..e/.ecdd/.cdcec/..dccb/...ccc",
    "bank": "..ww/.hw..k/khgrkhk/kmlkrchk/klkhggck/.kmglgk/..kkgk",
    "stone": "..ww/.hw...k/koc..khk/kchkkwhk/khrktbck/khrkcoak/.kwccack/..khbak",
    "bands": "..ff/.of..k/kofrkfk/kgrkofbk/kyftborok/.kroobok/..krrgk",
}
_DOWN = {
    "grass": "..ddd/.cdcdc/.ceccc/cdc.bc/.ed..c/..eec",
    "bank": "...kkkk/..kmmlgk/.klkhgsk/khhhgcck/kwkrrchk/.w..krhk/..w.khk/...w",
    "stone": "....kkkk/...kwhcck/..kchrkack/.kckhrkbck/kohkbktock/kwkk.ktck/.w..kwhk/..w..kk/...w",
    "bands": "...kkkk/..kryook/.kofrgrk/kffktbok/kftttrok/.f..krok/..f.kfk/...f",
}
_NORTHWEST = {
    "grass": "ee/e..c/.d.cc/..dcc/..ceddc/...cccc/....cccc/.....ccc",
    "bank": "ww/w..k/.h.khk/..hkrk/..khglgkk/...kmkhglk/....kmlggsk/.....kggcck/......kkk",
    "stone": "ww/w..k/.h.kw/..hktk/..koctckkk/...khrkbcck/....krkbcoak/.....kwccaak/......kkhhk/........kk",
    "bands": "ff/f..k/.g.kfk/..gktk/..koftgkk/...korfyok/....krrrok/.....kobfgk/......kkk",
}
_SOUTHWEST = {
    "grass": "......cc/....ccedc/..ddcccc/.ccbbcc/..e..c/.e..dc/e..cc/e",
    "bank": ".......kkk/....kkkmlgk/..kkgkhglk/.khhwkggk/kwkkrrck/w...khck/w..khhk/..khhk/..kk",
    "stone": ".......kkk/....kkwhcck/...kakrktbk/..kchrbock/..kohkbck/.wkkktck/w..kwhk/w..khk/...kk",
    "bands": ".......kkk/....kkryook/...kofrgrk/..kffktobk/..kfftrok/.f..kbok/f..kffk/f..kgk/...kk",
}
_ROOT = {"grass": (15, 21), "bank": (20, 21), "stone": (19, 22), "bands": (16, 22)}
# Upper-left origins of the closed profiles one beat before the rest frame.
_GATHER = {"grass": (10, 14), "bank": (13, 11), "stone": (9, 12), "bands": (10, 13)}
# Horizontal jaw line and base of the skull in each of the four drawings.
_Y = {"grass": 2, "bank": 3, "stone": 4, "bands": 3}
_X = {"grass": 5, "bank": 7, "stone": 9, "bands": 7}


def _draw(form, base, inks, pose, miss=False):
    action, x, jaw, first, last = pose
    image = base.copy()
    if miss:
        # Draw in the lowest turn one row behind a failed catch. Keep the
        # open tips off the adjacent miss stripe and the hood's outline.
        x = max(10, x)
        image.paste(base.crop((0, 24, 32, 28)), (0, 23))
    y = jaw - _Y[form]
    neck_x = x + _X[form]
    neck_y = jaw - int(action in ("catch", "clamp"))
    rows = _HEAD[form][action]
    if action in ("catch", "clamp"):
        neck_x += 1
    if action in ("rise", "lift"):
        neck_y += 2
    if action == "fall":
        neck_y -= 2
    if action == "front":
        neck_x -= 3
        neck_y += 2
    points = ((neck_x, neck_y), first, last, _ROOT[form])
    _throat(image, inks, form, points)
    # A dark rim along the outside of the skull stops where the plates
    # meet the upper neck. Otherwise a line of ink splits head from body.
    for v, row in enumerate(rows.split("/"), y):
        for u, c in enumerate(row, x):
            if c == "k" and u >= neck_x-1 and image.getpixel((u, v))[3]:
                continue
            if c != ".":
                _paint(image, inks, u, v, c)
    return image


def _turn(form, base, inks, front):
    x, y = _GATHER[form]
    if front:
        x = {"grass": 13, "bank": 12, "stone": 10, "bands": 12}[form]
    bends = {"grass": ((16, 17), (14, 19)), "bank": ((20, 15), (21, 18)),
             "stone": ((21, 16), (18, 19)), "bands": ((18, 17), (16, 19))}
    return _draw(form, base, inks, ("front" if front else "shut", x, y+_Y[form], *bends[form]))


def _vertical(form, base, inks, low, diagonal):
    image = Image.new("RGBA", (32, 32))
    shift = 4 if diagonal else 3
    if low:
        shift = -shift
    image.paste(base, (0, shift))
    rx, ry = _ROOT[form]
    heavy = form in ("stone", "bands")
    if diagonal:
        if low:
            rows = _SOUTHWEST[form]
            x, y = 1, 22
            path = (((10, 23), (12, 21), (14, 17), (17, 15), (20, 15))
                    if heavy else ((10, 22), (12, 20), (13, 17), (16, 15), (19, 14), (21, 16)))
        else:
            rows = _NORTHWEST[form]
            x, y = 2, 3
            path = (((10, 10), (14, 12), (18, 13), (21, 16), (21, 20))
                    if heavy else ((10, 10), (14, 11), (18, 13), (19, 15), (18, 19), (16, 22)))
    else:
        if low:
            rows = _DOWN[form]
            x, y = 10, 29-len(rows.split("/"))
            path = (((14, y+1), (12, 16), (13, 13), (17, 12), (20, 14))
                    if heavy else ((14, y+1), (12, 15), (13, 12), (17, 10), (20, 12), (21, 16)))
        else:
            rows = _UP[form]
            x, y = 10, 3
            start = (14, y+len(rows.split("/"))-2)
            path = ((start, (18, 12), (20, 15), (20, 18), (18, 21))
                    if heavy else (start, (18, 12), (19, 15), (17, 18), (16, 20)))
    _throat(image, inks, form, (*path, (rx, ry+shift)))
    _paint(image, inks, x, y, rows)
    return image


# Short vertical attacks keep the fang in the occupied cell. The passing
# hood and the stripe of a miss both need two more pixels of separation.
_HIGH_MISS = {
    "grass": ("e...d/ed..c/cd.cc/cedcc/.ccc/..cc",
              ".dd/cdddc/ceccc/.cccb/..cc"),
    "bank": ("ww...k/.wh..hk/.khgkrhk/kglkhrck/kmhkgggk/.kmlglk/..kggck/...kkk",
             ".kkk/khmlkk/kwhgmlk/.wkrkhgk/..khrggsk/..khccglk/...kkk"),
    "stone": ("ww....k/kwh..khk/.khckkwk/kchktthk/khrkbock/khrkcoak/.kwccaak/..khbck/...kkk",
              ".kkkk/khhcckk/kowhhcak/.wkhrktaak/..khrkbck/..kttbcoak/..khhbock/...khhck/....kkk"),
    "bands": ("ff...k/.fo..fk/.koykrfk/kgrktobk/kyfkborok/.korrok/..kgfgk/...kkk",
              ".kkk/kgorkk/kforoyk/.fkftyrk/..kttorok/..kffobk/...kkk"),
}


def _short_high(form, base, inks, closed):
    image = base.copy()
    image.paste(base.crop((0, 24, 32, 28)), (0, 23))
    heavy = form in ("stone", "bands")
    if closed:
        x, y = (11, 8) if heavy else (11, 7)
        path = ((17, 14), (20, 16), (19, 19)) if heavy else ((15, 12), (19, 14), (18, 17))
    else:
        x, y = (10, 6) if heavy else (10, 5)
        path = ((15, 12), (19, 14), (21, 17)) if heavy else ((14, 10), (17, 13), (18, 16))
    _throat(image, inks, form, (*path, _ROOT[form]))
    _paint(image, inks, x, y, _HIGH_MISS[form][closed])
    return image


# The mouth passes in front of the left-hand loop. Compress the near roll
# to the right to show clear ground under the lower tooth. Keep the dull
# taper separate from the eye, especially in the bright banded variant.
_SHORT_COIL = {
    "grass": (16, 20, "..cccc/....ccc/.cc..cc/.cc..dc/.cb..bb/..cccc"),
    "bank": (17, 20, "..kgmk/.khggsk/.kgssgk/.kslgkm/kglggsk/.kkkkk"),
    "stone": (16, 21, "..kcack/..kaaabk/..ktbcbk/.kohcabk/kkkkkkk"),
    "bands": (17, 20, "..krrk/.kogrok/.kfgrrk/krgforr/kbrrrek/.kkkkk"),
}
# Open miss, folded miss, pull straight back, pull back from the corner.
_SHORT_HEAD = {
    "grass": ("..ddd/.cccdc/.ceccc/cdbbc/ed..c/e...c",
              "...dd/.dcecc/cccbb/ed.cc/.ccc",
              "...dd/.dcdec/.ccccb/ccbbc/.e.dc/..ec",
              "....dd/..ddcce/.cccbb/cc..c/e.ddc"),
    "bank": ("...kkkk/..kmmlgk/.klkhgsk/khhhgcck/kwkrrchk/.w..krhk/..w..khk/......k",
             "...kkkk/..kmmlgk/.klkhgsk/khhhggck/.kwkrchk/..khhck/...kkk",
             "...kkkk/..kmmlgk/.klkhggk/kwhhkgck/.kwkrchk/..wkhhk/...kkk",
             ".....kkk/...kkmlgk/..klkhggk/.khhgslk/khwkrgck/kw.krcsk/...khhk/....kk"),
    "stone": ("....kkkk/...kwhcck/..kchrkck/.kckhrkbk/kohkbbock/kwk..ktk/.w..kwhk/....kh",
              "....kkkk/...kwhcck/..kchrkck/.kckhrkbk/kohkbtock/.kwkttck/..kwhhk/...kkk",
              "....kkkk/...kwhcck/..kchrkck/.kckhrkbk/kohkbcoak/.kwkktck/..wkhhk/...kkk",
              "......kkkk/....kkwhcck/...kakrktbk/..kckhrktck/.kchkbboak/kohkwktck/kw..khck/...kwhk/....kk"),
    "bands": ("...kkkk/..kryook/.kofrgrk/kffktbok/kftttrok/.f..krok/..f..kfk/......k",
              "...kkkk/..kryook/.kofrgrk/kffktbok/.kfktrok/..kffok/...kkk",
              "...kkkk/..kryook/.kofrgrk/kffktbok/.kfktrok/..fkffk/...kkk",
              ".....kkk/...kkryok/..kofrgrk/.kffktbok/kffktrok/kf..kbok/...kffk/....kk"),
}


def _short_low(form, inks, pose):
    image = Image.new("RGBA", (32, 32))
    heavy = form in ("stone", "bands")
    rows = _SHORT_HEAD[form][pose]
    x = (9, 10, 9, 9)[pose]
    y = (25, 22, 25, 24)[pose] - len(rows.split("/"))
    start = (x + (5 if pose == 3 else 4), y+1)
    end = (20, 21)
    if heavy:
        paths = (
            ((12, 15), (14, 12), (18, 12), (21, 15), (21, 18)),
            ((14, 13), (18, 12), (21, 15), (21, 18)),
            ((12, 16), (13, 13), (18, 12), (21, 15), (21, 18)),
            ((15, 14), (18, 13), (21, 15), (21, 17)),
        )
    else:
        paths = (
            ((12, 15), (13, 12), (17, 10), (20, 11), (21, 14), (21, 18)),
            ((14, 12), (18, 10), (21, 13), (21, 17)),
            ((12, 15), (13, 12), (17, 10), (20, 11), (21, 16)),
            ((15, 14), (17, 12), (20, 12), (21, 14), (21, 17)),
        )
    _throat(image, inks, form, (start, *paths[pose], end))
    _paint(image, inks, *_SHORT_COIL[form])
    _paint(image, inks, x, y, rows)
    return image


def frames(name, body, take=0):
    """Supply the centered resident at (8, 4). The renderer mirrors only the bite.

    Cels 0–4 strike level. Short bites use 5, 6 and 13 before returning.
    Cels 7–11 cover high, low, high withdrawal and both diagonal reaches.
    Use 12 on a turn across the body. Cels 14–17 miss high and low. Cels
    18–19 pull clear of a landing below and on the lower diagonal.
    """
    assert body.size == (32, 32) and body.mode == "RGBA"
    form = _FORM[name]
    inks = _inks(form, body)
    base = _support(form, body)
    poses = (_VIPER if name.startswith("Viper") else _SARI)[take]
    line = [_draw(form, base, inks, pose, i >= 4) for i, pose in enumerate(poses)]
    # An eastward bite may have to stop one pixel earlier at the pack.
    # Roll only the far tip under so the other side stays in this cell.
    if form in ("bank", "bands"):
        for bite in line[:2]:
            for y in (23, 24):
                bite.putpixel((23, y), (0, 0, 0, 0))
            if form == "bank":
                _paint(bite, inks, 22, 23, "m/g")
            else:
                _paint(bite, inks, 22, 23, "k/k")
    high = _draw(form, base, inks, ("lift", 9, 9, (18, 12), (20, 16)))
    return [
        *line[:4], _turn(form, base, inks, False), *line[4:6],
        _vertical(form, base, inks, False, False),
        _vertical(form, base, inks, True, False), high,
        _vertical(form, base, inks, False, True),
        _vertical(form, base, inks, True, True),
        _turn(form, base, inks, True), line[6],
        _short_high(form, base, inks, False), _short_high(form, base, inks, True),
        *[_short_low(form, inks, i) for i in range(4)],
    ]
