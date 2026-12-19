#!/usr/bin/env python3
"""Hand-crafted 16x48 pixel-art tileset generator for raised chunk platforms.

Zero external dependencies (pure Python PNG encoder/decoder).
Generates four editable RGBA32 PNG tilesets ready for Aseprite / LibreSprite /
Pyxel Edit and direct Unity Resources loading:

  Assets/Resources/Sprites/Live16x24/UpperPlatforms/
    - upper-spread-meadow.png      (Flower Meadow / Fallow / Grain Bank)
    - upper-grovelands-moss.png    (Loamyard / Spring Grove / Fruiting Wall / Tendril Fen)
    - upper-sodden-peat.png        (Bog Face / Drowned Copse knolls)
    - upper-beating-sandstone.png  (Salt Shelf / Dune Ridge / Strandline / Ironstone)

And preview sheets + editable source maps in ArtSource/Live16x24/upper-platforms/.

Atlas layout: 10 columns x 2 rows of 16x48 tiles (160x96 pixels total).
Inside each 16x48 tile (y=0 is TOP of PNG, y=47 is BOTTOM of PNG;
Unity Texture2D flips y so Unity y=0..17 is PNG y=47..30 cliff face,
and Unity y=18..41 is PNG y=29..6 top deck, Unity y=42..47 is PNG y=5..0 headroom):

  Row 0 (y = 0..47):
    0: NW outer corner        1: N back edge           2: NE outer corner
    3: W side edge            4: Center deck A         5: Center deck B
    6: E side edge            7: SW outer corner       8: S front cliff A
    9: SE outer corner

  Row 1 (y = 48..95):
   10: S front cliff B       11: Inner corner NW      12: Inner corner NE
   13: Front stair center    14: Front stair L-cheek  15: Front stair R-cheek
   16: West side stair       17: East side stair      18: West stair deck join
   19: East stair deck join
"""

import json
import math
import os
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_UNITY = ROOT / "Assets/Resources/Sprites/Live16x24/UpperPlatforms"
OUT_SRC = ROOT / "ArtSource/Live16x24/upper-platforms"

TW, TH = 16, 48
COLS, ROWS = 10, 2
LIFT = 18  # Unity bottom-up y=0..17 -> PNG y=47..30

# ============================================================================
# Minimal pure-Python PNG encoder & nearest-neighbor upscaler
# ============================================================================

def write_png(path: Path, w: int, h: int, rgba: bytearray):
    path.parent.mkdir(parents=True, exist_ok=True)
    raw = bytearray()
    stride = w * 4
    for y in range(h):
        raw.append(0)  # filter type 0 (None)
        raw.extend(rgba[y * stride : (y + 1) * stride])

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)  # 8-bit RGBA
    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", ihdr)
        + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
        + chunk(b"IEND", b"")
    )
    path.write_bytes(png)


def hex_rgba(c: int, a: int = 255):
    return ((c >> 16) & 255, (c >> 8) & 255, c & 255, a)


def blend_rgba(dst, src):
    sr, sg, sb, sa = src
    if sa == 0:
        return dst
    if sa == 255 or dst[3] == 0:
        return src
    dr, dg, db, da = dst
    af = sa / 255.0
    out_a = sa + int(da * (1.0 - af))
    if out_a <= 0:
        return (0, 0, 0, 0)
    r = int((sr * af + dr * (da / 255.0) * (1.0 - af)) / (out_a / 255.0))
    g = int((sg * af + dg * (da / 255.0) * (1.0 - af)) / (out_a / 255.0))
    b = int((sb * af + db * (da / 255.0) * (1.0 - af)) / (out_a / 255.0))
    return (min(255, r), min(255, g), min(255, b), min(255, out_a))


class Canvas:
    def __init__(self, w: int, h: int):
        self.w = w
        self.h = h
        self.buf = bytearray(w * h * 4)

    def get(self, x: int, y: int):
        if 0 <= x < self.w and 0 <= y < self.h:
            o = (y * self.w + x) * 4
            return (self.buf[o], self.buf[o + 1], self.buf[o + 2], self.buf[o + 3])
        return (0, 0, 0, 0)

    def set(self, x: int, y: int, rgba):
        if 0 <= x < self.w and 0 <= y < self.h:
            o = (y * self.w + x) * 4
            self.buf[o] = rgba[0]
            self.buf[o + 1] = rgba[1]
            self.buf[o + 2] = rgba[2]
            self.buf[o + 3] = rgba[3]

    def over(self, x: int, y: int, rgba):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.set(x, y, blend_rgba(self.get(x, y), rgba))

    def fill(self, x: int, y: int, w: int, h: int, rgba, blend: bool = False):
        for j in range(y, y + h):
            for i in range(x, x + w):
                if blend:
                    self.over(i, j, rgba)
                else:
                    self.set(i, j, rgba)

    def blit(self, src: "Canvas", dx: int, dy: int, sx: int = 0, sy: int = 0, sw: int = None, sh: int = None, blend: bool = True):
        sw = src.w if sw is None else sw
        sh = src.h if sh is None else sh
        for j in range(sh):
            for i in range(sw):
                px = src.get(sx + i, sy + j)
                if px[3] == 0:
                    continue
                if blend:
                    self.over(dx + i, dy + j, px)
                else:
                    self.set(dx + i, dy + j, px)

    def scale_nearest(self, factor: int) -> "Canvas":
        out = Canvas(self.w * factor, self.h * factor)
        for y in range(self.h):
            for x in range(self.w):
                px = self.get(x, y)
                if px[3] == 0:
                    continue
                for dy in range(factor):
                    for dx in range(factor):
                        out.set(x * factor + dx, y * factor + dy, px)
        return out

    def save(self, path: Path):
        write_png(path, self.w, self.h, self.buf)


class TilePainter:
    """Paints into a 16x48 tile using Unity bottom-up coordinates:
    x in [0..15] left->right, uy in [0..47] bottom->top.
    uy = 0..17  : cliff face + ground contact shadow (Lift = 18)
    uy = 18..41 : walkable upper deck (24 px tall)
    uy = 42..47 : upper headroom (6 px)
    """

    def __init__(self):
        self.c = Canvas(TW, TH)

    def dot(self, x: int, uy: int, col: int, a: int = 255, blend: bool = False):
        if 0 <= x < TW and 0 <= uy < TH:
            py = TH - 1 - uy
            rgba = hex_rgba(col, a)
            if blend:
                self.c.over(x, py, rgba)
            else:
                self.c.set(x, py, rgba)

    def clear(self, x: int, uy: int):
        if 0 <= x < TW and 0 <= uy < TH:
            self.c.set(x, TH - 1 - uy, (0, 0, 0, 0))

    def fill(self, x: int, uy: int, w: int, h: int, col: int, a: int = 255, blend: bool = False):
        for j in range(uy, uy + h):
            for i in range(x, x + w):
                self.dot(i, j, col, a, blend=blend)

    def get_uy(self, x: int, uy: int):
        if 0 <= x < TW and 0 <= uy < TH:
            return self.c.get(x, TH - 1 - uy)
        return (0, 0, 0, 0)

    def blit_pattern(self, ox: int, ouy: int, rows, cmap, blend: bool = False):
        """Stamp an ASCII pixel-art sprite (top row first) with bottom at ouy."""
        h = len(rows)
        for r_idx, row in enumerate(rows):
            uy = ouy + (h - 1 - r_idx)
            for c_idx, ch in enumerate(row):
                if ch in cmap:
                    val = cmap[ch]
                    if isinstance(val, tuple):
                        self.dot(ox + c_idx, uy, val[0], val[1], blend=blend)
                    else:
                        self.dot(ox + c_idx, uy, val, 255, blend=blend)


# ============================================================================
# Hue-shifted biome palettes (sampled & refined from live Flat16x24 terrain)
# ============================================================================

