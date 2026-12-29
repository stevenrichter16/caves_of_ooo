"""Native 16×16 rest drawings for the corresponding wildlife sheets.

Top row first. Each dot is transparent. An entry supplies both the resting
texture and the source used to articulate the animal. Keep the older,
shared Environment drawings intact for other owners and presentations.
"""

from PIL import Image

import pricklebrow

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
            "h": "ffc976",
            "e": "fff0c2",
            "d": "802a23",
        },
        (
            "................",
            "................",
            ".........k......",
            "......k..kk.....",
            "......kkkkhk....",
            "......khkrhk....",
            "....kkrrhkkk....",
            "..kkhrrrahkkk...",
            ".khrrrdrahkpkk..",
            "krrrddrdahkqaek.",
            "krkkkrddchqeeeek",
            "k...kdrttkmkkek.",
            "....kbkk.kmk....",
            "...kk..k.kck....",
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
            "k": "171f1b",
            "t": "25363a",
            "a": "15262b",
            "b": "395c50",
            "c": "88b275",
            "s": "e2edac",
            "L": "fff4b3",
            "r": "5d884e",
            "h": "b8dda0",
            "F": "ffe362",
            "Q": "fffee6",
            "v": "e8ffcf",
            "m": "2e2027",
        },
        (
            "................",
            "................",
            ".............k..",
            ".........k..ksk.",
            "........kvkkhrhk",
            ".......khrkrbrbk",
            "......kvhhkbcak.",
            "......kQFkrkcrkk",
            ".kk..kkttkshrbbk",
            "kskkkcchrkbratak",
            "kvshhhhttrhbrkk.",
            "kLkLkLktcrbthck.",
            ".kmmmmbcrrbbck..",
            "kvvvhshbkkckck..",
            ".kkkkrk...khkk..",
            "...kk.kk.kk.kk..",
        ),
    ),
    "pricklebrow_gecko": pricklebrow.BODY,
}


def draw(name):
    palette, rows = BODIES[name]
    assert len(rows) == 16 and all(len(row) == 16 for row in rows), name
    colors = {key: (*bytes.fromhex(value), 255) for key, value in palette.items()}
    colors["."] = (0, 0, 0, 0)
    result = Image.new("RGBA", (16, 16))
    result.putdata([colors[key] for row in rows for key in row])
    return result
