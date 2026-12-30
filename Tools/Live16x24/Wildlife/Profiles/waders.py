"""Natural strikes by the Magpie and Reedfrog. All coordinates are native pixels.

Draw to the left. The 16×24 resident is centered at (8,4) on each 32×32
cell. Read the ink from that very body, including the night animal.
"""
from PIL import Image, ImageOps


def _paint(ink, *parts):
    cel = Image.new("RGBA", (32, 32))
    for x, y, rows in parts:
        for v, row in enumerate(rows.split("/"), y):
            for u, c in enumerate(row, x):
                if c != ".":
                    assert 0 < u < 31 and 0 < v < 31, (u, v, row)
                    cel.putpixel((u, v), ink[c])
    return cel


def _palette(body, sources):
    colors = {key: body.getpixel((x+8, y+4)) for key, (x, y) in sources.items()}
    assert all(c[3] == 255 for c in colors.values()), colors
    return colors


# W14. Pin the near and far toe roots at (12,25) and (17,25), the same
# joints as the reflected standing bird. Only the flutter leaves the ground.
_PIED = {
    "k": (0, 7), "b": (7, 18), "g": (3, 10), "l": (2, 8),
    "t": (8, 12), "h": (6, 19), "w": (6, 12), "@": (11, 7),
}
_TOES = {
    "lean": (10, 20, ".hk..hk/.hk..hhk/.hhk..hk/..hk...hk/..hk...hk/thk..thk/k.kk.k.kk"),
    "stand": (10, 20, "..hk..hk/..hk..hk/..hk...hk/..hk...hk/..hk...hk/thk..thk/k.kk.k.kk"),
    "hop": (11, 18, ".khk...khk/..hk...khk/..hhk...khk/..khk....khht/.thk......kkk/.kk"),
    "back": (10, 20, ".hk..khk/.hk...khk/.hk....khht/..hk....kkk/..hk/thk/k.kk"),
    "kneel": (10, 21, ".hk..hk/.hk..hhk/.hhk..hhk/..hk...hk/thk..thk/k.kk.k.kk"),
    "rise": (11, 16, "..hk..hk/..hk..hhk/..hk...hk/.thk...hk/.kkk...thk/.......kkk"),
    "curl": (17, 17, "...hk/...hk/...hk/....hk/....hk/...thk/...k.kk"),
    "tuck": (15, 18, ".hk..hk/.hk..hk/..hk..hk/..khk.hk/...hk.thk/..kkk.kk"),
    "dive": (15, 19, "..hk.hk/..hk.hhk/..hk..hk/..hk..hk/..hk..hk/..hk..hk/.thk.thk/.k.kkk.k"),
}

