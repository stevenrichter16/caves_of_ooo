"""W02 and W05. The pale jaw and the indigo nip.

Each part starts at (left, top) on a 32-pixel cell. A slash starts a new
row. A dot exposes the drawing below. The opening cel is already at contact.
Only the attack cels turn. In the recovery the nose crosses the chest before
returning to the original east-facing body.
"""
from PIL import Image, ImageOps


def _palette(**inks):
    return {key: (*bytes.fromhex(color), 255) for key, color in inks.items()}


# The same inks as the living bodies. Use the deep red under the fox's
# pale muzzle, with the amber glint saved for the eye. Keep the lizard's
# pink mouth separate from the stronger yellow crest of the throat.
_SORREL = _palette(k="161b18", t="463424", a="974a29", b="705834", c="967846",
                   m="d49042", p="f0c850", q="ded2b4", r="c44925", o="ef762e",
                   i="ddbe93", h="ffc976", e="fff0c2", d="802a23")
_INDIGO = _palette(k="151522", t="292760", a="4149bb", c="8ba8fc", f="dedbed",
                  b="b74719", m="ff9b2e", s="ffce41", e="fffec1",
                  r="972e47", p="f28976")


def _paint(ink, *parts):
    frame = Image.new("RGBA", (32, 32))
    for left, top, rows in parts:
        for y, line in enumerate(rows.split("/"), top):
            for x, key in enumerate(line, left):
                if key != ".":
                    assert 0 < x < 31 and 0 < y < 31
                    frame.putpixel((x, y), ink[key])
    return frame


# W02. The brush lags behind the shoulders, leaving the pale chin as
# the first and largest patch of light. The hind paws tuck at the apex.
_BRUSH = {
    "trail": (16, 10, ".....kk/....kiqk/...kriqk/..krrok/.kordk/kdrdk"),
    "stream": (15, 11, "......kk/.....kiqk/....kriqk/..kkorok/.korrdk/kdrdkk"),
    "fall": (16, 12, "....kk/...kiqk/...kiqk/..krok/.krrdk/kordk/kdrk"),
    "tall": (17, 10, "....kk/...kqqk/...kiqk/...kork/..krrdk/..kordk/.krrdk/kdrdk"),
    "curve": (16, 12, ".....kk/....kiqk/....kiqk/...kork/..krrdk/.kordk/kdrdk"),
    "lash": (14, 14, ".......kk/.....kkiqk/...kkoriqk/.kkorrdkk/kdrddkk"),
    "flag": (17, 13, "....kk/...kiqk/...kiqk/..kork/.krrdk/kordk/kdrk"),
}

# Four legs. The following names describe the leading foot, which stays
# behind the jaw even in the low strike. The far paws remain in shade.
_TRACKS = {
    "flight": (11, 15, "...kk.ttk/..ktkk.kkk/..kcbk.ktbk/..kmtkk..kmk/..kk.ktk..kk/.....kck/......kk"),
    "drop": (10, 17, "...kk..ktbk/..kck..ktkk/..kbk..tk.kmk/...kmkktk..kk/..kck.kk/.kmmk/.kkk"),
    "reach": (10, 18, "...kck.ktkbk/..kbk..tk.kbk/..kmk.ktk..kmk/.kck..kk....kk/"
                      "kmmk/kkk"),
    "spread": (11, 18, "...kck...ktbk/...kbk..ktkbk/..kck..ktkkmk/.kmk...tk.ktk/"
                       ".kk....k..kmk/..........kk"),
    "plant": (10, 17, "...kkk...ktk/..kcbk..ktkbk/..kmkk..ktkck/..kckk..tk.kmk/"
                      "..kbkk..tk.kmk/.kmk....k..kk/kkk"),
    "kneel": (10, 18, "..kcbk..ktkbk/..kbkk..tkmk/..kmkk..tkkk/.kmk.k..k.bk/"
                      ".kk..k..k.mk/..........kk"),
    "coil": (11, 18, "..kcbk..kbk/..kmkk.ktbk/..kckk.ktkk/.kmk.k.k.bk/"
                     "kmk..k.k.mk/kk......kk"),
    "stand": (11, 18, "..kcbk..kbk/..ktkk.kkmk/..kmkk.ktkk/..kckk.ktkk/"
                      "km.k.k.k.mk/kk......kk"),
}

