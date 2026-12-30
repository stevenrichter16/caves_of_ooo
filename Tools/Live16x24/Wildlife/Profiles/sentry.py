"""Brocchinia Sentinel bite. Native 32-square attack cels, registered east.

The raised and dipping jaws straddle the boot and hood respectively. In a
crowd the snout turns through a narrow channel between the other occupants.
Coordinates below are screen pixels from the top left of a centered 32×32
drawing. Positive y runs down. Slot 4 is exactly the resting map.
"""
from talons import Cel, MOSS

# The lower diagonal supplies two more columns at the hood. Register this
# drawing two pixels toward the target after reflection, including pressure.
OFFSETS = {i: ((2, 0) if i in (11, 19, 22, 24) else (0, 0)) for i in range(29)}


def _draw(slot, *cuts):
    cel = Cel(MOSS)
    dx, dy = OFFSETS[slot]
    for x, y, ink in cuts:
        cel.paint(x-dx, y-dy, ink)
    return cel.image


# Heel, trailing taper and folded elbow occupy the same side of the cell.
# The tip pulls low behind the shoulders as the teeth close.
_COUNTER = {
    "snap": (9, 14, "k/kp/kp/.kppkk/.kmpppk/..kkmmk"),
    "trail": (9, 16, "k/kpk/kpppmk/.kkmmk"),
    "gather": (9, 17, ".kkk/kpppkk/kkmmpmk/..kktmk"),
    "level": (9, 18, "kkk/kppmpmk/kkktpkk"),
}
_HIP = (10, 18, "...kpmk/..kmpmk/.ktpkk/.kpk/kmpmk")
_BRACE = (15, 17, "...kkk/..kpmk/.kppk/kpmk/.kppk/..kmpmk")
_BENT = (15, 18, "..kpmk/.kppk/kpk/.kppk/..kmpmk")
_FORWARD = (12, 14, "......kkkk/....kkpppmk/..kkpppmtmk/.kppptmmmmdk/"
                    "kppmmmdkmk/.kmdmkkk/..kkk")
_PRESS = (12, 15, ".....kkkkk/...kkppppmk/.kkppptmmmk/kppmmtmmdk/.kmmdkkk/..kkk")
_RISE = (12, 14, ".....kkk/...kkppmk/..kppptmk/.kppptmdk/kppmmdpmk/mmpmkppk/tpkkpk")
_JAW = {
    "snap": (18, 13, "..kkk/.kppmk/kpmyykkmk/tmmkakmmmmk/mmdjoskk/"
                     ".mkjo~~~~/..kffommmk/...kkkkk"),
    "clamp": (18, 14, "..kkk/.kppmk/kpmyykkmk/tmmkakmmmmk/mmdjjjjjkk/.kdffmmmk/..kkkkk"),
    "let_go": (14, 12, "...kkk/.kkppmk/kpmmkyyk/ptmmkammk/mmdjoosk/.mkjok~k/..kffmmk/...kkkk"),
    "gather": (15, 11, "...kkk/.kkppmk/kpmmtmkk/pmtmkmmk/mmdfffmk/.kkkkkk"),
    "short": (14, 13, "...kkk/.kkppmk/kpmkyykk/ptmkammk/mmdjoskk/.mkjo~~k/..kffmmk/...kkkk"),
    "whiff": (14, 15, "...kkk/.kkppmk/kpmkyykk/ptmkammk/mmdjjjjk/.kffmmk/..kkkk"),
    "check": (14, 12, "...kkk/.kkppmk/kpmkyykk/ptmkammk/mmdfffk/.kkkkk"),
}
_SIDE = {
    0: ("snap", _FORWARD, _BRACE, "snap"),
    1: ("trail", _PRESS, _BENT, "clamp"),
    2: ("gather", _RISE, _BRACE, "let_go"),
    3: ("level", _RISE, _BENT, "gather"),
    5: ("trail", _RISE, _BRACE, "short"),
    6: ("gather", _RISE, _BENT, "whiff"),
    13: ("level", _RISE, _BENT, "check"),
}

# The right cheek turns up. The bent forearm folds inward under the eye.
# At the catch the rear toe and the nose still belong to one unbroken line.
_RAISED = (8, 8,
    "......kppmdk/.....kkpptmk/.....kpptmdk/....kppmmmk/....kpptmmk/"
    "....kppmtmk/...kppmmdk/...kppmdmk/..kppmdmk/.kkpmmmk/"
    ".kppmpmk/.kkmpmk/...ktpk/...kpk/..kmpmk")
_UP_ARM = (16, 9, "..kkk/.kpmk/kpmk/kpk/.kpmk/..kmpmk")
_UP_BEND = (16, 10, "..kk/.kpmk/kpmk/kpk/.kppk/..kmpmk")
_UP_FACE = (12, 1,
    ".kk..kk/.kpk.kmk/kpmk.ksk/kpmkosmk/kmmjojmk/kyykjffk/kakmtmk/.kppmk")