# The train is two separated black and jade quills. The gap between them
# survives both the deep dip and the flatter return past the shoulder.
_TRAIN = {
    "flag": (16, 4, "...k/..lk/..lk/..gk/..gk...k/.gkk..lk/.gk..lkk/.gk..gk/.gk.gkk/.gk.gk/"
                    "gkkgkk/gkggk/gggkk/ggkk/gkk"),
    "bow": (16, 5, "..k/.lk/.lk/.gk/.gk...k/.gk..lk/.gk..lk/.gk.gkk/.gk.gk/.gkgkk/"
                   ".gkgk/.ggkk/.ggk/.kk"),
    "raise": (17, 6, "...k/..lk/..lk/..gk/.gkk..k/.gk..lk/.gk.lkk/.gk.gk/gkkgkk/gkggk/gggkk/ggkk/gkk"),
    "fold": (17, 8, "....k/...lk/...lk/..gkk/..gk..k/..gk.lk/.gk.lkk/.gk.gk/gkkgkk/ggggk/ggkk/gkk"),
    "fall": (16, 9, ".......k/......lk/.....lkk/....gkk/...gkk/..gkk..k/.ggk.llk/.gk.ggkk/ggggkk/ggkk"),
    "low": (16, 11, "......k/.....lk/....lkk/...ggk/..ggk..k/.ggk.llk/.ggkggk/.kgggk/..kkk"),
    "clear": (16, 11, "......k/.....lk/....lkk/...ggk/..ggk.k/.ggk.lk/.ggkggk/.kgggk/..kkk"),
    "skate": (15, 8, "......k/.....lk/....lkk/...ggk/..ggk..k/.ggk.llk/.ggkggk/.kgggk/..kkk"),
    # Drop the two quills clear of the other sole during the upward peck.
    "bank": (16, 10, ".....k/....lk/...lkk/..ggk..k/.ggk..lk/.kgg.llk/..kggkk/...kkk"),
    "point": (16, 6, "...k/..lk/..lk/..gk/.gkk..k/.gk..lk/.gk.lkk/.gk.gk/gkkgkk/gkggk/gggkk/ggkk/gkk"),
    "turn": (13, 5, "...k/..lk/..lk..k/..gk.lk/..gk.lk/..gkgkk/.kgkgk/.kgkgk/.kggk/.kggk/.kggk"),
}
_KEEL = {
    "reach": (9, 14, "...kkkkk/..kkbbggk/.kkkbbgggk/kkkbkkggggk/kbwwtkkgggk/ktwwwwkkgk/"
                     ".kwwwwwkk/.kkttwwk/..kkttk/....kk"),
    "push": (9, 15, "..kkkkkk/.kkbbgggk/kkbkkggggk/kbtwkkgggk/ktwwwkkggk/kwwwwwkkk/"
                    ".kttwwwk/..kkkkk/...kk"),
    "lift": (10, 13, "...kkkkk/..kkbbggk/.kkkkbgggk/kkkbkkggggk/kkwwtkkgggk/ktwwwwkkgk/"
                     "kwwwwwtkk/.ktwwwkk/..kttkk/...kkk"),
    "set": (10, 14, "...kkkk/..kkbbkk/.kkkbbggk/kkkkbggggk/ktwwkbgggk/kwwwwkbggk/"
                    "ktwwwwkbk/.kttwwwkk/..kkttbk/....kkk"),
    "hop": (8, 11, "...kkkkk/..kkbbggk/.kkkbbgggk/kkkkbgggggk/kbtwwkkggggk/ktwwwwkkggk/"
                   ".ktwwwwkkk/..ktttwwk/...kkkkk"),
    "dip": (9, 16, "...kkkk/..kkbbggk/.kkkbggggk/kkwwkkgggk/ktwwwkkggk/kwwwwwkkk/"
                   ".ktwwwtk/..kkttk/....kk"),
    "rise": (11, 9, "...kkkk/..kkbbkk/.kkkbbggk/.kkkbgggk/kkwwkbgggk/ktwwwkgggk/"
                    "ktwwwtkgk/.ktwwwkk/..kttkk/...kkk"),
    "headlong": (12, 13, "...kkkk/..kkbbkk/.kkbbgggk/kkbkkggggk/kwwtkggggk/"
                       "ktwwwkgggk/kwwwwtkgkk/.ktwwwkkk/.ktttkk/..kkkk"),
    "turn": (10, 13, "...kkkkk/..kkbbbbbkk/.kkkbbbbbkk/kggkkkkkkggk/kggktwwtkggk/kggkwwwwkggk/"
                     "kgkwwwwwwkgk/kkktwwwwtkkk/.k.kttttk.k/.k..kkkk..k"),
}
_MANTLE = {
    "edge": (13, 12, ".kkk/kwwwkk/ktwwwgkk/.ktggglk/..kggglk/...kkggk/.....kkk"),
    "sweep": (13, 14, ".kkk/kwwwkk/ktwwggkk/.ktgggglk/..kkggglk/....kkkk"),
    "close": (13, 14, ".kkk/kwwwk/ktwwkk/.ktgglk/..kggglk/...kgglk/....kggk/.....kgk/......k"),
    "flare": (12, 5, ".....k..k/....klk.lk/..k.klkglk/..klkggggk/.klgglgkkk/.kgggggkgk/"
                     "klggggkgk/kkwggggkk/kwwwtkkk/ktwwwk/.kttk/..kk"),
    "brake": (13, 9, ".......k/....k.klk/...klkglk/..klggggk/.klgglgk/kwwwggkk/kwwwtkk/.kttkk/..kk"),
    "low": (13, 15, ".kkk/kwwwk/ktwwwkk/.ktggggk/..kggglk/...kkgglk/.....kkkk"),
    "fold": (14, 11, "..kkk/.kwwk/kwwwk/kttggk/.klggk/..kglk/..kgglk/...kkgk/.....kk"),
    "turn": (10, 13, "....k..k/..kkwkkwkk/.kwwt..twwk/kgttk..kttgk/klgk....kglk/kgk......kgk"),
}
# Each origin is the first column of horn. Keep a light edge on the last
# visible pixel against the traveler's coat, including from the far side.
_SKULL = {
    "jab": ".......kkk/......kbbbk/....kkk@bkbk/..khhwkbbbbk/hhhwwhkkbbk/..kkkkkkkk/.......kk",
    "nip": ".......kkk/......kbbbk/....kkk@kbk/..khhwkbbbk/hhhwhtkkbkk/..kkkkkkk/.......k",
    "chop": ".......kkkk/......kbbbbk/.....kk@kbkk/....khwkbbk/...khwhkkk/..khhhkk/.khhkk/hhk",
    "clamp": "......kkkk/.....kbbbbk/....kk@kbkk/...khwkbbkk/..khwhkkkk/.khhkk/hhk/k",
    "scoop": "hhkk...kkk/.thhwkkbbbk/..khhwk@bkbbk/...kkkkbbbbk/.....kkkbbk/.......kkk",
    "hook": "hhkk..kkk/.hhwwkbbbk/..khtk@bkk/...kkkbbbk/.....kkbk/......kkk",
    "check": "....kkk/...kbbbk/.kkk@bkbk/hhwkbbbbk/.kkkkkbk/....kkkk",
    "empty": "....kkk/...kbbbk/.kkk@bkbk/hhwkbbbbk/__kkkbk/.hhkkk/__.kk",
    "pull": ".....kkk/....kbbbk/...kk@bkbk/.hhwkbbbbk/htkkkkbbk/.....kkk",
    "tilt": "...kkk/..kbbbk/..k@bkbk/.khkbbbk/.whkkbk/htk_kk/k___",
    "lift": "hhk/.thhkkk/..kkkbbk/...k@bkbk/...kbbbk/....kkk",
    "up": "h/wh/khhk/.khkkkk/.kkkbbbk/..k@kbkk/..kbbbbk/...kkbbk/....kkkk/.....kk",
    # Only the north hit turns inward. Cut a notch above the shoulder
    # so the bill reads through the boot. The short miss still uses "up".
    "inward": ".......h/......hh/......h/.....hh/....hhk/...hhwk/..khww/..hwk___/.kkkk__/.k@bbk/.kbbbk/..kkbk",
    "unwind": ".h/.hh/.hhk/.khwk/.kkwk/.k@kkk/.kbbbk/..kbbk/...kk",
    "climb": "hk/.whk/..hhk/..kkwhkk/....khwkkk/.....khkbbbk/......kk@bkbk/......kbbbbk/.......kkkk",
    "center": "....kkkk/...kbbbbk/..k@bkbkk/..kbbbbkk/..kkhwkk/...khwk/...khwk/....khk/....kh/.....h",
    "dive": ".......kkk/......kbbbk/.....k@bkbk/....khkbbbk/...khwkkkk/..khhkkk/.khhk/hhk/h",
    "stoop": "....kkk/...kbbbk/..k@bkbkk/.kkbbbbk/.khkkbk/.whkk/.hk__/.hk__/hk",
    "swoop": "......kkk/.....kbbbk/....k@bkbk/...khkbbbk/..khhkkbk/.kwhkkk/hhk__/k___",
    "turn": ".kkkk/kbbbbk/k@kk@k/kbhwbk/kkhtkk/.khkk/..k",
}


