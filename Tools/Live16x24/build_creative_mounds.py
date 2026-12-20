#!/usr/bin/env python3
"""Hand-crafted pixel-art generator for unexpected, genuinely creative 'mounds'.

Zero external dependencies (pure Python PNG decoder/encoder).

Outputs under ArtSource/Live16x24/creative-mounds/:
  1. stamps/ (8 bespoke multi-tile 1x transparent RGBA PNG setpieces, 112x96 px each)
     - 01-gilled-bracket-shelf.png     (Colossal polypore fungus cantilever + gill undercut)
     - 02-basalt-organ-causeway.png    (Hexagonal volcanic basalt organ-pipe columns)
     - 03-travertine-brine-cauldron.png(Pamukkale sinter curtains + turquoise brine terrace)
     - 04-sunken-brass-cistern.png     (Half-buried Old-World riveted brass turbine hull)
     - 05-leviathan-carapace-mound.png (Fossilized giant scute carapace + bone rib arches)
     - 06-banyan-root-vault.png        (Hollow gothic arcade of braided strangler-roots)
     - 07-cathedral-termite-kiln.png   (Fluted clay buttresses + skyline chimney turrets)
     - 08-split-geode-uplift.png       (Cracked chalk rind exposing glowing amethyst geode)
  2. unexpected-mounds-gallery-3x.png  (4x2 showcase gallery at 3x with live Traveler)
  3. tilesets/ (4 drop-in 160x144 16x48 modular ArchwayArt tilesets + 3x showcase plates)
"""

import math
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "ArtSource/Live16x24/creative-mounds"
STAMPS_DIR = OUT_DIR / "stamps"
TILESETS_DIR = OUT_DIR / "tilesets"
TRAVELER_PNG = ROOT / "Assets/Resources/Sprites/Live16x24/opening-base.png"

# ============================================================================
# Pure-Python PNG encoder & decoder (RGBA8 / RGB8 / Indexed)
# ============================================================================

def write_png(path: Path, w: int, h: int, rgba: bytearray):
    path.parent.mkdir(parents=True, exist_ok=True)
    raw = bytearray()
    stride = w * 4
    for y in range(h):
        raw.append(0)
        raw.extend(rgba[y * stride : (y + 1) * stride])

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", ihdr)
        + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
        + chunk(b"IEND", b"")
    )
    path.write_bytes(png)


def read_png_rgba(path: Path):
    data = path.read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos = 8
    w = h = bit_depth = color_type = 0
    idat = bytearray()
    while pos < len(data):
        ln = struct.unpack(">I", data[pos : pos + 4])[0]
        tag = data[pos + 4 : pos + 8]
        payload = data[pos + 8 : pos + 8 + ln]
        pos += 12 + ln
        if tag == b"IHDR":
            w, h, bit_depth, color_type = struct.unpack(">IIBB", payload[:10])
        elif tag == b"IDAT":
            idat.extend(payload)
        elif tag == b"IEND":
            break
    assert bit_depth == 8 and color_type in (2, 6), f"Unsupported PNG mode {bit_depth}/{color_type}"
    bpp = 4 if color_type == 6 else 3
    raw = zlib.decompress(bytes(idat))
    stride = w * bpp
    out = bytearray(w * h * 4)
    prev = bytearray(stride)
    idx = 0
    for y in range(h):
        ftype = raw[idx]
        idx += 1
        row = bytearray(raw[idx : idx + stride])
        idx += stride
        if ftype == 1:
            for i in range(bpp, stride):
                row[i] = (row[i] + row[i - bpp]) & 255
        elif ftype == 2:
            for i in range(stride):
                row[i] = (row[i] + prev[i]) & 255
        elif ftype == 3:
            for i in range(stride):
                a = row[i - bpp] if i >= bpp else 0
                b = prev[i]
                row[i] = (row[i] + ((a + b) >> 1)) & 255
        elif ftype == 4:
            for i in range(stride):
                a = row[i - bpp] if i >= bpp else 0
                b = prev[i]
                c = prev[i - bpp] if i >= bpp else 0
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                row[i] = (row[i] + pr) & 255
        prev = row
        dst_row = y * w * 4
        if bpp == 4:
            out[dst_row : dst_row + w * 4] = row
        else:
            for x in range(w):
                out[dst_row + x * 4 : dst_row + x * 4 + 4] = bytes(
                    (row[x * 3], row[x * 3 + 1], row[x * 3 + 2], 255)
                )
    return w, h, out


# ============================================================================
# Canvas & pixel-art drawing primitives
# ============================================================================

def hex_c(c: int, a: int = 255):
    return ((c >> 16) & 255, (c >> 8) & 255, c & 255, a)