PALETTES = {
    "spread-meadow": {
        "title": "Spread Meadow Grass Bank",
        "kind": "meadow",
        # Bright sunlit golden-green pastoral meadow (hue-shifted yellow in light, cool teal-olive in shade)
        "t_deep": 0x2a4a20,
        "t_shd":  0x3d6627,
        "t_mid":  0x54812d,
        "t_base": 0x679434,
        "t_hi":   0x80ad40,
        "t_sun":  0x9ec452,
        "t_rim":  0xb7d66b,
        # Warm clay-loam bank & pale cream limestone cobbles
        "c_ao":   0x291a16,
        "c_deep": 0x482c1f,
        "c_mid":  0x6e442b,
        "c_warm": 0x8f5d38,
        "c_hi":   0xb27e4d,
        "s_shd":  0x645749,
        "s_mid":  0x91836d,
        "s_hi":   0xbcb092,
        "s_rim":  0xd8ceb2,
        # Delicate meadow clover & lilac/buttercup buds
        "root":   0x583823,
        "root_hi":0x865d3b,
        "accent1":0xc698d4,  # soft bellflower lilac
        "accent2":0xf6e29c,  # warm buttercup cream
        "g_ao":   0x1a2b13,
        # Warm seasoned golden-oak timber stairs (selective warm-umber outline, no harsh black!)
        "w_out":  0x3b2318,
        "w_shd":  0x6a4127,
        "w_mid":  0x946139,
        "w_top":  0xbd8951,
        "w_hi":   0xdab072,
        "w_sun":  0xf0d296,
        "worn":   0x8c7844,
        "worn_hi":0xa89258,
        "bg_preview": 0x4c752b,
    },
    "grovelands-moss": {
        "title": "Grovelands Mossy Root Bank",
        "kind": "moss",
        # Lush cool emerald-pine forest moss (distinctly cooler/deeper blue-green than Spread Meadow!)
        "t_deep": 0x162b20,
        "t_shd":  0x223f29,
        "t_mid":  0x2f5331,
        "t_base": 0x3d6639,
        "t_hi":   0x517d45,
        "t_sun":  0x6d9955,
        "t_rim":  0x8ab36a,
        # Rich cool-umber damp humus & pale mycelium-wrapped roots
        "c_ao":   0x181316,
        "c_deep": 0x2e1f20,
        "c_mid":  0x48302a,
        "c_warm": 0x644437,
        "c_hi":   0x805b47,
        "s_shd":  0x3e3b38,
        "s_mid":  0x5f5c52,
        "s_hi":   0x838070,
        "s_rim":  0xa7a38d,
        # Glowing amber shelf-fungi & pale roots
        "root":   0x625040,
        "root_hi":0x97846b,
        "accent1":0xc96c2b,  # shelf-fungus rust-amber
        "accent2":0xf0ae4e,  # sunlit spore-cap gold
        "g_ao":   0x101c14,
        # Weathered dark-cedar forest stairs
        "w_out":  0x251a18,
        "w_shd":  0x493329,
        "w_mid":  0x6d4e3b,
        "w_top":  0x916e51,
        "w_hi":   0xb28f6c,
        "w_sun":  0xccb08b,
        "worn":   0x5c5138,
        "worn_hi":0x756847,
        "bg_preview": 0x2f4425,
    },
    "sodden-peat": {
        "title": "Sodden Peat Rim & Knoll",
        "kind": "peat",
        # Damp desaturated olive-ochre bog sedge (distinctly marshier & greyer-olive than Meadow/Moss!)
        "t_deep": 0x25301f,
        "t_shd":  0x38462a,
        "t_mid":  0x4c5c34,
        "t_base": 0x5d6e3d,
        "t_hi":   0x73844a,
        "t_sun":  0x8d9c5c,
        "t_rim":  0xa6b372,
        # Dark wet cut-peat slabs & cool slate capillary tide line
        "c_ao":   0x151314,
        "c_deep": 0x281b17,
        "c_mid":  0x422c21,
        "c_warm": 0x5d3f2d,
        "c_hi":   0x79563c,
        "s_shd":  0x1d2b2b,  # dark wet bog waterline
        "s_mid":  0x2c3f3d,  # damp peat-seep slate
        "s_hi":   0x6a4f38,  # cut peat edge
        "s_rim":  0x8b6a4b,
        # Marsh reeds & bog stakes
        "root":   0x433325,
        "root_hi":0x6e5942,
        "accent1":0x979e54,  # dry reed stalk
        "accent2":0xcac47e,  # seed plume tip
        "g_ao":   0x131e19,
        # Cool weathered driftwood-grey boardwalk stairs (completely distinct from warm oak!)
        "w_out":  0x232221,
        "w_shd":  0x46443f,
        "w_mid":  0x6a665d,
        "w_top":  0x8d887a,
        "w_hi":   0xaca695,
        "w_sun":  0xc9c3b0,
        "worn":   0x685b3f,
        "worn_hi":0x827350,
        "bg_preview": 0x455a30,
    },
    "beating-sandstone": {
        "title": "Beating Sandstone & Salt Shelf",
        "kind": "sandstone",
        # Sun-bleached ochre flagstone & drifted cream sand (cool plum-umber shadow shift!)
        "t_deep": 0x7b4932,
        "t_shd":  0x9d643e,
        "t_mid":  0xbc824e,
        "t_base": 0xd39e62,
        "t_hi":   0xe4b67a,
        "t_sun":  0xf1cd95,
        "t_rim":  0xf9e2b8,
        # Sculpted terracotta-to-plum-umber desert mesa strata
        "c_ao":   0x381b1c,
        "c_deep": 0x5c2b24,
        "c_mid":  0x83412d,
        "c_warm": 0xa85937,
        "c_hi":   0xc97b49,
        "s_shd":  0x70392a,
        "s_mid":  0xb36b40,
        "s_hi":   0xd89458,
        "s_rim":  0xefc085,
        # Pale salt-crust veins & drifted sand wisps
        "root":   0x743d29,
        "root_hi":0xc78d59,
        "accent1":0xe8d5ae,
        "accent2":0xfaf0d6,
        "g_ao":   0x43241c,
        # Pale chiseled limestone/sandstone steps (distinct carved stone, not wood!)
        "w_out":  0x4b2920,
        "w_shd":  0x7c4b32,
        "w_mid":  0xa87148,
        "w_top":  0xcfa06c,
        "w_hi":   0xe7c28e,
        "w_sun":  0xf7dfb4,
        "worn":   0xc8955c,
        "worn_hi":0xdfaf74,
        "bg_preview": 0xb8864f,
    },
}


# ============================================================================
# Hand-crafted biome-specific deck micro-textures (zero grid repetition!)
# Calm, low-contrast interior so actors, items & props always pop cleanly.
# ============================================================================

# Spread Meadow: gentle wind-swept diagonal grass wisps (asymmetric A & B)
MEADOW_DECK_A = [
    "bbbbbbbbbbhbbbbb",
    "bbbbbbbbbhhbbbbb",
    "bbmbbbbbbbbbbbbb",
    "bmmbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbhbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbhbbbbbbbbbb",
    "bbbbhhbbbbbbbbbb",
    "bbbbbbbbbbmbbbbb",
    "bbbbbbbbbmmbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bhbbbbbbbbbbbbbb",
    "hhbbbbbbbbbbbhbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbmmbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbhbbbbbb",
    "bbbbbbbbhhbbbbmb",
    "bbmbbbbbbbbbbmmb",
    "bmmbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbhbbbbbbbbbb",
    "bbbbhhbbbbbbbbbb",
]

MEADOW_DECK_B = [
    "bbbbbhbbbbbbbbbb",
    "bbbbhhbbbbbbbbmb",
    "bbbbbbbbbbbbbmmb",
    "bbbbbbbbbbbbbbbb",
    "bbmbbbbbbhbbbbbb",
    "bmmbbbbbhhbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbhbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbmbbbbbbbbbbb",
    "bbbmmbbbbbbbbbbb",
    "bbbbbbbbbhbbbbbb",
    "bbbbbbbbhhbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbhbbbbbbbbbmbbb",
    "bhhbbbbbbbbmmbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbmmbbbbbbhbb",
    "bbbbbbbbbbbbhhbb",
    "bhbbbbbbbbbbbbbb",
    "hhbbbbbbbbbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbmmbbbbbb",
]

