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
        # Turf ramp: deep cool shadow -> rich mid -> warm sunlit crown
        "t_deep": 0x2f4d1c,
        "t_shd":  0x3f6523,
        "t_mid":  0x537c2a,
        "t_base": 0x628b31,
        "t_hi":   0x79a13c,
        "t_sun":  0x96b84c,
        "t_rim":  0xb2cc62,
        # Cliff earth & embedded fieldstone ramp
        "c_ao":   0x281c14,
        "c_deep": 0x452d1d,
        "c_mid":  0x694429,
        "c_warm": 0x875a35,
        "c_hi":   0xa87648,
        "s_shd":  0x5a4c3b,
        "s_mid":  0x84745c,
        "s_hi":   0xae9c7c,
        "s_rim":  0xc9ba98,
        # Accent: warm meadow flower / root / ground AO
        "root":   0x543822,
        "root_hi":0x7d5736,
        "accent1":0xe4a874,
        "accent2":0xf4d898,
        "g_ao":   0x1d2c12,
        # Timber stair ramp (warm weathered oak)
        "w_out":  0x2c1b13,
        "w_shd":  0x583620,
        "w_mid":  0x875632,
        "w_top":  0xb9854c,
        "w_hi":   0xdbb071,
        "w_sun":  0xf2d498,
        "worn":   0x907741,
        "worn_hi":0xad9356,
        "bg_preview": 0x4b7429,
    },
    "grovelands-moss": {
        "title": "Grovelands Mossy Root Bank",
        "kind": "moss",
        # Deep forest moss ramp (matches Loamyard / Springwell live ground)
        "t_deep": 0x1d2f18,
        "t_shd":  0x2c451e,
        "t_mid":  0x3c5a25,
        "t_base": 0x4b6a2c,
        "t_hi":   0x628036,
        "t_sun":  0x7e9944,
        "t_rim":  0x9cb258,
        # Rich damp loam & pale fungal root strata
        "c_ao":   0x1a1412,
        "c_deep": 0x322119,
        "c_mid":  0x4c3324,
        "c_warm": 0x674731,
        "c_hi":   0x825d3e,
        "s_shd":  0x473c2e,
        "s_mid":  0x6b5c47,
        "s_hi":   0x918065,
        "s_rim":  0xb3a182,
        # Fungal amber caps & pale choir-root accents
        "root":   0x5d4935,
        "root_hi":0x8d7758,
        "accent1":0xc96b2c,
        "accent2":0xeba148,
        "g_ao":   0x131e10,
        # Dark weathered cedar stairs
        "w_out":  0x211511,
        "w_shd":  0x462c1c,
        "w_mid":  0x6f482b,
        "w_top":  0x9a6d42,
        "w_hi":   0xbe935e,
        "w_sun":  0xdab782,
        "worn":   0x6c5933,
        "worn_hi":0x877142,
        "bg_preview": 0x3b4d22,
    },
    "sodden-peat": {
        "title": "Sodden Peat Rim & Knoll",
        "kind": "peat",
        # Damp olive-sedge marsh turf (harmonized with sodden-ground.png, NO 1px black wireframe!)
        "t_deep": 0x26351c,
        "t_shd":  0x364b25,
        "t_mid":  0x48622f,
        "t_base": 0x577338,
        "t_hi":   0x6d8943,
        "t_sun":  0x87a052,
        "t_rim":  0xa4b868,
        # Dark wet cut-peat layers & reed-root strata
        "c_ao":   0x181311,
        "c_deep": 0x2e1e17,
        "c_mid":  0x4a3121,
        "c_warm": 0x67462d,
        "c_hi":   0x845e3c,
        "s_shd":  0x243027,  # wet peat seep band
        "s_mid":  0x593d29,  # horizontal peat cut
        "s_hi":   0x7a5738,
        "s_rim":  0x9b744d,
        # Reed tufts & marsh bog-pegs
        "root":   0x432b1c,
        "root_hi":0x704d31,
        "accent1":0x8a9c4a,
        "accent2":0xc0b96e,
        "g_ao":   0x132014,
        # Wet driftwood/boardwalk timber stairs
        "w_out":  0x221712,
        "w_shd":  0x493221,
        "w_mid":  0x725135,
        "w_top":  0x9c764e,
        "w_hi":   0xbe986b,
        "w_sun":  0xd9ba8e,
        "worn":   0x725b37,
        "worn_hi":0x8e7448,
        "bg_preview": 0x4f6d2e,
    },
    "beating-sandstone": {
        "title": "Beating Sandstone & Salt Shelf",
        "kind": "sandstone",
        # Sun-baked ochre / pale salt crust ramp (harmonized with beating-materials.png)
        "t_deep": 0x85522f,
        "t_shd":  0xa46b3b,
        "t_mid":  0xc2874c,
        "t_base": 0xd69f5f,
        "t_hi":   0xe5b777,
        "t_sun":  0xf2ce91,
        "t_rim":  0xfbe3b6,
        # Terracotta-to-umber stratified sandstone cliff
        "c_ao":   0x381c16,
        "c_deep": 0x5c2e20,
        "c_mid":  0x84442a,
        "c_warm": 0xa85b35,
        "c_hi":   0xc97b46,
        "s_shd":  0x703925,
        "s_mid":  0xb36c3e,
        "s_hi":   0xd89456,
        "s_rim":  0xefc184,
        # Pale salt crust veins & drifted sand
        "root":   0x764228,
        "root_hi":0xc78d56,
        "accent1":0xead6ac,
        "accent2":0xfaf0d4,
        "g_ao":   0x422518,
        # Cut sandstone stairs
        "w_out":  0x44231a,
        "w_shd":  0x773f28,
        "w_mid":  0xa35e36,
        "w_top":  0xcf8e52,
        "w_hi":   0xe8b574,
        "w_sun":  0xf8d9a2,
        "worn":   0xc98f52,
        "worn_hi":0xe0ad6c,
        "bg_preview": 0xb8864f,
    },
}