def _bird(ink, skull, x, y, body, feather, train, feet):
    return _paint(ink, _TOES[feet], _TRAIN[train], _KEEL[body],
                  _MANTLE[feather], (x, y, _SKULL[skull]))


def _short(cel, left=10):
    # Register the checked blow inside the miss mark. Leave a one-pixel
    # step into the grounded recovery without moving the contact drawings.
    x, y, right, bottom = cel.getbbox()
    dx, dy = max(0, left-x), min(0, 26-bottom)
    assert right+dx < 32 and y+dy > 0
    out = Image.new("RGBA", cel.size)
    out.paste(cel, (dx, dy))
    return out


def _magpie(rest, take):
    ink = _palette(rest, _PIED)
    ink["_"] = (0, 0, 0, 0)
    # A planted dart, a wing-braked descending peck and a low scoop.
    hit = (
        (("jab", 3, 13, "reach", "edge", "flag", "lean"),
         ("nip", 3, 14, "push", "sweep", "bow", "lean"),
         ("pull", 8, 10, "set", "sweep", "raise", "stand"),
         ("lift", 10, 9, "set", "close", "fall", "stand")),
        (("chop", 3, 11, "hop", "flare", "skate", "hop"),
         ("clamp", 3, 13, "reach", "brake", "low", "back"),
         ("tilt", 8, 14, "push", "edge", "fold", "kneel"),
         ("check", 9, 11, "set", "sweep", "raise", "stand")),
        (("scoop", 3, 16, "dip", "low", "fall", "kneel"),
         ("hook", 3, 15, "push", "edge", "raise", "lean"),
         ("lift", 8, 10, "lift", "brake", "bow", "stand"),
         ("tilt", 9, 9, "set", "close", "fall", "stand")),
    )[take]
    miss = (
        (("empty", 10, 11, "set", "edge", "raise", "lean"),
         ("tilt", 10, 13, "set", "close", "raise", "lean"),
         ("check", 10, 11, "set", "sweep", "fold", "stand")),
        (("tilt", 10, 11, "lift", "flare", "low", "hop"),
         ("tilt", 10, 15, "lift", "brake", "fold", "back"),
         ("check", 10, 14, "set", "edge", "raise", "kneel")),
        (("lift", 10, 16, "set", "low", "fold", "kneel"),
         ("empty", 9, 11, "lift", "edge", "bow", "stand"),
         ("lift", 10, 8, "set", "sweep", "fold", "stand")),
    )[take]
    steep = (
        ("inward", 8, 2, "rise", "fold", "bank", "rise"),
        ("center", 10, 20, "headlong", "edge", "point", "tuck"),
        ("unwind", 9, 8, "lift", "sweep", "clear", "stand"),
        ("climb", 4, 3, "rise", "fold", "skate", "rise"),
        ("dive", 4, 21, "headlong", "edge", "flag", "tuck"),
        ("turn", 13, 9, "turn", "turn", "turn", "stand"),
    )
    # The miss stays on the appropriate axis. The shorter return out of a
    # successful plunge starts at the final angle of the mandible.
    checked = (
        ("up", 11, 6, "lift", "sweep", "low", "stand"),
        ("lift", 10, 9, "lift", "edge", "fall", "stand"),
        ("stoop", 10, 17, "headlong", "edge", "raise", "dive"),
        ("tilt", 10, 13, "lift", "sweep", "fold", "stand"),
        ("center", 10, 16, "headlong", "edge", "fold", "curl"),
        ("swoop", 8, 17, "headlong", "edge", "raise", "dive"),
    )
    folded = ImageOps.mirror(rest)
    # The quill completes the last pixel of lift on resuming the resident.
    folded.putpixel((20, 7), (0, 0, 0, 0))
    draw = lambda p: _bird(ink, *p)
    return ([draw(p) for p in hit] + [folded] +
            [_short(draw(p)) for p in miss[:2]] + [draw(p) for p in steep] +
            [_short(draw(miss[2]))] + [_short(draw(p), 8) for p in checked])


