"""Horizontal contact studies for W16 Sky-Sari and W17 Brocchinia-Sentinel.

Pillow only. All templates are original native pixel drawings, top row first.
An authored stamp covers what lies behind it. Dots are transparent. A tilde
cuts a hole through a previously drawn layer. Each sequence begins at contact.
No actor rotation, resampling, whole-sprite translation, blood or hit numbers.
"""

from PIL import Image


SKY = {
    "k": "15151c", "t": "3e3649", "c": "75677c", "m": "a7999e",
    "p": "e6dfd4", "s": "fffbe5", "r": "ff8928", "b": "a66535",
    "y": "ed9c3a", "g": "ffda80", "j": "71212b", "o": "d85840",
}
MOSS = {
    "k": "161914", "d": "36472b", "t": "663d2d", "m": "839746",
    "p": "b5c669", "f": "cab76b", "y": "fff549", "a": "ed9328",
    "j": "641f28", "o": "e56246", "s": "ffe5aa",
}
NAMES = ("contact", "compress", "release", "overshoot", "settle",
         "miss", "whiff", "high", "low", "high_return")
HIT_END_MS = (60, 106, 160, 222, 300)


class Cel:
    def __init__(self, palette):
        self.image = Image.new("RGBA", (32, 32))
        self.colors = {s: (*bytes.fromhex(rgb), 255) for s, rgb in palette.items()}
        self.colors["~"] = (0, 0, 0, 0)

    def paint(self, left, top, rows):
        for y, row in enumerate(rows.split("/"), top):
            for x, token in enumerate(row, left):
                if token == ".":
                    continue
                assert 0 <= x < 32 and 0 <= y < 32, (left, top, x, y, rows)
                self.image.putpixel((x,y), self.colors[token])