# ============================================================================
# Hand-crafted pixel-art cluster patterns (zero noisy single-pixel confetti)
# ============================================================================

# 16x24 calm, lush organic turf clusters (low-contrast interior so actors/items pop!)
# Letters: m=t_mid, b=t_base, h=t_hi, s=t_sun (NO dark polka-dot holes in flat turf!)
TURF_DECK_A = [
    "bbbbbmbbbhbbbbbb",
    "bbbbmmmbbhbbbbbb",
    "bbbbbmmbbbbbbhbb",
    "bbbbbbbbbbbbbhhb",
    "bbhbbbbbbbbbbbbb",
    "bbhbbbbbbmmbbbbb",
    "bbbbbbbbmmmmbbbb",
    "bbbbbbbbbmmbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bmbbbbbbbbbbbbbb",
    "bmmbbbbbbhhbbbbb",
    "bbmbbbbbbhbbbbmb",
    "bbbbbbbbbbbbbmmb",
    "bbbbbhbbbbbbbbmb",
    "bbbbbhbbbbbbbbbb",
    "bbbbbbbbbbmmbbbb",
    "bbbbbbbbbbmmbbbb",
    "bmmbbbbbbbbbbbbb",
    "bmmbbbbbbbbbhbbb",
    "bbbbbbhbbbbbhbbb",
    "bbbbbbhbbbbbbbbb",
    "bbbbbbbbbbmmbbbb",
    "bbhbbbbbbbmmbbbb",
    "bbbbbbbbbbbbbbbb",
]

TURF_DECK_B = [
    "bbbbbbbbbbbbbbhb",
    "bbmmbbbbbbbbbbhb",
    "bbmmbbbbhbbbbbbb",
    "bbbbbbbbhbbbbbbb",
    "bbbbbbbbbbbbmmbb",
    "bbbhbbbbbbbbmmbb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbmmbbbbbbbb",
    "bbbbbbmmbbbbhbbb",
    "bbbbbbbbbbbbhbbb",
    "bbbbbbbbbbbbbbbb",
    "bhbbbbbbbbbbbbbb",
    "bhbbbbbbmmbbbbbb",
    "bbbbbbbbmmbbbbbb",
    "bbbbbbbbbbbbbbmb",
    "bbmmbbbbbhbbbmmb",
    "bbmmbbbbbhbbbbmb",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbbhb",
    "bbbbhbbbbmmbbbhh",
    "bbbbhbbbbmmbbbbb",
    "bbbbbbbbbbbbbbbb",
    "bmmbbbbbhbbbbbbb",
    "bbbbbbbbhbbbbbbb",
]

# Natural weathered sandstone slabs (varied broad plates, subtle seams, wind-worn edges)
STONE_DECK_A = [
    "hbbbbbbbbmbhhbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbhbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "mmmmmdmmmmmmmdmm",
    "bbbhhbbbbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbbmbbbbbbhbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "bbbbbbmbbbbbbbbb",
    "mmdmmmmmmmmmdmmm",
    "bbbbbbbbbbhhbbbb",
    "bbhbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "bbbbbbbbbbbbbmbb",
    "mmmmmmmdmmmmmdmm",
]