# W15. The brighter Sodden animal has a golden eyelid, small orange cheek
# and pale lower lip. The common animal has a smaller cream eye and chin.
# The interior of the mouth uses the existing Slow Gulp reds.
_SODDEN = {
    "#": (3, 11), "m": (3, 12), "h": (4, 12), "g": (5, 12), "w": (5, 13),
    "o": (3, 14), "l": (3, 15), "f": (7, 15), "s": (2, 16), "c": (9, 18),
}
_COMMON = {
    "#": (3, 13), "m": (6, 14), "h": (9, 17), "g": (4, 14), "w": (4, 12),
    "o": (6, 14), "l": (6, 14), "f": (6, 14), "s": (5, 16), "c": (9, 17),
}
# Use the same bend in the knee throughout a push. A visible ankle turns
# back beneath it to keep the rear web from suggesting an extra tail.
_HAUNCH = {
    "push": (13, 17, "....####/..##lmml#/.#ggglggg#/.#sg#glgg#/#gg#lgssg#/#g#lgs#lg#/.#ggs##g#./..##..#l#/......#g#/.....#mm#m"),
    "bunch": (13, 18, "...####/..#gmlg#/.#gllggg#/#sg#glgg#/#g#lgslg#/.#ggs#l#/.###.#g#/.....#g#/....#mm#m"),
    "fold": (15, 18, "...####/..#mlgg#/.#gllgs#/#gg#lgs#/#g#lgs#/sg#gs##/.###sg#/....sg#/....#mm#"),
    "hug": (14, 18, "...#####/..#lmffl#/.#gggggl#/#gg##sgl#/#g#lgsgs#/.#ggs#s#/.###.sg#/"
                   ".....#g#/....#mm#m"),
    "hop": (12, 14, "....####/...#glmg#/..#ggllg#/.#g#sggg#/gg#ggss#/#gsg##g#/.##..#gg#/......#lg#/.......#g##/.......m#mm"),
    "heel": (13, 15, "..####/.#gmfg#/#ggllgg#/#g#sggs#/#gggss#/#sg##g#/.##.#gs#/.....#ls#/......#g#/.....#mm#"),
    "rise": (13, 11, ".....###/....#mlg#/...#glgs#/..#gs#gs#/..#ggsgs#/.#lggss#/..#sg##g#/"
                     "...##.#lg#/.......sg#/.......#g#/......#m#m"),
    "knee": (15, 12, "...####/..#gmfg#/.#ggllgg#/#gg#sggs#/#g#lgslg#/.#ggs#l#/.###.#gg#/.....#ls#/......#g#/.....#mm#"),
    "lower": (13, 15, "....####/...#gmfl#/..#lgggl#/.#g#ssgs#/.#gs#gs#/.#ggsgg#/..###sg#/.....#lg#/"
                      "......#g#/......#mm#"),
}
_FLANK = {
    "lunge": (10, 16, "..####/.#mffgg#/#lggglgs#/#gggslgs#/#gg#gggs#/#g#gggsl#/hccgslg#/sglgggs#/.#sgss#/..###"),
    "roll": (10, 17, "..####/.#fmflg#/#lggglgs#/#gggslgs#/#gg#gggs#/hhlgsgg#/lhclgg#/sglggs#/.####"),
    "sit": (11, 17, "...####/..#lffgg#/.#glggsgs#/#ggg#sgg#/#gg#ggss#/hwccgsgg#/lhcclgs#/"
                    "#ggllgs#/.#sggs#"),
    "tight": (10, 18, "...######/..#lffggg#/.#glggsgs#/#ggg#sgg#/#hhwwchhg#/glhccchls#/"
                      "sggllggs#/.#######"),
    "air": (8, 13, "...####/..#mffgg#/.#glggsgs#/#ggg#sgg#/#gggggsg#/#hccgsls#/#hccclg#/"
                   ".#ggllgs#/.#sggs#/..###"),
    "jump": (8, 14, "...####/..#lffgg#/.#glggsgs#/#ggg#sgg#/#lg#gggg#/#hhwwccgs#/"
                    ".#lhcccls#/.#ggllggs#/..######"),
    "up": (10, 8, "...#####/..#glmlgg#/.#gmfgggg#/#ggglgggs#/#sggggsgs#/#hhclggs#/"
                  "#hhclgls#/.#hccgs#/..#lgss#/..####"),
    "high": (11, 8, "....####/...#mflg#/..#ggsgg#/.#ggglggs#/#sgggssg#/#hhccglg#/lhhccgss#/"
                     "#hccclg#/sgllgs#/.#sgss#/..####"),
    "slope": (11, 13, "....####/...#mflg#/..#glggg#/.#ggglggs#/#sgggsgg#/#ggg#ggg#/hhlccglg#/"
                      "lhhccglg#/#hccclg#/sgllgs#/.#sgss#"),
    "descend": (9, 16, "....####/...#gmflg#/..#glgggg#/.#ggg#slg#/.#sgggsgs#/#gglgggs#/"
                        "#gggggs#/ggls###"),
}
_WRIST = {
    "reach": (9, 20, "....#lg#/....#sg#/...#lg#/..#glg#/..#gs#/..#lg#/..m#m"),
    "land": (9, 20, "....#lg#/....#sg#/...#lg#/..#glg#/..#gs#/..#lg#/..m#m"),
    "draw": (11, 20, "...#lg#/..#gl#/..#gs#/..#lg#/.#lg#/..#g#/.m#m"),
    "wrist": (9, 21, "....#lg#/...#gl#/...#gs#/..#lg#/..#gs#/.m#m"),
    "brace": (10, 20, ".....#lg#/....#gl#/....#lg#/...#gl#/...#lg#/...#gs#/..#m#m"),
    "tuck": (9, 17, "....#lg#/....#gl#/...#lg#/..#gl#/.#gs#/m#m"),
    "toss": (9, 18, "....#lg#/...#gl#/.##gs#/mglg#/m#m"),
    "curve": (11, 13, "....#lg#/...#gl#/..#sg#/..#gs#/..#lg#/..#gs#/..m#m"),
    "knot": (16, 16, ".#lg#/..#gl#/...#sg#/...#gs#/...#lg#/...m#m"),
    "high": (10, 11, "....#lg#/...#gl#/..#sg#/..#gs#/..#lg#/..m#m"),
}
# A black seam separates upper lip and pale gular fold. Keep the two
# chin rows behind the shoulder of a west-facing traveler.
_CHEEK = {
    "setlip": "...#glmmgglg#/.#lgg#gggggs#/#llggglggggg#/#lg######gg#/.#hhwwhclg#/..#cclg##",
    "checklip": "...#glmmgglg#/.#lgg#gggggs#/#llggggglggg#/#lg######gg#/.#hwwhhclg#/..#hwclg#/...#clg#/....###",
    "bite": "....#glmmgglg#/..##llgg#ggggs#/#lgg######clg#/chhhcchwwhhg#/..#hhwwcclg#/....#cclg#/.....####",
    "seal": "....#glmmgglg#/....#lgg#gggls#/.#llgggglg##gg#/#lgg######clg#/chhhcchwwhhlg#/.#chhwwwccglg#/...#gcccglg#/.....####",
    "pull": "..#gmmgglg#/.#lgfggggs#/#sgg#gg#gs#/.########g#/.#hhwwchh#/..#lcclg#/...#####",
    "whiff": "...#glmmgglg#/.#lgg#gggggs#/#lg#######gg#/......#rr#g#/.....#ppr#g#/.#hhwwwchh#/..##cchg#/....####",
    "shut": "...#glmmgglg#/.#lgg#gggggs#/#lg#######gg#/.#hwwhhcclg#/..#hcclggs#/....#####",
    "check": ".....#lgmmgggglg#/..###lggffggmmlg#/#lgg#gggg#ggsgg#/...#########gs#/...#rrrprrr#g#/.#hhwwwchhlg#/...#lhccchlg#/....#ggllggs#/.....######",
    "square": "..#glmmgglg#/.#lggffggmlg#/#lgg#gggg#gs#/.##########g#/..#rrrrprrg#/"
              ".#hhwwchhlg#/.#lhccchlg#/..#ggllgs#/...#####",
    "scrunch": "..#glmmgglg#/.#lggffggmlg#/#gg#gggg#gs#/.#########g#/..#hhwwchhg#/..#lhcchlg#/...#ggllgg#",
    "squash": "....#lgmmgggglg#/..##lggffggmmlg#/#lgg#gggg#ggs#/...########gg#/...#hhwwwchhlg#/....#lhcchlg#/.....#ggllggs#",
    "yaw": ".#oggo#gggglg#/#lmffggmglcsg#/#sg#gg#gggsgg#/.########gg##/.#hhwwchhg#/"
           "..#lhcchlg#/...######",
    "arc": ".....#fgmmgggg#/..###lgg#ggglg#/#lgg#####gggs#/......#rr#g#/......#prr#g#/.#hhwwchh#/...#lhcclg#/.....#####",
    "close": "....#fgmmgggg#/..##lgg#ggglg#/#lg#####gggs#/..#hhwwchhlg#/....#lhcclg#/.....#####",
}
_EYES = {
    "bank": (".###./#mhg#/##wh#/#o#og", "..../.ww./#w##/#ggg"),
    "blink": ("...../.###./#mlg#/####g", "..../..../.fg./###g"),
    "far": ("..../.##./#mh#/#w#o", "..../..../.w./#w#g"),
    "crook": (".###./#mhg#/#h#w#/go#o#", "..../.ww./##w#/ggg#"),
}


