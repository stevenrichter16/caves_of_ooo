"""Sky-Sari's ordinary adjacent rake. Keep the six airborne originals separate.

All stamps face east, with top-down coordinates in the 32x32 attack cell.
Only the six low hit/pressure drawings receive a 2 px downward displacement.
The marked stoop, planted body, timing and palette stay in their own sources.
"""
from PIL import Image
from aviary import draw
from talons import Cel, SKY, CHEST, TAIL, HEAD


def _paint(*layers):
    cel = Cel(SKY)
    for left, top, rows in layers:
        cel.paint(left, top, rows)
    return cel.image


# The far leg and toe stay at the same ground line on a sideways rake.
# Fold the outermost feather so it cannot touch a body behind the bird.
_SUPPORT = (13, 19, ".kkk/.kctk/.kbk/.kgyk/.kbkk")
_FAN = (8, 5,
        "kk/kmpkk/kkmppkk/.kcmpppk/kkccmpppk/kctcmpppk/"
        ".kttctcmppk/kctttctmmk/ktttttccck/.ktktktck/..kk.k.k")
_HALF = (8, 8,
         "kkk/kcmppkk/.kccmppkk/kkctcmpppk/kcttcmpppk/"
         ".ktttccmk/kttttcck/ktcttck/.kkktk/...kk")
_BACK = (8, 11,
         "..kkkkk/kkmppppkk/kctcmpppmk/kkttcmpppk/"
         "kcttctmmpk/.kttttctmk/..kkktctk/....kk.k")
_GATHER = (8, 13,
           "......kkk/....kpppmk/...kppmctk/..kmmpctk/.kmmpcttk/"
           ".kmctcttk/kcctcttk/kctttk/ktktk/kk.k")
# The upper digit forks before the pack occludes its tip. Darken the
# notch between the two claws on both impact and compression.
_RAKE = (16, 15,
         "........kkk/......kygyyk/...kkkykk..k/.kpmmyygyyyk/"
         "kpppyykk..ky/kmmckbyk...k/.kkk..kk")
_CURL = (16, 16,
         "........kkkk/......kygyyyk/..kppkykkkbk/.kppmygyyyyk/"
         "kmmcyyk..kkk/.kkkbykkbk/....kk")
_OUT = (14, 17,
        "..kkk/.kppmk.kk/kppmmkygyk/kkmcyyykyk/.kkbykk.kb/..kkk.k.k")
_SHORT = (15, 15, "....kk/...kyyk/..kmybk/.kmyyyk/kpmk.by/kmckk.k/.kkk")
_CLUTCH = (14, 15, "....kk/...kyyk/..kmykk/.kpmyyyk/kppmk.bk/kmmkybk/.kk.kk")
_PULL = (14, 17, "..kkk/.kppmk/kppmmyk/kkmcyyyk/.kkbykkb/..kkk.k")


def _side(wing, head, hx, hy, foot, brace=True):
    return _paint(TAIL["rest"], _SUPPORT, CHEST["brace" if brace else "stand"],
                  foot, wing, (hx, hy, HEAD[head]))


# A bird attacking high leans back and sweeps the heel past its cheek.
# The raised ankle passes behind the head on a straight strike. The claws
# reach into the upper cell. The dark wedge is the counterbalancing wing.
_LOOK_UP = ("...kkkk/.kkpsspkk/kmppkkgyk/kppmkrkyk/kmppmppkk/"
            ".kpppk~k/..kmppk/...kspk/....kk")
_HIGH_BODY = (10, 8,
              "....kkkk/...kmpppk/..kcmpmpk/.kctkmpppk/kcttkmpppk/"
              "kttttcmppk/kttcttcmk/.kttctck/..kkctk/....kk")
_SWEEP = (8, 11,
          "....kkk/...kmppk/..kmppctk/.kmppcttk/kmpctcttk/"
          "kmpctttk/kctctttk/kttcttkk/ktktktk/kktktk/.kk.k")
_BACK_BEAT = (6, 4,
              "kk/kppkk/.kmpmkk/.ktcmppkk/..kctcmppk/"
              "..kctttcmk/..kkctttck/..kcttttk/..kcttktk/...kk.kk")