# The same shoulder serves the planted bird, the short leap and the stoop.
# Each wing has its own line of primaries and the pale leading edge runs
# to the shoulder. The two long outer feathers stay separate when raised.
WING = {
    "fold": (8, 13,
        "....kmpm/...kmpmc/...kmpct/..kmpmtt/..kpctct/.kmpcttt/"
        ".kcttctk/.ktcttk/kctttkk/kctkk/kk"),
    "low": (6, 13,
        ".......kkk/.....kpppm/....kppmtc/...kmmpctt/..kmmpcttk/"
        ".kmctcttk/kcctcttk/kkcttk/ktkk/k"),
    "swept": (4, 11,
        "...kkk/.kkmppppkk/ktccmppppmk/kkkctcmmpppk/"
        ".kcmcttcmmpk/..kttccttcmk/..kkttttctk/...kttkkktk/"
        "....kk..kk"),
    "fan": (4, 5,
        "kk/kmpkk/kkmppkk/..kcmpppk/kkkccmpppk/kcmctcmpppk/"
        ".kttctcmpppk/..kkttctcmppk/.kccctttctmmk/..kktttttccck/"
        "...kctktktctk/....kk.kk.kk"),
    "flare": (3, 2,
        "kk./kmpk./.kmppk/.kkmppk/kk.kcmppk/"
        "kcmktcmppk/.kctttcmppk/..kctttcmppk/"
        "kckkctctcmppk/.kcttttctcmppk/..kktttttcmppk/"
        "...kccctttccmk/....kktctcttk/.....kktk.kk/.......k"),
    "half": (5, 8,
        "kkk/kcmppkk/.kccmppkk/kkctcmpppk/kccctcmpppk/"
        ".kttctcmpppk/..kttttccmk/..kttcttcck/...ktttktk/....kk.kk"),
    "down": (4, 11,
        "......kkkkk/....kmpppppk/...kmppmmmpmk/..kmppctccctk/"
        ".kmmpctctctk/.kmcttctttk/kctttctktk/ktkttktkk/kkkttkk/"
        "..ktk.k/..kk"),
    "knife": (4, 4,
        "kk/kpmkk/.kcmmkk/..kccmpkk/...ktcmppkk/..kcttcmpppk/"
        "...kcttcmpppk/....kcttcmpppk/.....kctttcmppk/"
        "......kctttcmkk/.......kttctk/........kkk"),
    "bank": (5, 12,
        "........kkk/......kmpppk/.....kmppcmk/....kmppcttk/...kmppctctk/"
        "..kmmpctttk/.kmmpcttktk/.kmctttktk/kctttktkk/ktktktkk/"
        "kk.ktkk/...kk"),
}
FAR = {
    "rise": (11, 3, "...kk/..kmpk/.kcmpk/kccmk/kctcmk/kctcmk/kcttcmk/.ktccmk/.kttctk/..ktttk/...kkk"),
    "rear": (7, 8, "kkk/kcckkk/.ktccckk/..kttccckk/...kkttccck/.....kkttcck/.......kttk/........kk"),
    "bank": (11, 3, "...kk/..kck/.kkck/kccmk/kctcmk/ktccmk/.ktccmk/.kttcmk/..ktctk/...kkk"),
}
TAIL = {
    "rest": (9, 18, "..ktck/.ktctk/kcttk/ktkk/kk"),
    "fan": (6, 15, "....kkk/..kkmmck/kmmctctk/kctcttk/kkctkk/.kkk"),
    "lift": (7, 13, "kkk/kmpmkk/kkccmck/.kttctk/..kkttk/....kk"),
    "dive": (7, 5, "kkk/kpmk/kcmck/.ktcmk/.kctcck/..kttctk/...kttck/....kkk"),
    "air": (5, 13, "....kkk/..kkmmck/kmmctctk/kctcttkk/kkctkk/.kkk"),
    "bank": (6, 10, "kkk/kpppkk/kkctcckk/.kttctck/..kktttk/....kkk"),
}
CHEST = {
    "stand": (12,12,
        "...kkkk/..kcmppk/.kctkpspk/ktttkppppk/ktctkmpppk/kttttkmpmk/"
        ".kttkcmck/.ktktmcck/..kttcck/...kkkk"),
    "brace": (12,12,
        "...kkkk/..kcmpmk/.kctkmppk/.kttkpsppk/kcttkppppk/kttktkmppk/"
        "kttctkcmmk/.ktkktcck/..ktttck/...kkkk"),
    "reach": (12,13,
        "....kkkk/...kmmmppk/..kmppppppk/.kctttkppspk/kttcttkmppk/"
        "ktcttttkcmk/.ktttttcck/..kkttcck/...kkkk"),
    "lift": (11,10,
        "....kkkk/...kmmppk/..kcmppppk/.kctkpsppk/kttctkppppk/kctttkmppmk/"
        ".ktcttcmmk/.ktttccck/..kkttck/....kkk"),
    "glide": (11,11,
        "....kkkk/...kcmpmpk/..kcmppppk/.kcctkpsppk/kctttkmpppk/ktttktcmppk/"
        ".ktttttcmk/..ktttcck/...kkkkk"),
    "dive": (12,10,
        ".kkkk/kcmtmk/kttccmk/.ktctcmk/.ktctcmppk/..ktctmpppk/..ktctkmppk/"
        "...kttkcmpk/....kttcck/.....kkkk"),
    "bank": (11,10,
        "....kkkk/...kmpppk/..kcpppppk/.kcmppspmk/kttttcmppk/kcttttcmk/"
        ".kttctcck/..kttcck/...kkkk"),
}
# The open bill has a dark mouth lining and a separate lower mandible.
# A bite closes on the second cel. No part of the traveler's art is baked in.
HEAD = {
    "watch": ("..kkkkk/kmppsspk/.kmppkkpkk/ksppkrkggyk/mppmmppkkyk/"
              "...kmmpk.kb/...kpspk..k"),
    "stare": (".kkkkkk/kmppsspk/.kmpsppkkk/kppmkrkggyk/kmppmppkkyk/"
              "...kmppk.kb/...kppk...k"),
    "shut": ("..kkkkk/kmppsspk/.kmppkkpkk/ksppkkkggyk/mppmmppkkyk/"
             "...kmmpk.kb/...kpspk..k"),
    "bite": ("..kkkkk/kkmppspk/kmpppkkpkk/.kpmkrkggyk/kpppmppkkyk/"
             "..kmmpkjo~b/...kpmkj~~k/....kkbyyk/......kkk"),
    "clamp": ("...kkkk/.kkmpspk/kmpppkkpkk/kppmkrkggyk/.kmppppkkyk/"
              "...kppkbybk/....kkk.kk"),
    "lower": ("..kkk/.kmmpkk/kmpssspk/.kmppkkpk/..kpmkrkkk/"
              "..kmpppgyyk/...kkpkjkyk/.....kbk~kb/......kykkk/.......kk"),
    "rise": ("....kkkk/..kkpsppkk/.kmppkkggyk/kmppkrkkyyk/.kpppmpk~kb/"
             "..kmppkbk~k/..kppk.kyk/...kk...k"),
    "dive": ("..kkk/.kmppkk/kppssppk/.kppkkpk/.kpmkrkkk/..kmppggyk/"
             "...kppkkyk/....kkk.kb/.........k"),
}
# Front toe ends at x27 in the forward reach and x22 on an empty strike.
# Each pose includes its own thigh, ankle, opposing toe and talon tips.
FOOT = {
    "rake": (16, 15,
        "........kkk/......kkygyk/...kkkyyk..k/.kpmmyygyyyk/kpppyykk..ky/"
        "kmmckbyk...k/.kkk..kk"),
    "curl": (16, 16,
        "......kkk/....kkygyk/..kppkykbk/.kppmygyygk/kmmcyyk..bk/.kkkbyk.kk/....kk"),
    "withdraw": (15, 17,
        "..kkk/.kppmk/kppmmyk/kkmcyyyk/.kkbykkb/..kkk.k"),
    "short": (16, 15,
        "....kk/...kyyk/..kmybk/.kmyyyk/kpmk.by/kmckk.k/.kkk"),
    "clutch": (15, 15,
        "....kk/...kyyk/..kmykk/.kpmyyyk/kppmk.bk/kmmkybk/.kk.kk"),
    "high": (16, 9,
        ".........kk/.......kkyyk/......kyykbk/.....kkyygbk/.....kyyk..k/"
        "....kyyk/...kpmyk/..kpmkk/.kppmk/kppmk/kmck/.kk"),
    "low": (16, 17,
        ".kkk/kpppk/kppmkk/kmmpmykk/.kccbyyyykk/..kk.kygkbyk/.....kyk.kyk/......kk..kk"),
    "liftback": (15, 13,
        "......kk/.....kyyk/....kykbk/...kmgyyk/..kpmyk.k/.kppmk/kmmck/.kkk"),
    "pounce": (16, 13,
        "........kkk/......kkygyk/....kkgyk..k/..kmpmyyygyk/.kppmyyk..ky/"
        "kpppkyyk...k/.kkk.kbk/......k"),
    "double": (12,15,
        "..kkk/.kpmyk/kpmyyk/kbykyyk/kbkk.kk/.k"),
    "drop": (14, 16,
        "..kkkk/.kpppmk/kpppmck/kmmcyyk/.kkbyyk/..kyyyyyk/..kykgykyk/..kb.kykyk/..k..kyk.k/......k"),
    "drop_far": (10,16,
        "...kkk/..kmmpk/.kmtck/.kctk/.kbyk/.kyyk/kbyyk/kk.ky/....k"),
    "fist": (14, 15,
        ".kkkk/kpppmk/kpmmyk/kmcyyyk/.kkykyk/..kyybk/...kkk"),
    "fist_far": (10,16,
        "..kkk/.kmmpk/.kcyk/.kyyk/.kbk/..k"),
    "pass": (14, 16, ".kkk/kppmk/kmmcyk/.kkyyyk/...kbyk/....kk"),
    "tuck": (13,15, ".kk/kpmk/kcbyk/.kyyk/..kk"),
}