_BACK = {
    "arc": (10, 12, "...kkkkk/..kroohok/.kohoorrk/kqoordrdk/.kcrdttk/..ktkkk"),
    "land": (10, 13, ".....kkk/...kkrook/..khoorrdk/.khoorrrdk/kqordttkk/.kctktk/..kk"),
    "stalk": (11, 14, ".....kkk/...kkoork/.kkhoorrk/kohoorrdk/kqordrdk/kctttkk/.kkkk"),
    "brace": (11, 14, "...kkkkk/..khoorok/.kohoordk/kqoordrdk/kcrrtttk/.kktkkk"),
    "compact": (12, 15, "...kkk/..krook/.khoorrk/kqordrdk/kcrttdk/.kkkkk"),
    "spring": (10, 12, ".kkk/khook/khorkkk/khoorrok/kqroorrdk/kcordrdk/.kttttk/..kkkk"),
    "rise": (10, 13, ".kkk/khohk/khorkkk/khoorrok/kqroordk/.kcordrdk/..kttttk/...kkkk"),
}

# The upper muzzle is a bright wedge hanging over the dark fork. The
# lower jaw begins under the ear and closes upward into the same cheek.
_SNOUT = {
    "leap": (3, 8, ".......k/.......kk..kk/.......khkkk/.......korqk/......kkhrok/....kkkhhork/"
                   "..kkakpkroh/keeeeeaqqho/kkkkeeqqqc/...kkkdrrqk/....kdrrqk/..keeeeqk/...kkkkk"),
    "snap": (3, 10, ".......k/.......kk..kk/.......khkkk/.......korqk/......kkhrok/.....kkhhork/"
                    "...kkakpkroh/.keeeeaqqho/keeeeeeqqc/.kkkkeeqk/....kkkk"),
    "low": (3, 11, "......k/......kk..kk/......khkkk/......korqk/......khrok/.....kkhhor/"
                    "...kkkpkro/.kkeeaqqhk/keeeeeqcck/kk.kdrrqk/..keeeqk/...kkkk"),
    "drag": (3, 12, ".....k/.....kk...kk/.....khkkkk/.....korqk/....kkhrok/...kkhhork/"
                    ".kkakpkroh/keeeeaqqhk/keeeeeqqc/.kkkeeqk/...kkk"),
    "up": (3, 9, "......k/......kk..kk/......khkkk/.....kkorqk/.kkkkkhrok/keeeakpkor/"
                "kkeeeaqhh/...kkdrqk/..krrrqk/.keeeqk/..kkkk"),
    "lock": (3, 10, "......k/......kk..kk/......khkkk/.....kkorqk/.kkkkkhrok/keeeakpkor/"
                    "keeeeaqhh/.kkeeeqk/...kkqck/.....kk"),
    "pull": (8, 10, "....k/....kk.kk/....khkkk/....korqk/...kkhrok/..kkhhork/"
                    ".kakpkroh/keeeaqho/kkeeeqck/..kkqkk"),
    "bow": (10, 11, "...k/..kk..kk/..khkkk/..korqk/..khrok/.kkhhork/.kpkrooh/"
                  "keeakqho/keeeeqc/.kkekk"),
    "wind": (9, 10, "...k/..kk..kk/..khkkk/..korqk/..khrok/.kkhhork/.kpkrooh/"
                   "keeakqho/keeeeqc/.kkekk"),
    "empty": (10, 9, "...k/..kk..kk/..khkkk/..korqk/..khrok/.kkhhork/.kpkrooh/"
                    "keeakqho/kkeeeqc/..kdrqk/.keeqk/..kkk"),
    "peck": (10, 11, "...k/..kk..kk/..khkkk/..korqk/..khrok/.kkhhork/.kpkrooh/"
                     "keeakqho/kkeeqqc/.kdrqk/.keeqk/..kkk"),
    "flinch": (10, 8, "....k/....kk..kk/....khkkk/....korqk/...kkhrok/.kkkpkor/"
                      "keeeaqhh/kkkdrqck/.keeqck/..kkk"),
    "drop": (10, 13, "....k/....kk..kk/....khkkk/....korqk/...kkhrok/..kkpkor/"
                     ".keakqhh/keeeeqck/.kkekk"),
    "brace": (10, 9, "....k/....kk..kk/....khkkk/....korqk/...kkhrok/.kkkpkor/"
                     "keeeaqhh/.kkeeqck/..kkk"),
    "duck": (10, 11, "..k....k/..kk..kk/..khkkk/..korqk/.kkhrok/.khhork/"
                     ".kpkroo/keakqho/keeeeqc/.kkekk/..kk"),
}


def _fox(snout, back, tracks, brush):
    return _paint(_SORREL, _BRUSH[brush], _TRACKS[tracks], _BACK[back], _SNOUT[snout])