_CLOSE = (8, 9,
          "kkk/kmppkk/kkmpppkk/kctcmpppk/ktttcmppk/"
          ".kcttctcmk/kctttttck/.ktttktk/..kk.kk")
_TRAIL = (9, 14, "..ktck/.ktctk/kcttk/kttk/kck/kk")
_BALANCE = (12, 15, "..kk/.kcmk/kcttk/.kctk/.kbyk/..kyyk/..kbk/...k")
# An empty notch beside the brow keeps the arc of the shin separate.
# The foot stays on the same boot pixels through the squeeze.
_HIGH = (
    (8, 1,
     ".......kk.kkk/......kyykyyk/....kkyybyyyk/...kyykk.kkbk/"
     "..kyybk....k/.kyyk/.kbyk/.kyyk/.kymk/.kpmmk/.kppmk/"
     "..kppmk/...kpmmk/....kkk"),
    (8, 1,
     ".......kk..kk/.......kyykyk/.....kkykgyyk/....kyykkbyk/"
     "...kyyk.kkk/..kbyk/.kyyk/.kyyk/.kymk/..kpmmk/..kppmk/"
     "...kpmk/....kk"),
)
_HOOK = ("...kkkk/.kkpsspkk/kmppkkpkk/kpspkrkggk/kmppmppkyk/"
         ".kpppk~kbk/..kmppk~k/...kspk/....kk")
_HEEL = (8, 5, "...kkk/..kygykk/.kyykbk/.kyykk/.kbyk/..kymk/..kppmk/...kmmk/....kk")
_FAR_WING = (15, 13,
             "..kkk/.kmmck/kcmppck/kctcmctk/kttctctk/"
             "ktttktk/.ktktkk/.kk.k")
_FAR_FOLD = (15, 14, "..kk/.kmck/kcmppck/kctcttk/kttktk/.kk.k")
_LIFT = (8, 11,
         "....kkk/...kmppk/..kmpmctk/.kppmcttk/kmpctcttk/"
         "kmpctttk/kctctttk/kttcttkk/ktktktk/kktktk/.kk.k")
# Between the two crowded corners, a short toe turns inward. If the
# adjacent cells are both clear, the other toe can spread into the gap.
_UP_CORNER = (
    (16, 1,
     "...........kk.k/.........kkyygk/.......kkyyykkk/......kkyyk/"
     "......kbygk/.....kbyyk/...~~kyyk/...~~kyyk/...~~kbk/"
     "...~kyyk/...~kymk/...kppmk/.kkppmk/kpmmck/.kkk"),
    (16, 1,
     "...........kkkk/.........kkyygk/.......kkybykkk/......kkyyk/"
     ".....kbyyk/.....kyyyk/...~~kbyk/...~~kyyk/...~~kyk/"
     "...~kbyk/...~kyyk/...kymmk/..kppmk/.kpmck/.kkk"),
)
_UP_SPREAD = (
    (16, 1,
     "..........kk.kk/.........kyykyk/........kbyygyk/.......kyyyk.k/"
     "......kbyykyyk/.....kyyykk.k/...~~kbyk/...~~kyyk/...~~kbk/"
     "...~kyyk/...~kymk/...kppmk/.kkppmk/kpmmck/.kkk"),
    (16, 1,
     "...........kkkk/.........kkyygk/........kyykbyk/.......kbyykkk/"
     "......kyyyykk/.....kbykkbk/...~~kyyk/...~~kyyk/...~~kyk/"
     "...~kbyk/...~kyyk/...kymmk/..kppmk/.kpmck/.kkk"),
)
_TURN_HIGH = (15, 6,
              ".....kk/....kyyk/....kbk/....kyyk/....kyyk/"
              "...kyyk/..kymk/.kpmck/kppmk/kmck/.kk")
_TURN_BACK = (15, 8,
              ".....kkk/....kyygk/....kykbk/....kyykk/....kbyk/"
              "...kmyyk/..kppmk/.kpmck/kpmck/.kk")