def bird(chest, wing, face, hx, hy, near=None, far="planted", tail="rest", back=None):
    p = Cel(SKY)
    if back:
        p.paint(*FAR[back])
    p.paint(*TAIL[tail])
    if far == "planted":
        p.paint(13,19,".kkk/.kctk/.kbk/.kgyk/.kbkk")
    elif far:
        p.paint(*FOOT[far])
    p.paint(*CHEST[chest])
    if near:
        p.paint(*FOOT[near])
    else:
        p.paint(17,19,".kk/kcck/kkyk/kygyk/kbk.kb")
    p.paint(*WING[wing])
    p.paint(hx, hy, HEAD[face])
    return p.image


# Slot order is shared across both species. The standing bird uses one talon,
# the second bites under a folded wing, the third jumps with both feet clear.
EAGLE_POSES = (
    (
        ("brace","fan","stare",13,8,"rake"),
        ("brace","half","stare",14,9,"curl"),
        ("stand","swept","shut",12,9,"withdraw"),
        ("stand","low","watch",12,8),
        ("stand","fold","watch",13,9),
        ("brace","fan","stare",12,8,"short"),
        ("brace","half","shut",12,10,"clutch"),
        ("stand","fan","stare",9,7,"high"),
        ("brace","swept","stare",13,10,"low"),
        ("stand","half","shut",12,8,"liftback"),
    ),
    (
        ("reach","low","bite",17,11),
        ("reach","low","clamp",16,12),
        ("brace","swept","shut",14,10),
        ("stand","fold","watch",12,8),
        ("stand","fold","watch",13,9),
        ("reach","low","bite",14,12),
        ("brace","low","lower",13,12),
        ("stand","swept","rise",17,7),
        ("reach","low","lower",17,13),
        ("brace","fold","clamp",14,8),
    ),
    (
        ("lift","flare","stare",13,6,"pounce","double","air","rise"),
        ("glide","fan","watch",14,8,"curl","double","lift","rear"),
        ("glide","down","shut",13,8,"pass","fist_far","fan"),
        ("brace","half","stare",13,10,"withdraw"),
        ("stand","fold","watch",13,9),
        ("lift","flare","stare",13,7,"short","double","air","rise"),
        ("glide","down","shut",13,9,"clutch","fist_far","lift"),
        ("lift","flare","stare",9,6,"high","double","fan","rise"),
        ("glide","fan","stare",13,9,"low","double","lift","rear"),
        ("glide","fan","watch",13,7,"liftback","fist_far","fan"),
    ),
)