STONE_DECK_B = [
    "bbbbbbbbbmbbbbbb",
    "bbbbhbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbhhbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "mmmdmmmmmmmmmdmm",
    "bbbbbbbbbbbbbbbb",
    "bbbbmbbbbbbbbbbb",
    "bbhhmbbbbbbbbbbb",
    "bbbbmbbbbbbbbbmb",
    "bbbbmbbbbbbbbbmb",
    "bbbbmbbbbbbbbbmb",
    "bbbbmbbbbbbbbbmb",
    "mmmmmmmdmmmmmmmm",
    "bbbbbbbbbbbbbbbb",
    "bbbbbbbbbhbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bhbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "bbbbbbbbbmbbbbbb",
    "mmdmmmmmmmmmmmdm",
]

# Hand-pixelled 16x18 cliff faces (top row = uy=17 just below deck lip, bottom row = uy=0 ground contact)
# Legend:
#   T=t_sun, H=t_hi, G=t_base, g=t_mid, D=t_shd, O=t_deep  (overhanging turf/moss lip)
#   a=c_ao (under-lip AO), 0=c_deep, 1=c_mid, 2=c_warm, 3=c_hi (earth/strata)
#   r=s_shd, R=s_mid, S=s_hi, L=s_rim (embedded rocks / peat bands / sandstone ledges)
#   k=root, K=root_hi, .=transparent, x=ground AO dark, y=ground AO soft
CLIFF_MEADOW_A = [
    "HTTHGHTTHGHTTHGH",  # uy=17 sunlit overhang crest
    "GGHGGGHGGGGHGGGH",  # uy=16 turf lip body
    "DgGDggGDDgGDggGD",  # uy=15 scalloped hanging grass blades
    "aODaaDgaaODaaDga",  # uy=14 crisp AO shadow tucked right under lip
    "21aa11a221aa11aa",  # uy=13 upper clay with shadow pocket
    "3211221322122112",  # uy=12 warm sunlit clay ridge
    "211SSSL21122kK21",  # uy=11 embedded fieldstone + root knuckle
    "11RSSRr1121kK111",  # uy=10
    "10rRRrr0111k0101",  # uy=9  recessed shadow under stone
    "0000000100001100",  # uy=8  mid horizontal stratum shadow
    "2211222111SSSL12",  # uy=7  lower warm clay + second stone
    "112211121RSSRr11",  # uy=6
    "101101101rRRrr01",  # uy=5
    "0000100000000000",  # uy=4  deep earth base
    "x00000000000000x",  # uy=3  base taper
    "xxDGxxxxgGDxxxxx",  # uy=2  contact AO + tiny grass blades bridging ground
    "yyyyyyyyyyyyyyyy",  # uy=1  soft ground shadow
    "..yyyyyyyyyyyy..",  # uy=0  feathered shadow
]