# Grovelands Moss: calm velvety forest moss (soft gentle drifts, zero leopard-spot contrast!)
MOSS_DECK_A = [
    "bbbbbbhhbbbbbbbb",
    "bbbbbhhhbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbmbbbbbbbbbbbbb",
    "bbmmbbbbbbbbbbbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbbbbbbbhhbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "bhhbbbbbbbbbbbbb",
    "bhhbbbbbbbbbbbbb",
    "bbbbbbbbbbhhhbbb",
    "bbbbbbbbbbhhbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbmbbbbbbbbbbb",
    "bbbbmmbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbmbbb",
    "bbbbbbhhbbbmmbbb",
    "bbbbbbhhbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
]

MOSS_DECK_B = [
    "bbmbbbbbbbbbbbbb",
    "bbmmbbbbbbhhbbbb",
    "bbbbbbbbbbhhbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbhhbbbbbbbbmbb",
    "bbhhhbbbbbbbmmbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbhhbbbbbb",
    "bbbbbbbhhhbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbmbbbbbbbbbbb",
    "bbbbmmbbbbbbbbbb",
    "bbbbbbbbbbbbbbhb",
    "bbbbbbbbbbbbbhhb",
    "bhbbbbbbbbbbbbbb",
    "bhhbbbbbbmbbbbbb",
    "bbbbbbbbbmmbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbhhbbbbbbbbbb",
    "bbbbhhbbbbbbbmbb",
    "bbbbbbbbbbbbmmbb",
]

# Sodden Peat: fibrous horizontal bog-sedge ripples & soft damp streaks
PEAT_DECK_A = [
    "bbbbbbbbhhhbmmmm",
    "bbbbbbbbbbbbbbbb",
    "bmmmbbbbbbbbbbbb",
    "bbbbbbbbbbbbhhhb",
    "bbbbbbbmmmbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbhhhbmmmmbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbmmmbb",
    "bbbbbhhbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "mmmbbbbbbbbbhbbb",
    "bbbbbbbbbbbhhbbb",
    "bbbbbbmmmbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bhhhbbbbbbbbmmmb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbhhhbmmmm",
    "bbbbbbbbbbbbbbbb",
    "bbbbmmmbbbbbbbbb",
    "bbbbbbbbbbbbhhbb",
    "bbmmbbbbbbbbbbbb",
    "bbbbbbbbhbbbbbbb",
    "bbbbbbbhhbbbbbbb",
]

PEAT_DECK_B = [
    "bbbmmmbbbbbbbbbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbbbbbbbbbbbb",
    "bhhhbbbbbbmmmbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmmbbbbbbb",
    "bbbbbbbbbbbbhhhb",
    "bmmmbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbhhhbmmmmbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbmmmbbb",
    "bbhhbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbhbbbbmmmb",
    "bbbbbbhhbbbbbbbb",
    "bbmmmbbbbbbbbbbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbmmmbbbbb",
    "bhhhbbbbbbbbbbbb",
    "bbbbbbbbbbbmmmbb",
    "bbbbbhhbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
]

# Beating Sandstone: calm sun-baked mesa bedrock + horizontal wind-drifted sand ripples (no diagonal slashes!)
SANDSTONE_DECK_A = [
    "bbbbbbbbbbbbhhhb",
    "bbbbbbbbbbbbbbbb",
    "bbmmmmbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbhhhbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmmbbbbbbb",
    "bbhhhhbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbmmbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bmmmbbbbbbbbbbbb",
    "bbbbbbbbbbbbhhhb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbmmmbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbhhhhbbbbbbbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbmmbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmmbbbbbbb",
    "bhhhbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
]

SANDSTONE_DECK_B = [
    "bbbbbbhhhbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbmmbb",
    "bbbbbbbbbbbbbbbb",
    "bbmmmbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbhhhbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bhhhbbbbbbbbbbbb",
    "bbbbbbbbbbbbmmmb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbhhhbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbmmbbbbbbbbbbb",
    "bbbbbbbbbbbbhhbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbmmbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bbhhhbbbbbbbbbbb",
    "bbbbbbbbbbbbmbbb",
    "bbbbbbbbbbbbbbbb",
]

# ============================================================================
# Seamless hand-sculpted 16x18 cliff faces (uy=17..0)
# Notice: uy=0..3 wrap SEAMLESSLY across x=0..15 (no vertical notches between tiles!)
# Corner rounding happens cleanly in apply_south_cliff_corner for SW/SE only!
# ============================================================================

CLIFF_MEADOW_A = [
    "HHTGHHHTGGHHTGGH",  # uy=17 organic wavy sunlit grass crest
    "GGHGHHGGHGGGHGHG",  # uy=16 thick grass overhang body
    "ggGDDgGGgGDDggGD",  # uy=15 scalloped drooping grass blades
    "aODgaODgaaODaaDg",  # uy=14 crisp AO shadow tucked under grass tufts
    "21aa11a221aa11aa",  # uy=13 upper sunlit clay + shaded pockets
    "3221221332122112",  # uy=12 warm clay ridge
    "211SSSL21122kK21",  # uy=11 embedded pale limestone cobble + root knuckle
    "11RSSRr1121kK111",  # uy=10
    "10rRRrr0111k0101",  # uy=9  soft shadow under stone
    "0000010100001100",  # uy=8  mid horizontal stratum shadow
    "2211222111SSSL12",  # uy=7  lower warm loam + second fieldstone
    "112211121RSSRr11",  # uy=6
    "101101101rRRrr01",  # uy=5
    "0001000000000100",  # uy=4  deep earth base
    "0000000000000000",  # uy=3  seamless grounded cliff foot!
    "xxDGxxxxgGDxxxxx",  # uy=2  contact AO + tiny grass blades bridging ground
    "yyyyyyyyyyyyyyyy",  # uy=1  continuous soft ground shadow
    "zzzzzzzzzzzzzzzz",  # uy=0  feathered outer ground shadow
]