# Empty ground lets the claws fold up. Keep the bright edge of the
# short outer wing separate from the far wrist and the gripping toes.
# The full spread above the warning and over an occupied mark is unchanged.
EMPTY_RETURN = (
    # Close over the mark, with both fists clear of the breast.
    (10, 7,
        "kk.....kk/kmpk..kck/kkppkkcck/.kcmppkkkk/"
        "kkctkmpsspk/kcttkmppkkk/ktttkpkrkgyk/"
        ".kttkmpmpkyk/kctttkmppk.b/.ktctkpppk.k/"
        ".kktkkpmmk/.kmtkmcyyyk/.kckkkykyyk/"
        ".kyyk.kybk/.kbk..kkk/..k"),
    # Drive the near wrist down. The far foot folds up behind it.
    (10, 7,
        ".....kkkkk/....kmpsspk/..kkkmppkkk/.kctkpkrkgyk/"
        ".kttkmpmpkyk/..kkkmpppk.b/.kmppkpspk.k/"
        ".kppckpppk/kmmpctkpmk/kmpctkkpyk/kctctkcyyk/"
        "ktctkykkyk/kttkkbk.kk/ktkk.k/kk"),
    # Recover the primaries above the shoulder, feet under the chest.
    (10, 6,
        "kk/kmpk...kk/.kmppkkck/.kkmppkck/"
        "kctkmppkkk/.kttkmpsspk/.kctkmppkkk/"
        ".kttkpkrkgyk/kkctkppmpkyk/kmkctkmppk.b/"
        ".kcttkpppk.k/..ktkkmmpk/...kkpmyk/"
        "....ykcyyk/....kk.kbk/........k"),
    # Drop the near foot and open a dark wedge below the pale shoulder.
    (10, 8,
        ".....kkkkk/....kmpsspk/.kkkkmppkkk/kcttkpkrkgyk/"
        "ktttkmpmpkyk/.kkttkmppk.b/..kmpkpspk.k/"
        ".kmpmkpppk/.kmpctkpmk/kmppctktck/kmcttkmpmk/"
        "kcttkkcyyk/ktkkbykkygk/kk..kk.kkbk/.........k"),
)

def empty_return():
    poses = []
    for x, y, pixels in EMPTY_RETURN:
        cel = Cel(SKY)
        cel.paint(x, y, pixels)
        left, top, right, bottom = cel.image.getbbox()
        assert left >= 10 and right <= 22 and top >= 6 and bottom <= 24
        poses.append(cel.image)
    return poses


def flight():
    # Airborne only during the existing marked stoop. The leading toe on the
    # fourth drawing is (20,25). On the fifth, the empty fist stays above it.
    return [bird(*pose) for pose in (
        ("glide","flare","watch",14,8,"pass","fist_far","air","rise"),
        ("lift","down","stare",14,7,"fist","fist_far","lift","rear"),
        ("dive","knife","dive",15,11,"tuck",None,"dive"),
        ("glide","flare","stare",14,9,"drop","drop_far","air","rise"),
        ("glide","fan","stare",14,10,"fist","fist_far","lift","rear"),
        ("bank","bank","watch",13,7,"pass","fist_far","bank","bank"),
    )] + empty_return()


