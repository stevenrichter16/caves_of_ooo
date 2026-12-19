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

Atlas layout: 10 columns x 3 rows of 16x48 tiles (160x144 pixels total).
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

  Row 2 (y = 96..143) — Creative Shapes, Narrow Ridges, Pillars & Elevated Bridges:
   20: Pillar (1x1 knoll)    21: RidgeH (1-deep N+S)  22: RidgeW (west nose)
   23: RidgeE (east nose)    24: SpineV (1-wide W+E)  25: SpineN (north tip)
   26: SpineS (south prow)   27: InnerSW (south bay)  28: InnerSE (south bay)
   29: BridgeSpan (pass-under elevated timber/stone span)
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
COLS, ROWS = 10, 3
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
# Row 2 Creative-Shape Builders (1x1 Pillars, Narrow Ridges, Spines, Inner Bays & Bridges)
# ============================================================================

def _apply_narrow_cliff_prow(tp: TilePainter, pal):
    """Smoothly round BOTH the west and east sides of a 1-tile-wide south cliff prow
    (used by Pillar and SpineS) without pinching the middle strata/stones."""
    curve = [6, 4, 2, 1, 0]
    orig = Canvas(TW, TH)
    orig.blit(tp.c, 0, 0, blend=False)
    for is_west in (True, False):
        for k, rise in enumerate(curve):
            if rise == 0:
                continue
            x = k if is_west else (TW - 1 - k)
            for uy in range(0, LIFT + 4):
                tp.clear(x, uy)
            for uy in range(0, LIFT + 3):
                px = orig.get(x, TH - 1 - uy)
                if px[3] > 0 and uy + rise < LIFT + 18:
                    tp.c.set(x, TH - 1 - (uy + rise), px)
            # Soft ground shadow curving around the rounded base
            tp.dot(x, max(0, rise - 1), pal["g_ao"], 96)
            if rise >= 2:
                tp.dot(x, rise - 2, pal["g_ao"], 46)
            # Cylindrical side shading on west (warm) and east (cool) flanks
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
            elif k == 2 and not is_west:
                for uy in range(rise + 3, LIFT + rise - 2):
                    tp.dot(x, uy, pal["c_deep"], 85, blend=True)


def build_pillar_tile(pal) -> TilePainter:
    """Tile 20: Isolated 1x1 rounded knoll / mesa outcrop / stepping pillar."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0)
    paint_cliff_base(tp, pal, 1)
    add_front_lip_polish(tp, pal)
    apply_side_slope(tp, pal, is_west=True, uy_start=LIFT + 6, uy_end=LIFT + 24)
    apply_side_slope(tp, pal, is_west=False, uy_start=LIFT + 6, uy_end=LIFT + 24)
    apply_north_slope(tp, pal)
    round_outer_north_corner(tp, pal, is_west=True)
    round_outer_north_corner(tp, pal, is_west=False)
    _apply_narrow_cliff_prow(tp, pal)
    # Tiny biome crown signature right near center of the knoll cap
    if pal["kind"] == "meadow":
        tp.dot(7, LIFT + 10, pal["accent1"])
        tp.dot(8, LIFT + 10, pal["accent2"])
    elif pal["kind"] == "moss":
        tp.dot(7, LIFT + 10, pal["accent1"])
        tp.dot(8, LIFT + 11, pal["accent2"])
    elif pal["kind"] == "peat":
        tp.dot(7, LIFT + 10, pal["accent1"])
        tp.dot(8, LIFT + 11, pal["accent2"])
    else:
        tp.dot(7, LIFT + 10, pal["accent1"])
        tp.dot(8, LIFT + 10, pal["accent2"])
    return tp


def build_ridge_h_tile(pal) -> TilePainter:
    """Tile 21: 1-tile-deep horizontal narrow ridge / cliff balcony (N + S exposed)."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0)
    paint_cliff_base(tp, pal, 0)
    add_front_lip_polish(tp, pal)
    apply_north_slope(tp, pal)
    return tp


