"""Native 16×16 rest drawings for the corresponding wildlife sheets.

Top row first. Each dot is transparent. An entry supplies both the resting
texture and the source used to articulate the animal. Keep the older,
shared Environment drawings intact for other owners and presentations.
"""

from PIL import Image

import brine
import orchard
import pricklebrow
import roost
import steward

BODIES = {
    "furrowstalker": (
        {
            "k": "161b18",
            "t": "463424",
            "a": "974a29",
            "b": "705834",
            "c": "967846",
            "m": "d49042",
            "p": "f0c850",
            "q": "ded2b4",
            "r": "c44925",
            "o": "ef762e",
            "i": "ddbe93",
            "h": "ffc976",
            "e": "fff0c2",
            "d": "802a23",
        },
        (
            "................",
            "................",
            "...........k....",
            ".......k..kk....",
            "kk.....kkkhk....",
            "kqqk...kqrok....",
            "kqik...korhk....",
            "krork.krohhkk...",
            "kdrrkkhoorkpkk..",
            ".kdroroohqkaeek.",
            "..kkdrdrcqeeeeek",
            "....kdrttkqkkek.",
            "....kbkk.kmk....",
            "...kkktk.kck....",
            "...km..k.k.mk...",
            "....kk.....kk...",
        ),
    ),
    "gin_frog": (
        {
            "k": "141814",
            "t": "1e201c",
            "a": "3f5345",
            "b": "768a70",
            "c": "a4b496",
            "m": "d6dec8",
            "s": "ffdf83",
            "p": "fff3c0",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "....ps....ps....",
            "...skksttskks...",
            "..tcskscccskst..",
            "..tmcbcbbcbcmt..",
            ".ttcttttttttctt.",
            "tcmtcmppmmmctcct",
            "tcbtcmpmmmmctcbt",
            "tabtccmmmmcctbat",
            ".tatctaccatctat.",
            "..tmct....tcbt..",
            ".bctct....tctcb.",
            "................",
        ),
    ),
    "riverwarden": (
        {
            "k": "12161a",
            "t": "263044",
            "b": "1e2b35",
            "c": "8cb6a9",
            "s": "e4f6d1",
            "L": "fff4bf",
            "r": "4c7267",
            "h": "afdcbb",
            "F": "ffda50",
            "Q": "ffffef",
            "v": "fff6c8",
            "m": "6d1e3b",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "......kkk.......",
            ".....krbbk.k....",
            ".....khkkkkrkk..",
            ".....kkQFkbrbbk.",
            ".k..kkkkkbccrhck",
            "kvbrchhhhrrbbbk.",
            "khchchhccbbkbk..",
            "kLkLkLkrbckcrkk.",
            "....mmmbhckkcck.",
            "kshhshhrck.khck.",
            ".kkkkkc...chkk..",
            "...kk.kk.kk.kk..",
        ),
    ),
    "pricklebrow_gecko": pricklebrow.BODY,
    "brittle_hound": brine.BODY,
    "sima_steward": steward.BODY,
    "cave_bat": roost.PERCH,
    "giant_spider": orchard.STAND,
}


def draw(name):
    return paint(BODIES[name])


def paint(drawing):
    palette, rows = drawing
    assert len(rows) == 16 and all(len(row) == 16 for row in rows), drawing
    colors = {key: (*bytes.fromhex(value), 255) for key, value in palette.items()}
    colors["."] = (0, 0, 0, 0)
    result = Image.new("RGBA", (16, 16))
    result.putdata([colors[key] for row in rows for key in row])
    return result