def blend(dst, src):
    sr, sg, sb, sa = src
    if sa == 0:
        return dst
    if sa == 255 or dst[3] == 0:
        return src
    dr, dg, db, da = dst
    inv = 255 - sa
    oa = sa + (da * inv) // 255
    if oa <= 0:
        return (0, 0, 0, 0)
    r = (sr * sa + dr * (da * inv // 255)) // oa
    g = (sg * sa + dg * (da * inv // 255)) // oa
    b = (sb * sa + db * (da * inv // 255)) // oa
    return (r, g, b, min(255, oa))


def ih(x: int, y: int, seed: int = 0) -> int:
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n ^ (n >> 16)) & 0xFFFFFFFF


class Canvas:
    def __init__(self, w: int, h: int, bg=None):
        self.w = w
        self.h = h
        self.buf = bytearray(w * h * 4)
        if bg is not None:
            r, g, b, a = bg
            for i in range(0, len(self.buf), 4):
                self.buf[i] = r
                self.buf[i + 1] = g
                self.buf[i + 2] = b
                self.buf[i + 3] = a

    def get(self, x: int, y: int):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 4
            return (self.buf[i], self.buf[i + 1], self.buf[i + 2], self.buf[i + 3])
        return (0, 0, 0, 0)

    def put(self, x: int, y: int, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 4
            if c[3] < 255:
                dst = (self.buf[i], self.buf[i + 1], self.buf[i + 2], self.buf[i + 3])
                r, g, b, a = blend(dst, c)
            else:
                r, g, b, a = c
            self.buf[i] = r
            self.buf[i + 1] = g
            self.buf[i + 2] = b
            self.buf[i + 3] = a

    def set_raw(self, x: int, y: int, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 4
            self.buf[i : i + 4] = bytes(c)

    def rect(self, x0: int, y0: int, w: int, h: int, c):
        for y in range(y0, y0 + h):
            for x in range(x0, x0 + w):
                self.put(x, y, c)

    def hline(self, x0: int, x1: int, y: int, c):
        if x1 < x0:
            x0, x1 = x1, x0
        for x in range(x0, x1 + 1):
            self.put(x, y, c)

    def vline(self, x: int, y0: int, y1: int, c):
        if y1 < y0:
            y0, y1 = y1, y0
        for y in range(y0, y1 + 1):
            self.put(x, y, c)

    def ellipse(self, cx: float, cy: float, rx: float, ry: float, c):
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - rx - 1), int(cx + rx + 2)):
                dx = (x + 0.5 - cx) / rx
                dy = (y + 0.5 - cy) / ry
                if dx * dx + dy * dy <= 1.0:
                    self.put(x, y, c)

    def line(self, x0: int, y0: int, x1: int, y1: int, c):
        dx = abs(x1 - x0)
        dy = -abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx + dy
        x, y = x0, y0
        while True:
            self.put(x, y, c)
            if x == x1 and y == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x += sx
            if e2 <= dx:
                err += dx
                y += sy

    def blit(self, src: "Canvas", dx: int, dy: int):
        for sy in range(src.h):
            ty = dy + sy
            if not (0 <= ty < self.h):
                continue
            for sx in range(src.w):
                tx = dx + sx
                if not (0 <= tx < self.w):
                    continue
                c = src.get(sx, sy)
                if c[3] > 0:
                    self.put(tx, ty, c)

    def upscale(self, factor: int) -> "Canvas":
        out = Canvas(self.w * factor, self.h * factor)
        for y in range(self.h):
            for x in range(self.w):
                c = self.get(x, y)
                if c[3] == 0:
                    continue
                for dy in range(factor):
                    row = ((y * factor + dy) * out.w + x * factor) * 4
                    for dx in range(factor):
                        out.buf[row + dx * 4 : row + dx * 4 + 4] = bytes(c)
        return out

    def save(self, path: Path):
        write_png(path, self.w, self.h, self.buf)


def load_traveler_sprite() -> Canvas:
    w, h, buf = read_png_rgba(TRAVELER_PNG)
    c = Canvas(16, 24)
    for y in range(24):
        for x in range(16):
            i = (y * w + x) * 4
            c.set_raw(x, y, (buf[i], buf[i + 1], buf[i + 2], buf[i + 3]))
    return c


# Crisp 3x5 / 4x5 uppercase pixel font for gallery labels
FONT_5X5 = {
    "A": ["0110", "1001", "1111", "1001", "1001"],
    "B": ["1110", "1001", "1110", "1001", "1110"],
    "C": ["0111", "1000", "1000", "1000", "0111"],
    "D": ["1110", "1001", "1001", "1001", "1110"],
    "E": ["1111", "1000", "1110", "1000", "1111"],
    "F": ["1111", "1000", "1110", "1000", "1000"],
    "G": ["0111", "1000", "1011", "1001", "0111"],
    "H": ["1001", "1001", "1111", "1001", "1001"],
    "I": ["111", "010", "010", "010", "111"],
    "J": ["0011", "0001", "0001", "1001", "0110"],
    "K": ["1001", "1010", "1100", "1010", "1001"],
    "L": ["1000", "1000", "1000", "1000", "1111"],
    "M": ["10001", "11011", "10101", "10001", "10001"],
    "N": ["1001", "1101", "1011", "1001", "1001"],
    "O": ["0110", "1001", "1001", "1001", "0110"],
    "P": ["1110", "1001", "1110", "1000", "1000"],
    "Q": ["0110", "1001", "1001", "1011", "0111"],
    "R": ["1110", "1001", "1110", "1010", "1001"],
    "S": ["0111", "1000", "0110", "0001", "1110"],
    "T": ["11111", "00100", "00100", "00100", "00100"],
    "U": ["1001", "1001", "1001", "1001", "0110"],
    "V": ["1001", "1001", "1001", "0110", "0110"],
    "W": ["10001", "10001", "10101", "11011", "10001"],
    "X": ["1001", "0110", "0110", "1001", "1001"],
    "Y": ["10001", "01010", "00100", "00100", "00100"],
    "Z": ["1111", "0010", "0100", "1000", "1111"],
    "0": ["0110", "1011", "1101", "1001", "0110"],
    "1": ["010", "110", "010", "010", "111"],
    "2": ["1110", "0001", "0110", "1000", "1111"],
    "3": ["1110", "0001", "0110", "0001", "1110"],
    "4": ["1001", "1001", "1111", "0001", "0001"],
    "5": ["1111", "1000", "1110", "0001", "1110"],
    "6": ["0111", "1000", "1110", "1001", "0110"],
    "7": ["1111", "0001", "0010", "0100", "0100"],
    "8": ["0110", "1001", "0110", "1001", "0110"],
    "9": ["0110", "1001", "0111", "0001", "1110"],
    "-": ["000", "000", "111", "000", "000"],
    ":": ["0", "1", "0", "1", "0"],
    "/": ["001", "001", "010", "100", "100"],
    " ": ["00", "00", "00", "00", "00"],
}


def draw_text(cv: Canvas, x: int, y: int, text: str, col, scale: int = 1):
    cx = x
    for ch in text.upper():
        glyph = FONT_5X5.get(ch, FONT_5X5[" "])
        gw = len(glyph[0])
        for ry, row in enumerate(glyph):
            for rx, bit in enumerate(row):
                if bit == "1":
                    cv.rect(cx + rx * scale, y + ry * scale, scale, scale, col)
        cx += (gw + 1) * scale


# ============================================================================
# Helper: subtle ground swatches for the gallery backdrop (matching game biomes)
# ============================================================================

def paint_ground(cv: Canvas, x0: int, y0: int, w: int, h: int, kind: str):
    if kind == "grovelands":
        base, a, b, c = hex_c(0x27402D), hex_c(0x223828), hex_c(0x314E34), hex_c(0x1C3022)
    elif kind == "basalt":
        base, a, b, c = hex_c(0x4A4C47), hex_c(0x41443F), hex_c(0x5A5B53), hex_c(0x363834)
    elif kind == "brine":
        base, a, b, c = hex_c(0xC29969), hex_c(0xB48B5D), hex_c(0xD3AC7A), hex_c(0x9C754D)
    elif kind == "overwrit":
        base, a, b, c = hex_c(0x8D8878), hex_c(0x817C6E), hex_c(0x9B9584), hex_c(0x6E6A5E)
    elif kind == "sodden":
        base, a, b, c = hex_c(0x223B38), hex_c(0x1B312F), hex_c(0x2C4A45), hex_c(0x162726)
    elif kind == "spring":
        base, a, b, c = hex_c(0x355331), hex_c(0x2C472A), hex_c(0x426439), hex_c(0x243B22)
    elif kind == "barrens":
        base, a, b, c = hex_c(0xB5794E), hex_c(0xA46A43), hex_c(0xC6895B), hex_c(0x8E5837)
    else:  # skycup / summit
        base, a, b, c = hex_c(0x69645F), hex_c(0x5E5955), hex_c(0x78736D), hex_c(0x4D4846)

    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            n = ih(x // 2, y // 2, 17)
            col = base
            if n % 17 == 0:
                col = a
            elif n % 29 == 0:
                col = b
            elif kind == "sodden" and (y % 9 == 0) and (ih(x // 5, y, 3) % 4 == 0):
                col = hex_c(0x3B6660)
            elif kind == "brine" and (x + y * 2) % 23 == 0 and n % 5 == 0:
                col = hex_c(0xE8CFA0)
            elif n % 53 == 0:
                col = c
            cv.set_raw(x, y, col)


# ============================================================================
# 1. GILLED BRACKET-SHELF ("Mycelial Cantilever") — Grovelands / Rot Choir
# ============================================================================

def build_mound_bracket_shelf() -> tuple[Canvas, tuple[int, int]]:
    """Colossal overlapping polypore shelf-fungus cantilevering in scalloped fans.
    Walkable velvety plum-and-ochre concentric top; radial pleated ivory gills &
    glowing amber spore beads in the undercut; stepped mini-bracket climb pegs."""
    cv = Canvas(112, 96)

    # Palette (warm Caves of Ooo Grovelands plum + cream gills + chartreuse lichen)
    ink = hex_c(0x1A0F1A)
    shd = hex_c(0x140A16, 145)
    stem_dk = hex_c(0x2E1A26)
    stem_md = hex_c(0x4D2C3A)
    stem_lt = hex_c(0x704652)
    gill_dk = hex_c(0x57363E)
    gill_md = hex_c(0x9E7563)
    gill_lt = hex_c(0xDFBC96)
    gill_hi = hex_c(0xF8DFB4)
    cap_dk = hex_c(0x4B283C)
    cap_md = hex_c(0x6D3D53)
    cap_lt = hex_c(0x915A6A)
    cap_och = hex_c(0xBC8669)
    cap_rim = hex_c(0xEBC592)
    cap_hi = hex_c(0xFFF0C6)
    lichen_dk = hex_c(0x5F762F)
    lichen_lt = hex_c(0x9FB64A)
    spore = hex_c(0xFFCA58)

    # 1. Ground cast shadow (wide overhanging canopy casts deep dark pool)
    cv.ellipse(58, 74, 42, 13, shd)
    cv.ellipse(56, 76, 34, 9, hex_c(0x120914, 110))

    # 2. Central thick knotted fungal stalk base beneath the cantilever
    for y in range(54, 78):
        t = (y - 54) / 24.0
        half_w = int(17 + 7 * (t ** 1.4))
        cx = 56 + int(math.sin(y * 0.25) * 1.5)
        for x in range(cx - half_w, cx + half_w + 1):
            dx = (x - cx) / max(1, half_w)
            rib = math.sin((x - cx) * 0.65 + y * 0.08)
            if abs(dx) > 0.90 or y >= 76:
                col = ink
            elif dx > 0.42:
                col = stem_dk
            elif rib > 0.35 and dx < 0.25:
                col = stem_lt
            else:
                col = stem_md
            cv.put(x, y, col)
    # Roots flaring into compost
    for rx, rw in [(39, 8), (47, 7), (65, 8), (72, 7)]:
        cv.ellipse(rx, 76, rw * 0.55, 2.6, stem_dk)
        cv.hline(rx - 2, rx + 2, 75, stem_md)

    # 3. Secondary lower mini-lobe cantilevered on the right (gives dramatic silhouette)
    def draw_bracket_lobe(cx, cy, rx, ry, gill_h, tilt=0.0, seed=1, is_main=False):
        # Compute scalloped front & back profile per x
        top_y = {}
        bot_y = {}
        for x in range(int(cx - rx - 2), int(cx + rx + 3)):
            nx = (x - cx) / rx
            if abs(nx) >= 1.0:
                continue
            ey = math.sqrt(max(0.0, 1.0 - nx * nx))
            # Organic scalloped ruffles along the outer lip!
            scallop = 2.6 * math.sin(nx * math.pi * 4.5 + seed * 1.3) * (0.4 + 0.6 * ey)
            if is_main:
                scallop += 1.6 * math.cos(nx * math.pi * 2.5 - 0.5)
            by = int(round(cy + ry * ey + scallop + nx * tilt))
            ty = int(round(cy - ry * ey * 0.92 + nx * tilt * 0.6 + 1.0 * math.sin(nx * 9.0 + seed)))
            top_y[x] = ty
            bot_y[x] = by

        # A) Pleated radial gills hanging underneath the cantilevered lip
        for x, by in bot_y.items():
            nx = (x - cx) / rx
            ey = math.sqrt(max(0.0, 1.0 - nx * nx))
            # Taper gill depth inward toward stalk like a real underside cup
            gh = int(round(gill_h * (0.45 + 0.55 * ey)))
            # Radial gill angle fanning from center back
            rad = (x - cx) * 0.58
            for dy in range(1, gh + 1):
                y = by + dy
                # Curved tuck inward on the bottom
                t = dy / max(1, gh)
                # Gill pleat wave radiates from center
                pleat = math.sin(rad * (1.0 + 0.35 * t) * 1.15)
                if dy == gh:
                    col = ink
                elif t > 0.72:
                    col = stem_dk if pleat < 0.2 else gill_dk
                elif pleat > 0.32:
                    col = gill_hi if (t < 0.32 and nx < 0.35) else gill_lt
                elif pleat > -0.25:
                    col = gill_md if nx < 0.55 else gill_dk
                else:
                    col = gill_dk if t < 0.65 else stem_dk
                cv.put(x, y, col)
            # Crisp dark lip shadow right under the cap rim
            cv.put(x, by + 1, ink if abs(nx) > 0.85 else gill_dk)

    # Velvety concentric-ringed cap deck (soft organic turkey-tail bands, not a bullseye)
        for x in sorted(top_y.keys()):
            ty = top_y[x]
            by = bot_y[x]
            nx = (x - cx) / rx
            for y in range(ty, by + 1):
                ny = (y - cy) / ry
                wob = 0.06 * math.sin(nx * 7.5 + ny * 4.0 + seed) + 0.04 * math.cos(nx * 13.0 - seed)
                dist = math.hypot((x - (cx - rx * 0.08)) / rx, (y - (cy - ry * 0.14)) / ry) + wob
                ring = math.sin(dist * 12.5 + math.sin(nx * 4.0 + ny * 3.0) * 0.8)
                grain = ih(x, y, 23 + seed) % 11
                d_bot = by - y
                d_top = y - ty
                d_side = min(abs(x - min(top_y)), abs(max(top_y) - x))

                if d_top == 0 or d_side == 0:
                    col = ink
                elif d_bot == 0:
                    col = cap_hi if nx < 0.45 else cap_rim
                elif d_bot == 1:
                    col = cap_rim if nx < 0.65 else cap_och
                elif d_top == 1:
                    col = cap_dk
                else:
                    if dist > 0.78:
                        col = cap_och if (ring > -0.25 or grain == 0) else cap_lt
                    elif dist > 0.48:
                        col = cap_lt if ring > 0.12 else cap_md
                    elif dist > 0.22:
                        col = cap_md if ring > -0.25 else cap_dk
                    else:
                        col = cap_och if ring > 0.2 else cap_lt
                    if nx > 0.50 and col == cap_lt:
                        col = cap_md
                    elif nx > 0.60 and col == cap_md:
                        col = cap_dk
                    # Velvety stipple breakup along band transitions
                    if grain == 1 and col == cap_md and dist < 0.7:
                        col = cap_lt
                    # Organic lichen tufts on north/west velvet
                    if is_main and dist > 0.28 and dist < 0.84:
                        ln = ih(x // 3, y // 3, 41) % 19
                        if ln == 0 and nx < 0.35:
                            col = lichen_lt if (x + y) % 2 == 0 else lichen_dk
                cv.put(x, y, col)

    # Rear-north secondary shelf peeking higher behind the main deck (creates depth!)
    draw_bracket_lobe(73, 27, 22, 11, 10, tilt=-2.0, seed=5, is_main=False)
    # Main grand walkable scalloped bracket-shelf!
    draw_bracket_lobe(54, 41, 41, 21, 17, tilt=1.0, seed=2, is_main=True)
    # Lower right cantilevered sub-shelf catching spores
    draw_bracket_lobe(87, 56, 15, 7, 8, tilt=1.5, seed=9, is_main=False)

    # Glowing golden spore beads tucked inside the main gill undercut
    for sx, sy in [(34, 65), (44, 69), (53, 71), (63, 70), (74, 65)]:
        cv.put(sx, sy, spore)
        cv.put(sx, sy - 1, hex_c(0xF59F40, 170))
        cv.put(sx, sy + 1, hex_c(0xFFCA58, 120))

    # Dew dimple & pair of tiny golden pin-mushrooms sprouting on the velvety deck
    cv.ellipse(40, 41, 4.5, 2.3, cap_dk)
    cv.ellipse(40, 41, 3.0, 1.4, hex_c(0x3B5E58))
    cv.hline(38, 40, 40, hex_c(0x88C8B4))
    for px, py, ph in [(76, 37, 4), (79, 39, 3)]:
        cv.vline(px, py - ph, py, gill_lt)
        cv.hline(px - 1, px + 1, py - ph, spore)
        cv.put(px, py - ph - 1, cap_hi)

    # 4. BESPOKE CLIMB ACCESS: 4 stepped mini-bracket fungal pegs spiralling up the left flank!
    steps = [(21, 71, 8, 3.5), (16, 65, 9, 3.8), (14, 58, 9, 4.0), (17, 51, 10, 4.2)]
    for idx, (sx, sy, rx, ry) in enumerate(steps):
        cv.ellipse(sx, sy + 2.5, rx * 0.85, ry * 0.85, gill_dk)
        cv.ellipse(sx, sy + 1.5, rx * 0.78, ry * 0.7, gill_md)
        cv.ellipse(sx, sy, rx, ry, ink)
        cv.ellipse(sx, sy, rx - 1, ry - 0.8, cap_och)
        cv.ellipse(sx, sy - 0.6, rx - 2, ry - 1.5, cap_rim)
        cv.hline(sx - rx // 2, sx + rx // 3, int(sy + 1), cap_hi)

    return cv, (53, 44)


# ============================================================================
# 2. BASALT ORGAN-PIPE CAUSEWAY ("Prismatic Giant's Steps") — Stump / Rim
# ============================================================================

def build_mound_basalt_prisms() -> tuple[Canvas, tuple[int, int]]:
    """Cluster of sheared hexagonal volcanic basalt organ-pipe columns at staggered
    heights. Crisp 3-facet vertical fluting, moss-wedged 60-degree hex mosaic top,
    and naturally stepped basalt column stubs climbing up the flank."""
    cv = Canvas(112, 96)

    ink = hex_c(0x16171F)
    shd = hex_c(0x15141E, 145)
    # Cool charcoal-slate with bruised indigo shadows & warm sunlit basalt caps
    top_hi = hex_c(0x9BA09B)
    top_lt = hex_c(0x7D8382)
    top_md = hex_c(0x63696B)
    top_dk = hex_c(0x494F54)
    lip_hi = hex_c(0xC2C4B6)
    face_w = hex_c(0x5E656B)   # west sunlit facet
    face_w_hi = hex_c(0x747B80)
    face_c = hex_c(0x414852)   # center front facet
    face_e = hex_c(0x2B303C)   # east deep shadow facet
    face_bot = hex_c(0x20232E)
    moss_lt = hex_c(0x9AB44D)
    moss_md = hex_c(0x637E34)
    moss_dk = hex_c(0x3D5225)
    mineral = hex_c(0x55B8B0)  # subtle volcanic turquoise mineral vein

    # Helper: draw one crisp hexagonal basalt prism column!
    # (cx, top_y) is center of top hex face; rx = half-width (typically 6-8), ry = half-depth (4-5), h = shaft height
    def draw_prism(cx: int, top_y: int, rx: int, ry: int, h: int, tint: int = 0, mossy: bool = False, cracked: bool = False):
        # Hex top vertices: left(-rx,0), nw(-rx/2,-ry), ne(rx/2,-ry), right(rx,0), se(rx/2,ry), sw(-rx/2,ry)
        hx = rx // 2
        # Compute top/bottom boundary of hex per local dx in [-rx, rx]
        top_b = {}
        bot_b = {}
        for dx in range(-rx, rx + 1):
            adx = abs(dx)
            if adx <= hx:
                t_off = -ry
                b_off = ry
            else:
                frac = (rx - adx) / max(1, rx - hx)
                t_off = -int(round(ry * frac))
                b_off = int(round(ry * frac))
            top_b[dx] = top_y + t_off
            bot_b[dx] = top_y + b_off

        # 1. Ground shadow at base of shaft
        for dx in range(-rx + 1, rx + 3):
            by = bot_b.get(min(rx, max(-rx, dx)), top_y) + h
            cv.put(cx + dx, by + 1, shd)
            cv.put(cx + dx, by + 2, shd)

        # 2. Vertical 3-faceted basalt shaft (West facet, Center front facet, East shadow facet)
        for dx in range(-rx, rx + 1):
            x = cx + dx
            y_start = bot_b[dx]
            y_end = y_start + h
            for y in range(y_start, y_end + 1):
                t = (y - y_start) / max(1, h)
                is_edge = (dx == -rx or dx == rx or y == y_end)
                is_ridge_l = (dx == -hx)
                is_ridge_r = (dx == hx)
                if is_edge:
                    col = ink
                elif dx < -hx:
                    # Sunlit West facet
                    col = face_w_hi if (dx == -rx + 1 and t < 0.65) else face_w
                elif dx <= hx:
                    # Center front facet
                    if is_ridge_l:
                        col = face_w_hi if t < 0.7 else face_w
                    elif is_ridge_r:
                        col = face_e
                    else:
                        col = face_c
                else:
                    # Shaded East facet
                    col = face_e if t < 0.78 else face_bot

                # Subtle horizontal cooling fracture bands across the prism
                if not is_edge and ((y + cx * 3) % 9 == 0) and (ih(x // 2, y, 7) % 3 == 0):
                    col = face_bot if dx > hx else face_e
                if t > 0.82 and not is_edge:
                    col = face_bot if dx >= -hx else face_e
                cv.put(x, y, col)

        # 3. Hexagonal top surface (walkable flat basalt cap)
        base_top = [top_md, top_lt, top_dk][tint % 3]
        for dx in range(-rx, rx + 1):
            x = cx + dx
            ty = top_b[dx]
            by = bot_b[dx]
            for y in range(ty, by + 1):
                if y == ty or dx == -rx or dx == rx:
                    col = ink
                elif y == by:
                    col = lip_hi if dx <= hx else top_lt
                elif y == by - 1 and dx < hx:
                    col = top_hi
                elif y == ty + 1:
                    col = top_dk
                else:
                    col = base_top
                    # Subtle geometric bevel highlight on west half of cap
                    if dx < -1 and (ih(x, y, 13) % 5 != 0):
                        col = top_lt if base_top == top_md else top_hi
                    elif dx > hx - 1:
                        col = top_dk if base_top != top_hi else top_md
                    if cracked and abs(dx - (y - top_y)) <= 0 and abs(dx) < rx - 2:
                        col = mineral if (x + y) % 2 == 0 else ink
                cv.put(x, y, col)

        # 4. Crisp moss tucked strictly along the upper seam / rim
        if mossy:
            for dx in range(-hx, hx + 1):
                if ih(cx + dx, top_y, 99) % 3 != 0:
                    cv.put(cx + dx, top_b[dx] + 1, moss_lt if dx < 1 else moss_md)
                    if ih(cx + dx, top_y + 1, 99) % 2 == 0:
                        cv.put(cx + dx, top_b[dx] + 2, moss_dk)
            # Tiny trailing moss tongue over one front prism ridge
            cv.vline(cx - hx + 1, bot_b[-hx + 1], bot_b[-hx + 1] + 4, moss_md)
            cv.put(cx - hx + 1, bot_b[-hx + 1], moss_lt)

    # Paint columns back-to-front (painter's algorithm by top_y + ry)!
    # A) Tall dramatic staggered skyline basalt spires along the back-north edge!
    back_spires = [
        (37, 21, 7, 4, 24, 1, True, False),
        (49, 10, 7, 4, 34, 0, False, True),
        (61, 14, 7, 4, 30, 2, True, False),
        (73, 21, 7, 4, 24, 0, False, False),
    ]
    # B) Main walkable interlocking hexagonal terrace plateau (elevated ~18-20px)
    deck_back = [
        (29, 30, 8, 5, 22, 0, True, False),
        (42, 29, 8, 5, 23, 1, False, False),
        (55, 28, 8, 5, 24, 0, False, True),
        (68, 29, 8, 5, 23, 1, True, False),
        (81, 31, 8, 5, 21, 2, False, False),
    ]
    deck_mid = [
        (35, 38, 8, 5, 22, 1, False, False),
        (48, 37, 8, 5, 23, 0, False, False),
        (61, 37, 8, 5, 23, 1, False, True),
        (74, 38, 8, 5, 22, 0, True, False),
        (87, 40, 7, 4, 20, 2, False, False),
    ]
    deck_front = [
        (41, 46, 8, 5, 22, 0, False, False),
        (54, 46, 8, 5, 23, 1, True, False),
        (67, 46, 8, 5, 22, 0, False, False),
        (80, 48, 7, 4, 20, 2, False, True),
    ]
    # C) BESPOKE CLIMB ACCESS: Naturally sheared stepped basalt organ-pipe stairs on West & South-East!
    step_columns = [
        (25, 45, 7, 4, 17, 1, True, False),   # upper west step
        (19, 53, 7, 4, 13, 0, False, False),  # mid west step
        (15, 61, 6, 4, 8, 2, True, False),    # lower west step
        (25, 66, 6, 3, 5, 1, False, False),   # entry stepping stone
        # Extra broken volcanic rubble column stubs on front-right for asymmetry
        (91, 56, 6, 4, 11, 2, False, False),
        (87, 65, 5, 3, 6, 0, True, False),
        (50, 62, 6, 4, 9, 2, False, True),    # low protruding front buttress prism!
    ]

    for grp in (back_spires, deck_back, deck_mid, deck_front, step_columns):
        for params in grp:
            draw_prism(*params)

    return cv, (54, 37)


# ============================================================================
# 3. TRAVERTINE BRINE-CAULDRON ("Pamukkale Salt-Rim Terrace") — Beating
# ============================================================================

def build_mound_travertine_brine() -> tuple[Canvas, tuple[int, int]]:
    """Cascading chalk-white & warm-ivory calcified sinter terraces with frozen
    stalactite waterfall drapes, rust-ironstone ribs, and a glowing turquoise
    brine mirror pool cradled right on the walkable upper rim."""
    cv = Canvas(112, 96)

    ink = hex_c(0x3D231D)
    shd = hex_c(0x47261C, 130)
    # Ironstone / salt-crusted base rock
    iron_dk = hex_c(0x663626)
    iron_md = hex_c(0x9C5334)
    iron_lt = hex_c(0xC97D4D)
    # Creamy calcified travertine sinter
    sin_dk = hex_c(0xA68D74)
    sin_md = hex_c(0xD8C4A6)
    sin_lt = hex_c(0xF1E4CA)
    sin_hi = hex_c(0xFFF9E6)
    # Glowing turquoise brine water
    br_deep = hex_c(0x16595C)
    br_mid = hex_c(0x238A8A)
    br_lt = hex_c(0x4DC3B8)
    br_hi = hex_c(0xA3EFE2)
    br_foam = hex_c(0xEBFFF8)

    # 1. Ground shadow
    cv.ellipse(57, 75, 43, 12, shd)

    # 2. Define scalloped multi-bowl travertine footprint!
    # Main upper deck = 2 fused rounded pools + dry salt-crust terrace shelf on right
    def in_travertine_deck(x, y):
        # Left scalloped bowl
        d1 = ((x - 42) / 26.0) ** 2 + ((y - 42) / 16.0) ** 2
        # Right dry terrace lobe
        d2 = ((x - 71) / 24.0) ** 2 + ((y - 40) / 15.0) ** 2
        # Center-front projecting cascade spout
        d3 = ((x - 56) / 17.0) ** 2 + ((y - 49) / 12.0) ** 2
        return (d1 <= 1.0) or (d2 <= 1.0) or (d3 <= 1.0)

    # Compute top/bot y per column for main upper tier
    top_y, bot_y = {}, {}
    for x in range(12, 100):
        ys = [y for y in range(20, 65) if in_travertine_deck(x, y)]
        if ys:
            top_y[x] = min(ys)
            bot_y[x] = max(ys)

    # 3. Front frozen-waterfall sinter curtain cliff (with stalactite ribs & ironstone peeking through!)
    cliff_h = 20
    for x, by in bot_y.items():
        # Vertical scalloped waterfall lobes!
        lobe_wave = math.sin(x * 0.36) * 0.65 + math.cos(x * 0.19) * 0.35
        drip = int(round(2.5 * math.sin(x * 0.42)))
        h_here = cliff_h + drip
        for dy in range(1, h_here + 1):
            y = by + dy
            t = dy / max(1, h_here)
            # Horizontal mineral terrace ribs + vertical frozen drips
            rib = math.sin(dy * 0.85 + lobe_wave * 1.4)
            is_iron_pocket = (lobe_wave < -0.55 and t > 0.42 and t < 0.88)
            if dy == h_here:
                col = ink
            elif is_iron_pocket:
                col = iron_dk if t > 0.72 else (iron_md if rib < 0.2 else iron_lt)
            else:
                if lobe_wave > 0.28:
                    # Bright protruding white sinter rib!
                    col = sin_hi if t < 0.32 else (sin_lt if t < 0.75 else sin_md)
                elif lobe_wave > -0.25:
                    col = sin_lt if rib > 0.2 else sin_md
                else:
                    # Deep fluted recess between curtains
                    col = sin_md if rib > 0.35 else sin_dk
                if t > 0.84:
                    col = iron_dk if lobe_wave < 0 else sin_dk
            cv.put(x, y, col)

    # 4. Stepped sub-basin jutting out in front (mini Pamukkale overflow bowl!)
    sub_cx, sub_cy, sub_rx, sub_ry = 55, 65, 18, 7
    for x in range(sub_cx - sub_rx, sub_cx + sub_rx + 1):
        nx = (x - sub_cx) / sub_rx
        ey = math.sqrt(max(0.0, 1.0 - nx * nx))
        by = int(round(sub_cy + sub_ry * ey))
        ty = int(round(sub_cy - sub_ry * ey))
        # Sub-basin curtain wall
        for dy in range(1, 9):
            t = dy / 8.0
            rib = math.sin(x * 0.55)
            col = ink if dy == 8 else (sin_hi if (rib > 0.3 and t < 0.5) else (sin_lt if rib > -0.2 else sin_dk))
            cv.put(x, by + dy, col)
        # Sub-basin rim & glowing mini turquoise splash pool
        for y in range(ty, by + 1):
            d = math.hypot((x - sub_cx) / (sub_rx - 2.5), (y - sub_cy) / (sub_ry - 2.0))
            if y == ty or abs(nx) > 0.94:
                col = sin_dk
            elif d <= 0.88:
                col = br_hi if (y == ty + 2 and abs(x - sub_cx) < 8) else (br_lt if d < 0.6 else br_mid)
            elif y == by:
                col = sin_hi
            else:
                col = sin_lt
            cv.put(x, y, col)

    # 5. Main upper travertine deck: snowy sintered rim + crisp umber outer contour + salt-crust shelf!
    rim_out = hex_c(0x7A5743)
    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        for y in range(ty, by + 1):
            is_outer = not (in_travertine_deck(x - 1, y) and in_travertine_deck(x + 1, y)
                            and in_travertine_deck(x, y - 1) and in_travertine_deck(x, y + 1))
            is_inner_rim = not (in_travertine_deck(x - 2, y) and in_travertine_deck(x + 2, y)
                                and in_travertine_deck(x, y - 2) and in_travertine_deck(x, y + 2))
            if is_outer:
                col = rim_out if y <= (ty + by) // 2 else sin_hi
            elif is_inner_rim:
                col = sin_hi if y > (ty + by) // 2 else sin_lt
            else:
                # Rippled chalky salt terrace texture
                ripple = math.sin(x * 0.22 + y * 0.48 + math.sin(x * 0.08) * 2.0)
                col = sin_hi if ripple > 0.65 else (sin_lt if ripple > -0.25 else sin_md)
            cv.put(x, y, col)

    # Crisp dark-umber outer outline along vertical left/right sinter cliff sides so white pops off tan sand
    for x in (min(bot_y.keys()), max(bot_y.keys())):
        for dy in range(0, cliff_h + 1):
            cv.put(x, bot_y[x] + dy, rim_out)

    # 6. Cradled shallow turquoise thermal brine pool inside the left bowl (with dry stepping islet!)
    for y in range(30, 52):
        for x in range(22, 60):
            # Kidney-shaped brine basin
            d1 = ((x - 39) / 16.0) ** 2 + ((y - 41) / 8.8) ** 2
            d2 = ((x - 49) / 10.0) ** 2 + ((y - 45) / 6.0) ** 2
            d = min(d1, d2)
            if d <= 1.0:
                if d > 0.82:
                    col = sin_hi if y > 42 else sin_dk  # crystalline salt rim
                elif d > 0.62:
                    col = br_lt if (x + y) % 5 != 0 else br_hi
                elif d > 0.30:
                    col = br_mid if (y % 4 != 0 or x % 3 != 0) else br_lt
                else:
                    col = br_deep if (x + y) % 4 != 0 else br_mid
                if (y == 37 and 31 <= x <= 38) or (y == 44 and 44 <= x <= 49):
                    col = br_foam
                cv.put(x, y, col)

    # Sparkling turquoise spillover trickle pouring from upper pool lip down into sub-basin + foam splash!
    for y in range(52, 63):
        wx = 54 + int(math.sin(y * 0.6) * 0.7)
        cv.put(wx - 1, y, br_lt)
        cv.put(wx, y, br_foam if y % 3 == 0 else br_hi)
        cv.put(wx + 1, y, br_mid)
    cv.hline(52, 56, 63, br_foam)
    cv.put(51, 64, br_hi)
    cv.put(57, 64, br_hi)

    # 7. Small knobby Mono-Lake tufa spires sprouting along the north-east rim (breaks silhouette!)
    for tx, ty, th in [(78, 26, 11), (84, 29, 8), (27, 29, 8)]:
        for dy in range(th):
            y = ty - dy
            w_h = max(1, int(3.2 * (1.0 - dy / (th + 2))))
            for dx in range(-w_h, w_h + 1):
                col = rim_out if (abs(dx) == w_h and dy < th - 1) else (sin_hi if dx < 0 else (sin_md if dx == 0 else sin_dk))
                cv.put(tx + dx, y, col)
        cv.put(tx, ty - th, sin_hi)

    # 8. BESPOKE CLIMB ACCESS: Curved calcified sinter flow-steps on the right flank!
    for s_idx in range(4):
        sx = 89 + s_idx * 3
        sy = 46 + s_idx * 6
        sw = 11 - s_idx
        cv.ellipse(sx, sy + 2.6, sw * 0.58, 2.7, rim_out)
        cv.ellipse(sx, sy + 1.3, sw * 0.52, 2.2, sin_dk)
        cv.ellipse(sx, sy, sw * 0.55, 2.1, sin_lt)
        cv.hline(sx - sw // 3, sx + sw // 3, sy, sin_hi)

    return cv, (71, 41)


# ============================================================================
# 4. SUNKEN BRASS CISTERN-HULL ("Buried Old-World Turbine") — Overwrit / Ruin
# ============================================================================

def build_mound_brass_cistern() -> tuple[Canvas, tuple[int, int]]:
    """Tilted giant pre-collapse riveted bronze-and-verdigris cistern dome half-swallowed
    by earth. Louvered vent grate, jutting copper elbow pipe, cracked glass pressure dial,
    wildflowers bursting from an inspection hatch, and bolted iron catwalk steps."""
    cv = Canvas(112, 96)

    ink = hex_c(0x1C1718)
    shd = hex_c(0x1A1816, 140)
    # Aged bronze / brass hull ramp
    br_dk = hex_c(0x473022)
    br_md = hex_c(0x785334)
    br_lt = hex_c(0xAE814B)
    br_hi = hex_c(0xE0B76E)
    br_spec = hex_c(0xFBE3A1)
    # Verdigris patina streaks
    vd_dk = hex_c(0x2F5E56)
    vd_md = hex_c(0x4C8C7B)
    vd_lt = hex_c(0x7FC0A8)
    # Bolted iron trim & grates
    ir_dk = hex_c(0x2B2F34)
    ir_md = hex_c(0x4D545C)
    ir_lt = hex_c(0x7C868E)
    # Dirt berm burying the base
    dirt_dk = hex_c(0x4A3C31)
    dirt_md = hex_c(0x6C5A4A)
    grass_md = hex_c(0x5E7A3D)
    grass_lt = hex_c(0x9BB556)
    flower = hex_c(0xF0A848)

    # 1. Ground shadow
    cv.ellipse(56, 75, 42, 11, shd)

    # 2. Cylindrical brass drum hull (oval top deck + tall riveted curved front barrel!)
    cx, cy, rx, ry = 55, 42, 36, 17
    hull_h = 22

    # Compute barrel lip
    top_y, bot_y = {}, {}
    for x in range(cx - rx, cx + rx + 1):
        nx = (x - cx) / rx
        ey = math.sqrt(max(0.0, 1.0 - nx * nx))
        top_y[x] = int(round(cy - ry * ey))
        bot_y[x] = int(round(cy + ry * ey))

    # A) Curved cylindrical vertical wall with riveted vertical seams & verdigris drips
    for x, by in bot_y.items():
        nx = (x - cx) / rx
        seam = ((x - cx) % 14 == 0)
        for dy in range(1, hull_h + 1):
            y = by + dy
            t = dy / hull_h
            # Cylinder shading: bright highlight at nx = -0.35, warm mid center, deep bronze right
            shade = -nx * 0.85
            if dy == hull_h or abs(nx) > 0.96:
                col = ink
            elif dy == 1 or dy == 2:
                # Heavy bolted flange collar under the rim!
                col = br_hi if (nx < 0.25 and dy == 1) else (br_dk if (x % 4 == 0) else br_md)
            elif dy == hull_h - 3:
                col = ir_dk
            elif seam:
                col = br_dk
            elif shade > 0.35:
                col = br_hi if (shade > 0.52 and t < 0.65) else br_lt
            elif shade > -0.18:
                col = br_lt if t < 0.45 else br_md
            else:
                col = br_md if (t < 0.35 and nx < 0.72) else br_dk

            # Rivets along the vertical plate seams
            if abs((x - cx) % 14) == 2 and dy in (5, 10, 15):
                col = br_spec if nx < 0.2 else br_lt

            # Verdigris copper-oxide runnels weeping down from the bolted flange!
            drip_h = (ih(x // 2, 1, 77) % 14) if (ih(x // 4, 2, 77) % 3 == 0) else 0
            if 2 < dy < 3 + drip_h and not seam and abs(nx) < 0.92:
                col = vd_lt if dy < 6 else (vd_md if dy < 11 else vd_dk)

            cv.put(x, y, col)

    # B) Recessed dark louvered intake grate on the center-left front hull!
    gx0, gy0, gw, gh = 33, 62, 16, 11
    cv.rect(gx0 - 1, gy0 - 1, gw + 2, gh + 2, ir_dk)
    cv.rect(gx0, gy0, gw, gh, ink)
    for ly in range(gy0 + 1, gy0 + gh - 1, 2):
        cv.hline(gx0 + 1, gx0 + gw - 2, ly, ir_md)
        cv.hline(gx0 + 1, gx0 + gw - 3, ly, ir_lt if ly < gy0 + 4 else ir_md)
    # 4 corner bolts on grate frame
    for bx, by_p in [(gx0 - 1, gy0 - 1), (gx0 + gw, gy0 - 1), (gx0 - 1, gy0 + gh), (gx0 + gw, gy0 + gh)]:
        cv.put(bx, by_p, br_spec)

    # C) Round brass pressure dial / porthole on center-right front hull!
    px, py = 62, 67
    cv.ellipse(px, py, 5.2, 5.2, ink)
    cv.ellipse(px, py, 4.3, 4.3, br_lt)
    cv.ellipse(px, py, 3.0, 3.0, hex_c(0xD8D4B8))  # aged ivory dial face
    cv.line(px, py, px + 2, py - 2, hex_c(0x9C362B))  # red pressure needle!
    cv.put(px - 1, py - 1, hex_c(0xFFFFFF))  # glass glint

    # D) Protruding curved copper exhaust pipe elbow jutting from the right hull!
    for y in range(60, 74):
        cv.hline(88, 94, y, br_dk)
        cv.hline(89, 93, y, br_md)
        cv.put(90, y, br_lt)
        cv.put(91, y, br_hi)
    # Pipe collar ring & dark open mouth
    cv.rect(86, 59, 9, 3, ir_md)
    cv.hline(87, 93, 59, ir_lt)
    cv.ellipse(91, 74, 3.5, 1.8, ink)
    cv.put(91, 74, vd_lt)  # dripping green mineral puddle under pipe!
    cv.ellipse(92, 77, 4.5, 1.5, hex_c(0x3D7A6E, 180))

    # E) Top circular plated walkable cistern deck (radial riveted steel/brass plates!)
    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        nx = (x - cx) / rx
        for y in range(ty, by + 1):
            ny = (y - cy) / ry
            d = math.hypot(nx, ny)
            ang = math.atan2(ny, nx)
            sector = int((ang + math.pi) / (math.pi / 4))
            seam_r = abs(d - 0.62) < 0.035
            seam_a = abs(((ang + math.pi) % (math.pi / 4)) - 0.0) < 0.055 and d > 0.28
            if y == ty or abs(nx) > 0.96:
                col = ink
            elif y == by:
                col = br_spec if nx < 0.35 else br_hi
            elif y == by - 1:
                col = br_hi if nx < 0.55 else br_lt
            elif y == ty + 1:
                col = br_dk
            elif seam_r or seam_a:
                col = br_dk
            else:
                # Alternating subtly toned bronze/verdigris deck plates
                if sector in (1, 5) and d > 0.48:
                    col = vd_md if (x + y) % 3 != 0 else vd_lt
                elif d < 0.62:
                    col = br_lt if nx < 0.1 else br_md
                else:
                    col = br_hi if nx < -0.25 else (br_lt if nx < 0.45 else br_md)
            cv.put(x, y, col)

    # F) Cracked open inspection hatch on top-left deck with wildflowers & ajar riveted lid!
    hx, hy = 39, 39
    # Ajar tilted circular bronze hatch lid resting just behind-left of the opening
    cv.ellipse(hx - 7, hy - 5, 6.2, 3.2, ink)
    cv.ellipse(hx - 7, hy - 5, 5.2, 2.4, br_md)
    cv.ellipse(hx - 7, hy - 6, 4.4, 1.8, br_lt)
    cv.hline(hx - 9, hx - 5, hy - 6, br_hi)
    # Open hatch collar & cavity
    cv.ellipse(hx, hy, 7.5, 4.0, ir_dk)
    cv.ellipse(hx, hy, 6.2, 3.1, ir_md)
    cv.ellipse(hx, hy, 4.8, 2.3, ink)
    # Sprouting green tuft & golden blossoms breaking out of the dead machine!
    for fx, fy, fh in [(36, 39, 5), (39, 38, 7), (42, 39, 5), (38, 40, 4)]:
        cv.vline(fx, fy - fh, fy, grass_md)
        cv.put(fx, fy - fh, grass_lt)
    cv.put(39, 31, flower)
    cv.put(36, 34, flower)
    cv.put(42, 33, hex_c(0xF8E08E))

    # Extra bright brass rivets around the front deck lip
    for rx_r in range(26, 86, 10):
        if rx_r in bot_y:
            cv.put(rx_r, bot_y[rx_r] - 2, br_spec)

    # G) Earth berm partially swallowing the lower-right base of the drum
    for x in range(68, 92):
        h_berm = int(4.5 * math.sin((x - 68) / 24.0 * math.pi))
        for dy in range(h_berm):
            cv.put(x, 75 - dy, dirt_md if dy > 1 else dirt_dk)
        if h_berm >= 3 and x % 4 == 0:
            cv.put(x, 75 - h_berm, grass_md)
            cv.put(x, 74 - h_berm, grass_lt)

    # H) BESPOKE CLIMB ACCESS: Bolted iron catwalk ladder-steps welded onto the left curved hull!
    for s_idx in range(4):
        sx = 14 + s_idx * 2
        sy = 69 - s_idx * 6
        # Support iron brackets
        cv.rect(sx, sy, 11, 3, ir_dk)
        cv.hline(sx + 1, sx + 9, sy, ir_lt)
        cv.hline(sx + 1, sx + 9, sy + 1, ir_md)
        # Brass rivets
        cv.put(sx + 1, sy + 1, br_hi)
        cv.put(sx + 9, sy + 1, br_hi)
    # Welded iron handrail stanchion along left edge of steps
    cv.line(13, 68, 20, 46, ir_dk)
    cv.line(14, 68, 21, 46, ir_lt)

    return cv, (58, 40)


# ============================================================================
# 5. PETRIFIED LEVIATHAN CARAPACE ("Fossilized Shell-Back") — Sodden Bog
# ============================================================================

def build_mound_leviathan_carapace() -> tuple[Canvas, tuple[int, int]]:
    """Giant fossilized chelonian/trilobite mega-shell half-submerged in dark peat water.
    Domed overlapping bone-and-amber hexagonal scute plates, pale dorsal ridge-crests,
    curved fossil rib-arches along the waterline cliff, and notched tail-plate steps."""
    cv = Canvas(112, 96)

    ink = hex_c(0x16141B)
    water_shd = hex_c(0x102224, 175)
    water_rip = hex_c(0x4C8A82)
    # Aged ivory-bone & warm amber-chitin scutes
    sc_dk = hex_c(0x5A4738)
    sc_md = hex_c(0x886E54)
    sc_lt = hex_c(0xB99B74)
    sc_hi = hex_c(0xDFC79C)
    bone_hi = hex_c(0xF6EAD0)
    bone_md = hex_c(0xCBB794)
    bone_dk = hex_c(0x7B6855)
    peat_dk = hex_c(0x28362D)
    peat_lt = hex_c(0x4E6849)
    reed = hex_c(0x8BA250)

    # 1. Dark bog water halo & pale waterline ripples around the submerged shell
    cv.ellipse(56, 73, 45, 13, water_shd)
    for rx, ry in [(20, 72), (34, 79), (58, 82), (82, 77), (92, 70)]:
        cv.hline(rx - 4, rx + 4, ry, water_rip)

    # 2. Oval domed carapace footprint (wider in back-left, tapering gently toward rear tail on right)
    cx, cy, rx, ry = 53, 45, 37, 21

    def in_shell(x, y):
        nx = (x - cx) / rx
        ny = (y - cy) / ry
        # Slightly pointed chelonian contour!
        if nx > 0:
            ny *= 1.0 + 0.14 * nx
        return (nx * nx + ny * ny) <= 1.0

    top_y, bot_y = {}, {}
    for x in range(10, 98):
        ys = [y for y in range(18, 72) if in_shell(x, y)]
        if ys:
            top_y[x] = min(ys)
            bot_y[x] = max(ys)

    # 3. Lower cliff: dark recessed ribcage under-shell with CURVING inward-sweeping fossil ribs!
    skirt_h = 16
    for x, by in bot_y.items():
        nx = (x - cx) / rx
        for dy in range(1, skirt_h + 1):
            y = by + dy
            t = dy / skirt_h
            if dy == skirt_h:
                col = water_rip if (x % 5 == 0) else ink
            elif dy <= 3:
                # Overhanging flared bony carapace eaves casting deep shadow!
                col = bone_md if dy == 1 else (sc_dk if dy == 2 else ink)
            else:
                # Deep hollow under-carapace dark shadow & wet peat base
                col = ink if t < 0.72 else peat_dk
            if dy in (skirt_h - 2, skirt_h - 1) and (ih(x // 2, y, 5) % 3 == 0):
                col = peat_lt if dy == skirt_h - 2 else peat_dk
            cv.put(x, y, col)

    # Paint 5 sculpted CURVING fossilized ribs arching inward from the shell eaves into the bog!
    for r_idx, rx_start in enumerate([25, 37, 50, 63, 75]):
        if rx_start not in bot_y:
            continue
        # Ribs curve gracefully inward toward the center keel!
        curve_dir = 1 if rx_start < 50 else (-1 if rx_start > 50 else 0)
        for dy in range(3, skirt_h - 1):
            t = (dy - 3) / float(skirt_h - 4)
            cx_r = int(round(rx_start + curve_dir * 3.8 * (t ** 1.6)))
            y = bot_y[rx_start] + dy
            # Taper rib width from thick top joint to narrow wet bone tip
            w_r = 2 if t < 0.55 else 1
            for dx in range(-w_r, w_r + 1):
                if dx == -w_r:
                    col = bone_hi if t < 0.45 else bone_md
                elif dx == w_r:
                    col = bone_dk if t > 0.35 else sc_dk
                else:
                    col = bone_md if t < 0.65 else bone_dk
                cv.put(cx_r + dx, y, col)
            # Subtle warm highlight along top outer bend of rib
            if t < 0.35:
                cv.put(cx_r - 1, y, bone_hi)

    # 4. Walkable domed scute-plate deck (overlapping bone-amber polygonal plates!)
    # Centers of 9 interlocking hexagonal carapace scutes
    scutes = [
        (36, 36), (53, 34), (70, 37),
        (29, 47), (45, 45), (61, 46), (77, 48),
        (40, 56), (57, 56), (72, 55),
    ]
    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        nx = (x - cx) / rx
        for y in range(ty, by + 1):
            # Voronoi nearest + 2nd nearest scute center -> crisp suture cracks!
            dists = sorted([(math.hypot((x - sx) * 0.9, (y - sy) * 1.25), idx) for idx, (sx, sy) in enumerate(scutes)])
            d1, idx1 = dists[0]
            d2, _ = dists[1]
            suture = (d2 - d1) < 1.35
            inner_ring = abs(d1 - 4.2) < 0.85

            is_edge = (y == ty or y == by or x == min(top_y) or x == max(top_y))
            if y == ty or x == min(top_y) or x == max(top_y):
                col = ink
            elif y == by:
                col = bone_hi if nx < 0.4 else bone_md
            elif y == by - 1:
                col = sc_hi if nx < 0.55 else sc_lt
            elif suture:
                col = sc_dk
            elif inner_ring:
                col = sc_hi if nx < 0.25 else sc_lt
            else:
                # Sunlit domed scute shading
                if d1 < 3.2:
                    col = bone_hi if nx < 0.0 else sc_hi
                elif nx < 0.2:
                    col = sc_lt if idx1 % 2 == 0 else sc_hi
                elif nx < 0.6:
                    col = sc_md if idx1 % 2 == 1 else sc_lt
                else:
                    col = sc_dk if y > cy + 4 else sc_md
                # Subtle bog-moss tucked in the northern suture creases
                if y < cy - 5 and ih(x // 2, y // 2, 31) % 7 == 0:
                    col = peat_lt
            cv.put(x, y, col)

    # 5. Pale sculpted dorsal ridge-spines along the north crest (unmistakable fossil silhouette!)
    for rx_p, ry_p, rh in [(38, 25, 6), (52, 23, 7), (66, 25, 6)]:
        for dy in range(rh):
            w_s = max(1, 3 - dy // 2)
            for dx in range(-w_s, w_s + 1):
                col = ink if abs(dx) == w_s else (bone_hi if dx <= 0 else bone_md)
                cv.put(rx_p + dx, ry_p - dy, col)
        cv.put(rx_p, ry_p - rh, bone_hi)

    # 6. BESPOKE CLIMB ACCESS: Overlapping stepped armored tail-plates curving down the right flank!
    tail_plates = [(86, 51, 8, 4), (91, 58, 7, 3.5), (94, 65, 6, 3.2), (92, 71, 6, 2.8)]
    for tx, ty, trx, try_ in tail_plates:
        cv.ellipse(tx, ty + 2, trx, try_, ink)
        cv.ellipse(tx, ty + 1, trx - 1, try_ - 0.5, sc_dk)
        cv.ellipse(tx, ty, trx - 1, try_ - 0.8, sc_lt)
        cv.hline(int(tx - trx + 2), int(tx + trx - 2), ty, bone_hi)

    # 7. Bog reeds growing beside the submerged waterline
    for bx, by, bh in [(16, 70, 10), (19, 72, 8), (83, 76, 9)]:
        cv.vline(bx, by - bh, by, peat_lt)
        cv.put(bx, by - bh, reed)
        cv.put(bx + 1, by - bh + 2, reed)

    return cv, (53, 44)


# ============================================================================
# 6. LIVING STILT-ROOT BANYAN KNOT ("Hollowed Strangler-Root Island") — Spring
# ============================================================================

def build_mound_banyan_roots() -> tuple[Canvas, tuple[int, int]]:
    """Elevated mossy island hoisted aloft on a gothic arcade of braided strangler-roots!
    You can see dark hollow root-vaults with glinting bog water & pale glowing spores
    inside the arches beneath the deck; sunken spring-eye basin on top; braided root steps."""
    cv = Canvas(112, 96)

    ink = hex_c(0x171117)
    shd = hex_c(0x131914, 155)
    # Gnarled wet bark / strangler-root wood ramp
    bk_dk = hex_c(0x3B231D)
    bk_md = hex_c(0x69422D)
    bk_lt = hex_c(0x986843)
    bk_hi = hex_c(0xC79867)
    # Lush spring-grove moss & fern deck
    ms_dk = hex_c(0x2D4B26)
    ms_md = hex_c(0x4D7833)
    ms_lt = hex_c(0x7EA444)
    ms_hi = hex_c(0xB6CD5F)
    # Hollow cave interior + spring glint + pale spore wisps
    cav_dk = hex_c(0x13171B)
    cav_w1 = hex_c(0x24565B)
    cav_w2 = hex_c(0x5CC0B8)
    spore_glow = hex_c(0xE8F69A)

    # 1. Ground cast shadow & shallow water pooling underneath the root vault!
    cv.ellipse(56, 76, 42, 11, shd)
    cv.ellipse(55, 74, 28, 6, hex_c(0x1D4245, 200))

    # 2. Dark hollow under-vault backdrop (behind the arching root piers!)
    cv.rect(24, 51, 64, 23, cav_dk)
    # Glinting shallow water reflection deep inside the hollow arches!
    for wy in (70, 72):
        cv.hline(34, 46, wy, cav_w1)
        cv.hline(54, 68, wy, cav_w1)
    cv.hline(38, 43, 71, cav_w2)
    cv.hline(59, 64, 71, cav_w2)
    # Floating luminous root-spores glowing softly inside the dark arches!
    for sx, sy in [(41, 62), (61, 60), (75, 64)]:
        cv.put(sx, sy, spore_glow)
        cv.put(sx, sy - 1, hex_c(0x9CD470, 140))

    # 3. Gothic arcade of 5 braided strangler-root piers arching up to hold the island!
    # Each pier flares wide at top (forming pointed gothic arches) and grips the earth below!
    pier_xs = [25, 41, 56, 72, 86]
    for p_idx, px in enumerate(pier_xs):
        for dy in range(0, 25):
            y = 50 + dy
            t = dy / 24.0
            # Gothic arch flare at top (t near 0) and gnarled root flare at bottom (t near 1)
            arch_flare = int(round(6.5 * ((1.0 - t) ** 2.6)))
            foot_flare = int(round(3.5 * (t ** 2.8)))
            half_w = 2 + arch_flare + foot_flare
            sway = int(round(math.sin(t * math.pi * 1.4 + p_idx) * 1.8))
            cx_p = px + sway
            for dx in range(-half_w, half_w + 1):
                x = cx_p + dx
                strand = math.sin((dx + dy * 0.35) * 1.15 + p_idx)
                if abs(dx) == half_w or (dy == 24 and abs(dx) > half_w - 2):
                    col = ink
                elif dx < -half_w // 2 or (strand > 0.35 and dx < 1):
                    col = bk_hi if (dx < 0 and t < 0.45) else bk_lt
                elif strand > -0.25:
                    col = bk_md
                else:
                    col = bk_dk
                cv.put(x, y, col)

    # Extra diagonal braided cross-tendrils lacing across the arches!
    for (x0, y0, x1, y1) in [(29, 55, 40, 66), (45, 62, 54, 54), (60, 56, 70, 67), (76, 62, 84, 54)]:
        cv.line(x0, y0 + 1, x1, y1 + 1, ink)
        cv.line(x0, y0, x1, y1, bk_lt)

    # 4. Walkable woven root-and-moss top island deck (organic undulating root-rim!)
    cx, cy, rx, ry = 56, 39, 36, 17
    top_y, bot_y = {}, {}
    for x in range(16, 97):
        nx = (x - cx) / rx
        if abs(nx) >= 1.0:
            continue
        ey = math.sqrt(max(0.0, 1.0 - nx * nx))
        wiggle = 2.0 * math.sin(nx * 10.5)
        top_y[x] = int(round(cy - ry * ey + wiggle * 0.6))
        bot_y[x] = int(round(cy + ry * ey + wiggle))

    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        nx = (x - cx) / rx
        for y in range(ty, by + 1):
            d_bot = by - y
            d_top = y - ty
            # Organic lush moss pillows (no mathematical checkerboard!)
            pillow = math.sin(x * 0.13 + math.sin(y * 0.18) * 1.4) + math.cos(y * 0.16 - x * 0.07)
            if d_top == 0 or abs(nx) > 0.96:
                col = ink
            elif d_bot == 0:
                col = bk_hi if (x % 7 < 3) else ms_hi
            elif d_bot == 1:
                col = ms_hi if nx < 0.45 else ms_lt
            elif d_bot == 2:
                col = ms_lt
            elif d_top == 1:
                col = ms_dk
            else:
                if pillow > 0.75 and nx < 0.4:
                    col = ms_hi
                elif pillow > 0.05:
                    col = ms_lt if nx < 0.45 else ms_md
                elif pillow > -0.75:
                    col = ms_md
                else:
                    col = ms_dk
            cv.put(x, y, col)

    # Sweeping curved strangler-root cables braiding organically across the mossy top!
    root_curves = [
        [(23, 44), (36, 39), (52, 36), (68, 39)],
        [(30, 50), (45, 46), (61, 47), (78, 43)],
        [(38, 28), (48, 34), (58, 43), (67, 51)],
        [(62, 26), (67, 33), (71, 39)],
    ]
    for pts in root_curves:
        for i in range(len(pts) - 1):
            x0, y0 = pts[i]
            x1, y1 = pts[i + 1]
            cv.line(x0, y0 + 1, x1, y1 + 1, bk_dk)
            cv.line(x0, y0, x1, y1, bk_lt)
            cv.line(x0, y0 - 1, x1, y1 - 1, bk_hi if i == 0 else bk_md)

    # Tiny pale spring blossoms dotted in the moss pillows
    for fx, fy in [(32, 36), (43, 49), (57, 32), (82, 42)]:
        cv.put(fx, fy, hex_c(0xF6F0B8))

    # Hanging moss curtains dripping over the root arches!
    for mx in range(24, 90, 5):
        if mx in bot_y:
            mlen = 3 + ih(mx, 7, 19) % 5
            for dy in range(1, mlen):
                cv.put(mx, bot_y[mx] + dy, ms_lt if dy == 1 else (ms_md if dy < mlen - 1 else ms_dk))

    # 5. Sunken crystalline spring-eye basin nestled in the right side of the root deck!
    sx, sy = 71, 39
    cv.ellipse(sx, sy, 8.5, 4.5, bk_dk)
    cv.ellipse(sx, sy, 7.2, 3.6, bk_lt)
    cv.ellipse(sx, sy, 5.8, 2.7, cav_w1)
    cv.ellipse(sx - 1, sy, 3.5, 1.5, cav_w2)
    cv.hline(sx - 2, sx + 1, sy - 1, hex_c(0xD4FFF6))

    # 6. BESPOKE CLIMB ACCESS: Braided living root-steps anchored by curving side root-cables!
    cv.line(23, 50, 12, 71, ink)
    cv.line(24, 50, 13, 71, bk_md)
    cv.line(25, 51, 15, 72, bk_dk)
    for s_idx in range(4):
        rx_s = 19 - s_idx * 2
        ry_s = 54 + s_idx * 5
        cv.ellipse(rx_s, ry_s + 1.5, 6.2, 2.3, ink)
        cv.ellipse(rx_s, ry_s + 0.5, 5.5, 2.0, bk_md)
        cv.hline(rx_s - 4, rx_s + 3, ry_s, bk_hi)
        cv.put(rx_s + 2, ry_s - 1, ms_lt)

    return cv, (48, 39)


# ============================================================================
# 7. CATHEDRAL TERMITE-KILN ("Fluted Clay Chimneys & Buttress Mound") — Barrens
# ============================================================================

def build_mound_termite_kiln() -> tuple[Canvas, tuple[int, int]]:
    """Inspired by Australian magnetic termite cathedrals & Mali Djenné clay architecture.
    Steep fluted terracotta mud-clay buttress fins rising into sculpted skyline chimney
    turrets, dark breathing-vent slits, sun-baked rippled court, and carved clay trench steps."""
    cv = Canvas(112, 96)

    ink = hex_c(0x2B1410)
    shd = hex_c(0x3B1A12, 135)
    # Baked terracotta & sun-bleached ochre clay ramp
    cl_dk = hex_c(0x5E281B)
    cl_md = hex_c(0x8E3F26)
    cl_lt = hex_c(0xBE6438)
    cl_hi = hex_c(0xE09356)
    cl_top = hex_c(0xF3BE7C)
    cl_pale = hex_c(0xFFE0A8)
    vent = hex_c(0x210D0C)
    ember = hex_c(0xF28430)  # faint warm kiln-draft glow deep in one vent

    # 1. Ground shadow
    cv.ellipse(57, 76, 41, 11, shd)

    # 2. Main scalloped buttress clay deck (elevated ~19px)
    cx, cy, rx, ry = 56, 44, 34, 15
    top_y, bot_y = {}, {}
    for x in range(18, 95):
        nx = (x - cx) / rx
        if abs(nx) >= 1.0:
            continue
        ey = math.sqrt(max(0.0, 1.0 - nx * nx))
        # Pronounced vertical buttress lobes bulging outward around perimeter!
        flute = 2.8 * abs(math.sin(nx * math.pi * 4.0))
        top_y[x] = int(round(cy - ry * ey - flute * 0.4))
        bot_y[x] = int(round(cy + ry * ey + flute))

    # 3. Steep fluted terracotta cathedral buttress wall (with vertical breathing-vent slits!)
    wall_h = 19
    for x, by in bot_y.items():
        nx = (x - cx) / rx
        # 8 bold vertical clay ribs tapering slightly outward at the foot
        flute_v = math.sin(nx * math.pi * 8.0)
        for dy in range(1, wall_h + 1):
            y = by + dy
            t = dy / wall_h
            if dy == wall_h or abs(nx) > 0.96:
                col = ink
            elif flute_v > 0.35:
                # Sun-caught clay buttress ridge!
                col = cl_hi if (nx < 0.35 and t < 0.65) else cl_lt
            elif flute_v > -0.35:
                col = cl_lt if t < 0.35 else cl_md
            else:
                # Deep fluted valley between buttresses
                col = cl_md if t < 0.25 else cl_dk
            # Subtle horizontal mud-course plaster bands
            if dy in (6, 12) and flute_v > -0.2 and dy != wall_h:
                col = cl_hi if flute_v > 0.35 else cl_md
            cv.put(x, y, col)

    # Dark arched breathing-vent slots tucked inside the buttress valleys!
    for vx in [32, 44, 68, 80]:
        if vx in bot_y:
            vy = bot_y[vx] + 6
            cv.rect(vx - 1, vy, 3, 7, vent)
            cv.put(vx, vy - 1, vent)
            cv.hline(vx - 1, vx + 1, vy + 7, cl_hi)  # tiny clay sill
            if vx == 68:
                cv.put(vx, vy + 5, ember)  # warm inner updraft glow!

    # 4. Sun-baked walkable clay terrace deck with concentric mud-court rings & subtle cracks (no stripes!)
    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        nx = (x - cx) / rx
        for y in range(ty, by + 1):
            ny = (y - cy) / ry
            d_bot = by - y
            d_top = y - ty
            rad = math.hypot(nx * 1.05, ny * 1.0)
            drift = math.sin(rad * 7.5 + math.sin(nx * 4.0) * 0.5)
            if d_top == 0 or abs(nx) > 0.96:
                col = ink
            elif d_bot == 0:
                col = cl_pale if nx < 0.45 else cl_top
            elif d_bot == 1:
                col = cl_top if nx < 0.6 else cl_hi
            elif d_top == 1:
                col = cl_md
            else:
                if rad < 0.45:
                    col = cl_top if nx < 0.25 else cl_hi
                elif drift > 0.35:
                    col = cl_top if nx < 0.35 else cl_hi
                else:
                    col = cl_hi if nx < 0.45 else cl_lt
                # Sun-baked clay hairline crack clusters
                if ih(x // 2, y // 2, 61) % 23 == 0 and rad > 0.25:
                    col = cl_md
            cv.put(x, y, col)

    # Recessed circular kiln-vent chimney grate + warm ochre dust apron right on top court
    cv.ellipse(40, 44, 5.5, 3.0, cl_dk)
    cv.ellipse(40, 44, 4.2, 2.1, vent)
    for gx in range(37, 44, 2):
        cv.vline(gx, 42, 46, cl_lt)
    cv.hline(36, 44, 47, cl_pale)
    # Second smaller vent hole on the east court
    cv.ellipse(72, 45, 3.5, 2.0, cl_dk)
    cv.ellipse(72, 45, 2.4, 1.2, vent)

    # 5. SCULPTED SKYLINE CHIMNEY TURRETS flowing seamlessly out of the north parapet!
    turrets = [
        (30, 34, 6, 15),
        (43, 30, 7, 19),
        (69, 30, 7, 18),
        (82, 34, 6, 14),
    ]
    for tx, ty, tw, th in turrets:
        for dy in range(th):
            y = ty - dy
            t = dy / max(1, th)
            half_w = max(1, int(round(tw * (1.0 - 0.64 * (t ** 0.85)))))
            for dx in range(-half_w, half_w + 1):
                if abs(dx) == half_w and dy > 2:
                    col = ink
                elif dx < 0:
                    col = cl_top if t > 0.38 else cl_hi
                elif dx == 0:
                    col = cl_hi if t > 0.5 else cl_lt
                else:
                    col = cl_md if t < 0.68 else cl_lt
                cv.put(tx + dx, y, col)
        cv.hline(tx - 1, tx + 1, ty - th, cl_pale)
        cv.put(tx, ty - th, vent)
        if th >= 16:
            cv.vline(tx, ty - th + 4, ty - th + 7, vent)

    # 6. BESPOKE CLIMB ACCESS: Carved clay switchback trench steps cut cleanly between two center buttress fins!
    sx0 = 51
    for step in range(4):
        sy = 57 + step * 5
        sw = 10
        # Recessed shaded riser + sunlit baked-clay tread
        cv.rect(sx0 - 1, sy, sw + 2, 5, cl_dk)
        cv.rect(sx0, sy, sw, 2, cl_pale if step == 0 else cl_top)
        cv.hline(sx0, sx0 + sw - 1, sy + 2, cl_hi)
        cv.hline(sx0, sx0 + sw - 1, sy + 3, cl_md)
        cv.hline(sx0, sx0 + sw - 1, sy + 4, cl_dk)
        # Sculpted flanking clay cheek-rails
        cv.put(sx0 - 1, sy, cl_hi)
        cv.put(sx0 + sw, sy, cl_lt)

    return cv, (58, 42)


# ============================================================================
# 8. SPLIT-GEODE QUARTZ UPLIFT ("Cracked Amethyst-Chalk Outcrop") — Skycup
# ============================================================================

def build_mound_split_geode() -> tuple[Canvas, tuple[int, int]]:
    """Angular cracked chalk-limestone outcrop fractured open across the front cliff
    face to expose a glittering dark cavity packed with glowing faceted amethyst &
    rose-quartz crystal teeth. Cleaved pale-quartz deck + stepped crystal-block stairs."""
    cv = Canvas(112, 96)

    ink = hex_c(0x1C1524)
    shd = hex_c(0x1B1324, 145)
    # Chalky outer limestone / quartzite rind
    rk_dk = hex_c(0x5B555B)
    rk_md = hex_c(0x888184)
    rk_lt = hex_c(0xB6AEA9)
    rk_hi = hex_c(0xDDD5C8)
    rk_top = hex_c(0xF3ECE0)
    # Glowing inner amethyst / rose-quartz crystal palette!
    cav = hex_c(0x1E102C)
    am_dk = hex_c(0x522575)
    am_md = hex_c(0x8543AD)
    am_lt = hex_c(0xC27BE0)
    am_hi = hex_c(0xF0BDF8)
    am_sp = hex_c(0xFFFFFF)

    # 1. Ground shadow
    cv.ellipse(56, 76, 42, 11, shd)

    # 2. Angular polygonal cracked-rock top deck (deliberately faceted, NOT puffy!)
    # Define jagged convex-ish rock polygon via angular radius modulation
    cx, cy, rx, ry = 55, 42, 36, 17
    top_y, bot_y = {}, {}
    for x in range(16, 95):
        nx = (x - cx) / rx
        if abs(nx) >= 1.0:
            continue
        # Angular faceted outline using piecewise-linear polygon feel
        ey = math.sqrt(max(0.0, 1.0 - nx * nx))
        facet_t = 2.5 * math.cos(nx * 5.2) + 1.5 * math.sin(nx * 11.0)
        facet_b = 2.0 * math.sin(nx * 4.5 + 0.6)
        top_y[x] = int(round(cy - ry * ey + facet_t))
        bot_y[x] = int(round(cy + ry * ey + facet_b))

    # 3. Cracked front cliff face with an ASYMMETRIC BANDED AGATE GEODE CAVITY (crystal pocket, not a jaw!)
    agate_warm = hex_c(0xD9B5C2)
    wall_h = 20
    for x, by in bot_y.items():
        nx = (x - cx) / rx
        for dy in range(1, wall_h + 1):
            y = by + dy
            t = dy / wall_h
            # Asymmetric crystalline pocket biased slightly left-of-center with banded chalcedony rind
            gx = (x - 53) / 21.0
            gy = (dy - 10.5) / 5.8
            jag = 0.16 * math.sin(x * 0.42 + 1.2) + 0.08 * math.cos(x * 0.9)
            d_cav = gx * gx + gy * gy + jag
            in_cav = d_cav < 0.85
            in_inner_band = (0.85 <= d_cav < 1.05)
            in_outer_band = (1.05 <= d_cav < 1.26)

            if dy == wall_h or abs(nx) > 0.96:
                col = ink
            elif in_cav:
                # Deep glittering druzy amethyst interior lining!
                druzy = ih(x, y, 88) % 13
                if druzy == 0 and dy > 8:
                    col = am_lt
                elif druzy == 1:
                    col = am_md
                else:
                    col = cav
            elif in_inner_band:
                col = am_hi if dy < 11 else am_lt
            elif in_outer_band:
                col = agate_warm if (x + dy) % 3 != 0 else rk_top
            else:
                facet = (x // 7 + dy // 8) % 3
                if nx < -0.2:
                    col = rk_hi if facet == 0 else rk_lt
                elif nx < 0.4:
                    col = rk_lt if facet == 0 else rk_md
                else:
                    col = rk_md if facet == 0 else rk_dk
                if dy <= 2:
                    col = rk_top if nx < 0.35 else rk_hi
                elif t > 0.8:
                    col = rk_dk
            cv.put(x, y, col)

    # 4. Asymmetric radiating hexagonal AMETHYST & ROSE-QUARTZ PRISM CLUSTERS inside the geode!
    def draw_crystal_tooth(bx, by, w_base, h, pointing_up=True, tilt=0.0):
        sign = -1 if pointing_up else 1
        for step in range(h):
            y = by + sign * step
            cx_s = int(round(bx + step * tilt))
            half_w = max(0, int(round(w_base * (1.0 - (step / max(1, h)) ** 1.3))))
            for dx in range(-half_w, half_w + 1):
                if step == h - 1:
                    col = am_sp
                elif dx < 0:
                    col = am_hi if step > h // 3 else am_lt
                elif dx == 0:
                    col = am_lt if step > h // 2 else am_md
                else:
                    col = am_dk
                cv.put(cx_s + dx, y, col)

    # Dense asymmetric bottom-left radiating cluster + smaller right cluster (unmistakably mineral geode!)
    clusters = [
        (39, 15, 2.8, 8, True, -0.25),
        (43, 15, 3.3, 10, True, 0.05),
        (48, 15, 2.5, 7, True, 0.25),
        (56, 15, 2.2, 5, True, -0.1),
        (63, 15, 3.0, 9, True, -0.15),
        (68, 15, 2.4, 6, True, 0.2),
    ]
    for bx, off_y, wb, ch, up, tilt in clusters:
        if bx in bot_y:
            draw_crystal_tooth(bx, bot_y[bx] + off_y, wb, ch, pointing_up=up, tilt=tilt)

    # Sparkling specular glints inside the druzy pocket
    for gx, gy in [(43, 66), (52, 68), (62, 65), (58, 69)]:
        cv.put(gx, gy, am_sp)

    # 5. Cleaved pale-quartz walkable top slab with stepped mineral plates (no striped noise!)
    # Voronoi mineral plates on the cleaved chalk-quartz top
    plates = [(32, 36), (50, 34), (69, 36), (38, 48), (58, 47), (76, 48)]
    for x in sorted(top_y.keys()):
        ty, by = top_y[x], bot_y[x]
        nx = (x - cx) / rx
        for y in range(ty, by + 1):
            d_bot = by - y
            d_top = y - ty
            ds = sorted([(math.hypot(x - px, (y - py) * 1.4), i) for i, (px, py) in enumerate(plates)])
            seam = (ds[1][0] - ds[0][0]) < 1.0
            p_idx = ds[0][1]
            if d_top == 0 or abs(nx) > 0.96:
                col = ink
            elif d_bot == 0:
                col = rk_top if nx < 0.5 else rk_hi
            elif d_bot == 1:
                col = rk_hi if nx < 0.6 else rk_lt
            elif d_top == 1:
                col = rk_dk
            elif seam:
                col = am_lt if (p_idx in (1, 4) and (x + y) % 3 == 0) else rk_md
            else:
                col = rk_top if (p_idx in (0, 3) and nx < 0.15) else (rk_hi if p_idx % 2 == 0 else rk_lt)
                if nx > 0.55 and col == rk_hi:
                    col = rk_lt
            cv.put(x, y, col)

    # 6. Bursting crystal cluster spires crowning the north-west & north-east rim (breaks silhouette!)
    rim_crystals = [
        (33, 29, 3.0, 11), (37, 28, 3.6, 15), (42, 29, 2.8, 9),
        (73, 30, 3.2, 12), (78, 32, 2.5, 8),
    ]
    for cx_c, cy_c, wb, ch in rim_crystals:
        # Dark outline halo behind crystal spire
        for step in range(ch + 1):
            hw = max(0, int(round((wb + 0.9) * (1.0 - step / max(1, ch + 1)))))
            for dx in range(-hw, hw + 1):
                cv.put(cx_c + dx, cy_c - step, ink)
        draw_crystal_tooth(cx_c, cy_c, wb, ch, pointing_up=True)

    # 7. BESPOKE CLIMB ACCESS: Stepped cleaved amethyst-quartz crystal block shelves on the left!
    for s_idx in range(4):
        sx = 13 + s_idx * 2
        sy = 68 - s_idx * 6
        sw = 11 - s_idx
        # Dark faceted crystal block underside
        cv.rect(sx, sy + 2, sw, 4, am_dk)
        cv.rect(sx, sy + 2, sw // 2, 3, am_md)
        cv.vline(sx - 1, sy, sy + 5, ink)
        cv.vline(sx + sw, sy, sy + 5, ink)
        cv.hline(sx - 1, sx + sw, sy + 6, ink)
        # Bright flat walkable quartz step top
        cv.rect(sx, sy, sw, 2, am_hi if s_idx % 2 == 0 else rk_top)
        cv.hline(sx, sx + sw - 1, sy, am_sp if s_idx == 1 else rk_top)

    return cv, (56, 39)


# ============================================================================
# Build all 8 bespoke stamps + 4x2 showcase gallery (with live Traveler!)
# ============================================================================

def build_bespoke_stamps_and_gallery():
    STAMPS_DIR.mkdir(parents=True, exist_ok=True)
    traveler = load_traveler_sprite()

    mounds = [
        ("01-gilled-bracket-shelf", "01 BRACKET-SHELF", "GROVELANDS", "grovelands", build_mound_bracket_shelf),
        ("02-basalt-organ-causeway", "02 BASALT ORGAN-PIPES", "STUMP / RIM", "basalt", build_mound_basalt_prisms),
        ("03-travertine-brine-cauldron", "03 TRAVERTINE BRINE", "BEATING SALT", "brine", build_mound_travertine_brine),
        ("04-sunken-brass-cistern", "04 BRASS CISTERN-HULL", "OVERWRIT RUIN", "overwrit", build_mound_brass_cistern),
        ("05-leviathan-carapace-mound", "05 LEVIATHAN CARAPACE", "SODDEN BOG", "sodden", build_mound_leviathan_carapace),
        ("06-banyan-root-vault", "06 BANYAN ROOT-VAULT", "SPRING GROVE", "spring", build_mound_banyan_roots),
        ("07-cathedral-termite-kiln", "07 TERMITE-KILN MOUND", "WIND BARRENS", "barrens", build_mound_termite_kiln),
        ("08-split-geode-uplift", "08 SPLIT-GEODE UPLIFT", "SKYCUP SUMMIT", "skycup", build_mound_split_geode),
    ]

    # Gallery layout: 4 columns x 2 rows of 112x112 tiles (96px art + 16px caption bar)
    cell_w, cell_h = 112, 112
    pad = 4
    cols, rows = 4, 2
    gw = cols * cell_w + (cols + 1) * pad
    gh = rows * cell_h + (rows + 1) * pad + 18  # header strip
    gallery = Canvas(gw, gh, hex_c(0x141318))

    draw_text(gallery, 6, 6, "UNEXPECTED CREATIVE MOUNDS  -  CAVES OF OOO  (16X24 LIVE SCALE + TRAVELER)", hex_c(0xF0DFB8), 1)

    for idx, (slug, title, biome_lbl, ground_kind, builder) in enumerate(mounds):
        stamp, (tx, ty) = builder()
        stamp.save(STAMPS_DIR / f"{slug}.png")

        col = idx % cols
        row = idx // cols
        ox = pad + col * (cell_w + pad)
        oy = 18 + pad + row * (cell_h + pad)

        # Ground backdrop + stamp + live Traveler standing on the walkable deck!
        paint_ground(gallery, ox, oy, 112, 96, ground_kind)
        gallery.blit(stamp, ox, oy)
        # Subtle shadow under Traveler's feet on deck
        gallery.ellipse(ox + tx, oy + ty, 4.2, 1.6, hex_c(0x140E14, 115))
        gallery.blit(traveler, ox + tx - 8, oy + ty - 22)

        # Crisp caption bar beneath each panel
        gallery.rect(ox, oy + 96, 112, 16, hex_c(0x1E1C24))
        draw_text(gallery, ox + 3, oy + 99, title[:22], hex_c(0xF5E8C8), 1)
        draw_text(gallery, ox + 3, oy + 106, biome_lbl, hex_c(0x9FA89E), 1)

    gallery.save(OUT_DIR / "unexpected-mounds-gallery-1x.png")
    gallery.upscale(3).save(OUT_DIR / "unexpected-mounds-gallery-3x.png")
    print(f"Wrote 8 bespoke mound stamps + 3x gallery -> {OUT_DIR}")


if __name__ == "__main__":
    build_bespoke_stamps_and_gallery()