def build_ridge_cap_tile(pal, is_west: bool) -> TilePainter:
    """Tiles 22 & 23: West or East rounded nose of a 1-tile-deep horizontal ridge."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0 if is_west else 1)
    paint_cliff_base(tp, pal, 0 if is_west else 1)
    add_front_lip_polish(tp, pal)
    apply_north_slope(tp, pal)
    apply_side_slope(tp, pal, is_west=is_west, uy_start=LIFT + 8, uy_end=LIFT + 24)
    round_outer_north_corner(tp, pal, is_west=is_west)
    apply_south_cliff_corner(tp, pal, is_west=is_west)
    return tp


def build_spine_v_tile(pal) -> TilePainter:
    """Tile 24: 1-tile-wide vertical causeway / finger spine (W + E exposed)."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0)
    apply_side_slope(tp, pal, is_west=True)
    apply_side_slope(tp, pal, is_west=False)
    return tp


def build_spine_n_tile(pal) -> TilePainter:
    """Tile 25: North semicircular tip of a 1-tile-wide vertical peninsula."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0)
    apply_north_slope(tp, pal)
    apply_side_slope(tp, pal, is_west=True)
    apply_side_slope(tp, pal, is_west=False)
    round_outer_north_corner(tp, pal, is_west=True)
    round_outer_north_corner(tp, pal, is_west=False)
    return tp


def build_spine_s_tile(pal) -> TilePainter:
    """Tile 26: South sculpted cliff prow of a 1-tile-wide vertical finger."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 1)
    paint_cliff_base(tp, pal, 1)
    add_front_lip_polish(tp, pal)
    apply_side_slope(tp, pal, is_west=True, uy_start=LIFT + 6, uy_end=LIFT + 24)
    apply_side_slope(tp, pal, is_west=False, uy_start=LIFT + 6, uy_end=LIFT + 24)
    _apply_narrow_cliff_prow(tp, pal)
    return tp


def build_inner_south_corner(pal, is_west: bool) -> TilePainter:
    """Tiles 27 & 28: Concave SW or SE inner bay corner (where the south-west or
    south-east diagonal neighbor is lower ground, e.g., U-courtyards, rings & zig-zags)."""
    tp = TilePainter()
    paint_deck_base(tp, pal, 0)
    for uy in range(LIFT, LIFT + 6):
        for x in range(TW):
            dx = x if is_west else (TW - 1 - x)
            dy = uy - LIFT
            dist = math.hypot(dx, dy)
            if dist < 1.5:
                tp.dot(x, uy, pal["t_shd"] if not is_west else pal["t_mid"])
            elif dist < 2.7:
                tp.dot(x, uy, pal["t_mid"] if not is_west else pal["t_hi"])
            elif dist < 3.9:
                tp.dot(x, uy, pal["t_hi"] if is_west else pal["t_base"])
    return tp