def _face(ink, local, cheek, x, y, a, b, far="far", near="bank"):
    """Set the eyes just above the snout. A shorter far ridge gives the yaw."""
    return ((x, y, _CHEEK[cheek]),
            (x+a, y-3, _EYES[far][int(not local)]),
            (x+b, y-3, _EYES[near][int(not local)]))


def _side(ink, local, face, x, y, a, b, belly, knee, arm, near="bank"):
    far = "bank" if face in ("check", "squash", "square", "scrunch") else "far"
    edges = ()
    if not local and face in ("seal", "bite"):
        # Join the small pale eye flecks to the olive brow on the dry bank.
        edges = ((x+a, y-1, "#.g#"), (x+b, y-2, "#..#"))
    return _paint(ink, _HAUNCH[knee], _FLANK[belly], _WRIST[arm],
                  *_face(ink, local, face, x, y, a, b, far, near), *edges)


def _frontal(body, ink, local, blink=False):
    # Keep the original frontal seat, and turn only the eye ridges.
    cel = body.copy()
    alpha = body.getchannel("A").point(lambda a: 255 if a == 255 else 0)
    cel = Image.composite(cel, Image.new("RGBA", (32, 32)), alpha)
    top = 15 if local else 16
    if blink:
        for x in (10, 17) if local else (11, 17):
            for j in range(3 if local else 2):
                for i in range(5 if local else 4):
                    cel.putpixel((x+i, top+j), (0, 0, 0, 0))
            cel.alpha_composite(_paint(ink, (x, 15, _EYES["blink"][int(not local)])))
    else:
        if local:
            cel.alpha_composite(_paint(ink, (10, 15, _EYES["bank"][0]), (17, 15, _EYES["bank"][0])))
        else:
            cel.alpha_composite(_paint(ink, (11, 15, _EYES["crook"][1])))
    return cel