CLIFF_MEADOW_B = [
    "THGHTTHGHHTTHGHT",  # uy=17
    "HGGGHGGGGGHGGGHG",  # uy=16
    "ggGDDgGGggGDgGGD",  # uy=15
    "aDgaaODaaDgaaODa",  # uy=14
    "1aa221a11aa221a1",  # uy=13
    "21kK321221232212",  # uy=12 root + clay cluster
    "1kK2211211221121",  # uy=11
    "1k1111SSSL111211",  # uy=10 central boulder cluster
    "00101RSSRr101101",  # uy=9
    "00000rRRrr000000",  # uy=8
    "1221100000221122",  # uy=7
    "2112112211122111",  # uy=6
    "1011011010110101",  # uy=5
    "0000000100000000",  # uy=4
    "x00000000000000x",  # uy=3
    "xxxxgGDxxxxDGxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_MOSS_A = [
    "HTTHGHTTHGHTTHGH",  # uy=17
    "GGHGGGGHGGGHGGGG",  # uy=16
    "DgGGDgGGDDgGGDgG",  # uy=15
    "aODgaODgaaODgaOD",  # uy=14 deep moss lip + AO
    "1aDgaaD11aDgaaD1",  # uy=13 hanging moss tendrils!
    "21g122g221g12212",  # uy=12
    "211kKK21121kKK21",  # uy=11 pale gnarled fungal roots
    "10kK1k1011kK1k10",  # uy=10
    "00k0000000k00000",  # uy=9  dark loam hollow
    "1211221112112211",  # uy=8
    "2112112121121121",  # uy=7
    "1011011010110110",  # uy=6
    "1001001010010010",  # uy=5
    "0000000000000000",  # uy=4
    "x00000000000000x",  # uy=3
    "xxDGxxxxDGxxxxDx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_MOSS_B = [
    "GHTTHGHTTHGHHTTH",  # uy=17
    "GGGHGGGHGGGGHGGG",  # uy=16
    "DDgGGDgGGDgGGDgG",  # uy=15
    "aaODgaODgaODgaOD",  # uy=14
    "21aD1aDga1aD1aDg",  # uy=13
    "221g21g1221g21g1",  # uy=12
    "1211211kKK211211",  # uy=11
    "110110kK1k110110",  # uy=10
    "000000k000000000",  # uy=9
    "2211221112211221",  # uy=8
    "1121121211211211",  # uy=7
    "1011011010110110",  # uy=6
    "0001000100010001",  # uy=5
    "0000000000000000",  # uy=4
    "x00000000000000x",  # uy=3
    "xxxDGxxxxgGDxxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_PEAT_A = [
    "HTTHGHHTTHGHTTHG",  # uy=17
    "GGHGGGGGHGGGHGGG",  # uy=16
    "DgGDgGGDDgGDgGGD",  # uy=15
    "aODaaDgaaODaaDga",  # uy=14
    "21aa22aa21aa22aa",  # uy=13 rich dark cut peat
    "3222112232221122",  # uy=12 horizontal peat layer
    "1110111011101110",  # uy=11 cut seam
    "rrrrrrrrrrrrrrrr",  # uy=10 dark wet seep band
    "2211221122112211",  # uy=9
    "322kK223322kK223",  # uy=8  weathered shoring stake/root
    "211kK112211kK112",  # uy=7
    "100k0001100k0001",  # uy=6
    "rrrrrr00rrrrrrrr",  # uy=5  lower wet line
    "0000000000000000",  # uy=4
    "x00000000000000x",  # uy=3
    "xxDGxxxxgGDxxxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_PEAT_B = [
    "THGHTTHGHTTHGHHT",  # uy=17
    "HGGGHGGGHGGGGHGG",  # uy=16
    "gGGDDgGDgGGDDgGD",  # uy=15
    "aDgaaODaaDgaaODa",  # uy=14
    "22aa21aa22aa21aa",  # uy=13
    "1122322211223222",  # uy=12
    "1110111011101110",  # uy=11
    "rrrrrrrrrrrrrrrr",  # uy=10
    "2112211221122112",  # uy=9
    "2211322222113222",  # uy=8
    "1101211111012111",  # uy=7
    "0000100000001000",  # uy=6
    "00rrrrrrrrrrrr00",  # uy=5
    "0000000000000000",  # uy=4
    "x00000000000000x",  # uy=3
    "xxxxgGDxxxxDGxxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_SANDSTONE_A = [
    "TTHHHTTHHHTTHHHT",  # uy=17 crisp sunlit sandstone/salt rim
    "HGGGHGGGHGGGHGGG",  # uy=16 upper cap plate
    "DggDDggDDggDDggD",  # uy=15 stepped cap underside
    "aaaa0aaaaaaaa0aa",  # uy=14 sharp overhang shadow + vertical crack
    "3322033322233022",  # uy=13 warm ochre upper bed
    "2221022211222011",  # uy=12
    "1110011100111001",  # uy=11 stratum recess
    "SSSLSSSSSLSSSSSL",  # uy=10 protruding sandstone shelf!
    "RRRRRRRRRRRRRRRR",  # uy=9
    "1101111011110111",  # uy=8  recessed shade
    "2202222022220222",  # uy=7  lower terracotta bed
    "1101111011110111",  # uy=6
    "0000000000000000",  # uy=5  deep umber fissure
    "1121111211112111",  # uy=4  base ledge
    "x00000000000000x",  # uy=3
    "xxSSxxxxSSxxxxxx",  # uy=2  drifted sand/salt pebbles at base
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
]

CLIFF_SANDSTONE_B = [
    "HHHTTHHHTTHHHTTH",  # uy=17
    "GGGHGGGHGGGHGGGH",  # uy=16
    "ggDDggDDggDDggDD",  # uy=15
    "aa0aaaaaaaa0aaaa",  # uy=14
    "2203322233203322",  # uy=13
    "1102211222102211",  # uy=12
    "0001100111001100",  # uy=11
    "SLSSSSSLSSSSSLSS",  # uy=10
    "RRRRRRRRRRRRRRRR",  # uy=9
    "1111011110111101",  # uy=8
    "2222022220222202",  # uy=7
    "1111011110111101",  # uy=6
    "0000000000000000",  # uy=5
    "1112111121111211",  # uy=4
    "x00000000000000x",  # uy=3
    "xxxxSSxxxxxxSSxx",  # uy=2
    "yyyyyyyyyyyyyyyy",  # uy=1
    "..yyyyyyyyyyyy..",  # uy=0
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
        return (pal["g_ao"], 128)
    if ch == "y":
        return (pal["g_ao"], 64)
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
        }[ch],
        255,
    )