_UP_BITE = (12, 1,
    "...kk/.kppmk/.kppmmk/kpmtjfk/kmmjjfk/kpmtffk/kyykmtk/.kakmk")
_UP_RELEASE = (12, 6,
    "....kk/..kkpmk/.kppmkk/kpmmjfk/kmyykmk/kmaktmk/.kpmffk/..kmmk")
_UP_GATHER = (8, 11,
    "........kkk/......kkppmk/.....kppptmk/....kppmtmk/...kppmtmmk/"
    "...kppmdmk/..kppmtmk/.kkpppmmk/.kppmpmk/.kkktpkk/...kpk/..kmpmk")
_UP_SHORT = (13, 7, "..kk..kk/.kpk.kmk/kppkosmk/kmmjojmk/kyykjfk/kakmtmk/.kppmk")
_UP_CHECK = (13, 9, "...kk/..kpmk/.kppmmk/kpmjjfk/kyykffk/kakmtmk/.kppmk")
_UP_LOW_ARM = (16, 14, "..kkk/.kpmk/kpmk/kpk/.kpmk/..kmpmk")
_UP = {
    7: (_RAISED, _UP_ARM, _UP_FACE),
    9: (_RAISED, _UP_BEND, _UP_BITE),
    25: (_UP_GATHER, _UP_LOW_ARM, _UP_RELEASE),
    14: (_UP_GATHER, _UP_LOW_ARM, _UP_SHORT),
    15: (_UP_GATHER, _UP_LOW_ARM, _UP_CHECK),
}

# Knees stay above the downward bite. The gold eye moves down the cheek
# before the lighter edge of the jaw closes across the top of the hood.
_DIPPED = (9, 9,
    "k/kp/kpmk/.kppk/..kppk/..kppmk/...kppmk/..kkpptmk/.kpmmpptmk/"
    ".kpkmmpptmk/.kpk.kmpptk/..kpk.kmpmk/.kpk..kmpmk/kmpmk.kmmk")
_DOWN_ARM = (17, 17, ".kkk/kpmk/.kpmk/..kpmk/...kpk/..kmpk")
_DOWN_BEND = (17, 18, ".kkk/kpmk/.kpmk/..kpmk/..kmpk")
_DOWN_FACE = (12, 22,
    "...kppmk/..kptmmk/.kmyykmmk/.kmakjffk/.kpmjoomk/kppkoofk/kpmk.ksk/.kpk.kmk/.kk..kk")
_DOWN_BITE = (12, 22,
    "...kppmk/..kptmmk/.kpmtmmk/.kmyykmmk/.kmakjffk/.kpmjjfk/..kppmk/..kpmk/..kkkk")
_DOWN_REST = (9, 12,
    "k/kp/kpmk/.kppk/..kppkk/.kkpptmk/.kpmmpptmk/.kpkmmpptmk/..kpk.kmpmk/.kpk..kmpmk/kmpmk.kmmk")
_DOWN_RELEASE = (13, 19,
    "...kkk/..kppmk/.kpmtyyk/.kmmkammk/kpmjoffk/.kpmjfk/..kppk/...kk")
_DOWN_SHORT = (14, 18,
    "..kkk/.kppmk/kpmkyyk/kpmkammk/kpmjofmk/kpmk.ksk/.kk..kk")
_DOWN_CHECK = (14, 17, "..kkk/.kppmk/kpmkyyk/kpmkammk/kpmjjfk/.kpmfk/..kkk")
_DOWN = {
    8: (_DIPPED, _DOWN_ARM, _DOWN_FACE),
    18: (_DIPPED, _DOWN_BEND, _DOWN_BITE),
    26: (_DOWN_REST, _DOWN_BEND, _DOWN_RELEASE),
    16: (_DOWN_REST, _DOWN_ARM, _DOWN_SHORT),
    17: (_DOWN_REST, _DOWN_BEND, _DOWN_CHECK),
}

# Diagonal bites share the hind foot and the bent wrist. Tight variants
# leave the adjacent standing silhouettes free on either side of the jaw.
_CLIMB = (8, 7,
    "...........kkk/..........kppmk/.........kppmtk/........kppmtmk/"
    ".......kppmtmmk/......kppmtmmk/.....kppptmmk/.....kpptmmk/"
    ".k..kppmtmk/.kpkppptmk/..kppmmmk/..kppmdmk/...kmpmk/...ktpkk/...kpk/..kmpmk")