def _steep(ink, local):
    # Nose leads on both verticals. Hold every eye and heel behind it.
    eye = _EYES["bank"][int(not local)]
    up = (9, 3, ".#gg#.h#/..#gg#wh#/..#lg#rwh#/..#gl#rhch#/.#ggg##rhg#/"
          "#lgggg####g#/.#glgggglg#/.#ggggssg#/..###ss#")
    rise = (10, 8, ".#gg#/#glgg#/#lg#hh#/##g#hwh#/..###cch#/....#glg#")
    climb = (4, 3, "gg#../glg#..h/#lg#.wh/.#g#rrwh#/...#gg#phc#/.....#g###g#/"
             ".....#lgggglg#/......#glgggs#/......#ggggs#/.......###")
    check_low = (10, 17, "..#lmmffggg#/.#lggg#gglg#/#gg#####ggs#/#lg#rrr#gg#/#gg#ppphh#/"
           ".#g#hwh#/.#glchh#/.#hwch#/hhwwh#")
    low = (9, 21, "..#lmmffggg#/#llggggggll#/#gggggglggs#/#lggg##ggg#/#lg######g#/#ghhwwwwhg#/.#lhhwwhc#/..#hchcl#/...cchh#")
    drop = (4, 21, "......#gllgggg/...#llgggggg#/..#lggggggg#/..#lgggg##/.#lggg###/.#gg#chwh/#gg#hwwc/gl#hwhc/chhwc#")
    def pair(x, y):
        return ((x, y, eye), (x+6, y, eye))

    check_up = (10, 8, up[2])
    check_rise = (11, 10, rise[2])
    curl = (10, 18, "..#gmgflggg#/.#lggg#ggg#/#gg######g#/#g#rrrpr#/."
            "#g#hwwh#/.#hcch#/..#hh#")
    pluck = (9, 17, "..#lffgggg#/.#lggggglg#/#ggggggggs#/#lggg##ggs#/#lg######g#/#ghhwwwhg#/.#hhwwhc#/.#hhccl#/..#chh#")
    angle = (8, 17, ".....#mggggg#/....#glg#glg#/...#llggggg#/..#gggg##/.#lgg###/#gg##hc#/#g#hww#/#lhwhh#/..hh#")
    return (
        _paint(ink, _HAUNCH["rise"], _FLANK["up"], _WRIST["high"], up,
               (8, 7, eye), (15, 8, eye)),
        _paint(ink, _HAUNCH["lower"], _FLANK["descend"], low, (9, 18, eye), (15, 18, eye)),
        _paint(ink, _HAUNCH["heel"], _FLANK["jump"], _WRIST["tuck"], rise, (10, 11, eye), (16, 12, eye)),
        _paint(ink, _HAUNCH["rise"], _FLANK["high"], _WRIST["curve"], climb,
               (9, 6, eye), (14, 8, eye)),
        _paint(ink, _HAUNCH["knee"], _FLANK["slope"], _WRIST["knot"],
               (11, 19, "#glggg#/#gggggs#"), drop, (10, 21, eye), (14, 18, eye)),
        _paint(ink, _HAUNCH["heel"], _FLANK["jump"], _WRIST["tuck"], check_up, *pair(9, 12)),
        _paint(ink, _HAUNCH["bunch"], _FLANK["roll"], _WRIST["land"], check_rise, *pair(10, 13)),
        _paint(ink, _HAUNCH["heel"], _FLANK["slope"], _WRIST["knot"], check_low, *pair(10, 14)),
        _paint(ink, _HAUNCH["hug"], _FLANK["sit"], _WRIST["wrist"], curl, *pair(10, 15)),
        _paint(ink, _HAUNCH["lower"], _FLANK["descend"], _WRIST["knot"], pluck, *pair(9, 14)),
        _paint(ink, _HAUNCH["knee"], _FLANK["slope"], _WRIST["knot"], angle,
               (10, 14, eye), (15, 12, eye)),
    )