def _fox_steps(take):
    return (
        # Chest lifts over folded wrists. Front toes brake on the clamp.
        (("leap", "arc", "flight", "trail"), ("snap", "land", "drop", "stream"),
         ("pull", "brace", "coil", "fall"), ("bow", "compact", "stand", "curve"),
         ("empty", "brace", "coil", "flag"), ("duck", "compact", "stand", "curve")),
        # The leading foot skims the ground. Haunches stay low.
        (("low", "stalk", "spread", "tall"), ("drag", "brace", "reach", "curve"),
         ("pull", "stalk", "kneel", "flag"), ("wind", "compact", "coil", "fall"),
         ("peck", "stalk", "kneel", "curve"), ("drop", "compact", "stand", "fall")),
        # Push up through the shoulder, keeping both hocks under the tail.
        (("up", "spring", "plant", "lash"), ("lock", "rise", "plant", "trail"),
         ("pull", "brace", "kneel", "tall"), ("bow", "compact", "coil", "fall"),
         ("flinch", "rise", "plant", "lash"), ("brace", "rise", "plant", "trail")),
    )[take]

# The upper diagonals carry the chin through the corner beside a boot.
# The low pair carry it around the hood. Keep the ears and foreleg inside
# the approach so a neighboring creature never becomes a second target.
_HIGH_FOX = (
    (11, 13, "....kkkk/...khoork/..kohoordk/.kqroorddk/.kcrdttktk/"
             "..kttk..ktk/.kck....kck/.kmk.....kmk/.kk.......kk"),
    (17, 17, ".kk/..ktk/..kmk/...kbk/...kmk/....kk"),
    (18, 12, ".....kk/....kiqk/....kqqk/...krork/..krrdk/.kordk/kdrdk"),
)
_UP_FOX = (
    (11, 11, "....kkk/...khoork/..khoorrk/.kqroordk/kc.ktrdk/kb.kkttk/"
             "kmk.kb.k/.kk.kmkk/....kk.bk/.......kmk/........kk"),
    (16, 14, ".....kk/....kiqk/....kqqk/...krork/..krrdk/.kordk/kdrdk"),
)
_LOW_FOX = (
    (10, 12, ".......kkkk/.....kkrook/....kohoork/...khoorrdk/..kqordrdk/.kqcrttkbk/"
             "kqk.ttk.kmk/kk..kck..ktk/....kmk..kmk/....kk...kk"),
    (17, 8, ".....kk/....kiqk/....kqqk/...krork/..krrdk/.kordk/kdrdk"),
)
_DOWN_FOX = (
    (10, 11, ".....kkk/...kkorrk/..khoorrdk/..khoorddk/.kqorrttbk/kqkrttkkbk/"
             "kmkkttk.kmk/kk.kmkk..kk/...kk.k"),
    (16, 8, ".....kk/....kiqk/....kqqk/...krork/..krrdk/.kordk/kdrdk"),
)
# Free diagonals lead with the shoulder and jaw. In a crowd the
# narrow turn leaves room for bodies on either side of the target.
_HIGH_FOX_OPEN = (7, 8, ".....kk/...kkohkk/..khoorrok/..khooorddk/..kqorrddkk/.ktkcrtttbk/"
                   "kck.kttk.ktk/kmk..kk..kmk/kk...ktk..kk/.....kmk/.....kk")
_LOW_FOX_OPEN = (12, 14, ".....kkk/...kkroork/..khoorrdk/..khoordtbk/..koorrk.tk/.kcordk..kmk/"
                    "kcrtttk..kk/.kkkcbk/....kbk/....kck/....kmk/...kmk/...kk")
