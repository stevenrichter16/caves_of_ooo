#!/usr/bin/env python3
"""Generates 4 drop-in modular 160x144 (10x3 of 16x48) weird-mound tilesets
100% compatible with ArchwayArt.Tilesets.cs (Assets/Resources/Sprites/Live16x24/UpperPlatforms/).

Saved non-destructively under ArtSource/Live16x24/creative-mounds/tilesets/ so
any sheet can be edited in Aseprite/Pyxel Edit or copied straight into Unity:
  - mound-bracket-shelf.png     (Colossal polypore fungus + pleated gills)
  - mound-basalt-prisms.png     (Hexagonal basalt organ-pipe columns)
  - mound-travertine-brine.png  (Pamukkale sinter curtains + turquoise brine pools)
  - mound-brass-cistern.png     (Riveted Old-World bronze hull + grates & verdigris)

Also renders a 3x assembled modular shapes showcase with the live Traveler sprite.
"""

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_creative_mounds import (
    Canvas,
    OUT_DIR,
    TILESETS_DIR,
    draw_text,
    hex_c,
    ih,
    load_traveler_sprite,
    paint_ground,
)

TW, TH = 16, 48
COLS, ROWS = 10, 3
LIFT = 18  # PNG y=30..47 is front cliff (18px), y=6..29 is walkable top deck (24px), y=0..5 headroom


# ============================================================================
# Shared 16x48 tile geometry helpers (exact match to ArchwayArt.Tilesets.cs)
# ============================================================================

def tile_bounds(x: int, west: bool, east: bool, north: bool, south: bool, front_stair: bool = False):
    """Returns (top_y, bot_y) in PNG coordinates (y downward) for deck column x in 0..15."""
    edge = min(x if west else TW, (TW - 1 - x) if east else TW)
    bevel = (4, 2, 1, 1, 0)[min(edge, 4)] if not front_stair else 0
    top_y = 6 + (bevel if north else 0)
    bot_y = 29 - (bevel if (south and not front_stair) else 0)
    return top_y, bot_y, edge


# ============================================================================
# 4 Distinct Non-Generic Material Themes for 16x48 Modular Platform Tiles
# ============================================================================