def _reed(rest, take):
    local = rest.getpixel((11, 15))[3] == 255
    ink = _palette(rest, _SODDEN if local else _COMMON)
    ink["p"] = (202, 111, 107, 255) if ink["g"][:3] == (41, 97, 107) else (233, 135, 102, 255)
    ink["r"] = (109, 50, 61, 255)

    # Braced jaw snap, full-width cheek check, folded-wrist leap.
    hit = (
        (("seal", 3, 15, 5, 10, "lunge", "push", "reach"),
         ("bite", 3, 17, 5, 9, "roll", "bunch", "land"),
         ("pull", 8, 15, 1, 5, "sit", "fold", "draw"),
         ("yaw", 9, 18, 1, 5, "tight", "hug", "brace", "blink")),
        (("check", 3, 15, 5, 11, "roll", "bunch", "land"),
         ("squash", 3, 17, 5, 11, "tight", "hug", "wrist"),
         ("yaw", 8, 17, 1, 5, "tight", "fold", "brace", "blink"),
         ("yaw", 9, 16, 1, 6, "sit", "fold", "draw")),
        (("arc", 3, 14, 5, 9, "air", "hop", "toss"),
         ("close", 3, 17, 5, 9, "jump", "heel", "tuck"),
         ("pull", 8, 17, 1, 5, "tight", "bunch", "wrist", "blink"),
         ("yaw", 9, 15, 1, 6, "sit", "fold", "draw")),
    )[take]
    miss = (
        (("checklip", 9, 14, 2, 6, "sit", "fold", "draw"),
         ("setlip", 9, 17, 2, 6, "tight", "hug", "wrist"),
         ("pull", 10, 16, 1, 5, "sit", "bunch", "brace")),
        (("square", 10, 16, 1, 7, "tight", "hug", "brace"),
         ("scrunch", 10, 18, 1, 7, "tight", "hug", "brace"),
         ("yaw", 10, 17, 1, 5, "sit", "fold", "draw")),
        (("whiff", 9, 12, 2, 6, "jump", "heel", "toss"),
         ("shut", 9, 14, 2, 6, "sit", "fold", "draw"),
         ("pull", 10, 17, 1, 5, "tight", "bunch", "brace", "blink")),
    )[take]
    draw = lambda p: _side(ink, local, *p)
    angles = _steep(ink, local)
    return ([draw(p) for p in hit] + [_frontal(rest, ink, local)] +
            [_short(draw(p)) for p in miss[:2]] + list(angles[:5]) +
            [_frontal(rest, ink, local, True), _short(draw(miss[2]))] +
            [_short(cel, 8) for cel in angles[5:]])


def frames(name, body, take=0):
    """Twenty attack cels. The idle atlas and actual rest stay untouched."""
    assert body.mode == "RGBA" and body.size == (32, 32) and take in range(3)
    if name == "Magpie":
        return _magpie(body, take)
    if name in ("Reedfrog", "Reedfrog-Marsh", "Reedfrog-Marsh-Night"):
        return _reed(body, take)
    raise ValueError(name)