def paint_deck_base(tp: TilePainter, pal, variant: int = 0):
    pat = (
        (STONE_DECK_A if variant == 0 else STONE_DECK_B)
        if pal["kind"] == "sandstone"
        else (TURF_DECK_A if variant == 0 else TURF_DECK_B)
    )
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
    """Tiny hand-placed biome details on center deck tiles."""
    kind = pal["kind"]
    if kind == "meadow" and variant == 1:
        # Small 3-pixel wildflower bud cluster
        tp.dot(5, LIFT + 14, pal["t_shd"])
        tp.dot(5, LIFT + 15, pal["accent1"])
        tp.dot(6, LIFT + 15, pal["accent2"])
        tp.dot(11, LIFT + 6, pal["t_shd"])
        tp.dot(11, LIFT + 7, pal["accent2"])
    elif kind == "moss" and variant == 1:
        # Tiny amber cap pair
        tp.dot(4, LIFT + 13, pal["c_deep"])
        tp.dot(4, LIFT + 14, pal["accent1"])
        tp.dot(5, LIFT + 14, pal["accent2"])
        tp.dot(10, LIFT + 7, pal["accent1"])
        tp.dot(11, LIFT + 8, pal["accent2"])
    elif kind == "peat" and variant == 1:
        # Small sedge tuft
        tp.dot(6, LIFT + 12, pal["t_deep"])
        tp.dot(6, LIFT + 13, pal["accent1"])
        tp.dot(7, LIFT + 14, pal["accent2"])
        tp.dot(5, LIFT + 13, pal["t_hi"])
    elif kind == "sandstone" and variant == 1:
        # Subtle wind-blown salt rim fleck
        tp.dot(4, LIFT + 15, pal["accent1"])
        tp.dot(5, LIFT + 15, pal["accent2"])
        tp.dot(6, LIFT + 14, pal["accent1"])
        tp.dot(11, LIFT + 7, pal["accent1"])
        tp.dot(12, LIFT + 7, pal["accent2"])


def apply_north_slope(tp: TilePainter, pal, x_start: int = 0, x_end: int = TW):
    """Soft, shaded north shoulder (NO 1px black wireframe!)."""
    # Organic 1px wave along top crown (uy = LIFT+23 .. LIFT+18)
    wave = [1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 0]
    for x in range(x_start, x_end):
        top = LIFT + 23 - wave[x]
        # Clear above top
        for uy in range(top + 1, TH):
            tp.clear(x, uy)
        # Soft semi-transparent ground shadow behind the north slope
        tp.dot(x, top + 1, pal["g_ao"], 58)
        # Gentle shaded slope down from sunlit crest into cool north rim
        tp.dot(x, top, pal["t_deep"], 210)
        tp.dot(x, top - 1, pal["t_shd"])
        tp.dot(x, top - 2, pal["t_mid"] if (x % 3) else pal["t_shd"])
        tp.dot(x, top - 3, pal["t_hi"] if (x % 4 != 0) else pal["t_sun"])
        tp.dot(x, top - 4, pal["t_base"] if (x % 3 != 0) else pal["t_hi"])


