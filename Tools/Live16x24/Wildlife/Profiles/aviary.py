"""W16 and W17 static proposals. Run python3 -B aviary.py <study-directory>.

Native right-facing, row 0 at top. The local center pivot is (8,8) at 16 PPU.
Preserve the square frame inside its 16×24 cell. Mirror x by 15-x for the
opposite facing. Art only. No changes to the shared Environment PNGs or idles.
"""
import argparse
import json
from pathlib import Path

from PIL import Image, ImageOps


# E5s. SkySari. D0 SkySari, original sky_sari.png, Proportions row 1 center.
# Keep the clear interval under the bill, separate dark underwing and three toes.
SKY_SARI = (
    {
        "k": "15151c", "t": "3e3649", "c": "75677c", "m": "a7999e",
        "p": "e6dfd4", "s": "fffbe5", "r": "ff8928", "b": "a66535",
        "y": "ed9c3a", "g": "ffda80",
    },
    (
        "................",
        ".......kkkkk....",
        ".....kmppsspk...",
        "......kmppkkpkk.",
        ".....ksppkrkggyk",
        "....kmppmmppkkyk",
        "...kmpmckmmpk.kb",
        "...kmpctkpspk..k",
        "..kmpmttkppppk..",
        "..kpctcttkmpmk..",
        ".kmpctttkcmck...",
        ".kcttctktmcck...",
        ".ktcttkttcck....",
        "kctttkkbkkyk....",
        "kctkk.kgykygyk..",
        "kk....kbkkbk.kb.",
    ),
)

# K34. The taper stays low and the lifted brow leads into one clear elbow.
# The far foreleg is hidden. The visible heel and toe hold row 14.
BROCCHINIA_SENTINEL = (
    {
        "k": "161914", "d": "36472b", "t": "663d2d", "m": "839746",
        "p": "b5c669", "f": "cab76b", "y": "fff549", "a": "ed9328",
    },
    (
        "................",
        "................",
        "................",
        "................",
        "...........kkk..",
        ".........kkppmk.",
        "........kpmkyykk",
        ".......kppmkammk",
        ".....kkppmtfffk.",
        "...kkppptmdkkk..",
        ".kkpppmmdpmk....",
        "kpppmpmkppk.....",
        ".kkktpkkpk......",
        "...kpk..kppk....",
        "..kmpmk..kmpmk..",
        "................",
    ),
)

BODIES = {"sky_sari": SKY_SARI, "brocchinia_sentinel": BROCCHINIA_SENTINEL}
SPECIES = {"sky_sari": "SkySari", "brocchinia_sentinel": "BrocchiniaSentinel"}

# All points are actual painted pixels. These are visual references, separate
# from the simulation's chosen target cell, contact event and actor facing.
LANDMARKS = {
    "sky_sari": {
        "eye": (10, 4), "bill_root": (12, 4), "bill_ridge": (14, 4),
        "bill_hook": (15, 6), "bill_tip": (15, 7), "wing_root": (7, 6),
        "wing_tip": (0, 15), "breast": (11, 8), "near_ankle": (10, 13),
        "near_claw": (14, 15), "middle_claw": (10, 15), "far_claw": (7, 15),
    },
    "brocchinia_sentinel": {
        "eye": (12, 6),
        "snout": (15, 7),
        "chin": (13, 8),
        "jaw_hinge": (10, 8),
        "shoulder": (9, 10),
        "hip": (5, 11),
        "tail_root": (4, 10),
        "tail_tip": (0, 11),
        "elbow": (8, 12),
        "hind_pad": (4, 14),
        "fore_pad": (11, 14),
    },
}


def draw(key):
    palette, rows = BODIES[key]
    assert len(rows) == 16 and all(len(r) == 16 for r in rows)
    assert set("".join(rows)) == set(palette) | {"."}
    colors = {symbol: (*bytes.fromhex(rgb), 255) for symbol, rgb in palette.items()}
    colors["."] = (0, 0, 0, 0)
    body = Image.new("RGBA", (16, 16))
    body.putdata([colors[symbol] for row in rows for symbol in row])
    assert all(body.getpixel(p)[3] == 255 for p in LANDMARKS[key].values())
    assert body.getbbox() == ((0,1,16,16) if key == "sky_sari" else (0,4,16,15))
    return body


def export(directory):
    directory.mkdir(parents=True, exist_ok=True)
    bodies, points = {}, {}
    for key, name in SPECIES.items():
        palette, rows = BODIES[key]
        bodies[name] = dict(rows=rows, palette=palette)
        im = draw(key)
        im.save(directory / ("wild_" + key + ".png"), optimize=True)
        ImageOps.mirror(im).save(directory / (name + "-left.png"), optimize=True)
        points[name] = dict(
            size=im.size, pivot=(8, 8), ppu=16, support=im.getbbox()[3]-1,
            right=LANDMARKS[key],
            left={label: (15-x, y) for label, (x, y) in LANDMARKS[key].items()},
        )
    for filename, payload in (("proposal.json", bodies), ("landmarks.json", points)):
        (directory / filename).write_text(json.dumps(payload, indent=2) + "\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="Output directory for a standalone art study")
    export(parser.parse_args().directory)