_TURNS_FOX = {
    7: (*_UP_FOX, (10, 4, "...kk/...kek/.kkkek....k/kekkeek..kk/.ke.kee.kqk/"
                          ".kekdqqkork/..keqapkhrk/..kkqkhoork/...kqhoork/...kqordk")),
    9: (_UP_FOX[0], (16, 13, ".....kk/....kiqk/....kqqk/....krok/...krrk/..kork/.kdrk"),
        (10, 4, "...kk/..keek/..keek....k/..kqeek..kk/..kqeek.kqk/"
                "..kqqqakork/..kkqapkhrk/...kqkhhork/...kqhoork/...kqordk")),
    10: (*_HIGH_FOX, (4, 4, "kkk/.kek/..kek/.k.ke/..e.ek/...qrdk......k/....eqkpkhhrqk/"
                            ".....kqkhhrok/.....kqhrork/......kroork/......kqordk/.......kk")),
    20: (*_HIGH_FOX[:2], (17, 11, ".....kk/....kiqk/....kqqk/...krork/..krrdk/.kordk/kdrdk"),
         (4, 4, "kkk/.kek/.keek/..keq/..keek/...kqqk......k/....eqkpkhhrqk/.....kqkhhrok/"
                ".....kqhrork/......kroork/......kqordk/.......kk")),
    8: (*_DOWN_FOX, (9, 15, ".k.........k/.kk.......kk/.khk.....kqk/.krokk.kkrok/.khhohhhohk/"
                            "..korohork/..kpkoroqk/..kaqkhkpk/..kqeqqak/..keeqqk/"
                            "..keekdrek/...kek.kek/...kek..kk/...kk")),
    18: (_DOWN_FOX[0], _BRUSH["tall"],
         (9, 15, ".k.........k/.kk.......kk/.khk.....kqk/.krokk.kkrok/.khhohhhohk/"
                 "..korohork/..kpkoroqk/..kaqkhkpk/..kqeqqak/..kqeeqk/"
                 "..keeqk/...keeqk/....keek/.....kk")),
    11: (*_LOW_FOX, (3, 15, "........k/........kk/........khk/........krok/........khhrk..kk/"
                            "........khohkkkqk/........khrohoork/.......kpkh/......eaqh/"
                            "....keeqk/...keedr/..kek.qk/kke..ek/.kk..k")),
    19: (_LOW_FOX[0], _BRUSH["tall"],
         (3, 15, "........k/........kk/........khk/........krok/........khhrk..kk/"
                 "........khohkkkqk/........khrohoork/.......kpkh/......eaqh/....keeqk/"
                 "...keeqk/..keeeqk/kkeeqqk/.kk")),
    # A quarter turn brings the wedge under both ears before release
    # into the original drawing. The far tip of the brush trails the hip.
    12: ((17, 13, "....kk/...kiqk/...kiqk/..krok/.krrdk/kordk/kdrk"),
         (11, 10, "k.......k/kk.....kk/kqkk.kkqk/korhkhrak/.khoorhk/.kpkrokpk/"
                  ".kqahekqk/.kqeeeqk/..keekkk/..kqkkmk/.kckkkbk/.kmk.kck/..mk.kmk/..kk.kk")),
    13: (_BRUSH["fall"], _TRACKS["coil"], _BACK["compact"],
         (10, 10, "...k/..kk..kk/..khkkk/..korqk/..khrok/.kkhhork/.kkkrooh/keeakqho/keeeeqc/.kkekk")),
    14: (_BRUSH["stream"], _TRACKS["coil"], _BACK["rise"],
         (10, 6, "..kk/..kek/..keek...k/.kqkeekkkk/kekdeeqrok/.kerraqhkk/.keeqpkohk/"
                 "..kkqhhork/...kqhoork/...kqcrdk")),
    15: (_BRUSH["fall"], _TRACKS["stand"], _BACK["rise"],
         (10, 7, "..kk/..kek/.keeek...k/.kqeeekkkk/.kqeeeqrok/..kqkaqhkk/..kqqpkohk/"
                 "..kkqhhork/...kqhoork/...kqcrdk")),
    16: (_BRUSH["tall"], _TRACKS["stand"], _BACK["stalk"],
         (10, 12, "....k/...kk/...khk....k/...krkk..kk/..khhohkkqk/.kkphhork/kqeaqqrk/"
                  "keeedrqk/keek.dek/kek.keek/kk..kkk")),
    17: (_BRUSH["curve"], _TRACKS["stand"], _BACK["compact"],
         (10, 13, "....k/...kk/...khk....k/...krkk..kk/..khhohkkqk/.kkphhork/kqeaqqrk/"
                  "keeeeqqk/keeeqkk/kqekk/kk")),
    21: ((15, 9, ".....kk/....kiqk/....kiqk/...korok/.kkorrk/kdrddk/..kkk"),
         _HIGH_FOX_OPEN,
         (3, 3, ".......k/.kek...kk/.kek...khk...k/..keekkorkkkqk/...keeaakkhrk/"
                ".kk.keekpkho/.kerdrkqhhoh/..keeeqqor/...kkkkqc")),
    23: ((15, 8, "....kk/...kiqk/...kiqk/...korok/..korok/.korrdk/kdrddk/..kkk"),
         _HIGH_FOX_OPEN,
         (3, 3, ".......k/.kek..kk/.keek.khk...k/..keekkorkkqk/...keeakkkrok/...keekpkhoh/"
                "....keeqhhor/.....kkqor/.......kc")),
    22: ((17, 10, "...kk/..kiqk/..kiqk/.korok/korrk/kdrdk"),
         _LOW_FOX_OPEN,
         (3, 16, ".......k/.......kk/.......khk/.......kork....kk/.......khhhkkkqk/"
                 "......khhohorok/.....kkkhhork/....kakpkroh/...keeaqqhqk/..keeedrqqk/"
                 ".keek.krqk/kek..keeqk/kek...kkk")),
    24: ((17, 11, "....kk/...kiqk/..kriqk/.korok/korrk/kdrdk"),
         _LOW_FOX_OPEN,
         (3, 16, ".......k/.......kk/.......khk/.......kork....kk/.......khhhkkkqk/"
                 "......khhohorok/......kkhhork/.....kkkhhoh/....kakpkqh/...keeeqqck/"
                 "..keeeqqkk/keeeeqk/kekk")),
    # Release straight up, straight down, high diagonal, low diagonal.
    # Fold the leading paw as the far hock drops. The brush follows the
    # shoulder one beat later, before the animal turns home.
    25: ((10, 8, ".kk....k/.kek..kk/.keekkqk/.keeeakrk/.kqakpkok/.kkqkhork.kk/..kqhorok.iq/"
                 "..kqorrdkiqk/..kqorrdkrrk/.kmkttrrdok/.kmk.kbddk/..kk.kmtktk/.....kk.kbk/"
                 "........kmk/.......kmk/.......kk"),),
    26: ((10, 10, ".........kk/........kiqk/........kiqk/....kkkkork/...kohoorrk/k.khoorrrdk/"
                  "kkkrrrttbk.k/khkttk.kbkkq/krokkkkrokk/khhhohhrktk/.kpkorqkkmk/.kaqkhkpkmk/"
                  ".keeqqak.kk/..keeek.ktk/..keek.kmk/...kk..kk"),),
    27: ((9, 6, "kk....k/kek..kk...k/.keekhk..kk/.keeakrkkqk/.keakpkrok/..kqkhhok.kk/"
                "..kqqorrkkiqk/...khoorrkiqk/...khoorrrok/..kkqoordrdk/.kcktrrdkkk/"
                ".kmk.kttk.ktk/..kk.kbkk.kbk/.....kmk..kmk/.....kk..kmk/.........kk"),),
    28: ((10, 12, ".........kk/........kiqk/........kiqk/.k...kkkorok/.kk.khoorrdk/.khkorrrdk/"
                  ".kroktttk..k/.khrkk.tk.kk/khhorkkorkqk/khhkroorkkk/kkpkhhorkmk/kaqqqck.kmk/"
                  "keeeqk..kk/keekk"),),
}