# The tail is a counterweight. In the flat snap it uncoils backwards.
# In the downward pinch it rises. A rearing bite presses it to the ground.
CURL = {
    "rest": (8,14, "k/km/.kp/.ktmm/..kdt"),
    "open": (6,14, "km/.kp/.kmmk/..ktmpmmk/....kkdtmm"),
    "trail": (5,15, "kmk/.kpmk/..ktmpmk/...kkdmmmk/......kk"),
    "whip": (3,14, "kk/km/.kmk/..kmmkk/....kmtmmmk/......kkddmmk"),
    "high": (5,11, "k/km/.km/.kmt/..kmp/..ktmmk/...kmmmk/....kkdtmm"),
    "flag": (6,12, "k/km/kmm/.kmk/.ktmk/..kmmpmk/...kkdtmmk"),
    "arch": (7,13, "k/km/.km/.kmmk/..ktmmm/..kkdmm"),
    "low": (4,14, ".kk/kp/km/.kmmkk/..ktmppmk/...kkddmmmk"),
    "flat": (3,18, "kk........kk/km.......kpmk/.kmkk..kpmkk/..kmmmtmk/....kkk"),
    "spring": (6,14, "..kkk/.kmmk/kp/km/kdmmm/.kdtmmmk/..kkkddmk"),
}
# Legs begin at the current hip or shoulder rather than at a moving head.
# The heel on x12,22 stays on the same support pixel during all three bites.
HIND = {
    "plant": (10,18, "..kpm/.kmppt/.ktmk/kpmk/k.mmk"),
    "load": (10,18, "..kpm/.ktmpk/.kmtmk/kpmk/k.mmk"),
    "brace": (10,17, "...kkk/..kpmmk/.kmpmtk/.ktmkk/kpmk/k.mmk"),
}
FRONT = {
    "rest": (16,18, "...kkk/mdkmk/kmk.mk/kpmk.km/.k.mk.k"),
    "long": (16,17, "...kkk/..kppmk/.kmdpdk/kmk.kmk/kpmk.km/.k.mk.k"),
    "bent": (16,18, "...kkk/..kpmkk/.kmmkd/kpmk.km/.k.mk.k"),
    "brace": (16,19, "..kpmkk/.kmtkd/kpmk.km/.k.mk.k"),
    "rise": (17,15, "..kk/.kpmk/kmpdmk/kmk.ktk/kmpk.kk/.kk"),
    "up": (17,14, ".kkk/kmpmk/kmkdmk/.kmpkkmk/..kk..k"),
    "fold": (17,16, ".kkk/kmpdk/kmktmk/.kpmkk/..kk"),
}
SPINE = {
    "run": (12,15, ".....kkkk/..kkppmtmk/.kmppttmmk/kdtpmmmpmdk/.kmmmdmmtk/..kkkkkk"),
    "snap": (12,16, ".....kkkkk/..kkppmmmtk/.kmmttppmmdk/ktpmmpmmtkk/.kmmdkkk/..kkk"),
    "dip": (12,16, "..kkkk/..kpppkk/.kmtmtmmkk/kpmmmpptmmk/.kmdmmdmmk/..kkkkkkk"),
    "bend":(12,17, "...kkkk/.kkpmppkk/kmpmtmtpmk/kmmptmmmddk/.kkkkkkkk"),
    "rear":(12,12, "......kkk/.....kpmmk/.....kmtmk/....kmptmk/...kmpmtmk/..kpmmpmk/.kmtmdmk/kpmmmkk/.kkkk"),
    "rise":(12,13, "......kkk/.....kmpmk/....kpmmtk/...ktmmptk/..kpmptmk/.kpmtmmk/kmtmmmk/.kkkkk"),
    "pull":(12,14, "......kkk/....kkpmmk/...kmpmtmk/..kpmtppmk/.ktppmmmdk/kmmmdmmk/.kkkkkk"),
    "rest":(12,15, "....kpmk/.kkpmtmk/mptmtmd/dppmmdk/mmmdpmt/kmmmkk"),
}
# The yellow and amber pair stays on the skull. Leave a dark row between
# the bright iris and the peach-colored interior of the open mouth.
JAW = {
    "wide": ("..kkk/.kppmkkk/kpmkyakmk/tmmkkkmmk/mmdjoosk/.mkjo~~~"
             "/..kfoommk/...kkkkk"),
    "open": ("..kkk/.kppmk/kpmkyakk/tmmkkmmmk/mmdjoskk/.mkjo~~k/..kffmmk/...kkkk"),
    "clamp": ("..kkk/.kppmkk/kpmkyakk/tmmkkmmmk/mmdjjjjkk/.kdffmmk/..kkkkk"),
    "shut": ("..kkk/.kppmk/kpmkyakk/tmmkkmmk/mmdffmk/.kkkkk"),
    "blink": ("..kkk/.kppmk/kpmttmkk/tmmkkmmk/mmdffmk/.kkkkk"),
    "low": ("..kkk/.kppmk/kpmkyakk/tmmkkmmk/mmdjopmmk/.kdjoskkk/..kfo~~k"
            "/...kfmkk/....kkk"),
    "pin": ("..kkk/.kppmk/kpmkyakk/tmmkkmmk/mmtjjmpmk/.kdfjjmmk/..kkffkk/...kkkk"),
    "lift": ("......kkk/...kkkmpk/.kppmpmk/kpmkyak~~/tmmkkjo~~"
             "/mmdjoopmk/.kdfmmmk/.kkkkkk"),
    "grab": ("......kk/..kkkmpmk/.kpmkmmkk/kpmkyakk/tmmkkjffk/mmdffmk/.kkkkk"),
}