_TURN_OUT = (15, 7,
             ".....kkk/....kyygk/....kykbk/....kyyk/...kyyk/..kymk/"
             ".kpmck/kppmk/kmck/.kk")


# The body tips into the diagonal. Bend the feathered thigh up in
# front of the near shoulder. Keep the other leg trailing well below it.
_HIGH_FLANK = (11, 7,
               ".....kkkk/...kkmpppk/..kcmpppspk/.kctkmppppk/kcttkmmpppk/"
               "kttttctmmk/kttcttcckk/.kttctck/..kkctk/....kk")
_DIAG_WING = (8, 9,
              "......kkkk/....kkmppmk/...kmpppctk/..kmppctttk/.kmmpctctk/"
              "kmmpctttkk/kcttctctk/kttcttkk/ktktktk/kktktk/.kk.k")
_REAR_LEG = (13, 14, "..kkk/.kcmtk/kctk/.kbykk/..kyyk/..kbk/...k")


def _up(foot, press=False):
    if foot in _UP_CORNER or foot in _UP_SPREAD:
        return _paint(_TRAIL, _REAR_LEG, _HIGH_FLANK, _BACK_BEAT if press else _DIAG_WING,
                      foot, (9, 6 if press else 5, _HOOK))
    if foot in _HIGH or foot == _HEEL:
        return _paint(_TRAIL, _FAR_FOLD if press else _FAR_WING, _BALANCE,
                      _HIGH_BODY, foot, _CLOSE if press else _LIFT,
                      (12 if foot == _HEEL else 13, 8 if press else 7, _HOOK))
    return _paint(_TRAIL, _BALANCE, _HIGH_BODY, _CLOSE if press else _SWEEP,
                  (9, 7 if press else 6, _LOOK_UP), foot)


# On the downward reach the far leg braces behind a rounded thigh.
# Two dark notches divide the near toes from the hook of the bill.
_LOOK_DOWN = ("..kkkkk/.kmppspk/kmppppkkk/.kpmkrkggk/"
              "..kmppmkyk/...kmpkkbk/....kk~~k")
_LOW_WING = (8, 5,
             "kk/kppk/kkmpkk/.kcmpmk/kkccmppk/kctcmpppk/"
             ".kcttcmppk/kttttctcmk/ktctttctk/.kttcttk/..kktkk/...kk")
_OVERHEAD = (8, 5,
             "kk/kmpkk/kkmppkk/.kcmpppk/kcccmpppk/"
             "kttctcmpppk/kkttctctmmk/kcttttccmk/ktttktctk/ktktktkk/"
             "kk.ktk/...kk")
_OUTER = (14, 8,
          "....kk/..kkmpk/.kmmpppk/kmppcttk/kcctcttk/"
          "kctcttkk/kttktk/kk.kk")
_OUTER_FOLD = (14, 10,
               "....kk/..kkmpk/.kmppck/kmpctctk/kctttkk/ktktk/kk.k")
_LOW_BODY = (9, 12,
             "...kkkk/..kcmpmk/.kcttmppk/kctttmpppk/kttctkmppk/"
             ".kttttkmmpk/..ktkttcmk/...kttctk/....kkkk")
_LOW_BRACE = (10, 17, "..kkk/.kcmk/.kctk/kbyyk/kkbk")
_LOW = (
    (12, 19,
     "..kkkk/.kpppmk/kpppmmk/kmpmmmk/.kkbyyk/...kyyk/.kkyyykk/"
     "kgyygyyyk/kykkykbyk/kb.kk.kyk/k....kbyk/.....kk"),
    (12, 19,
     "..kkkk/.kpppmk/kpppmmk/kmpmmmk/.kkbyyk/..kyyyk/..kyyykk/"
     ".kykgyyyk/.kbkkkbyk/.kk..kyk/....kbyk/....kk"),
)
_DOWN_CORNER = (
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmmmk/...kkppmk/"
     ".....kbyyk/......kgyyk/.......kbyykyyk/.......kk.kkyyyk/"
     "...........kbkyyk/...........kk.kyk/..............kkk"),
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmpmpk/..kmpppmk/...kkppmk/"
     ".....kbyyk/......kgyyk/........kyykyyk/........kbkkyyyk/"
     "........kk.kbyyyk/...........kk.kyk/..............kkk"),
)
_DOWN_SPREAD = (
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmppmk/...kkppmmyk/"
     "......kbyyyk/.......kygyykkk/........kykkbyyk/........kbk.kyyyk/"
     "........kk..kkyyk/............kykyk/............kk.kk"),
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmppmk/...kkppmmk/"
     "......kbyyk/.......kyyykk/........kygyyyk/........kbkkkyyk/"
     "........kk..kyyyk/............kbkyk/............kk.kk"),
)
_LOW_PULL = (13, 17, ".kkkk/kpppmk/kpppmk/.kmmyk/..kbyk/..kyyyk/..kbkyk/..kk.kk")
_LOW_OUT = (14, 17, ".kkkk/kpppmk/kpppmyk/.kmmcyyk/..kkbyyk/....kyyk/....kbkyk/....kk.kk")