def build_bridge_span_tile(pal) -> TilePainter:
    """Tile 29: Elevated pass-under timber or carved-stone bridge span (UpperSupport.Span).
    Upper walkable deck at uy=19..40 with guard curbs, heavy underside arch/beam at uy=11..18,
    and an open translucent pass-through ground shadow at uy=1..6 so water, paths & actors pass beneath!"""
    tp = TilePainter()
    is_stone = pal["kind"] == "sandstone"

    # Soft translucent pass-under shadow cast onto the lower ground (uy = 0..6)
    tp.fill(0, 1, TW, 1, pal["g_ao"], 40)
    tp.fill(0, 2, TW, 3, pal["g_ao"], 88)
    tp.fill(0, 5, TW, 1, pal["g_ao"], 44)

    # Heavy underside structural arch / timber stringer beam (uy = 12..18)
    for x in range(TW):
        # Gentle central arch lift: 2px higher in middle so bridge reads as spanning open air!
        arch_lift = 2 if 5 <= x <= 10 else (1 if 2 <= x <= 13 else 0)
        y_bot = 11 + arch_lift
        for uy in range(y_bot, LIFT + 1):
            if uy == y_bot:
                tp.dot(x, uy, pal["w_out"])
            elif uy == y_bot + 1:
                tp.dot(x, uy, pal["w_shd"])
            elif uy == LIFT:
                # Underside shadow tuck beneath south curb overhang
                tp.dot(x, uy, pal["w_out"] if (x % 4 == 0) else pal["w_shd"])
            else:
                if is_stone:
                    # Voussoir stone arch blocks
                    joint = (x in (3, 8, 12))
                    tp.dot(x, uy, pal["w_shd"] if joint else (pal["w_mid"] if uy < LIFT - 1 else pal["w_top"]))
                else:
                    # Timber truss cross-bracing & boltheads
                    post = (x in (1, 2, 13, 14))
                    brace = (abs(x - 7.5) < 5 and ((x + uy) % 4 == 0))
                    tp.dot(x, uy, pal["w_shd"] if (post or brace) else pal["w_mid"])

    # South guard curb / low railing beam (uy = LIFT+1 .. LIFT+3)
    for x in range(TW):
        post = (x in (1, 2, 13, 14))
        tp.dot(x, LIFT + 1, pal["w_shd"])
        tp.dot(x, LIFT + 2, pal["w_top"] if not post else pal["w_sun"])
        tp.dot(x, LIFT + 3, pal["w_hi"] if not post else pal["w_sun"])

    # Walkable planked/flagged elevated bridge deck (uy = LIFT+4 .. LIFT+19)
    for uy in range(LIFT + 4, LIFT + 20):
        for x in range(TW):
            if is_stone:
                # Dressed sandstone flagstones with worn center wheel/foot track
                seam_x = (x in (0, 5, 11)) if ((uy // 6) % 2 == 0) else (x in (3, 8, 14))
                seam_y = (uy in (LIFT + 9, LIFT + 15))
                if seam_x or seam_y:
                    c = pal["w_mid"]
                elif 4 <= x <= 11 and (LIFT + 7 <= uy <= LIFT + 16):
                    c = pal["w_sun"] if ((x + uy) % 5 == 0) else pal["w_hi"]
                else:
                    c = pal["w_hi"] if ((x * 3 + uy) % 4 != 0) else pal["w_top"]
            else:
                # Transverse wooden boardwalk planks (vertical plank joints every 4px!)
                seam = (x % 4 == 0)
                nail = (x % 4 == 2) and (uy in (LIFT + 5, LIFT + 18))
                if seam:
                    c = pal["w_shd"]
                elif nail:
                    c = pal["w_shd"]
                elif x % 4 == 1:
                    c = pal["w_sun"] if (LIFT + 6 <= uy <= LIFT + 17) else pal["w_hi"]
                elif x % 4 == 2:
                    c = pal["w_hi"] if ((x + uy) % 5 != 0) else pal["w_top"]
                else:
                    c = pal["w_top"]
            tp.dot(x, uy, c)

    # North guard curb / back railing (uy = LIFT+20 .. LIFT+22)
    for x in range(TW):
        post = (x in (1, 2, 13, 14))
        tp.dot(x, LIFT + 20, pal["w_mid"] if not post else pal["w_top"])
        tp.dot(x, LIFT + 21, pal["w_top"] if not post else pal["w_hi"])
        tp.dot(x, LIFT + 22, pal["w_shd"], 215)
        tp.dot(x, LIFT + 23, pal["g_ao"], 50)
    return tp


# ============================================================================
# Assemble complete 10x3 (160x144) tileset per biome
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

    # --- Row 2: Creative shapes, narrow ridges, pillars, inner south bays & bridge spans ---
    tiles.append(build_pillar_tile(pal))                           # 20: Pillar (1x1)
    tiles.append(build_ridge_h_tile(pal))                          # 21: RidgeH (1-deep)
    tiles.append(build_ridge_cap_tile(pal, is_west=True))          # 22: RidgeW
    tiles.append(build_ridge_cap_tile(pal, is_west=False))         # 23: RidgeE
    tiles.append(build_spine_v_tile(pal))                          # 24: SpineV (1-wide)
    tiles.append(build_spine_n_tile(pal))                          # 25: SpineN
    tiles.append(build_spine_s_tile(pal))                          # 26: SpineS
    tiles.append(build_inner_south_corner(pal, is_west=True))      # 27: InnerSW
    tiles.append(build_inner_south_corner(pal, is_west=False))     # 28: InnerSE
    tiles.append(build_bridge_span_tile(pal))                      # 29: BridgeSpan

    sheet = Canvas(COLS * TW, ROWS * TH)
    for idx, tp in enumerate(tiles):
        col = idx % COLS
        row = idx // COLS
        sheet.blit(tp.c, col * TW, row * TH, blend=False)
    return sheet


# ============================================================================
# Auto-tiling compositor (mirrors ArchwayArt.Tilesets.cs 1:1!) & 12 Creative Shapes
# ============================================================================

# Legend for ASCII shape blueprints:
#   '.' = lower ground
#   '#' = solid raised platform (UpperSupport.Solid)
#   '=' = elevated pass-under bridge span (UpperSupport.Span)
#   'v' = front stair foot (climbs north onto solid tile at y-1)
#   '<' = west side stair foot (climbs east onto solid tile at x+1)
#   '>' = east side stair foot (climbs west onto solid tile at x-1)
CREATIVE_SHAPES = [
    (
        "tiny-stepping-knoll",
        "Tiny Stepping Knoll (1x1)",
        [
            ".....",
            "..#>.",
            ".....",
        ],
    ),
    (
        "narrow-lookout-ridge",
        "Narrow Lookout Ridge (5x1)",
        [
            ".......",
            ".#####.",
            "...v...",
        ],
    ),
    (
        "promontory-finger",
        "Promontory Finger (1x4)",
        [
            ".....",
            "..#..",
            ".<#..",
            "..#..",
            "..#..",
            ".....",
        ],
    ),
    (
        "compact-square-terrace",
        "Compact Terrace (3x3)",
        [
            "......",
            ".###..",
            ".###>.",
            ".###..",
            "..v...",
        ],
    ),
    (
        "twin-mesa-skybridge",
        "Twin-Mesa Skybridge",
        [
            "..........",
            ".###..###.",
            ".###==###.",
            ".###..###.",
            "..v....v..",
        ],
    ),
    (
        "horseshoe-courtyard",
        "Horseshoe Courtyard (U-Bay)",
        [
            ".........",
            ".#######.",
            ".##...##.",
            "<##...##>",
            "..v...v..",
        ],
    ),
    (
        "ring-atoll-hollow",
        "Ring Atoll (Sunken Pit)",
        [
            "........",
            ".######.",
            ".##..##.",
            "<##..##.",
            ".######.",
            "....v...",
        ],
    ),
    (
        "switchback-escarpment",
        "Switchback Zig-Zag Escarpment",
        [
            ".........",
            ".####....",
            "...###...",
            "....####>",
            ".<##==##.",
            "...v.....",
        ],
    ),
    (
        "cross-bastion",
        "Cross Bastion Keep",
        [
            ".........",
            "...###...",
            ".#######.",
            "<#######>",
            "...###...",
            "....v....",
        ],
    ),
    (
        "stepping-archipelago",
        "Archipelago Outcrops",
        [
            ".........",
            ".#....##.",
            ".#==####.",
            "....###>.",
            ".#...v...",
            ".........",
        ],
    ),
    (
        "crescent-overlook",
        "Crescent Moon Terrace",
        [
            ".........",
            "..#####..",
            ".###.###.",
            "<##...##>",
            ".........",
        ],
    ),
    (
        "grand-causeway-bastion",
        "Grand Causeway Bastion",
        [
            "...........",
            ".##.....##.",
            ".#########.",
            "<#########>",
            ".##.....##.",
            "..v.....v..",
        ],
    ),
]


def parse_shape(grid):
    """Parse an ASCII platform blueprint into supports dict + stairs dict."""
    supports = {}
    stairs = {}  # top (x,y) -> foot (x,y), plus foot_to_top
    foot_to_top = {}
    h = len(grid)
    w = len(grid[0])
    for y, row in enumerate(grid):
        for x, ch in enumerate(row):
            if ch == "#":
                supports[(x, y)] = "solid"
            elif ch == "=":
                supports[(x, y)] = "span"
    for y, row in enumerate(grid):
        for x, ch in enumerate(row):
            if ch == "v" and supports.get((x, y - 1)) == "solid":
                stairs[(x, y - 1)] = (x, y)
                foot_to_top[(x, y)] = (x, y - 1)
            elif ch == "<" and supports.get((x + 1, y)) == "solid":
                stairs[(x + 1, y)] = (x, y)
                foot_to_top[(x, y)] = (x + 1, y)
            elif ch == ">" and supports.get((x - 1, y)) == "solid":
                stairs[(x - 1, y)] = (x, y)
                foot_to_top[(x, y)] = (x - 1, y)
    return w, h, supports, stairs, foot_to_top


def _compose_cell_tile(sheet: Canvas, supports, stairs, x: int, y: int) -> Canvas:
    """Compose one 16x48 platform tile using the exact same rules as ArchwayArt.Tilesets.cs."""
    cell = Canvas(TW, TH)

    def blit_slot(slot: int, x0: int = 0, x1: int = TW, uy0: int = 0, uy1: int = TH, blend: bool = False):
        sx = (slot % COLS) * TW
        sy = (slot // COLS) * TH
        py0 = TH - uy1
        py1 = TH - uy0
        cell.blit(sheet, x0, py0, sx + x0, sy + py0, x1 - x0, py1 - py0, blend=blend)

    kind = supports[(x, y)]
    if kind == "span":
        blit_slot(29)
        return cell

    west = (x - 1, y) not in supports
    east = (x + 1, y) not in supports
    north = (x, y - 1) not in supports
    south = (x, y + 1) not in supports
    west_span = supports.get((x - 1, y)) == "span"
    east_span = supports.get((x + 1, y)) == "span"

    foot = stairs.get((x, y))
    front_stair = foot is not None and foot[1] > y
    west_stair = foot is not None and foot[1] == y and foot[0] < x
    east_stair = foot is not None and foot[1] == y and foot[0] > x

    nw_inner = (not west) and (not north) and ((x - 1, y - 1) not in supports)
    ne_inner = (not east) and (not north) and ((x + 1, y - 1) not in supports)
    sw_inner = (not west) and (not south) and ((x - 1, y + 1) not in supports)
    se_inner = (not east) and (not south) and ((x + 1, y + 1) not in supports)

    alt = ((((x * 73 + y * 151) ^ (x * 19 - y * 37)) & 3) == 1) or ((((x * 31 + y * 59) >> 2) & 3) == 2)

    if front_stair:
        blit_slot(13)
        if north:
            if west and east:
                blit_slot(25, 0, TW, LIFT + 14, TH)
            elif west:
                blit_slot(0, 0, TW, LIFT + 14, TH)
            elif east:
                blit_slot(2, 0, TW, LIFT + 14, TH)
            else:
                blit_slot(1, 0, TW, LIFT + 14, TH)
    elif north and south:
        if west and east:
            blit_slot(20)  # Pillar (1x1)
        elif west:
            blit_slot(22)  # RidgeW
        elif east:
            blit_slot(23)  # RidgeE
        else:
            blit_slot(21)  # RidgeH
    elif west and east:
        if north:
            blit_slot(25)  # SpineN
        elif south:
            blit_slot(26)  # SpineS
        else:
            blit_slot(24)  # SpineV
    elif south:
        if west:
            blit_slot(7)
        elif east:
            blit_slot(9)
        else:
            blit_slot(10 if alt else 8)
    elif north:
        if west:
            blit_slot(0)
        elif east:
            blit_slot(2)
        else:
            blit_slot(1)
    else:
        if west:
            blit_slot(18 if west_stair else 3)
        elif east:
            blit_slot(19 if east_stair else 6)
        else:
            blit_slot(5 if alt else 4)

    # Cut cheeks beside an adjacent front stair
    front_left = (x - 1, y) in stairs and stairs[(x - 1, y)][1] > y
    front_right = (x + 1, y) in stairs and stairs[(x + 1, y)][1] > y
    if south and (not front_stair) and (front_left != front_right):
        if front_left:
            blit_slot(15, 0, 4, 0, LIFT + 4)
        else:
            blit_slot(14, TW - 4, TW, 0, LIFT + 4)

    # Side stair landing joins on narrow/corner tiles, and bridge abutment landings on EVERY span entry!
    if west_span or (west_stair and (north or south or (west and east))):
        blit_slot(18, 0, 7, LIFT + 2, LIFT + 19)
    if east_span or (east_stair and (north or south or (west and east))):
        blit_slot(19, TW - 7, TW, LIFT + 2, LIFT + 19)

    # Concave inner corners (north & south bays)
    if nw_inner:
        blit_slot(11, 0, 7, LIFT + 16, LIFT + 24)
    if ne_inner:
        blit_slot(12, 9, TW, LIFT + 16, LIFT + 24)
    if sw_inner:
        blit_slot(27, 0, 6, LIFT, LIFT + 7)
    if se_inner:
        blit_slot(28, 10, TW, LIFT, LIFT + 7)

    return cell


def render_shape_scene(sheet: Canvas, pal_key: str, grid, transparent_bg: bool = False) -> Canvas:
    """Render any ASCII platform shape onto biome ground (or transparent canvas for stamps)."""
    pal = PALETTES[pal_key]
    gw, gh, supports, stairs, foot_to_top = parse_shape(grid)
    cw, ch = gw * 16, gh * 24 + 24
    scene = Canvas(cw, ch)

    if not transparent_bg:
        bg = pal["bg_preview"]
        bg_d = pal["t_shd"] if pal["kind"] != "sandstone" else pal["c_hi"]
        for y in range(ch):
            for x in range(cw):
                n = ((x // 4) * 31 + (y // 4) * 17) % 11
                scene.set(x, y, hex_rgba(bg_d if n == 0 else bg, 255))

    # Paint back-to-front (north to south) matching Unity's Tilemap row sorting
    for gy in range(gh):
        for gx in range(gw):
            dx = gx * 16
            dy = (gy + 1) * 24 - TH + 24
            if (gx, gy) in supports:
                tile_canvas = _compose_cell_tile(sheet, supports, stairs, gx, gy)
                scene.blit(tile_canvas, dx, dy, blend=True)
            elif (gx, gy) in foot_to_top:
                tx, ty = foot_to_top[(gx, gy)]
                if ty == gy:
                    slot = 16 if gx < tx else 17
                    sx = (slot % COLS) * TW
                    sy = (slot // COLS) * TH
                    scene.blit(sheet, dx, dy, sx, sy, TW, TH, blend=True)
    return scene


def render_island_mockup(sheet: Canvas, pal_key: str) -> Canvas:
    """Default L-shaped showcase island (for the 2x2 biome comparison preview)."""
    grid = [
        ".........",
        "...####..",
        "..#####>.",
        ".<#####..",
        "..####...",
        "....v....",
    ]
    return render_shape_scene(sheet, pal_key, grid, transparent_bg=False)


def render_biome_shape_plate(sheet: Canvas, pal_key: str, shape_indices) -> Canvas:
    """Compose a 3x2 gallery plate of 6 distinct creative platform shapes for one biome."""
    panels = []
    for idx in shape_indices:
        _, _, grid = CREATIVE_SHAPES[idx]
        panels.append(render_shape_scene(sheet, pal_key, grid, transparent_bg=False))
    cell_w = max(p.w for p in panels)
    cell_h = max(p.h for p in panels)
    pad = 4
    cols, rows = 3, 2
    plate = Canvas(cols * cell_w + (cols + 1) * pad, rows * cell_h + (rows + 1) * pad)
    plate.fill(0, 0, plate.w, plate.h, hex_rgba(0x16181c, 255))
    pal = PALETTES[pal_key]
    bg = pal["bg_preview"]
    bg_d = pal["t_shd"] if pal["kind"] != "sandstone" else pal["c_hi"]
    for i, p in enumerate(panels):
        cx = pad + (i % cols) * (cell_w + pad)
        cy = pad + (i // cols) * (cell_h + pad)
        # Fill panel frame with biome ground so all 6 panels align cleanly
        for y in range(cell_h):
            for x in range(cell_w):
                n = ((x // 4) * 31 + (y // 4) * 17) % 11
                plate.set(cx + x, cy + y, hex_rgba(bg_d if n == 0 else bg, 255))
        ox = cx + (cell_w - p.w) // 2
        oy = cy + (cell_h - p.h) // 2
        plate.blit(p, ox, oy, blend=False)
    return plate


def render_all_12_shapes_gallery(sheets: dict) -> Canvas:
    """Render all 12 creative platform shapes across all 4 biomes in one 4x3 showcase!"""
    biomes = ["spread-meadow", "grovelands-moss", "sodden-peat", "beating-sandstone"]
    panels = []
    for idx, (_, _, grid) in enumerate(CREATIVE_SHAPES):
        bkey = biomes[idx % len(biomes)]
        panels.append((bkey, render_shape_scene(sheets[bkey], bkey, grid, transparent_bg=False)))
    cell_w = max(p.w for _, p in panels)
    cell_h = max(p.h for _, p in panels)
    pad = 4
    cols, rows = 4, 3
    gallery = Canvas(cols * cell_w + (cols + 1) * pad, rows * cell_h + (rows + 1) * pad)
    gallery.fill(0, 0, gallery.w, gallery.h, hex_rgba(0x16181c, 255))
    for i, (bkey, p) in enumerate(panels):
        pal = PALETTES[bkey]
        bg = pal["bg_preview"]
        bg_d = pal["t_shd"] if pal["kind"] != "sandstone" else pal["c_hi"]
        cx = pad + (i % cols) * (cell_w + pad)
        cy = pad + (i // cols) * (cell_h + pad)
        for y in range(cell_h):
            for x in range(cell_w):
                n = ((x // 4) * 31 + (y // 4) * 17) % 11
                gallery.set(cx + x, cy + y, hex_rgba(bg_d if n == 0 else bg, 255))
        ox = cx + (cell_w - p.w) // 2
        oy = cy + (cell_h - p.h) // 2
        gallery.blit(p, ox, oy, blend=False)
    return gallery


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

    # Build all 4 biome sheets (160x144 = 10x3 of 16x48) + 4x sheet/mockup previews
    sheets = {}
    mockups = {}
    for key in PALETTES:
        sheet = build_biome_sheet(key)
        sheets[key] = sheet
        out_png = OUT_UNITY / f"upper-{key}.png"
        sheet.save(out_png)
        write_unity_meta(out_png, guids[key])
        sheet.scale_nearest(4).save(OUT_SRC / f"upper-{key}-sheet-4x.png")
        mock = render_island_mockup(sheet, key)
        mockups[key] = mock
        mock.scale_nearest(4).save(OUT_SRC / f"upper-{key}-preview-4x.png")
        print(f"Built {out_png} ({sheet.w}x{sheet.h}) + 4x previews")

    # Combined 2x2 biome comparison grid (at 3x zoom)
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

    # Full 4x3 showcase of all 12 creative platform shapes across all 4 biomes (3x zoom)
    gallery = render_all_12_shapes_gallery(sheets)
    gallery.scale_nearest(3).save(OUT_SRC / "creative-shapes-gallery-3x.png")
    print(f"Built creative-shapes-gallery-3x.png ({gallery.w * 3}x{gallery.h * 3})")

    # Per-biome 3x2 creative shape plates (6 varied shapes per biome at 3x zoom)
    biome_plates = {
        "spread-meadow":     [0, 1, 4, 5, 6, 10],
        "grovelands-moss":   [2, 3, 4, 6, 7, 8],
        "sodden-peat":       [0, 1, 4, 9, 10, 11],
        "beating-sandstone": [1, 3, 4, 5, 8, 11],
    }
    for bkey, indices in biome_plates.items():
        plate = render_biome_shape_plate(sheets[bkey], bkey, indices)
        plate.scale_nearest(3).save(OUT_SRC / f"shapes-{bkey}-3x.png")

    # Export standalone 1x transparent PNG stamps for all 12 shapes in their showcase biome
    var_dir = OUT_SRC / "variations"
    var_dir.mkdir(parents=True, exist_ok=True)
    for idx, (slug, _, sgrid) in enumerate(CREATIVE_SHAPES):
        bkey = keys[idx % len(keys)]
        stamp = render_shape_scene(sheets[bkey], bkey, sgrid, transparent_bg=True)
        stamp.save(var_dir / f"{slug}-{bkey}.png")

    # Write atlas + creative shapes spec JSON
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
            "20:Pillar", "21:RidgeH", "22:RidgeW", "23:RidgeE", "24:SpineV",
            "25:SpineN", "26:SpineS", "27:InnerSW", "28:InnerSE", "29:BridgeSpan",
        ],
        "shapes": [
            {"id": slug, "name": title, "grid": sgrid}
            for slug, title, sgrid in CREATIVE_SHAPES
        ],
    }
    (OUT_SRC / "tileset-spec.json").write_text(json.dumps(spec, indent=2) + "\n")
    print("Done!")


if __name__ == "__main__":
    main()