CLIFF_MEADOW_B = [
    "TGGHHTGHHHTGGHHT",  # uy=17
    "HGGGHGHGGGHGHHGG",  # uy=16
    "gGDDggGDggGDDgGG",  # uy=15
    "aaODaaDgaODgaODg",  # uy=14
    "1aa221a11aa221a1",  # uy=13
    "21kK321221232212",  # uy=12
    "1kK2211211221121",  # uy=11
    "1k1111SSSL111211",  # uy=10 centered fieldstone cluster
    "00101RSSRr101101",  # uy=9
    "00000rRRrr000000",  # uy=8
    "1221100000221122",  # uy=7
    "2112112211122111",  # uy=6
    "1011011010110101",  # uy=5
    "0000000100000000",  # uy=4
    "0000000000000000",  # uy=3
    "xxxxgGDxxxxDGxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

# Grovelands Moss: lush hanging moss curtains (down to uy=12!) + gnarled pale roots + glowing amber shelf-fungi!
CLIFF_MOSS_A = [
    "HTHGGHTTHGGHTHGG",  # uy=17 plush velvet moss crest
    "GGHGGGGHGGGHGGGG",  # uy=16
    "gGGDgGGDDgGGDgGG",  # uy=15 deep moss lip
    "DgGDgaODgDgGDgaO",  # uy=14 heavy moss drape
    "aODgaaDgaaODgaaD",  # uy=13 long hanging moss tendrils!
    "1ag122g111ag1221",  # uy=12 moss tips trailing over damp humus
    "211kKK21121kKK21",  # uy=11 gnarled pale mycelium roots
    "10kK1k1011kK1k10",  # uy=10
    "00k000fF000k0000",  # uy=9  tiny amber bracket fungus tucked into damp root hollow!
    "1211221112112211",  # uy=8
    "2112112121121121",  # uy=7
    "1011011010110110",  # uy=6
    "1001001010010010",  # uy=5
    "0000000000000000",  # uy=4
    "0000000000000000",  # uy=3
    "xxDGxxxxDGxxxxDx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

CLIFF_MOSS_B = [
    "GHTHGGHTTHGGHTHG",  # uy=17
    "GGGHGGGGHGGGHGGG",  # uy=16
    "DDgGGDgGGgGGDgGG",  # uy=15
    "aODgDgGDgaODgDgG",  # uy=14
    "aaDgaODgaaaDgaOD",  # uy=13
    "21g11ag1221g11ag",  # uy=12
    "1211211kKK211211",  # uy=11
    "110110kK1k110110",  # uy=10
    "000000k00000fF00",  # uy=9  bracket fungus pair
    "2211221112211221",  # uy=8
    "1121121211211211",  # uy=7
    "1011011010110110",  # uy=6
    "0001000100010001",  # uy=5
    "0000000000000000",  # uy=4
    "0000000000000000",  # uy=3
    "xxxDGxxxxgGDxxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

# Sodden Peat: stepped cut-peat turves + dark wet blue-slate capillary tide line + bog shoring stakes
CLIFF_PEAT_A = [
    "HTGHHTGGHTGHHTGG",  # uy=17 damp sedge rim
    "GGHGGGGGHGGGHGGG",  # uy=16
    "DgGDgGGDDgGDgGGD",  # uy=15
    "aODaaDgaaODaaDga",  # uy=14
    "21aa22aa21aa22aa",  # uy=13 dark upper cut peat
    "3222112232221122",  # uy=12 horizontal peat-spade layer
    "1110111011101110",  # uy=11 crisp peat block seam
    "rrrrrrrrrrrrrrrr",  # uy=10 dark wet slate capillary line
    "R2112211R2112211",  # uy=9  damp peat seam
    "322kK223322kK223",  # uy=8  weathered bog-oak shoring stake
    "211kK112211kK112",  # uy=7
    "100k0001100k0001",  # uy=6
    "rRRRRrr0rRRRRrr0",  # uy=5  lower marsh tide mark!
    "rrrrrr00rrrrrr00",  # uy=4  soaked peat foot
    "0000000000000000",  # uy=3
    "xxDGxxxxgGDxxxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

CLIFF_PEAT_B = [
    "TGGHTGHHTGGHTGHH",  # uy=17
    "HGGGHGGGHGGGGHGG",  # uy=16
    "gGGDDgGDgGGDDgGD",  # uy=15
    "aDgaaODaaDgaaODa",  # uy=14
    "22aa21aa22aa21aa",  # uy=13
    "1122322211223222",  # uy=12
    "1110111011101110",  # uy=11
    "rrrrrrrrrrrrrrrr",  # uy=10
    "2112211R2112211R",  # uy=9
    "2211322222113222",  # uy=8
    "1101211111012111",  # uy=7
    "0000100000001000",  # uy=6
    "0rRRRRrr0rRRRRrr",  # uy=5
    "00rrrrrr00rrrrrr",  # uy=4
    "0000000000000000",  # uy=3
    "xxxxgGDxxxxDGxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

# Beating Sandstone: sculpted desert mesa strata with natural diagonal wind-cracks & salt veins (NO harsh white stripe!)
CLIFF_SANDSTONE_A = [
    "HHTGHHHTGGHHTGGH",  # uy=17 warm sunlit sandstone cap
    "GGHGHHGGHGGGHGHG",  # uy=16 weathered cap stone
    "gDDggDDggDDggDDg",  # uy=15 chiseled underside bevel
    "aaaa0aaaaaaaa0aa",  # uy=14 crisp overhang shadow + fissure
    "3322033322233022",  # uy=13 warm ochre upper bed
    "2221022211222011",  # uy=12
    "1110011100111001",  # uy=11 deep stratum recess
    "SSSLSSSSSLSSSSSL",  # uy=10 sunlit protruding sandstone ledge
    "RRRRR0RRRRRR0RRR",  # uy=9  fractured ledge face
    "1101101111010111",  # uy=8  shaded hollow
    "2202222202222022",  # uy=7  terracotta lower strata
    "1101111101111011",  # uy=6
    "0000000000000000",  # uy=5  deep plum-umber fissure
    "1121111211112111",  # uy=4  base talus ledge
    "0000000000000000",  # uy=3
    "xxSSxxxxSSxxxxxx",  # uy=2  drifted sand/salt pebbles at foot
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]

CLIFF_SANDSTONE_B = [
    "TGGHHTGHHHTGGHHT",  # uy=17
    "HGGGHGHGGGHGHHGG",  # uy=16
    "ggDDggDDggDDggDD",  # uy=15
    "aa0aaaaaaaa0aaaa",  # uy=14
    "2203322233203322",  # uy=13
    "1102211222102211",  # uy=12
    "0001100111001100",  # uy=11
    "SLSSSSSLSSSSSLSS",  # uy=10
    "RRR0RRRRRR0RRRRR",  # uy=9
    "1110111101011101",  # uy=8
    "2222022220222202",  # uy=7
    "1111011110111101",  # uy=6
    "0000000000000000",  # uy=5
    "1112111121111211",  # uy=4
    "0000000000000000",  # uy=3
    "xxxxSSxxxxxxSSxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "zzzzzzzzzzzzzzzz",  # uy=0
]


# ============================================================================
# Core Tile Builder
# ============================================================================

def deck_color(pal, ch):
    return {
        "d": pal["t_shd"],
        "m": pal["t_mid"],
        "b": pal["t_base"],
        "h": pal["t_hi"],
        "s": pal["t_sun"],
    }[ch]


def cliff_color(pal, ch):
    if ch == ".":
        return None
    if ch == "x":
        return (pal["g_ao"], 145)
    if ch == "y":
        return (pal["g_ao"], 86)
    if ch == "z":
        return (pal["g_ao"], 42)
    return (
        {
            "T": pal["t_sun"],
            "H": pal["t_hi"],
            "G": pal["t_base"],
            "g": pal["t_mid"],
            "D": pal["t_shd"],
            "O": pal["t_deep"],
            "a": pal["c_ao"],
            "0": pal["c_deep"],
            "1": pal["c_mid"],
            "2": pal["c_warm"],
            "3": pal["c_hi"],
            "r": pal["s_shd"],
            "R": pal["s_mid"],
            "S": pal["s_hi"],
            "L": pal["s_rim"],
            "k": pal["root"],
            "K": pal["root_hi"],
            "f": pal["accent1"],
            "F": pal["accent2"],
        }[ch],
        255,
    )


def paint_deck_base(tp: TilePainter, pal, variant: int = 0):
    kind = pal["kind"]
    if kind == "sandstone":
        pat = SANDSTONE_DECK_A if variant == 0 else SANDSTONE_DECK_B
    elif kind == "moss":
        pat = MOSS_DECK_A if variant == 0 else MOSS_DECK_B
    elif kind == "peat":
        pat = PEAT_DECK_A if variant == 0 else PEAT_DECK_B
    else:
        pat = MEADOW_DECK_A if variant == 0 else MEADOW_DECK_B
    for row_idx in range(24):
        uy = LIFT + 23 - row_idx
        row = pat[row_idx]
        for x in range(TW):
            tp.dot(x, uy, deck_color(pal, row[x]))


def paint_cliff_base(tp: TilePainter, pal, variant: int = 0):
    kind = pal["kind"]
    if kind == "meadow":
        pat = CLIFF_MEADOW_A if variant == 0 else CLIFF_MEADOW_B
    elif kind == "moss":
        pat = CLIFF_MOSS_A if variant == 0 else CLIFF_MOSS_B
    elif kind == "peat":
        pat = CLIFF_PEAT_A if variant == 0 else CLIFF_PEAT_B
    else:
        pat = CLIFF_SANDSTONE_A if variant == 0 else CLIFF_SANDSTONE_B

    for row_idx in range(LIFT):
        uy = LIFT - 1 - row_idx
        row = pat[row_idx]
        for x in range(TW):
            val = cliff_color(pal, row[x])
            if val is not None:
                tp.dot(x, uy, val[0], val[1])


def add_deck_accents(tp: TilePainter, pal, variant: int):
    """Subtle hand-placed biome details on CenterB tiles so large decks feel alive."""
    kind = pal["kind"]
    if kind == "meadow" and variant == 1:
        # Tiny lilac & cream wildflower cluster with soft stem shadow
        tp.dot(5, LIFT + 14, pal["t_shd"])
        tp.dot(5, LIFT + 15, pal["accent1"])
        tp.dot(6, LIFT + 15, pal["accent2"])
        tp.dot(11, LIFT + 6, pal["t_shd"])
        tp.dot(11, LIFT + 7, pal["accent2"])
    elif kind == "moss" and variant == 1:
        # Pair of tiny warm amber moss-caps nestled in shade
        tp.dot(4, LIFT + 13, pal["c_deep"])
        tp.dot(4, LIFT + 14, pal["accent1"])
        tp.dot(5, LIFT + 14, pal["accent2"])
        tp.dot(11, LIFT + 6, pal["c_deep"])
        tp.dot(11, LIFT + 7, pal["accent1"])
        tp.dot(12, LIFT + 7, pal["accent2"])
    elif kind == "peat" and variant == 1:
        # Bent marsh sedge blades catching light
        tp.dot(6, LIFT + 12, pal["t_deep"])
        tp.dot(6, LIFT + 13, pal["accent1"])
        tp.dot(7, LIFT + 14, pal["accent2"])
        tp.dot(5, LIFT + 13, pal["t_hi"])
        tp.dot(11, LIFT + 7, pal["t_shd"])
        tp.dot(12, LIFT + 8, pal["accent1"])
    elif kind == "sandstone" and variant == 1:
        # Wind-blown pale salt-crust wisps along a crack
        tp.dot(4, LIFT + 15, pal["accent1"])
        tp.dot(5, LIFT + 15, pal["accent2"])
        tp.dot(6, LIFT + 14, pal["accent1"])
        tp.dot(11, LIFT + 6, pal["accent1"])
        tp.dot(12, LIFT + 6, pal["accent2"])


def apply_north_slope(tp: TilePainter, pal, x_start: int = 0, x_end: int = TW):
    """Smooth, continuous shaded north shoulder (clean colored sel-out, zero dashed fringe)."""
    wave = [0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 1, 1, 0, 0]
    for x in range(x_start, x_end):
        top = LIFT + 23 - wave[x]
        for uy in range(top + 1, TH):
            tp.clear(x, uy)
        # Continuous soft ambient shadow above the north crest
        tp.dot(x, top + 1, pal["g_ao"], 72)
        tp.dot(x, top + 2, pal["g_ao"], 28)
        # Smooth shaded shoulder stepping warmly onto the upper deck
        tp.dot(x, top, pal["t_deep"], 230)
        tp.dot(x, top - 1, pal["t_shd"])
        tp.dot(x, top - 2, pal["t_mid"] if (x % 4 != 0) else pal["t_shd"])
        tp.dot(x, top - 3, pal["t_hi"] if (x % 3 != 0) else pal["t_base"])


def apply_side_slope(tp: TilePainter, pal, is_west: bool, uy_start: int = LIFT, uy_end: int = LIFT + 24):
    """Clean sunlit west shoulder or cool shaded east shoulder with continuous soft AO."""
    for uy in range(uy_start, uy_end):
        if is_west:
            # West edge catches top-left key light cleanly (no jagged wobble gaps!)
            tp.dot(0, uy, pal["t_deep"], 180)
            tp.dot(1, uy, pal["t_mid"])
            tp.dot(2, uy, pal["t_sun"] if (uy % 4 != 0) else pal["t_hi"])
            tp.dot(3, uy, pal["t_hi"] if (uy % 3 != 0) else pal["t_base"])
        else:
            # East edge sits in cool shadow + casts a smooth 2px soft shadow onto lower ground
            tp.dot(15, uy, pal["g_ao"], 96)
            tp.dot(14, uy, pal["t_deep"], 235)
            tp.dot(13, uy, pal["t_shd"])
            tp.dot(12, uy, pal["t_mid"] if (uy % 3 != 0) else pal["t_shd"])
            tp.dot(11, uy, pal["t_base"] if (uy % 2 == 0) else pal["t_mid"])


def round_outer_north_corner(tp: TilePainter, pal, is_west: bool):
    """Smooth circular bevel on NW or NE corner with continuous soft outer shadow."""
    cx = 7 if is_west else 8
    cy = LIFT + 16
    for uy in range(LIFT + 16, TH):
        for x in range(TW):
            if (is_west and x > 7) or (not is_west and x < 8):
                continue
            dist = math.hypot(x - cx, uy - cy)
            if dist > 8.6:
                tp.clear(x, uy)
            elif dist > 7.7:
                tp.dot(x, uy, pal["g_ao"], 32)
            elif dist > 6.9:
                tp.dot(x, uy, pal["g_ao"], 78)
            elif dist > 5.9:
                tp.dot(x, uy, pal["t_deep"], 230)
            elif dist > 4.8:
                tp.dot(x, uy, pal["t_mid"] if is_west else pal["t_shd"])
            elif dist > 3.7:
                tp.dot(x, uy, pal["t_hi"] if is_west else pal["t_mid"])


def apply_south_cliff_corner(tp: TilePainter, pal, is_west: bool):
    """Sculpted 3D cylindrical corner bevel on SW (warm lit wrap) or SE (cool shaded wrap)."""
    curve = [8, 6, 4, 3, 2, 1, 1, 0]
    orig = Canvas(TW, TH)
    orig.blit(tp.c, 0, 0, blend=False)
    for k, rise in enumerate(curve):
        x = k if is_west else (TW - 1 - k)
        if rise == 0:
            continue
        for uy in range(0, LIFT + 4):
            tp.clear(x, uy)
        for uy in range(0, LIFT + 3):
            px = orig.get(x, TH - 1 - uy)
            if px[3] > 0 and uy + rise < LIFT + 20:
                tp.c.set(x, TH - 1 - (uy + rise), px)
        # Smooth feathered ground shadow wrapping under the corner
        if rise >= 1:
            tp.dot(x, max(0, rise - 1), pal["g_ao"], 96)
        if rise >= 2:
            tp.dot(x, rise - 2, pal["g_ao"], 48)
        # Cylindrical side lighting on the turning cliff wall
        if k == 0:
            for uy in range(rise + 3, LIFT + rise):
                tp.dot(x, uy, pal["c_ao"] if not is_west else pal["c_deep"], 230)
            tp.dot(x, LIFT + rise, pal["t_deep"], 230)
            tp.dot(x, LIFT + rise + 1, pal["t_shd"] if not is_west else pal["t_mid"])
        elif k == 1:
            for uy in range(rise + 3, LIFT + rise - 2):
                tp.dot(x, uy, pal["c_deep"] if not is_west else pal["c_warm"])
            tp.dot(x, LIFT + rise, pal["t_shd"] if not is_west else pal["t_hi"])
            tp.dot(x, LIFT + rise + 1, pal["t_mid"] if not is_west else pal["t_sun"])
        elif k <= 3:
            if not is_west:
                # Cool deeper shade wrapping around SE corner
                for uy in range(rise + 3, LIFT + rise - 2):
                    tp.dot(x, uy, pal["c_deep"], 95 if k == 2 else 55, blend=True)
            else:
                # Warm key-light bounce catching the SW corner shoulder!
                for uy in range(rise + 6, LIFT + rise - 3):
                    if (uy + k) % 2 == 0:
                        tp.dot(x, uy, pal["c_hi"], 65, blend=True)


def add_front_lip_polish(tp: TilePainter, pal):
    """Organic wavy sunlit crest just behind the front overhang (NO flat straight neon bar!)."""
    crest = [0, 1, 1, 0, 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 1, 0]
    for x in range(TW):
        if crest[x]:
            tp.dot(x, LIFT, pal["t_sun"] if pal["kind"] != "sandstone" else pal["t_hi"])
            if x % 3 == 1:
                tp.dot(x, LIFT + 1, pal["t_hi"])
        else:
            tp.dot(x, LIFT, pal["t_hi"])
            if x % 4 == 0:
                tp.dot(x, LIFT - 1, pal["t_base"])


def build_inner_corner(pal, is_west: bool) -> TilePainter:
    """Concave NW or NE inner corner tile blending smoothly into W/E and N shoulders."""
    tp = TilePainter()
    paint_deck_base(tp, pal, variant=0)
    for uy in range(LIFT + 16, LIFT + 24):
        for x in range(TW):
            dx = x if is_west else (TW - 1 - x)
            dy = (LIFT + 23) - uy
            dist = math.hypot(dx, dy)
            if dist < 1.5:
                tp.clear(x, uy)
                tp.dot(x, uy, pal["g_ao"], 68)
            elif dist < 2.6:
                tp.dot(x, uy, pal["t_deep"], 225)
            elif dist < 3.8:
                tp.dot(x, uy, pal["t_shd"])
            elif dist < 4.9:
                tp.dot(x, uy, pal["t_mid"])
    return tp


# ============================================================================
# Pass-3 Hand-Sculpted 3/4 Stairs (Architectural Front Cut + Broad Side Treads)
# ============================================================================

def paint_front_recessed_stairs(tp: TilePainter, pal, offset: int = 0):
    """Sculpt 4 solid, architectural 3/4 steps recessed cleanly into the south cliff.
    - offset = 0 : center stair tile with framed stone/timber side curbs & organic entry pad
    - offset = -1: left adjacent cliff tile (receives clean angled retaining cheek on x=12..15)
    - offset = +1: right adjacent cliff tile (receives clean angled retaining cheek on x=0..3)
    """
    is_stone = pal["kind"] == "sandstone"
    if offset == 0:
        # Organic feathered worn landing pad on the upper deck (uy = LIFT..LIFT+4)
        pad_profile = [
            (2, 13, 255),
            (2, 13, 255),
            (3, 12, 230),
            (4, 11, 165),
            (5, 10, 95),
        ]
        for row_i, (x0, x1, alpha) in enumerate(pad_profile):
            uy = LIFT + row_i
            for x in range(x0, x1 + 1):
                col = pal["worn_hi"] if ((x + row_i * 2) % 4 == 1) else pal["worn"]
                if row_i == 0 and x in (2, 13):
                    col = pal["w_mid"]
                tp.dot(x, uy, col, alpha, blend=(alpha < 255))
        # Grounded contact shadow at stair base
        tp.fill(0, 0, TW, 1, pal["g_ao"], 50)
        tp.fill(0, 1, TW, 1, pal["g_ao"], 105)
        tp.fill(0, 2, TW, 1, pal["g_ao"], 165)

    # 4 steps ascending uy=3..22 (5px each), tapering cleanly from bottom flare to upper deck
    # step 0: half_w=9 (2px cheek buttress at base), step 1: 9 (1px cheek), steps 2-3: 7 (cleanly inside stair tile)
    step_half_widths = [9, 8, 7, 7]
    for step in range(4):
        half_w = step_half_widths[step]
        y0 = 3 + step * 5
        for col in range(TW):
            gx = col - 8 + offset * TW
            dist = half_w - abs(gx)
            if dist < -2:
                continue
            if dist == -2:
                # Subtle recessed shadow on cliff wall right outside retaining curb (strictly below grass lip!)
                for j in range(4):
                    if y0 + j < LIFT - 2:
                        tp.dot(col, y0 + j, pal["c_ao"], 115, blend=True)
                continue
            if dist == -1:
                # Retaining curb buttress tucked cleanly UNDER the overhanging grass/moss lip (never pierces turf!)
                if offset != 0 and y0 >= LIFT - 3:
                    continue
                for j, col_val in enumerate((
                    pal["w_out"],
                    pal["w_shd"],
                    pal["w_mid"] if gx < 0 else pal["w_shd"],
                    pal["w_top"] if gx < 0 else pal["w_mid"],
                    pal["w_shd"],
                )):
                    if y0 + j < LIFT - 2:
                        tp.dot(col, y0 + j, col_val)
                continue
            if dist == 0:
                # Inner framed stringer rail (catches warm light on east side, shades west side)
                tp.dot(col, y0 + 0, pal["w_out"])
                tp.dot(col, y0 + 1, pal["w_shd"])
                tp.dot(col, y0 + 2, pal["w_mid"] if gx < 0 else pal["w_hi"])
                tp.dot(col, y0 + 3, pal["w_top"] if gx < 0 else pal["w_sun"])
                if step < 3:
                    tp.dot(col, y0 + 4, pal["w_mid"] if gx < 0 else pal["w_top"])
                else:
                    # Top corner melts softly into the worn entry pad
                    tp.dot(col, y0 + 4, pal["worn"], 180, blend=True)
                continue

            # Inner step tread & recessed riser (dist >= 1)
            grain = (gx * 7 + step * 11) % 13
            joint = (is_stone and gx in (-3, 3) and (step % 2 == 0)) or (is_stone and gx == 0 and (step % 2 == 1))
            tp.dot(col, y0 + 0, pal["w_out"])
            tp.dot(col, y0 + 1, pal["w_out"] if joint else (pal["w_shd"] if grain != 0 else pal["w_out"]))
            tp.dot(col, y0 + 2, pal["w_top"] if joint else (pal["w_sun"] if grain != 3 else pal["w_hi"]))
            tp.dot(col, y0 + 3, pal["w_mid"] if joint else (pal["w_hi"] if grain % 4 != 0 else pal["w_top"]))
            if step < 3:
                tp.dot(col, y0 + 4, pal["w_shd"] if joint else (pal["w_top"] if grain % 5 != 0 else pal["w_mid"]))
            else:
                # Topmost tread back edge blends smoothly into the worn deck landing pad
                tp.dot(col, y0 + 4, pal["worn_hi"] if (grain % 3 == 0) else pal["worn"], 210, blend=True)
            # Gentle ambient occlusion inside left cheek wall
            if gx == -(half_w - 1):
                tp.dot(col, y0 + 2, pal["w_top"])
                tp.dot(col, y0 + 3, pal["w_mid"])
                if step < 3:
                    tp.dot(col, y0 + 4, pal["w_shd"])


def build_side_stair_flight(pal, ascends_right: bool) -> TilePainter:
    """Pass-3 3/4-perspective side stair flight — broad warm walkable horizontal treads,
    soft selective colored outlines (NO harsh vertical zebra stripes!), and cribbing/stone carriage.
      ascends_right=True  : West side stair (foot at x=0, climbs rightward to x=15)
      ascends_right=False : East side stair (foot at x=15, climbs leftward to x=0)
    """
    tp = TilePainter()
    tread_h = 16
    is_stone = pal["kind"] == "sandstone"

    for step in range(4):
        # Step bottoms rise cleanly from lower ground to flush upper deck: 8, 12, 16, 20
        base_y = 8 + step * 4
        top_y = base_y + tread_h  # 24, 28, 32, 36 (meets deck cleanly at uy=20..36!)
        for local_x in range(4):
            u = step * 4 + local_x  # 0 (ground foot) .. 15 (platform join)
            x = u if ascends_right else (TW - 1 - u)
            # Smooth sloped ground contact line from uy=4 (outer) to uy=12 (inner)
            ground_y = 4 + (u * 8) // 15

            # Soft grounded cast shadow underneath the carriage foot
            tp.dot(x, ground_y - 2, pal["g_ao"], 45)
            tp.dot(x, ground_y - 1, pal["g_ao"], 110)

            # Solid cribbing / stone-block carriage wall from ground_y up to base_y
            for sy in range(ground_y, base_y):
                if sy == ground_y:
                    tp.dot(x, sy, pal["w_out"])
                elif sy == base_y - 1:
                    # Subtle shadow lip right beneath overhanging stair tread
                    tp.dot(x, sy, pal["w_shd"])
                elif sy == ground_y + 1:
                    tp.dot(x, sy, pal["w_shd"])
                else:
                    # Horizontal timber cribbing / coursed stone courses (breaks vertical striping!)
                    horiz_seam = (sy % 3 == 0)
                    vert_joint = (u % 4 == 0) and ((sy // 3) % 2 == 0)
                    if horiz_seam or vert_joint:
                        tp.dot(x, sy, pal["w_shd"])
                    elif (sy % 3 == 2) and not is_stone:
                        tp.dot(x, sy, pal["w_top"])
                    else:
                        tp.dot(x, sy, pal["w_mid"])

            # Soft selective-outline north back-curb (warm mid-dark, NOT harsh black!)
            tp.dot(x, top_y + 1, pal["w_shd"], 195)
            tp.dot(x, top_y, pal["w_top"] if local_x > 0 else pal["w_mid"])
            # Crisp south overhanging nosing underside
            tp.dot(x, base_y, pal["w_out"] if local_x == 0 else pal["w_shd"])

            # Broad walkable 3/4 tread & soft shaded riser (horizontal plank/stone feel!)
            for uy in range(base_y + 1, top_y):
                rel_y = uy - base_y  # 1..15
                # Two subtle horizontal plank/slab joints across the depth of the step
                plank_seam = rel_y in (5, 11)
                if local_x == 0:
                    # Soft shaded vertical riser (NO near-black stripe! Uses w_shd / w_mid)
                    if rel_y == 1 or rel_y == tread_h - 1:
                        c = pal["w_shd"]
                    elif plank_seam:
                        c = pal["w_out"]
                    else:
                        c = pal["w_shd"] if ascends_right else pal["w_mid"]
                elif local_x == 1:
                    # Sunlit step nosing (warm highlight without harsh white bar)
                    if plank_seam:
                        c = pal["w_mid"]
                    elif rel_y == tread_h - 1:
                        c = pal["w_top"]
                    else:
                        c = pal["w_sun"] if ascends_right else pal["w_hi"]
                elif local_x == 2:
                    # Broad central walkable tread
                    if plank_seam:
                        c = pal["w_mid"]
                    elif rel_y == tread_h - 1:
                        c = pal["w_mid"]
                    else:
                        c = pal["w_hi"] if ascends_right else pal["w_sun"]
                else:
                    # Inner tread edge softening gently into the next step's riser
                    if plank_seam:
                        c = pal["w_shd"]
                    elif rel_y == tread_h - 1:
                        c = pal["w_mid"]
                    else:
                        c = pal["w_top"] if step < 3 else pal["w_hi"]
                tp.dot(x, uy, c)

    # Extra soft ground shadow on the outer toe of step 0
    toe_x = 0 if ascends_right else (TW - 1)
    tp.dot(toe_x, 3, pal["g_ao"], 125)
    return tp


def build_side_stair_deck_join(pal, is_west: bool) -> TilePainter:
    """Platform edge tile where a West or East side stair lands onto the upper deck.
    Feathered organic footpath mouth (blends naturally into grass/moss/stone — no geometric patch!)."""
    tp = TilePainter()
    paint_deck_base(tp, pal, variant=0)
    # Clean side bevel above (uy=37..41) and below (uy=18..19) the stair opening
    apply_side_slope(tp, pal, is_west=is_west, uy_start=LIFT, uy_end=LIFT + 2)
    apply_side_slope(tp, pal, is_west=is_west, uy_start=LIFT + 19, uy_end=LIFT + 24)

    # Organic worn footpath mouth aligned flush with top step (uy = 20..36)
    # Irregular hand-shaped profile so it feels trodden rather than stamped!
    apron_depths = [2, 3, 5, 5, 6, 7, 6, 6, 5, 6, 5, 4, 4, 3, 3, 2, 1]
    for idx, depth in enumerate(apron_depths):
        uy = LIFT + 2 + idx  # uy = 20..36
        for k in range(depth):
            x = k if is_west else (TW - 1 - k)
            if k == 0:
                # Clean flush timber/stone threshold lip meeting the top step
                if idx in (0, 16):
                    tp.dot(x, uy, pal["w_mid"])
                elif idx in (5, 11):
                    tp.dot(x, uy, pal["w_top"])
                else:
                    tp.dot(x, uy, pal["w_hi"])
            elif k == 1:
                tp.dot(x, uy, pal["worn_hi"] if (idx % 3 != 0) else pal["worn"])
            elif k < depth - 2:
                tp.dot(x, uy, pal["worn"] if ((k + idx * 3) % 4 != 0) else pal["worn_hi"], 220, blend=True)
            elif k == depth - 2:
                tp.dot(x, uy, pal["worn"], 150, blend=True)
            else:
                # Feathered transition back into grass/moss/sandstone
                tp.dot(x, uy, pal["worn"], 82, blend=True)
    return tp


# ============================================================================
# Assemble complete 10x2 (160x96) tileset per biome
# ============================================================================

def build_biome_sheet(pal_key: str) -> Canvas:
    pal = PALETTES[pal_key]
    tiles = []

    # --- Row 0: 9-slice + center B ---
    # 0: NW outer corner
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    apply_north_slope(t, pal)
    apply_side_slope(t, pal, is_west=True)
    round_outer_north_corner(t, pal, is_west=True)
    tiles.append(t)

    # 1: N back edge
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    apply_north_slope(t, pal)
    tiles.append(t)

    # 2: NE outer corner
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    apply_north_slope(t, pal)
    apply_side_slope(t, pal, is_west=False)
    round_outer_north_corner(t, pal, is_west=False)
    tiles.append(t)

    # 3: W side edge
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    apply_side_slope(t, pal, is_west=True)
    tiles.append(t)

    # 4: Center deck A
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    add_deck_accents(t, pal, 0)
    tiles.append(t)

    # 5: Center deck B
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    add_deck_accents(t, pal, 1)
    tiles.append(t)

    # 6: E side edge
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    apply_side_slope(t, pal, is_west=False)
    tiles.append(t)

    # 7: SW outer corner (cliff + deck)
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    paint_cliff_base(t, pal, 0)
    add_front_lip_polish(t, pal)
    apply_side_slope(t, pal, is_west=True, uy_start=LIFT + 8, uy_end=LIFT + 24)
    apply_south_cliff_corner(t, pal, is_west=True)
    tiles.append(t)

    # 8: S front cliff A
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    paint_cliff_base(t, pal, 0)
    add_front_lip_polish(t, pal)
    tiles.append(t)

    # 9: SE outer corner (cliff + deck)
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    paint_cliff_base(t, pal, 1)
    add_front_lip_polish(t, pal)
    apply_side_slope(t, pal, is_west=False, uy_start=LIFT + 8, uy_end=LIFT + 24)
    apply_south_cliff_corner(t, pal, is_west=False)
    tiles.append(t)

    # --- Row 1: Front B, inner corners, front stairs + cheeks, side stairs + joins ---
    # 10: S front cliff B
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    paint_cliff_base(t, pal, 1)
    add_front_lip_polish(t, pal)
    tiles.append(t)

    # 11: Inner corner NW
    tiles.append(build_inner_corner(pal, is_west=True))

    # 12: Inner corner NE
    tiles.append(build_inner_corner(pal, is_west=False))

    # 13: Front stair center (recessed into cliff face)
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    paint_cliff_base(t, pal, 0)
    add_front_lip_polish(t, pal)
    paint_front_recessed_stairs(t, pal, offset=0)
    tiles.append(t)

    # 14: Front stair left cheek (tile immediately WEST of front stair)
    t = TilePainter()
    paint_deck_base(t, pal, 0)
    paint_cliff_base(t, pal, 0)
    add_front_lip_polish(t, pal)
    paint_front_recessed_stairs(t, pal, offset=-1)
    tiles.append(t)

    # 15: Front stair right cheek (tile immediately EAST of front stair)
    t = TilePainter()
    paint_deck_base(t, pal, 1)
    paint_cliff_base(t, pal, 1)
    add_front_lip_polish(t, pal)
    paint_front_recessed_stairs(t, pal, offset=+1)
    tiles.append(t)

    # 16: West side stair flight (climbs rightwards)
    tiles.append(build_side_stair_flight(pal, ascends_right=True))

    # 17: East side stair flight (climbs leftwards)
    tiles.append(build_side_stair_flight(pal, ascends_right=False))

    # 18: West side stair deck join
    tiles.append(build_side_stair_deck_join(pal, is_west=True))

    # 19: East side stair deck join
    tiles.append(build_side_stair_deck_join(pal, is_west=False))

    sheet = Canvas(COLS * TW, ROWS * TH)
    for idx, tp in enumerate(tiles):
        col = idx % COLS
        row = idx // COLS
        sheet.blit(tp.c, col * TW, row * TH, blend=False)
    return sheet


# ============================================================================
# Visual mockup compositor (renders a realistic L-shaped chunk island per biome!)
# ============================================================================

def render_island_mockup(sheet: Canvas, pal_key: str) -> Canvas:
    """Composite a realistic multi-tile L-shaped raised platform with front stairs
    and side stairs onto a biome-colored ground field so we can visually inspect
    every seam, corner, shadow, and stair transition at 4x zoom."""
    pal = PALETTES[pal_key]
    gw, gh = 9, 6  # 9x6 tiles (144x144 px in 16x24 cell grid!)
    cw, ch = gw * 16, gh * 24 + 24
    scene = Canvas(cw, ch)
    # Soft organic biome ground background
    bg = pal["bg_preview"]
    bg_d = pal["t_shd"] if pal["kind"] != "sandstone" else pal["c_hi"]
    for y in range(ch):
        for x in range(cw):
            n = ((x // 4) * 31 + (y // 4) * 17) % 11
            scene.set(x, y, hex_rgba(bg_d if n == 0 else bg, 255))

    def stamp_tile(tile_idx: int, gx: int, gy: int):
        sx = (tile_idx % COLS) * TW
        sy = (tile_idx // COLS) * TH
        # Unity pivot (0.5, 12/48) places tile bottom (py=47) at ground cell bottom!
        dx = gx * 16
        dy = (gy + 1) * 24 - TH + 24
        scene.blit(sheet, dx, dy, sx, sy, TW, TH, blend=True)

    # L-shaped raised platform (gy=1..4, gx=2..6, with a notch at (2,1) and (6,4)):
    # Row gy=1 (north crest):      (3,1)=NW, (4,1)=N, (5,1)=N, (6,1)=NE
    # Row gy=2 (step out west):    (2,2)=NW, (3,2)=InnerNW, (4,2)=CenterA, (5,2)=CenterB, (6,2)=EastStairJoin, (7,2)=EastStair
    # Row gy=3 (full middle):      (1,3)=WestStair, (2,3)=WestStairJoin, (3,3)=CenterB, (4,3)=CenterA, (5,3)=CenterB, (6,3)=SE
    # Row gy=4 (south front):      (2,4)=SW, (3,4)=FrontLCheek, (4,4)=FrontStair, (5,4)=FrontRCheek
    # Paint back-to-front (north to south) just like Unity Tilemap sorting!
    layout = [
        # gy = 1
        (0, 3, 1), (1, 4, 1), (1, 5, 1), (2, 6, 1),
        # gy = 2
        (0, 2, 2), (11, 3, 2), (4, 4, 2), (5, 5, 2), (19, 6, 2), (17, 7, 2),
        # gy = 3
        (16, 1, 3), (18, 2, 3), (5, 3, 3), (4, 4, 3), (5, 5, 3), (9, 6, 3),
        # gy = 4
        (7, 2, 4), (14, 3, 4), (13, 4, 4), (15, 5, 4),
    ]
    for tid, gx, gy in layout:
        stamp_tile(tid, gx, gy)
    return scene


def write_unity_meta(png_path: Path, guid_hex: str):
    meta_path = png_path.with_suffix(".png.meta")
    if meta_path.exists():
        return
    meta = f"""fileFormatVersion: 2
guid: {guid_hex}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 1
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 0
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.25}}
  spritePixelsToUnits: 16
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    meta_path.write_text(meta)


def write_folder_meta(folder: Path, guid_hex: str):
    meta_path = folder.parent / (folder.name + ".meta")
    if meta_path.exists():
        return
    meta_path.write_text(
        f"""fileFormatVersion: 2
guid: {guid_hex}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    )


def main():
    OUT_UNITY.mkdir(parents=True, exist_ok=True)
    OUT_SRC.mkdir(parents=True, exist_ok=True)
    write_folder_meta(OUT_UNITY, "8a41e09b7c2f4d18b62a9f401d773c00")

    guids = {
        "spread-meadow":     "8a41e09b7c2f4d18b62a9f401d773c01",
        "grovelands-moss":   "8a41e09b7c2f4d18b62a9f401d773c02",
        "sodden-peat":       "8a41e09b7c2f4d18b62a9f401d773c03",
        "beating-sandstone": "8a41e09b7c2f4d18b62a9f401d773c04",
    }

    # Also build one combined 2x2 showcase of all four biomes in context (4x zoomed)
    mockups = {}
    for key in PALETTES:
        sheet = build_biome_sheet(key)
        out_png = OUT_UNITY / f"upper-{key}.png"
        sheet.save(out_png)
        write_unity_meta(out_png, guids[key])
        # Save 4x zoomed tileset sheet for visual inspection
        sheet.scale_nearest(4).save(OUT_SRC / f"upper-{key}-sheet-4x.png")
        mock = render_island_mockup(sheet, key)
        mockups[key] = mock
        mock.scale_nearest(4).save(OUT_SRC / f"upper-{key}-preview-4x.png")
        print(f"Built {out_png} ({sheet.w}x{sheet.h}) + 4x previews")

    # Combined 2x2 biome comparison grid (at 3x zoom so it's super crisp to inspect)
    keys = ["spread-meadow", "grovelands-moss", "sodden-peat", "beating-sandstone"]
    mw, mh = mockups[keys[0]].w, mockups[keys[0]].h
    pad = 4
    grid = Canvas(mw * 2 + pad * 3, mh * 2 + pad * 3)
    grid.fill(0, 0, grid.w, grid.h, hex_rgba(0x16181c, 255))
    for idx, k in enumerate(keys):
        gx = pad + (idx % 2) * (mw + pad)
        gy = pad + (idx // 2) * (mh + pad)
        grid.blit(mockups[k], gx, gy, blend=False)
    grid.scale_nearest(3).save(OUT_SRC / "all-biomes-preview-3x.png")

    # Write atlas spec JSON so pixel editors / Unity code share one contract
    spec = {
        "tileWidth": TW,
        "tileHeight": TH,
        "lift": LIFT,
        "columns": COLS,
        "rows": ROWS,
        "tiles": [
            "0:NW", "1:N", "2:NE", "3:W", "4:CenterA", "5:CenterB", "6:E", "7:SW", "8:S_A", "9:SE",
            "10:S_B", "11:InnerNW", "12:InnerNE", "13:FrontStair", "14:FrontStairL", "15:FrontStairR",
            "16:WestStair", "17:EastStair", "18:WestStairJoin", "19:EastStairJoin",
        ],
    }
    (OUT_SRC / "tileset-spec.json").write_text(json.dumps(spec, indent=2) + "\n")
    print("Done!")


if __name__ == "__main__":
    main()