_DOWN_WING = (8, 7,
              "kk/kmpkk/kkmppkk/.kcmpppkk/kkccmppppk/kctctcmpppk/"
              ".kttctcmpppk/kkctttctmmk/ktttttcccmk/.ktktktctk/..kk.kk.k")
_DOWN_FLANK = (11, 13,
               "...kkkkk/..kcmpmpk/.kcttmpppk/kctttmppppk/kttctkmpppk/"
               ".kttttkmmpk/..ktkttcmk/...kttctk/....kkkk")
_DOWN_CHEST = (15, 18, ".kkkkk/kppppmk/kpppppmk/.kmmmcmk/..kkkmmkk")


def _down(foot, press=False):
    if foot in _DOWN_CORNER or foot in _DOWN_SPREAD:
        return _paint(TAIL["rest"], _LOW_BRACE, _DOWN_FLANK, _HALF if press else _DOWN_WING,
                      _DOWN_CHEST, foot, (13, 14 if press else 13, _LOOK_DOWN))
    if foot in _LOW:
        return _paint(TAIL["rest"], _LOW_BRACE, _OUTER_FOLD if press else _OUTER,
                      _LOW_BODY, _HALF if press else _OVERHEAD, foot,
                      (11, 13 if press else 12, _LOOK_DOWN))
    return _paint(TAIL["rest"], _LOW_BRACE, _LOW_BODY, _HALF if press else _LOW_WING,
                  foot, (11, 13 if press else 12, _LOOK_DOWN))


def attacks():
    rest = Image.new("RGBA", (32, 32))
    rest.paste(draw("sky_sari"), (8, 8))
    return {
        0: _side(_FAN, "stare", 13, 8, _RAKE),
        1: _side(_HALF, "stare", 13, 9, _CURL),
        2: _side(_BACK, "shut", 11, 9, _OUT, False),
        3: _side(_GATHER, "watch", 12, 8, (17, 19, ".kk/kcck/kkyk/kygyk/kbk.kb"), False),
        4: rest,
        5: _side(_FAN, "stare", 11, 8, _SHORT),
        6: _side(_HALF, "shut", 11, 10, _CLUTCH),
        7: _up(_HIGH[0]),
        8: _down(_LOW[0]),
        9: _up(_HIGH[1], True),
        10: _up(_UP_CORNER[0]),
        11: _down(_DOWN_CORNER[0]),
        12: rest.copy(),
        13: _side(_BACK, "shut", 11, 9, _PULL, False),
        14: _up(_TURN_HIGH),
        15: _up(_TURN_OUT, True),
        16: _down(_LOW_PULL),
        17: _down(_LOW_OUT, True),
        18: _down(_LOW[1], True),
        19: _down(_DOWN_CORNER[1], True),
        20: _up(_UP_CORNER[1], True),
        21: _up(_UP_SPREAD[0]),
        22: _down(_DOWN_SPREAD[0]),
        23: _up(_UP_SPREAD[1], True),
        24: _down(_DOWN_SPREAD[1], True),
        25: _up(_HEEL, True),
        26: _down(_LOW_PULL, True),
        27: _up(_TURN_BACK),
        28: _down(_LOW_OUT),
    }