# W05. Keep the same two thin brow spines, angular elbows and low tail as
# the standing animal. The rear pad occupies x14–16 on row 23 throughout
# the level nip. At least one column of ground separates it from the tail.
_HIP = {
    "set": (13, 16, "...kkk/.kaccakck/kttaaaaaak/.kkttta.ka/.kakack/..kakack/..katac/.kca.kkaccf"),
    "push": (13, 16, "..kkkk/.kacccack/kttaaaaaak/.kkttta.ka/.kakack/..kakack/..katac/.kca.kkaccf"),
    "splay": (13, 16, "...kkk/..kccaack/.kttaaaaak/.kkttta.ka/.kakack/..kakack/..katac/.kca.kkaccf"),
    "rise": (13, 15, "...kk/...kcck/.kacaaack/kttaaaaaak/.kkttta.ka/.kakack/..kakack/..katac/.kca.kkaccf"),
    "bend": (13, 16, "...kkk/..kcccack/.kttaaaaak/.kkttta.ka/.kakaak/..kakack/..katack/.kca.kkaccf"),
}

# Open the triangle behind the wrist. The free elbow gives before the
# belly does. Let a single toe catch the light beneath the dark fold.
_ELBOW = {
    "plant": (8, 16, "...kack/...kaak/..kaktk/.kak.ktk/.ka...k/.kaak/.kaac"),
    "point": (8, 16, "....kck/...kack/..katkk/.kak.k/.ka..k/.kaak/.kaac"),
    "dash": (8, 15, "....kck/...kack/..kaatk/.kak.tk/.ka..tk/.ka..kk/kak/kcaak"),
    "brace": (8, 16, "....kk/...kack/..kakk/.kak.tk/.ka..tk/.kaak.k/.kaac"),
    "lift": (8, 14, "....kck/...kack/...katk/..kaktk/..ka.tk/.kak.kk/.ka/..kaak/.kcaak"),
    "fold": (8, 16, "....kk/...kack/..kaktk/.kak.tk/.ka..kk/..kaak/.kaac"),
}

_STERNUM = {
    "drive": (8, 13, "....kkk/...kccck/..kccaaak/.kccaaattkk/.kaaattkk/..kttkk"),
    "low": (9, 14, "....kk/...kack/..kccaak/.kccaaaak/.kaaattkk/..kttkk"),
    "whip": (9, 15, "....kk/..kccck/.kccaaak/.kaaattk/..kttkk"),
    "high": (9, 12, "....kk/...kack/..kccaak/.kccaaaak/.kaaattkk/..kattkk/...kkk"),
    "fold": (10, 15, "...kk/..kcck/.kccaak/.kaaattk/..kttkk"),
}