THEMES = {
    "mound-bracket-shelf": {
        "title": "BRACKET-SHELF FUNGUS",
        "ground": "grovelands",
        "ink": hex_c(0x1A0F1A),
        "shd": hex_c(0x140A16, 145),
        "deck_hi": hex_c(0xF8DFB4),
        "deck_rim": hex_c(0xE8BE8C),
        "deck_lt": hex_c(0x9E6774),
        "deck_md": hex_c(0x704056),
        "deck_dk": hex_c(0x4B283C),
        "accent1": hex_c(0xBC8669),  # warm ochre concentric band
        "accent2": hex_c(0x9FB64A),  # chartreuse lichen
        "cliff_hi": hex_c(0xF5D9AE), # bright ivory gill ridge
        "cliff_lt": hex_c(0xD8B08A),
        "cliff_md": hex_c(0x9A6E5F),
        "cliff_dk": hex_c(0x4E2D3A),
        "cliff_deep": hex_c(0x2A1624),
        "spark": hex_c(0xFFCA58),    # amber spore bead
        "stair_hi": hex_c(0xF8DFB4),
        "stair_md": hex_c(0xC5916B),
        "stair_dk": hex_c(0x5E3640),
        "style": "fungus",
    },
    "mound-basalt-prisms": {
        "title": "BASALT ORGAN-PIPES",
        "ground": "basalt",
        "ink": hex_c(0x15171F),
        "shd": hex_c(0x14151E, 145),
        "deck_hi": hex_c(0xC4C6B8),
        "deck_rim": hex_c(0x9EA39E),
        "deck_lt": hex_c(0x7D8382),
        "deck_md": hex_c(0x61676A),
        "deck_dk": hex_c(0x474D53),
        "accent1": hex_c(0x8AA647),  # hex-seam moss
        "accent2": hex_c(0x56B8B0),  # volcanic turquoise mineral vein
        "cliff_hi": hex_c(0x788086),
        "cliff_lt": hex_c(0x5E666D),
        "cliff_md": hex_c(0x404752),
        "cliff_dk": hex_c(0x2A2F3B),
        "cliff_deep": hex_c(0x1D202A),
        "spark": hex_c(0xA4BE56),
        "stair_hi": hex_c(0xB2B6AC),
        "stair_md": hex_c(0x6D7478),
        "stair_dk": hex_c(0x303642),
        "style": "basalt",
    },
    "mound-travertine-brine": {
        "title": "TRAVERTINE BRINE-POOL",
        "ground": "brine",
        "ink": hex_c(0x6D4D3B),
        "shd": hex_c(0x47261C, 128),
        "deck_hi": hex_c(0xFFFBE8),
        "deck_rim": hex_c(0xF3E6CD),
        "deck_lt": hex_c(0xE8D8BC),
        "deck_md": hex_c(0xD5BF9F),
        "deck_dk": hex_c(0xAE9478),
        "accent1": hex_c(0x289392),  # turquoise brine pool
        "accent2": hex_c(0x82E3D6),  # sparkling brine highlight
        "cliff_hi": hex_c(0xFFF8E4),
        "cliff_lt": hex_c(0xEADCC2),
        "cliff_md": hex_c(0xC6AF92),
        "cliff_dk": hex_c(0x985234), # rust ironstone pocket
        "cliff_deep": hex_c(0x5F3022),
        "spark": hex_c(0x4FC5BA),
        "stair_hi": hex_c(0xFFF9E6),
        "stair_md": hex_c(0xDEC9A8),
        "stair_dk": hex_c(0x91664C),
        "style": "travertine",
    },
    "mound-brass-cistern": {
        "title": "SUNKEN BRASS CISTERN",
        "ground": "overwrit",
        "ink": hex_c(0x1D1718),
        "shd": hex_c(0x1A1816, 140),
        "deck_hi": hex_c(0xFBE3A1),
        "deck_rim": hex_c(0xDFAF65),
        "deck_lt": hex_c(0xB2844D),
        "deck_md": hex_c(0x835C39),
        "deck_dk": hex_c(0x533826),
        "accent1": hex_c(0x4E917E),  # verdigris patina
        "accent2": hex_c(0x83C7AE),  # bright verdigris
        "cliff_hi": hex_c(0xE0B46A),
        "cliff_lt": hex_c(0xAD7E48),
        "cliff_md": hex_c(0x765132),
        "cliff_dk": hex_c(0x472F21),
        "cliff_deep": hex_c(0x2A1D19),
        "spark": hex_c(0xD8D4B8),    # pressure dial ivory
        "stair_hi": hex_c(0x88929B), # bolted iron catwalk treads
        "stair_md": hex_c(0x525A63),
        "stair_dk": hex_c(0x2A2E34),
        "style": "brass",
    },
}