def lizard(tail, back, legs, fore, mouth, hx, hy):
    p = Cel(MOSS)
    p.paint(*CURL[tail])
    p.paint(*SPINE[back])
    p.paint(*HIND[legs])
    p.paint(*FRONT[fore])
    p.paint(hx, hy, JAW[mouth])
    return p.image


LIZARD_POSES = (
    (
        ("whip","run","load","long","wide",19,13),
        ("trail","snap","load","bent","clamp",18,14),
        ("open","pull","plant","long","open",14,12),
        ("arch","pull","plant","rest","blink",15,11),
        ("rest","rest","plant","rest","shut",16,13),
        ("whip","run","load","long","wide",14,13),
        ("trail","snap","load","bent","clamp",14,15),
        ("whip","rise","brace","rise","lift",19,9),
        ("flag","dip","load","brace","low",19,16),
        ("spring","pull","plant","fold","grab",16,11),
    ),
    (
        ("high","dip","load","brace","low",19,15),
        ("flag","bend","load","brace","pin",18,16),
        ("arch","snap","plant","bent","shut",17,15),
        ("open","pull","plant","long","blink",15,11),
        ("rest","rest","plant","rest","shut",16,13),
        ("high","dip","brace","brace","low",16,15),
        ("flag","bend","load","brace","pin",16,16),
        ("arch","rise","brace","rise","lift",19,10),
        ("high","bend","load","brace","low",19,17),
        ("open","pull","plant","long","shut",16,12),
    ),
    (
        ("flat","rear","brace","up","lift",19,9),
        ("low","rise","brace","rise","grab",18,10),
        ("spring","pull","brace","fold","shut",16,11),
        ("open","dip","load","bent","blink",16,14),
        ("rest","rest","plant","rest","shut",16,13),
        ("flat","rear","brace","up","lift",16,9),
        ("low","rise","brace","rise","grab",15,10),
        ("flat","rear","brace","up","lift",19,8),
        ("flag","dip","load","brace","low",19,16),
        ("spring","rise","brace","fold","grab",16,10),
    ),
)


def frames(name, rest, variant):
    """Return ten 32×32 RGBA cels. Supply the unmirrored source centered at (16,16)."""
    if rest.mode != "RGBA" or rest.size != (32,32):
        raise ValueError("Expected a centered 32×32 RGBA body")
    if variant not in (0,1,2):
        raise ValueError("Expected performance 0, 1 or 2")
    if name == "sky_sari":
        result = [bird(*spec) for spec in EAGLE_POSES[variant]]
    elif name == "brocchinia_sentinel":
        result = [lizard(*spec) for spec in LIZARD_POSES[variant]]
    else:
        raise ValueError(name)
    # Let the last primary or tail tip catch up with an otherwise exact
    # copy of the shared rest. This avoids changing the support feet on return.
    settle = Cel(SKY if name == "sky_sari" else MOSS)
    settle.image = rest.copy()
    if name == "sky_sari":
        settle.paint(7, 19, ".kmpctctk/.ktctttk/kctttkk/kctkk~/kkk")
    else:
        settle.paint(7, 14, "km~/.kmk/..kp")
    result[4] = settle.image
    return result