# The rusty mouth has a thin cool lower edge. Let the bite close before
# flashing the amber throat. The pale points bend back against the collar.
_BROW = {
    "dart": (3, 9, ".......f/.......ck/......kck....f/....kkcck..kc/"
                   "....kaaacccck/..kkaakekaack/kacaaaataack/kkktkttrrttk/"
                   "......kprtak/..kaccaaaktk/....ktakssmk/........bmk"),
    "nip": (3, 11, ".......f/.......ck....f/......kck..kc/....kkcckcck/"
                   "...kkaaaccck/.kcaaakekaak/kaaaaaatack/kkktttttaak/......kssmk/.......bmk"),
    "cut": (3, 12, "........f....f/.......kck.kc/......kkccck/....kkaacck/"
                  "..kkaaakekak/.kcaaaatack/kaaaattrttk/kkk.kprrak/..kaaccaktk/...kkkkssk/.......bb"),
    "tug": (3, 11, ".......f.....f/......kck..kc/....kkcckcck/..kkaaaccck/"
                  ".kcaakekaak/kaaaaatack/kkttttaak/....kssmmk/.....kbmk"),
    "spring": (3, 7, ".......f/.......ck....f/.......ck..kc/....kkcckcck/"
                     "..kkaaaccck/.kcaakekaak/kaaaaatack/kkkkttttrk/"
                     "....krprtk/kaacccack/...kkkssmk/......kbmk"),
    "chop": (3, 10, ".......f/.......ck....f/.......ck..kc/.....kkcckck/"
                   "...kkaaaccck/..kcaakekaak/.kaaaaatack/kaaaattaak/kkkttssmk/....kkbmk"),
    "fold": (8, 10, "......f/.....kck...f/....kcck.kc/..kaaacckc/.kaakekaak/"
                    "kaaaatack/.ktttaak/..kbmssk/...kbmk"),
    "settle": (9, 12, ".....f/....kcc...f/.kaaacck.c/kaakekack/kaataackk/"
                      ".kkttack/..bmssk/...bkk"),
    "alert": (9, 8, ".....f/.....ck/....kcc...f/.kaaacck.c/kaakekack/kaataackk/"
                     ".kkttack/..bmssk/...bkk"),
    "empty": (10, 9, ".....f/.....ck/....kcc...f/..kaacck.c/.kakekack/kaataackk/"
                     ".krrttck/.kpcaktk/..kbmssk/...bmk"),
    "duck": (10, 12, ".....f/....kcc...f/.kaaacck.c/kaakekack/kaataackk/"
                     ".ktttack/..bmssk/...bkk"),
    "curl": (10, 12, ".....f/....kcc...f/..kaacck.c/.kakekack/kaataackk/"
                     ".krrttck/.kpcaktk/..kbmssk/...bmk"),
    "check": (10, 8, ".....f/.....ck/....kcc...f/..kaacck.c/.kakekack/kaataackk/"
                     ".ktttack/..bmssk/...bkk"),
}


def _gecko(brow, throat, fore, hip):
    return _paint(_INDIGO, _HIP[hip], _ELBOW[fore], _STERNUM[throat], _BROW[brow])


def _gecko_steps(take):
    return (
        # A dart from a planted pad. Only the throat and eye advance.
        (("dart", "drive", "plant", "push"), ("nip", "low", "point", "push"),
         ("fold", "drive", "brace", "set"), ("settle", "fold", "fold", "bend"),
         ("empty", "low", "plant", "splay"), ("duck", "low", "point", "set")),
        # Both elbows spread, then the animal turns the cheek outward.
        (("cut", "whip", "dash", "splay"), ("tug", "low", "dash", "bend"),
         ("alert", "high", "lift", "rise"), ("fold", "drive", "brace", "set"),
         ("curl", "whip", "brace", "splay"), ("duck", "low", "fold", "bend")),
        # Push up from the litter and snap down on the near arm.
        (("spring", "high", "lift", "rise"), ("chop", "drive", "plant", "push"),
         ("settle", "fold", "point", "bend"), ("fold", "drive", "brace", "set"),
         ("empty", "high", "lift", "rise"), ("check", "low", "brace", "set")),
    )[take]