def apply_side_slope(tp: TilePainter, pal, is_west: bool, uy_start: int = LIFT, uy_end: int = LIFT + 24):
    """Beveled sunlit west shoulder or cool shaded east shoulder + soft cast shadow."""
    for uy in range(uy_start, uy_end):
        wobble = 1 if ((uy // 4) % 3 == 0) else 0
        if is_west:
            # West edge faces the top-left key light -> warm sunlit rim!
            if wobble == 1:
                tp.clear(0, uy)
                tp.dot(0, uy, pal["g_ao"], 45)
                tp.dot(1, uy, pal["t_shd"], 230)
                tp.dot(2, uy, pal["t_hi"])
                tp.dot(3, uy, pal["t_sun"])
                tp.dot(4, uy, pal["t_hi"] if (uy % 2) else pal["t_base"])
            else:
                tp.dot(0, uy, pal["t_deep"], 200)
                tp.dot(1, uy, pal["t_mid"])
                tp.dot(2, uy, pal["t_sun"])
                tp.dot(3, uy, pal["t_hi"])
        else:
            # East edge is away from key light -> cool shaded bevel + soft cast shadow!
            if wobble == 1:
                tp.dot(15, uy, pal["g_ao"], 80)
                tp.dot(14, uy, pal["t_deep"], 220)
                tp.dot(13, uy, pal["t_shd"])
                tp.dot(12, uy, pal["t_mid"])
                tp.dot(11, uy, pal["t_base"] if (uy % 2) else pal["t_mid"])
            else:
                tp.dot(15, uy, pal["g_ao"], 95)
                tp.dot(14, uy, pal["t_deep"], 235)
                tp.dot(13, uy, pal["t_shd"])
                tp.dot(12, uy, pal["t_mid"])


def round_outer_north_corner(tp: TilePainter, pal, is_west: bool):
    """Smooth circular bevel on NW or NE corner."""
    # Radius ~7 px centered inside corner
    cx = 7 if is_west else 8
    cy = LIFT + 16
    for uy in range(LIFT + 16, TH):
        for x in range(TW):
            if (is_west and x > 7) or (not is_west and x < 8):
                continue
            dx = x - cx
            dy = uy - cy
            dist = math.hypot(dx, dy)
            if dist > 8.1:
                tp.clear(x, uy)
            elif dist > 7.1:
                tp.dot(x, uy, pal["g_ao"], 62)
            elif dist > 6.1:
                tp.dot(x, uy, pal["t_deep"], 220)
            elif dist > 5.0:
                tp.dot(x, uy, pal["t_shd"] if not is_west else pal["t_mid"])
            elif dist > 3.8:
                tp.dot(x, uy, pal["t_mid"] if not is_west else pal["t_sun"])


def apply_south_cliff_corner(tp: TilePainter, pal, is_west: bool):
    """Bevel the SW or SE corner smoothly from the rounded turf lip all the way down the cliff face."""
    # Corner rise curve (how many pixels each outer column lifts to round the corner)
    curve = [8, 6, 4, 3, 2, 1, 1, 0]
    # Snapshot original tile so we can shift columns vertically cleanly
    orig = Canvas(TW, TH)
    orig.blit(tp.c, 0, 0, blend=False)
    for k, rise in enumerate(curve):
        x = k if is_west else (TW - 1 - k)
        if rise == 0:
            continue
        # Shift cliff pixels (uy = 0..LIFT+2) upward by `rise`
        for uy in range(0, LIFT + 4):
            tp.clear(x, uy)
        for uy in range(0, LIFT + 3):
            px = orig.get(x, TH - 1 - uy)
            if px[3] > 0 and uy + rise < LIFT + 20:
                tp.c.set(x, TH - 1 - (uy + rise), px)
        # Soft feathered shadow right below the lifted corner
        tp.dot(x, max(0, rise - 1), pal["g_ao"], 90)
        if rise >= 2:
            tp.dot(x, rise - 2, pal["g_ao"], 45)
        # Crisp outer bevel shading on the side of the cliff
        if k == 0:
            for uy in range(rise + 3, LIFT + rise):
                tp.dot(x, uy, pal["c_ao"], 225)
            tp.dot(x, LIFT + rise, pal["t_deep"], 220)
            tp.dot(x, LIFT + rise + 1, pal["t_shd"] if not is_west else pal["t_mid"])
        elif k == 1:
            for uy in range(rise + 3, LIFT + rise - 2):
                tp.dot(x, uy, pal["c_deep"] if not is_west else pal["c_mid"])
            tp.dot(x, LIFT + rise, pal["t_shd"] if not is_west else pal["t_hi"])
            tp.dot(x, LIFT + rise + 1, pal["t_mid"] if not is_west else pal["t_sun"])
        elif not is_west and k <= 3:
            # Shade the right (SE) cliff turn subtly cooler/darker
            for uy in range(rise + 3, LIFT + rise - 2):
                if (uy + k) % 2 == 0:
                    tp.dot(x, uy, pal["c_deep"], 85, blend=True)


def add_front_lip_polish(tp: TilePainter, pal):
    """Warm sunlit top-edge highlight just behind the front cliff overhang."""
    for x in range(TW):
        tp.dot(x, LIFT, pal["t_rim"] if (x % 3 == 1) else pal["t_sun"])
        if x % 4 != 0:
            tp.dot(x, LIFT + 1, pal["t_hi"])


def build_inner_corner(pal, is_west: bool) -> TilePainter:
    """Concave NW or NE inner corner tile (where the diagonal neighbor is lower ground).
    Blends seamlessly into the neighboring W/E and N slopes without bright notch halos."""
    tp = TilePainter()
    paint_deck_base(tp, pal, variant=0)
    for uy in range(LIFT + 16, LIFT + 24):
        for x in range(TW):
            dx = x if is_west else (TW - 1 - x)
            dy = (LIFT + 23) - uy
            dist = math.hypot(dx, dy)
            if dist < 1.6:
                tp.clear(x, uy)
                tp.dot(x, uy, pal["g_ao"], 58)
            elif dist < 2.7:
                tp.dot(x, uy, pal["t_deep"], 215)
            elif dist < 3.9:
                tp.dot(x, uy, pal["t_shd"])
            elif dist < 5.0:
                tp.dot(x, uy, pal["t_mid"])
    return tp


# ============================================================================
# Redesigned 3/4-Perspective Stairs (Front Recessed + West/East Angled Flights)
# ============================================================================

def paint_front_recessed_stairs(tp: TilePainter, pal, offset: int = 0):
    """Carve 4 crisp recessed steps into the south cliff face.
    offset = 0: center stair tile; offset = -1 / +1: left/right cut cheek beside stair.
    """
    if offset == 0:
        # Organic worn landing pad at top of stair on the upper deck
        for uy in range(LIFT, LIFT + 5):
            for x in range(2, 14):
                if uy == LIFT + 4 and (x < 4 or x > 11):
                    continue
                if uy == LIFT + 3 and (x == 2 or x == 13):
                    continue
                c = pal["worn_hi"] if ((x + uy) % 4 == 0) else pal["worn"]
                tp.dot(x, uy, c)
        # Soft contact shadow at stair foot
        tp.fill(0, 0, TW, 2, pal["g_ao"], 68)
        tp.fill(0, 2, TW, 2, pal["g_ao"], 128)

    # 4 steps ascending uy=3..22 (each step 5px tall, narrowing gently into the cut)
    for step in range(4):
        half_w = 10 - step  # step 0: 10px (2px into cheeks), step 3: 7px (inside center)
        y0 = 3 + step * 5
        for col in range(TW):
            gx = col - 8 + offset * TW
            dist_from_edge = half_w - abs(gx)
            if dist_from_edge < -1:
                continue
            if dist_from_edge == -1:
                # Only cast cheek recess shadow inside the cliff face (below turf crest)
                for j in range(4):
                    if y0 + j < LIFT:
                        tp.dot(col, y0 + j, pal["c_ao"], 165, blend=True)
                continue
            if dist_from_edge == 0:
                # Recessed wooden/stone side cheek rail
                tp.dot(col, y0 + 0, pal["w_out"])
                tp.dot(col, y0 + 1, pal["w_shd"])
                tp.dot(col, y0 + 2, pal["w_mid"] if gx < 0 else pal["w_hi"])
                tp.dot(col, y0 + 3, pal["w_top"] if gx < 0 else pal["w_sun"])
                tp.dot(col, y0 + 4, pal["w_shd"] if gx < 0 else pal["w_mid"])
                continue
            grain = (gx * 7 + step * 11) % 13
            tp.dot(col, y0 + 0, pal["w_out"])
            tp.dot(col, y0 + 1, pal["w_shd"] if grain != 0 else pal["w_out"])
            tp.dot(col, y0 + 2, pal["w_sun"] if grain != 3 else pal["w_hi"])
            tp.dot(col, y0 + 3, pal["w_hi"] if grain % 4 != 0 else pal["w_top"])
            tp.dot(col, y0 + 4, pal["w_top"] if grain % 5 != 0 else pal["w_mid"])
            if gx == -(half_w - 1):
                tp.dot(col, y0 + 2, pal["w_top"])
                tp.dot(col, y0 + 3, pal["w_mid"])
                tp.dot(col, y0 + 4, pal["w_shd"])


def build_side_stair_flight(pal, ascends_right: bool) -> TilePainter:
    """Proper 3/4-perspective side stair flight aligned directly with the upper deck!
    ascends_right=True  : West side stair (foot on left x=0, climbs to right x=15)
    ascends_right=False : East side stair (foot on right x=15, climbs to left x=0)

    Key geometry fix:
      - Deck walkable band is uy = 18..41 (24px tall).
      - Top step (step 3) sits flush with the deck: tread uy = 20..36, stringer uy = 13..19!
      - Steps descend smoothly down to step 0 (tread uy = 8..24, ground toe uy = 4..7)!
      - Solid sloped earth/timber cheek underneath (NO spindly floating stilt legs!),
        warm sunlit treads with subtle plank lines, and soft ground contact shadow.
    """
    tp = TilePainter()
    tread_h = 16
    for step in range(4):
        # Step bottoms rise cleanly from ground to upper deck: 8, 12, 16, 20
        base_y = 8 + step * 4
        top_y = base_y + tread_h  # 24, 28, 32, 36 (meets deck cleanly at uy=20..36!)
        for local_x in range(4):
            u = step * 4 + local_x  # 0 (outer/ground) .. 15 (inner/platform join)
            x = u if ascends_right else (TW - 1 - u)
            # Smooth sloped ground contact line from uy=4 (outer) to uy=12 (inner)
            ground_y = 4 + (u * 8) // 15
            # Soft 2-row ground contact shadow right under the stair carriage
            tp.dot(x, ground_y - 2, pal["g_ao"], 55)
            tp.dot(x, ground_y - 1, pal["g_ao"], 115)

            # Solid sloped timber/stone carriage cheek from ground_y up to base_y
            for sy in range(ground_y, base_y):
                if sy == ground_y:
                    tp.dot(x, sy, pal["w_out"])
                elif sy == base_y - 1:
                    tp.dot(x, sy, pal["w_top"] if local_x > 0 else pal["w_mid"])
                elif sy == ground_y + 1:
                    tp.dot(x, sy, pal["w_shd"])
                else:
                    # Subtle diagonal timber/stone grain in the solid carriage wall
                    seam = (u % 4 == 0)
                    tp.dot(x, sy, pal["w_shd"] if seam else pal["w_mid"])

            # North curb / back edge of stair
            tp.dot(x, top_y + 1, pal["w_out"], 210)
            tp.dot(x, top_y, pal["w_mid"] if local_x > 0 else pal["w_shd"])
            # South curb lip of stair
            tp.dot(x, base_y, pal["w_out"])

            # 3/4 tread & riser face (clean warm treads, soft shaded risers — no harsh stripes!)
            for uy in range(base_y + 1, top_y):
                plank_seam = (uy - base_y) in (5, 11)
                if local_x == 0:
                    # Shaded vertical riser face
                    c = pal["w_out"] if (uy == base_y + 1 or uy == top_y - 1) else (
                        pal["w_shd"] if ascends_right else pal["w_mid"]
                    )
                elif local_x == 1:
                    # Bright sunlit nosing edge of step
                    c = pal["w_top"] if plank_seam else (pal["w_sun"] if ascends_right else pal["w_hi"])
                elif local_x == 2:
                    # Mid tread surface
                    c = pal["w_mid"] if plank_seam else (pal["w_hi"] if ascends_right else pal["w_sun"])
                else:
                    # Inner tread edge tucked gently toward next riser
                    c = pal["w_mid"] if plank_seam else pal["w_top"]
                    if step < 3 and uy > base_y + 1:
                        c = pal["w_mid"]
                if uy == top_y - 1 and local_x > 0:
                    c = pal["w_mid"]
                tp.dot(x, uy, c)
    return tp


def build_side_stair_deck_join(pal, is_west: bool) -> TilePainter:
    """Platform edge tile where a West or East side stair lands onto the upper deck."""
    tp = TilePainter()
    paint_deck_base(tp, pal, variant=0)
    # Soft side bevel above (uy=37..41) and below (uy=18..19) the stair landing opening
    apply_side_slope(tp, pal, is_west=is_west, uy_start=LIFT, uy_end=LIFT + 2)
    apply_side_slope(tp, pal, is_west=is_west, uy_start=LIFT + 19, uy_end=LIFT + 24)
    # Organic hand-shaped worn dirt/stone landing apron (no mechanical checkerboard!)
    apron_depths = [3, 5, 6, 7, 7, 8, 8, 7, 7, 7, 6, 6, 5, 5, 4, 3, 2]
    for idx, depth in enumerate(apron_depths):
        uy = LIFT + 2 + idx  # uy = 20..36, matching top step exactly!
        for k in range(depth):
            x = k if is_west else (TW - 1 - k)
            if k == 0:
                tp.dot(x, uy, pal["w_hi"] if (idx not in (0, 16)) else pal["w_mid"])
            elif k == 1:
                tp.dot(x, uy, pal["worn_hi"])
            elif k < depth - 1:
                tp.dot(x, uy, pal["worn_hi"] if ((k + idx * 3) % 5 == 0) else pal["worn"])
            else:
                # Soft feathered edge into grass
                tp.dot(x, uy, pal["worn"], 170, blend=True)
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