def paint_deck_pixel(th: dict, x: int, y: int, west: bool, east: bool, north: bool, south: bool,
                     top_y: int, bot_y: int, edge: int, variant_b: bool = False):
    style = th["style"]
    d_top = y - top_y
    d_bot = bot_y - y
    lx = x
    ly = y - 6  # 0..23 inside deck

    # Outer border & sunlit front lip
    if (north and d_top == 0) or (west and x == 0) or (east and x == TW - 1):
        return th["ink"]
    if south and d_bot == 0:
        return th["deck_hi"] if not east or x < TW - 3 else th["deck_rim"]
    if south and d_bot == 1:
        return th["deck_rim"] if not east or x < TW - 2 else th["deck_lt"]
    if north and d_top == 1:
        return th["deck_dk"]
    if west and x == 1:
        return th["deck_rim"] if style != "basalt" else th["deck_hi"]
    if east and x == TW - 2:
        return th["deck_dk"]

    if style == "fungus":
        # Calm velvety polypore cap (organic stippled plum + subtle warm ochre halo near sunlit rim, NO chevron wallpaper!)
        grain = ih(lx // 2, ly // 2, 13) % 9
        fine = ih(lx, ly, 29) % 13
        if variant_b and math.hypot(lx - 8, ly - 12) < 4.0:
            return th["accent2"] if (lx + ly) % 2 == 0 else th["deck_dk"]
        if south and d_bot <= 5:
            return th["accent1"] if (d_bot <= 3 or fine < 4) else th["deck_lt"]
        if (west and lx <= 4) or (north and d_top <= 4):
            return th["deck_dk"] if grain < 3 else th["deck_md"]
        if grain in (0, 1):
            return th["deck_lt"]
        if grain == 2 and fine < 5:
            return th["accent1"]
        return th["deck_md"] if fine != 0 else th["deck_dk"]

    if style == "basalt":
        # Crisp interlocking hexagonal basalt column caps with softer slate seams so Traveler pops!
        row = ly // 6
        rx = (lx + (4 if row % 2 else 0)) % 8
        ry = ly % 6
        is_seam = (rx == 0 and 1 <= ry <= 4) or (ry == 0 and (rx <= 1 or rx >= 7)) or (ry == 5 and (rx == 1 or rx == 7))
        if is_seam:
            if (variant_b or north or west) and ih(lx // 2, ly // 2, 11) % 4 == 0:
                return th["accent1"]  # moss wedged in hex seam!
            return th["cliff_dk"]
        h_id = ih((lx + (4 if row % 2 else 0)) // 8, row, 19) % 3
        if ry == 1 and 2 <= rx <= 6:
            return th["deck_hi"] if h_id == 0 else th["deck_rim"]
        if rx == 1:
            return th["deck_rim"]
        if rx == 7:
            return th["deck_dk"]
        if variant_b and h_id == 1 and abs(rx - ry) == 1 and 2 <= rx <= 5:
            return th["accent2"]  # volcanic turquoise mineral vein
        return (th["deck_lt"], th["deck_md"], th["deck_dk"])[h_id]

    if style == "travertine":
        # Serene creamy Pamukkale sinter deck; lush turquoise thermal brine pool ONLY on CenterB (no polka-dots!)
        if variant_b and not north and not south and not west and not east:
            d_pool = math.hypot((lx - 8) / 6.2, (ly - 12) / 5.4)
            if d_pool < 0.82:
                if ly == 10 and 5 <= lx <= 10:
                    return th["deck_hi"]
                return th["accent2"] if d_pool < 0.52 else th["accent1"]
            if d_pool < 1.06:
                return th["deck_hi"] if ly > 12 else th["deck_dk"]
        # Calm, subtle wind-blown travertine sinter texture (very gentle value variation)
        rip = math.sin(ly * 0.22 + math.sin(lx * 0.20) * 0.8)
        n = ih(lx // 2, ly // 2, 37) % 17
        if rip > 0.72 or n == 0:
            return th["deck_hi"]
        if rip > -0.45:
            return th["deck_lt"]
        return th["deck_md"]

    # style == "brass": Larger staggered riveted Old-World bronze plates + soft seams + verdigris streaks!
    stagger = 8 if (ly >= 12) else 0
    px_s = (lx + stagger) % 16
    if ly == 12 or px_s == 0:
        return th["deck_dk"]
    if (px_s in (2, 14)) and (ly in (3, 10, 15, 22)):
        return th["deck_hi"]  # corner rivets
    # Organic verdigris copper-patina patches on variant_b & weathered edges
    if (variant_b or north or east) and (ih(lx // 3, ly // 3, 7) % 5 == 0):
        return th["accent2"] if (lx + ly) % 3 == 0 else th["accent1"]
    if ly in (1, 13) or px_s == 1:
        return th["deck_rim"]
    plate = (ly // 12 + (lx + stagger) // 16) % 2
    return th["deck_lt"] if plate == 0 else th["deck_md"]


def paint_cliff_column(cv: Canvas, ox: int, oy: int, x: int, bot_y: int, th: dict,
                       west: bool, east: bool, variant_b: bool = False):
    """Paints the 18px front cliff face below deck lip bot_y (PNG y = bot_y+1 .. bot_y+18)."""
    style = th["style"]
    h = LIFT
    # Soft ground cast shadow beneath cliff foot
    for sy in range(min(TH - 1, bot_y + h - 1), min(TH, bot_y + h + 2)):
        cv.put(ox + x, oy + sy, th["shd"])

    for dy in range(1, h):
        y = bot_y + dy
        if y >= TH:
            continue
        t = dy / float(h)
        is_side = (west and x == 0) or (east and x == TW - 1)
        if is_side or dy == h - 1:
            col = th["ink"]
        elif style == "fungus":
            # Radial pleated ivory underside gills + glowing amber spore beads!
            pleat = math.sin(x * 1.35 + (0.25 if variant_b else 0.0))
            if dy == 1:
                col = th["ink"]
            elif dy == 2:
                col = th["cliff_dk"]
            elif t > 0.76:
                col = th["cliff_deep"] if pleat < 0.2 else th["cliff_dk"]
            elif pleat > 0.30:
                col = th["cliff_hi"] if t < 0.45 else th["cliff_lt"]
            elif pleat > -0.25:
                col = th["cliff_md"]
            else:
                col = th["cliff_dk"]
            # Glowing amber spore-beads tucked in the undercut
            if variant_b and x in (5, 11) and dy == 11:
                col = th["spark"]
            elif not variant_b and x == 8 and dy == 12:
                col = th["spark"]
        elif style == "basalt":
            # Two crisp 8px-wide 3-faceted vertical basalt organ-pipe columns per 16px tile!
            cx_col = x % 8
            if cx_col == 0:
                col = th["ink"]
            elif cx_col in (1, 2):
                col = th["cliff_hi"] if (cx_col == 1 and t < 0.7) else th["cliff_lt"]
            elif cx_col in (3, 4, 5):
                col = th["cliff_md"] if t < 0.78 else th["cliff_dk"]
            else:
                col = th["cliff_dk"] if t < 0.75 else th["cliff_deep"]
            # Horizontal volcanic joint fracture
            joint_y = 7 if (x // 8) % 2 == 0 else 11
            if dy == joint_y and cx_col != 0:
                col = th["cliff_deep"]
            if variant_b and cx_col == 2 and dy <= 4:
                col = th["spark"] if dy <= 2 else th["accent1"]  # moss tongue
        elif style == "travertine":
            # Frozen-waterfall white stalactite curtains + rust ironstone pockets!
            lobe = math.sin(x * 0.78 + (1.2 if variant_b else 0.0))
            rib = math.sin(dy * 0.9 + lobe)
            if lobe < -0.52 and 0.42 < t < 0.86:
                col = th["cliff_deep"] if t > 0.72 else th["cliff_dk"]
            elif lobe > 0.25:
                col = th["cliff_hi"] if t < 0.42 else th["cliff_lt"]
            elif lobe > -0.25:
                col = th["cliff_lt"] if rib > 0.1 else th["cliff_md"]
            else:
                col = th["cliff_md"] if rib > 0.35 else th["cliff_dk"]
            # Tiny shimmering turquoise brine drip on variant_b!
            if variant_b and x == 8 and 2 <= dy <= 14:
                col = th["spark"] if dy % 2 == 0 else th["accent2"]
        else:
            # style == "brass": Riveted bolted hull + louvered grate (S_A) or pressure dial (S_B)!
            if dy in (1, 2):
                col = th["cliff_hi"] if (dy == 1 and x % 4 != 0) else th["cliff_dk"]
            elif dy == h - 3:
                col = th["stair_dk"]
            elif x in (0, 15):
                col = th["ink"]
            else:
                col = th["cliff_lt"] if x < 6 else (th["cliff_md"] if x < 12 else th["cliff_dk"])
                # Verdigris drip streaks from flange
                if (x in (3, 12)) and 2 < dy < 9:
                    col = th["accent2"] if dy < 5 else th["accent1"]
            # Grate on S_A (not west/east edge) or round pressure dial on S_B!
            if not west and not east:
                if not variant_b and 3 <= x <= 12 and 5 <= dy <= 12:
                    if x in (3, 12) or dy in (5, 12):
                        col = th["stair_dk"]
                    else:
                        col = th["stair_hi"] if dy % 2 == 0 else th["ink"]
                elif variant_b:
                    d_dial = math.hypot(x - 8, dy - 9)
                    if d_dial < 2.6:
                        col = th["spark"]
                        if x == 9 and dy == 8:
                            col = hex_c(0xA83228)  # red needle!
                    elif d_dial < 3.6:
                        col = th["cliff_hi"] if x < 8 else th["cliff_dk"]
        cv.put(ox + x, oy + y, col)


def paint_tile(cv: Canvas, col_idx: int, row_idx: int, th: dict,
               west=False, east=False, north=False, south=False,
               variant_b=False, inner_nw=False, inner_ne=False, inner_sw=False, inner_se=False,
               front_stair=False, side_stair=None, stair_join=None, bridge_span=False,
               stair_cheek=None):
    ox = col_idx * TW
    oy = row_idx * TH
    style = th["style"]

    if bridge_span:
        # Elevated pass-under skybridge span (y=6..29 deck, y=30..37 arch beam + shadow below)
        for x in range(TW):
            for y in range(7, 29):
                if y in (7, 28):
                    col = th["ink"]
                elif y in (8, 27):
                    col = th["stair_hi"] if y == 27 else th["stair_dk"]
                else:
                    if style == "fungus":
                        # Braided fibrous mycelial bridge deck
                        col = th["stair_md"] if (x + y // 2) % 3 != 0 else th["stair_hi"]
                    elif style == "basalt":
                        # Stone lintel slabs
                        col = th["deck_lt"] if (x % 5 != 0) else th["deck_dk"]
                    elif style == "travertine":
                        # White tufa stone span
                        col = th["deck_hi"] if (y < 14 and x % 4 != 0) else th["deck_lt"]
                    else:
                        # Industrial iron catwalk grating!
                        col = th["stair_hi"] if (x % 2 == 0 and y % 3 == 0) else (th["stair_md"] if (x + y) % 2 == 0 else th["stair_dk"])
                cv.put(ox + x, oy + y, col)
            # Arched pass-under structural underside (y=29..36)
            arch_drop = int(round(5.0 * (abs(x - 7.5) / 7.5) ** 1.6))
            for dy in range(1, 3 + arch_drop):
                cv.put(ox + x, oy + 28 + dy, th["ink"] if dy == 2 + arch_drop else th["cliff_dk"])
            # Ground pass-under shadow at foot
            for sy in range(42, 46):
                cv.put(ox + x, oy + sy, th["shd"])
        return

    if side_stair in ("west", "east"):
        # Solid grounded 3/4 side stair flight (4 wide themed steps with full masonry/root/hull sidewall!)
        for step in range(4):
            if side_stair == "west":
                x0 = step * 4
                x1 = x0 + 4
            else:
                x1 = TW - step * 4
                x0 = x1 - 4
            top_s = 25 - step * 4       # rises cleanly from y=25 up to y=13 matching deck!
            bot_s = 44                  # grounded cleanly down to foot at y=44!
            for x in range(x0, x1):
                for y in range(top_s, bot_s):
                    dy_s = y - top_s
                    if y == bot_s - 1 or (side_stair == "west" and step == 0 and x == 0) or (side_stair == "east" and step == 0 and x == TW - 1):
                        col = th["ink"]
                    elif dy_s == 0:
                        col = th["stair_hi"]
                    elif dy_s <= 3:
                        col = th["stair_md"]
                    elif dy_s == 4:
                        col = th["stair_dk"]
                    elif dy_s <= 11:
                        # Themed solid supporting buttress under each tread!
                        col = th["cliff_lt"] if (x == x0 or (step % 2 == 0 and dy_s < 8)) else th["cliff_md"]
                    else:
                        col = th["cliff_dk"] if dy_s < 16 else th["cliff_deep"]
                    cv.put(ox + x, oy + y, col)
                # Soft ground cast shadow under foot
                cv.put(ox + x, oy + bot_s, th["shd"])
                cv.put(ox + x, oy + bot_s + 1, th["shd"])
        return

    # Paint solid top deck + front cliff (if south)
    for x in range(TW):
        top_y, bot_y, edge = tile_bounds(x, west, east, north, south, front_stair=front_stair)
        for y in range(top_y, bot_y + 1):
            col = paint_deck_pixel(th, x, y, west, east, north, south, top_y, bot_y, edge, variant_b=variant_b)
            # Worn stair landing join highlight (clean threshold aligned to stair width)
            if stair_join == "west" and 1 <= x <= 4 and 13 <= y <= 24:
                col = th["stair_hi"] if x <= 2 else th["stair_md"]
            elif stair_join == "east" and TW - 5 <= x <= TW - 2 and 13 <= y <= 24:
                col = th["stair_hi"] if x >= TW - 3 else th["stair_md"]
            cv.put(ox + x, oy + y, col)

        if front_stair:
            # 4 recessed themed steps cut into the 18px front cliff!
            for dy in range(1, LIFT):
                y = bot_y + dy
                if y >= TH:
                    continue
                if x in (0, TW - 1):
                    col = th["ink"]
                elif x in (1, TW - 2):
                    col = th["cliff_dk"]
                else:
                    s_band = (dy - 1) % 4
                    col = th["stair_hi"] if s_band == 0 else (th["stair_md"] if s_band <= 2 else th["stair_dk"])
                cv.put(ox + x, oy + y, col)
            cv.put(ox + x, oy + min(TH - 1, bot_y + LIFT), th["shd"])
        elif south:
            paint_cliff_column(cv, ox, oy, x, bot_y, th, west, east, variant_b=variant_b)
            # Extra crisp shadow cheek beside a recessed front stair
            if stair_cheek == "left" and x >= TW - 2:
                for dy in range(1, LIFT):
                    cv.put(ox + x, oy + min(TH - 1, bot_y + dy), th["ink"] if x == TW - 1 else th["cliff_deep"])
            elif stair_cheek == "right" and x <= 1:
                for dy in range(1, LIFT):
                    cv.put(ox + x, oy + min(TH - 1, bot_y + dy), th["ink"] if x == 0 else th["cliff_deep"])

    # Concave inner corner accents (NW, NE, SW, SE)
    if inner_nw:
        for y in range(6, 10):
            for x in range(0, 4):
                if x + (y - 6) < 4:
                    cv.put(ox + x, oy + y, th["ink"] if x + (y - 6) == 3 else th["deck_dk"])
    if inner_ne:
        for y in range(6, 10):
            for x in range(TW - 4, TW):
                if (TW - 1 - x) + (y - 6) < 4:
                    cv.put(ox + x, oy + y, th["ink"] if (TW - 1 - x) + (y - 6) == 3 else th["deck_dk"])
    if inner_sw:
        for y in range(26, 30):
            for x in range(0, 4):
                if x + (29 - y) < 4:
                    cv.put(ox + x, oy + y, th["deck_hi"] if x + (29 - y) == 3 else th["deck_rim"])
    if inner_se:
        for y in range(26, 30):
            for x in range(TW - 4, TW):
                if (TW - 1 - x) + (29 - y) < 4:
                    cv.put(ox + x, oy + y, th["deck_hi"] if (TW - 1 - x) + (29 - y) == 3 else th["deck_rim"])


def build_tileset(key: str, th: dict) -> Canvas:
    sheet = Canvas(TW * COLS, TH * ROWS)
    # Row 0: 9-slice + deck variation
    paint_tile(sheet, 0, 0, th, west=True, north=True)                            # NW
    paint_tile(sheet, 1, 0, th, north=True)                                       # N
    paint_tile(sheet, 2, 0, th, east=True, north=True)                            # NE
    paint_tile(sheet, 3, 0, th, west=True)                                        # W
    paint_tile(sheet, 4, 0, th)                                                   # CenterA
    paint_tile(sheet, 5, 0, th, variant_b=True)                                   # CenterB
    paint_tile(sheet, 6, 0, th, east=True)                                        # E
    paint_tile(sheet, 7, 0, th, west=True, south=True)                            # SW
    paint_tile(sheet, 8, 0, th, south=True)                                       # S_A
    paint_tile(sheet, 9, 0, th, east=True, south=True)                            # SE

    # Row 1: Front B, inner N corners, front stairs + cheeks, side stairs + joins
    paint_tile(sheet, 0, 1, th, south=True, variant_b=True)                       # S_B
    paint_tile(sheet, 1, 1, th, inner_nw=True)                                    # InnerNW
    paint_tile(sheet, 2, 1, th, inner_ne=True)                                    # InnerNE
    paint_tile(sheet, 3, 1, th, south=True, front_stair=True)                     # FrontStair
    paint_tile(sheet, 4, 1, th, south=True, stair_cheek="left")                   # FrontStairL
    paint_tile(sheet, 5, 1, th, south=True, stair_cheek="right")                  # FrontStairR
    paint_tile(sheet, 6, 1, th, side_stair="west")                                # WestStair
    paint_tile(sheet, 7, 1, th, side_stair="east")                                # EastStair
    paint_tile(sheet, 8, 1, th, west=True, stair_join="west")                     # WestStairJoin
    paint_tile(sheet, 9, 1, th, east=True, stair_join="east")                     # EastStairJoin

    # Row 2: Creative shapes — Pillar, Ridges, Spines, Inner S bays, BridgeSpan
    paint_tile(sheet, 0, 2, th, west=True, east=True, north=True, south=True)     # Pillar
    paint_tile(sheet, 1, 2, th, north=True, south=True)                           # RidgeH
    paint_tile(sheet, 2, 2, th, west=True, north=True, south=True)                # RidgeW
    paint_tile(sheet, 3, 2, th, east=True, north=True, south=True)                # RidgeE
    paint_tile(sheet, 4, 2, th, west=True, east=True)                             # SpineV
    paint_tile(sheet, 5, 2, th, west=True, east=True, north=True)                 # SpineN
    paint_tile(sheet, 6, 2, th, west=True, east=True, south=True)                 # SpineS
    paint_tile(sheet, 7, 2, th, inner_sw=True)                                    # InnerSW
    paint_tile(sheet, 8, 2, th, inner_se=True)                                    # InnerSE
    paint_tile(sheet, 9, 2, th, bridge_span=True)                                 # BridgeSpan
    return sheet


def blit_tile(dst: Canvas, sheet: Canvas, tile_idx: int, dx: int, dy: int):
    col = tile_idx % COLS
    row = tile_idx // COLS
    sx0, sy0 = col * TW, row * TH
    for y in range(TH):
        for x in range(TW):
            c = sheet.get(sx0 + x, sy0 + y)
            if c[3] > 0:
                dst.put(dx + x, dy + y, c)


def render_modular_scene(sheet: Canvas, ground_kind: str, traveler: Canvas, layout_kind: int) -> Canvas:
    """Renders an assembled multi-tile creative platform using the exact 16x48 ArchwayArt autotile logic!"""
    w, h = 144, 128
    cv = Canvas(w, h)
    paint_ground(cv, 0, 0, w, h, ground_kind)

    # 4 creative modular footprints (one per theme):
    # 0: Twin mesas + skybridge + pillar outcrop
    # 1: Horseshoe amphitheater + dual stairs
    # 2: Switchback terraced ridge + span
    # 3: Ring atoll hollow courtyard + side & front stair
    if layout_kind == 0:
        # Twin mesas + skybridge + pillar outcrop (with CenterB deck cells!)
        solids = {(1, 1), (2, 1), (1, 2), (2, 2), (5, 1), (6, 1), (7, 1), (5, 2), (6, 2), (7, 2), (5, 3), (6, 3), (7, 3), (3, 3)}
        spans = {(3, 1), (4, 1)}
        front_stairs = {(2, 2), (6, 3)}
        west_stairs, east_stairs = set(), set()
        t_pos = (3 * 16 + 8, 1 * 24 + 18)
    elif layout_kind == 1:
        # Horseshoe amphitheater + dual side & front stairs
        solids = {(1, 1), (2, 1), (3, 1), (4, 1), (5, 1), (6, 1), (1, 2), (2, 2), (5, 2), (6, 2), (1, 3), (6, 3)}
        spans = set()
        front_stairs = {(2, 2), (5, 2)}
        west_stairs, east_stairs = {(0, 2)}, {(7, 2)}
        t_pos = (3 * 16 + 8, 1 * 24 + 18)
    elif layout_kind == 2:
        # Wide terraced travertine salt-pool bastion + tufa skybridge to a north-east pillar!
        solids = {
            (1, 1), (2, 1), (3, 1), (4, 1), (6, 1),
            (1, 2), (2, 2), (3, 2), (4, 2), (5, 2), (6, 2),
            (1, 3), (2, 3), (3, 3), (4, 3), (5, 3), (6, 3),
        }
        spans = {(5, 1)}
        front_stairs = {(3, 3)}
        west_stairs, east_stairs = set(), {(7, 2)}
        t_pos = (4 * 16 + 8, 2 * 24 + 18)
    else:
        # Fortified sunken brass cistern terrace with recessed hollow & both S_A grate + S_B dial!
        solids = {
            (2, 1), (3, 1), (4, 1), (5, 1), (6, 1), (7, 1),
            (2, 2), (3, 2), (6, 2), (7, 2),
            (2, 3), (3, 3), (4, 3), (5, 3), (6, 3), (7, 3),
        }
        spans = set()
        front_stairs = {(4, 3)}
        west_stairs, east_stairs = {(1, 2)}, set()
        t_pos = (6 * 16 + 8, 2 * 24 + 18)

    all_sup = solids | spans
    for gy in range(5):
        for gx in range(9):
            px, py = gx * 16, gy * 24 - 6
            if (gx, gy) in west_stairs:
                blit_tile(cv, sheet, 16, px, py)
                continue
            if (gx, gy) in east_stairs:
                blit_tile(cv, sheet, 17, px, py)
                continue
            if (gx, gy) in spans:
                blit_tile(cv, sheet, 29, px, py)
                continue
            if (gx, gy) not in solids:
                continue

            west = (gx - 1, gy) not in all_sup
            east = (gx + 1, gy) not in all_sup
            north = (gx, gy - 1) not in all_sup
            south = (gx, gy + 1) not in all_sup
            alt = ((gx * 73 + gy * 151) & 1) == 1

            if (gx, gy) in front_stairs:
                tile = 13
            elif north and south:
                tile = 20 if (west and east) else (22 if west else (23 if east else 21))
            elif west and east:
                tile = 25 if north else (26 if south else 24)
            elif west and north:
                tile = 0
            elif east and north:
                tile = 2
            elif north:
                tile = 1
            elif west and south:
                tile = 7
            elif east and south:
                tile = 9
            elif south:
                if (gx + 1, gy) in front_stairs:
                    tile = 14
                elif (gx - 1, gy) in front_stairs:
                    tile = 15
                else:
                    tile = 10 if alt else 8
            elif west:
                tile = 18 if (gx - 1, gy) in west_stairs else 3
            elif east:
                tile = 19 if (gx + 1, gy) in east_stairs else 6
            else:
                tile = 5 if alt else 4
            blit_tile(cv, sheet, tile, px, py)

    # Stamp live Traveler on the modular platform!
    tx, ty = t_pos
    cv.ellipse(tx, ty, 4.0, 1.5, hex_c(0x140E14, 115))
    cv.blit(traveler, tx - 8, ty - 22)
    return cv


def main():
    TILESETS_DIR.mkdir(parents=True, exist_ok=True)
    traveler = load_traveler_sprite()

    pad = 4
    pw, ph = 144, 144  # 128 art + 16 caption
    gal = Canvas(2 * pw + 3 * pad, 2 * ph + 3 * pad + 18, hex_c(0x141318))
    draw_text(gal, 6, 6, "MODULAR 16X48 WEIRD-MOUND TILESETS (ARCHWAYART DROP-IN)", hex_c(0xF0DFB8), 1)

    for idx, (key, th) in enumerate(THEMES.items()):
        sheet = build_tileset(key, th)
        sheet.save(TILESETS_DIR / f"{key}.png")
        sheet.upscale(3).save(TILESETS_DIR / f"{key}-sheet-3x.png")

        scene = render_modular_scene(sheet, th["ground"], traveler, idx)
        col = idx % 2
        row = idx // 2
        ox = pad + col * (pw + pad)
        oy = 18 + pad + row * (ph + pad)
        gal.blit(scene, ox, oy)
        gal.rect(ox, oy + 128, pw, 16, hex_c(0x1E1C24))
        draw_text(gal, ox + 4, oy + 131, th["title"], hex_c(0xF5E8C8), 1)
        draw_text(gal, ox + 4, oy + 138, f"{key.upper()}.PNG", hex_c(0x9FA89E), 1)

    gal.save(OUT_DIR / "modular-weird-mounds-preview-1x.png")
    gal.upscale(3).save(OUT_DIR / "modular-weird-mounds-preview-3x.png")
    print(f"Wrote 4 drop-in 16x48 weird-mound tilesets + 3x preview -> {TILESETS_DIR}")


if __name__ == "__main__":
    main()
