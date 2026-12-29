"""Native 16×16 rest drawings for the corresponding wildlife sheets.

Top row first. Each dot is transparent. An entry supplies both the resting
texture and the source used to articulate the animal. Keep the older,
shared Environment drawings intact for other owners and presentations.
"""

from PIL import Image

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
            "................",
            "................",
            "......kk........",
            "......khk.......",
            "....kkkrhkk.....",
            "..kkhrrrhhkk....",
            ".khrrrdraktpk...",
            "krrrddrdahktakk.",
            "krkkkrddchrqeeek",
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
            "t": "242e24",
            "a": "344632",
            "b": "526846",
            "c": "7a8851",
            "m": "96966e",
            "s": "b3b880",
            "p": "c5c58a",
            "q": "ffc75a",
            "g": "e4dbac",
            "L": "fff4c0",
        },
        (
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "........k..k....",
            "..kk...kskkbk..k",
            "kkqbkkkccabcbkkc",
            "kpbbaabataataabk",
            "kLLLgmmbmmabbkk.",
            ".kkkaabmmbsabk..",
            "...kckk...kckk..",
            "...kk.k...kk.k..",
        ),
    ),
    "pricklebrow_gecko": (
        {
            "k": "171923",
            "t": "25334d",
            "a": "3a5071",
            "b": "945126",
            "c": "697e92",
            "m": "e6973b",
            "s": "ffe373",
        },
        (
            "................",
            "................",
            "................",
            ".......k..k.....",
            "........ck.k....",
            "..kkk...kkckk...",
            ".kc.kk.kacaaakk.",
            "ka....kcakasaatk",
            "ktk..kaaaattttkk",
            ".kcckcataammmk..",
            "..ktactatambkk..",
            "...kcaattktaak..",
            "..kakktk.kktkck.",
            "..kck.k...kk.kak",
            ".kckk.......kckk",
            "................",
        ),
    ),
}


def draw(name):
    palette, rows = BODIES[name]
    assert len(rows) == 16 and all(len(row) == 16 for row in rows), name
    colors = {key: (*bytes.fromhex(value), 255) for key, value in palette.items()}
    colors["."] = (0, 0, 0, 0)
    result = Image.new("RGBA", (16, 16))
    result.putdata([colors[key] for row in rows for key in row])
    return result