# The spine tips sit behind the brow. Carry the point of the bite
# through the corner between the neighboring silhouettes, keeping the
# elbow and the sweep of the tail on this side of the corner.
_LIFT = (
    (10, 9, ".......kaak/.....kaacck/.kk.kccaatk/kaa.kcaakk/.kackaatk/"
            "..kcaaattk/.kckaatak/.ak.kttakk/.ak.kaatkaak/..k..kak..kk/"
            "....kkak/....kaaktk/....ka.kack/........kaccf"),
    (19, 11, "..kck/.kack/kaak/kak"),
)
_DESCENT = (
    (10, 9, "........kaccf/......kack/.....kaak/.....katk/.kk.kcaak.kk/"
            ".kakccaatkaak/.k.kcaaat..ak/..kcaattk...k/..kaattk/..kttkk"),
    (9, 17, "..kk/..kak/.kak/kak/ka/kcaak"),
    (17, 17, "..kak/.kack/.kak/..ka/...ak/..kac"),
)
_NORTHWEST = (
    (12, 10, "......kck/.....kack/....kcaak/..kkcatk/.kccaak/kccaaatk/"
             ".kaaattak/.kttataak/..kak.kak/..ka..katk/..ka..katk/"
             "..kac..kack/.......kaccf"),
    (11, 13, ".kak/kaak/kak/ka/kac"),
    (17, 12, "....kk/...kak/..kaak/.ka/kac"),
)
_SOUTHWEST = (
    (11, 10, ".........kacf/.......kack/......kaak/..kk.kaak/.kaakcatk.kk/"
             ".ka.kccatkaak/kakccaattk.ka/kkcaattkak..k/.kaattkkak/"
             ".kttkk..ak/......kack/......kkk"),
    (10, 14, "..ka/kka/ka/kaak"),
)
# Free diagonals lead with the shoulder and jaw. In a crowd the
# narrow turn leaves room for bodies on either side of the target.
_NORTHWEST_OPEN = (6, 9, "..........kk/.......kkack/.....kcccaak/...kkccaaatkk/.kkattattkaak/"
                    "kaak.kak.ktaak/ka..kaak.ka.kack/kac.ka..ka...kack/....kac.kac..kaccf")
_SOUTHWEST_OPEN = (12, 11, ".........acf/........ka/.......ka/......kak/.....kaak/....kccak.kk/"
                      "...kccaakkak/..kcaattk.ak/.kaaattkk.kc/.kattk/..kkaak/.....kaak/"
                      "......kak/.....kak/....kca")