_HIGH_ARM = (17, 11, "...kkk/..kpmk/.kppk/kpmk/.kppk/..kmpk")
_HIGH_WRIST = (17, 12, "..kkk/.kppk/kpmk/.kppk/..kmpk")
_CORNER_UP = (17, 1,
    "..........kkkk/........kkppmk/........kpmk/.......kpok/.....kkosk/....kpmjk/"
    "...kyykf/..kmakfk/.kppmk/.kmmk")
_CORNER_CLOSE = (17, 1,
    "..........kkkk/.........kpmkk/........kpmk/.......kpmk/......kmfk/.....kpjk/"
    "....kmtk/...kyykk/..kpak/.kmmk")
_FREE_UP = (18, 1,
    ".........kkkk/.......kkppmk/.....kkppmmk/....kppmtkk.k/...kpmmoo.kmk/"
    "..kpmyyjoffmk/.kpmtakjffmk/kppmmdffkk/.kppmtmk/..kmmmk")
_FREE_CLOSE = (18, 1,
    ".........kkkk/.......kkppmk/.....kkppmmmk/....kppptmmk/...kppmmjjfk/"
    "..kppmtkffk/.kpmyykffk/kppmakfkk/.kppmtmk/..kmmmk")
_HIGH_RELEASE = (14, 7,
    "......kk/....kkpmk/...kppmmk/..kpmmtfk/.kpyykfk/kpmaktk/kpptmk/.kmmk")
_HIGH_DIAGONAL = {
    10: (_CLIMB, _HIGH_ARM, _CORNER_UP),
    20: (_CLIMB, _HIGH_WRIST, _CORNER_CLOSE),
    21: (_CLIMB, _HIGH_ARM, _FREE_UP),
    23: (_CLIMB, _HIGH_WRIST, _FREE_CLOSE),
    27: (_UP_GATHER, _UP_LOW_ARM, _HIGH_RELEASE),
}

_FALL = (8, 11,
    ".k/.kp/.kppk/.kppk/..kppkk/..kpppmk/...kppptmk/..kkmpptmmk/"
    "..kpmmpptmmk/...kpkmpptmmk/..kpk.kmpptmmk/..kmpmk.kmpptmk/"
    ".........kmpptk/..........kppmk/...........kmmk")
_LOW_ARM = (14, 20, "...kkk/..kpmk/.kppk/kpmk/.kppk/..kmpmk")
_LOW_WRIST = (14, 21, "..kkk/.kppk/kpmk/.kppk/..kmpmk")
_CORNER_DOWN = (18, 22,
    ".kppk/kpmmk/kpyyk/kpmak/.kpmk/..kpmk/...kpjoskkk/....kffjo..kmk/"
    ".....kkffmmmpmk")
_CORNER_PIN = (18, 22,
    ".kppk/kpmmk/kpmtk/kpyyk/.kpak/..kpmk/...kppmmkk/....kpmjmmmpmk/"
    "......kkfffmmkk")
_FREE_DOWN = (19, 22,
    ".kkppmk/kppmtmmk/kptmyykmk/kppmakmmmk/.kpmjookmmmk/"
    "..kptjfooskmmk/...kkffkk..kmk/.....kffmmmmmk/.......kkffmmk")
_FREE_PIN = (19, 22,
    ".kkppmk/kppmtmmk/kptmmmmmk/kppmyykmmk/.kpmakjkmmmk/"
    "..kptmjjffmmmk/...kkffmmppmmk/.....kkffmmmmk/........kkfmmk")
_LOW_RELEASE = (15, 18,
    "..kkk/.kppmk/kpmkyyk/kpmkammk/kpmjofmk/.kpmmffk/..kppmmk/...kkkk")
_LOW_DIAGONAL = {
    11: (_FALL, _LOW_ARM, _CORNER_DOWN),
    19: (_FALL, _LOW_WRIST, _CORNER_PIN),
    22: (_FALL, _LOW_ARM, _FREE_DOWN),
    24: (_FALL, _LOW_WRIST, _FREE_PIN),
    28: (_DOWN_REST, _DOWN_BEND, _LOW_RELEASE),
}


def attacks(rows=None):
    """Return independent 32×32 RGBA cels for east before mirroring."""
    if rows is None:
        from aviary import BROCCHINIA_SENTINEL
        rows = BROCCHINIA_SENTINEL[1]
    result = {}
    for slot, (tail, chest, arm, head) in _SIDE.items():
        result[slot] = _draw(slot, _COUNTER[tail], chest, _HIP, arm, _JAW[head])
    for turns in (_UP, _DOWN, _HIGH_DIAGONAL, _LOW_DIAGONAL):
        for slot, cuts in turns.items():
            result[slot] = _draw(slot, *cuts)
    result[4] = _draw(4, (8, 8, "/".join(rows)))
    result[12] = result[4].copy()
    return {i: result[i] for i in range(29)}