_TURNS_GECKO = {
    7: (*_LIFT, (9, 4, "....kk/..kkkak/..kckak/..ka.kak....f/.kaakrak...c/"
                       ".kcarraackc/..kakekcck/..kbmkaacck/.kssmktaccckc/.kbmk.kcaack.f/"
                       "..kk...kak")),
    9: (_LIFT[0], (19, 12, "..kck/.kack/kaak/kak"),
        (9, 4, "....kk/...kack/..kcaak/..kaaakk....f/..kaatak...c/"
               "..kaaacackc/..kakekcck/..kbmkaacck/.kbsmktaccck/..kbk.kcaackf/"
               ".......kak")),
    8: (*_DESCENT, (9, 15, ".........f/.f......kc/..kc...kc/...kcckck/..kccaacck/"
                          "..kaakekaak/.kaaaataksmk/.kcaattakbmk/.kaattkraakk/"
                          "..kaakrpak/..kak.krck/...ak.kak/...ak..k/...kk")),
    18: (*_DESCENT, (9, 15, "........f/..f.....c/...c...kc/...kcckck/..kccaacck/"
                           "..kaakekaak/.kaaaataksmk/.kcaattakmbk/.kaattkakk/"
                           "..kaatak/..kaack/...kak/...kak/....kk")),
    10: (*_NORTHWEST, (4, 4, "kkk/.kck/..kak/.k.ka/..c.ak/...arpk......f/....kckekaccc/"
                             ".....ktaacckc/.....kbmaak..f/......smktak/......kbk.k")),
    20: (*_NORTHWEST[:2], (17, 13, "....kk/...kak/..kaak/.ka/kac"),
         (4, 4, "kkk/.kck/.kcak/..kaa/..kaak/...ktak......f/....kckekaccc/.....ktaacckc/"
                ".....kbmaak..f/......smktak/......kbk.k")),
    11: (*_SOUTHWEST, (3, 15, "........f/........ck/........kcck/.........kcak..f/"
                              "........kcaakkc/........kaacck/........kacatt/.......keks/"
                              "......caam/....kaatk/...kaarp/..kak.ck/kka..ck/.kk..k")),
    19: (*_SOUTHWEST, (3, 15, "........f/........ck/........kcck/.........kcak.f/"
                              "........kcaakkc/........kaacck/........kacatt/.......keks/"
                              "......caam/....kaatk/...kaatk/..kaaack/kkaatk/.kk")),
    # Both pads spread for the turn. The spine tips stay above the eyes.
    12: ((17, 17, "kaak/.kak/.kck/.kak/..kak/...kak/....acf"),
         (9, 11, "..f......f/...c....c/..kcckkcck/.kaacaacaak/.kekaaakekk/"
                  "..kaatttak/...ksssmk/.kkaabmbtakk/ka.kcaatka.ak/"
                  "ka.kaattkk.ak/.ka.kkk.kak/kaak.kak.kaak/.....kca"),),
    13: (_HIP["bend"], _ELBOW["brace"], _STERNUM["low"],
         (10, 10, ".....f/....kcc...f/.kaaacck.c/kaakkkaac/kaataackk/.ktttack/..bmssk/...bkk")),
    14: (_HIP["push"], _ELBOW["lift"], _STERNUM["high"],
         (10, 7, "..kk/..kak/..kcaak...f/.kakaak.kc/kckrrkack/kaapkkekack/"
                 ".kaacaatak.c/..kbsmkak...f/...kbmk")),
    15: (_HIP["set"], _ELBOW["plant"], _STERNUM["low"],
         (10, 8, "..kk/..kak/..kcaak...f/.kaaaak.kc/.ktaaaack/.kakkekack/"
                 ".kaccaatakc/..kbsmkak..f/...kbmk")),
    16: (_HIP["push"], _ELBOW["plant"], _STERNUM["low"],
         (10, 13, "...f/....ck....f/....kck.kc/..kaaccck/.kakekaak/.kaaataak/"
                  "kcaarksmk/kaakpbmk/kak.kak/kk..kk")),
    17: (_HIP["bend"], _ELBOW["point"], _STERNUM["whip"],
         (10, 13, "...f/....ck....f/....kck.kc/..kaaccck/.kakekaak/.kaaataak/"
                  "kcaatsmk/.kakbmk/.kak/..kk")),
    21: (_NORTHWEST_OPEN,
         (3, 3, ".......f/.kck..kc/.kck..kck....f/..kak.kcck.kc/...kaakkackc/.kk.kaakekac/"
                ".kcarprttak/..kaacksmk/...kk.kbmk/.......kk")),
    23: (_NORTHWEST_OPEN,
         (3, 3, "......f/.kck..ck/.kcak.kck...f/..kcakcck.kc/...kaakkack/...kaakekac/"
                "....kaaattk/.....kksmk/......kbmk/.......kk")),
    22: (_SOUTHWEST_OPEN,
         (3, 16, ".......f/.......ck/.......kck/.......kcck/.......kcck.....f/"
                 "......kcaack..kc/.....kcaaakcc/....kaakekak/...kcaaatak/..kaaarpkmk/"
                 ".kaakrrksmk/kak..kackbk/kak...kk")),
    24: (_SOUTHWEST_OPEN,
         (3, 16, ".......f/.......ck/.......kck/.......kcck/.......kcck.....f/"
                 "......kcaack..kc/......kcaaakcc/.....kcaaak/....kaakekak/...kcaaatmk/"
                 "..kaaatksmk/kaaaack.kk/kakk")),
    # Keep the two bright spine tips and the amber throat together on
    # the way back. The upper jaw still leads as the near elbow lowers.
    25: ((10, 7, "..kk/..kak..f/..kcak.c/.kaaaack...f/.kaacack.kkc/.ktkekackck/.ksmkaacck/"
                 ".kbmktack.kk/..kkkaackka/.kk.kaat.ka/kakcaaatkac/ka.kattak/.kckak.kak/"
                 "..kkka..ka/....katkkac/....ka.kak/....kc..kacf"),),
    26: ((10, 11, ".......kacf/......ka/.....ka/.....kak/.kk.kcaak..f/fakkcaatkkc/kc.kcaackc/"
                  ".kcckcckkak/.kcccaak.ka/.kaakekak.kc/.kcaatatksmk/.kcaattk.bmk/..kaatk..ka/"
                  "..kack..kac/...kk"),),
    27: ((9, 6, "kk...f/kck..c....f/.kaakck..kc/.kcaackkkc/.kakekack/.ktaattak/.kbmstcaak.kk/"
                "..kbkaata.ka/...kkcaatkkc/..kkcaattk/.ka.kattak/.ka.ka..kak/.kac.ka..kk/"
                ".....ka.kak/.....ka..ka/.....kac..acf"),),
    # Lead with one low forefoot as the throat draws back. Stagger
    # the spine tips so the far one follows the top of the shoulder.
    28: ((10, 14, ".........acf/........ka/.......kaak/...f..kcaak/...ckkcatk/..kcccaak.f/"
                  "..kaaccckc/.kaaacaakkak/kakekaatk.ka/kcaassmk.kac/kaakbk.kak/kk...kaac"),),
}


def frames(name, centered_body, take=0):
    """Three level performances per creature with shared steep turns."""
    if take not in (0, 1, 2):
        raise ValueError(f"Unknown performance {take}")
    if name == "Furrowstalker":
        draw, steps, turns, ink = _fox, _fox_steps, _TURNS_FOX, _SORREL
    elif name == "PrickleBrowGecko":
        draw, steps, turns, ink = _gecko, _gecko_steps, _TURNS_GECKO, _INDIGO
    else:
        raise ValueError(f"Unknown creature {name}")
    level = [draw(*step) for step in steps(take)]
    return (level[:4] + [ImageOps.mirror(centered_body)] + level[4:] +
            [_paint(ink, *turns[i]) for i in range(7, 29)])
