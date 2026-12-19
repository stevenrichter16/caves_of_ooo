#!/usr/bin/env python3
"""Non-destructive pixel-art iterations for recently improved sprites on main.

NEVER overwrites any file under Assets/Resources/Sprites/.
Writes drop-in-ready 1x candidate PNGs into:
  ArtSource/Live16x24/sprite-iterations/drop-in/
and 6x Before-vs-After comparison sheets into:
  ArtSource/Live16x24/sprite-iterations/

Every sprite keeps its exact original dimensions, frame count, and live
FlatBlinkAtlas eye coordinates so any candidate can be dropped straight in.
"""

import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "ArtSource/Live16x24/sprite-iterations"
DROP_DIR = OUT_DIR / "drop-in"


# ============================================================================
# Minimal pure-Python PNG reader/writer + Canvas
# ============================================================================

def hex_rgba(h: int, a: int = 255):
    return ((h >> 16) & 255, (h >> 8) & 255, h & 255, a)


def write_png(path: Path, w: int, h: int, rgba: bytearray):
    path.parent.mkdir(parents=True, exist_ok=True)
    raw = bytearray()
    stride = w * 4
    for y in range(h):
        raw.append(0)
        raw.extend(rgba[y * stride:(y + 1) * stride])

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    png = bytearray(b"\x89PNG\r\n\x1a\n")
    png.extend(chunk(b"IHDR", ihdr))
    png.extend(chunk(b"IDAT", zlib.compress(bytes(raw), 9)))
    png.extend(chunk(b"IEND", b""))
    path.write_bytes(bytes(png))


def read_png_canvas(path: Path):
    data = path.read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", f"Not PNG: {path}"
    pos = 8
    idat = bytearray()
    w = h = bit = col = 0
    plte = []
    trns = None
    while pos < len(data):
        ln, typ = struct.unpack(">I4s", data[pos:pos + 8])
        ch = data[pos + 8:pos + 8 + ln]
        pos += 12 + ln
        if typ == b"IHDR":
            w, h, bit, col = struct.unpack(">IIBB", ch[:10])
        elif typ == b"PLTE":
            plte = [tuple(ch[i:i + 3]) for i in range(0, len(ch), 3)]
        elif typ == b"tRNS":
            trns = ch
        elif typ == b"IDAT":
            idat.extend(ch)
    raw = zlib.decompress(bytes(idat))
    bpp = {6: 4, 2: 3, 3: 1, 4: 2, 0: 1}[col]
    stride = w * bpp
    recon = bytearray(h * stride)
    for y in range(h):
        ft = raw[y * (stride + 1)]
        row = raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)]
        for i in range(stride):
            a = recon[y * stride + i - bpp] if i >= bpp else 0
            b = recon[(y - 1) * stride + i] if y > 0 else 0
            c = recon[(y - 1) * stride + i - bpp] if (y > 0 and i >= bpp) else 0
            v = row[i]
            if ft == 1:
                v = (v + a) & 255
            elif ft == 2:
                v = (v + b) & 255
            elif ft == 3:
                v = (v + ((a + b) >> 1)) & 255
            elif ft == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                v = (v + pr) & 255
            recon[y * stride + i] = v
    cv = Canvas(w, h)
    for y in range(h):
        for x in range(w):
            o = y * stride + x * bpp
            if col == 6:
                cv.set(x, y, tuple(recon[o:o + 4]))
            elif col == 2:
                cv.set(x, y, (recon[o], recon[o + 1], recon[o + 2], 255))
            elif col == 3:
                idx = recon[o]
                a = trns[idx] if (trns and idx < len(trns)) else 255
                cv.set(x, y, (*plte[idx], a))
            elif col == 4:
                g, a = recon[o], recon[o + 1]
                cv.set(x, y, (g, g, g, a))
            else:
                g = recon[o]
                cv.set(x, y, (g, g, g, 255))
    return cv


class Canvas:
    def __init__(self, w: int, h: int):
        self.w = w
        self.h = h
        self.buf = bytearray(w * h * 4)

    def set(self, x: int, y: int, rgba):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 4
            self.buf[i:i + 4] = bytes(rgba)

    def dot(self, x: int, y: int, col: int, a: int = 255, blend: bool = False):
        if blend:
            self.over(x, y, hex_rgba(col, a))
        else:
            self.set(x, y, hex_rgba(col, a))

    def get(self, x: int, y: int):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 4
            return (self.buf[i], self.buf[i + 1], self.buf[i + 2], self.buf[i + 3])
        return (0, 0, 0, 0)

    def over(self, x: int, y: int, rgba):
        if not (0 <= x < self.w and 0 <= y < self.h):
            return
        sr, sg, sb, sa = rgba
        if sa == 0:
            return
        if sa == 255:
            self.set(x, y, rgba)
            return
        dr, dg, db, da = self.get(x, y)
        if da == 0:
            self.set(x, y, rgba)
            return
        inv = 255 - sa
        oa = sa + (da * inv) // 255
        if oa <= 0:
            return
        da_inv = (da * inv) // 255
        self.set(
            x, y,
            (
                (sr * sa + dr * da_inv) // oa,
                (sg * sa + dg * da_inv) // oa,
                (sb * sa + db * da_inv) // oa,
                min(255, oa),
            ),
        )

    def fill(self, x: int, y: int, w: int, h: int, col: int, a: int = 255, blend: bool = False):
        for py in range(y, y + h):
            for px in range(x, x + w):
                self.dot(px, py, col, a, blend=blend)

    def stamp_ascii(self, ox: int, oy: int, rows, cmap, blend: bool = False):
        for r_i, row in enumerate(rows):
            for c_i, ch in enumerate(row):
                if ch in cmap:
                    v = cmap[ch]
                    if isinstance(v, tuple):
                        self.dot(ox + c_i, oy + r_i, v[0], v[1], blend=blend)
                    else:
                        self.dot(ox + c_i, oy + r_i, v, 255, blend=blend)

    def blit(self, src: "Canvas", dx: int, dy: int, sx: int = 0, sy: int = 0, sw=None, sh=None, blend: bool = True):
        if sw is None:
            sw = src.w
        if sh is None:
            sh = src.h
        for y in range(sh):
            for x in range(sw):
                px = src.get(sx + x, sy + y)
                if blend:
                    self.over(dx + x, dy + y, px)
                else:
                    self.set(dx + x, dy + y, px)

    def scale_nearest(self, factor: int) -> "Canvas":
        out = Canvas(self.w * factor, self.h * factor)
        for y in range(self.h):
            for x in range(self.w):
                px = self.get(x, y)
                for dy in range(factor):
                    for dx in range(factor):
                        out.set(x * factor + dx, y * factor + dy, px)
        return out

    def save(self, path: Path):
        write_png(path, self.w, self.h, self.buf)


# ============================================================================
# 1. grove-steps.png (160x24 = 10 frames of 16x24)
#    Frame 0: Stairs Down (mossy root-framed arch into dark cool lair)
#    Frame 1: Stairs Up (stepped limestone & root ascent to sunlit forest crown)
#    Frames 2..9: 8 seamless living Grovelands lair floor tiles (dark forest slate/loam,
#                 subtle gnarled roots, glowing teal spore dots, damp moss flecks)
# ============================================================================

def build_grove_steps() -> Canvas:
    cv = Canvas(160, 24)

    # Rich mossy golden-limestone stairs descending into / climbing out of Grovelands lairs
    c_stair = {
        "o": 0x1a1920,  # cool deep slate-umber sel-out
        "v": 0x0d1016,  # deep subterranean stairwell void
        "d": 0x242630,  # cool shadowed cavern stone
        "1": 0x4c3c2f,  # shadowed limestone cheek
        "2": 0x7b5e42,  # mid weathered limestone
        "3": 0xad8655,  # warm golden limestone tread
        "4": 0xd8b173,  # sunlit tread nosing
        "5": 0xf2d99d,  # bright sunlit crown
        "m": 0x2d5430,  # deep moss
        "M": 0x4c7a3e,  # lush mid moss
        "L": 0x77a854,  # sunlit moss tip
        "g": 0x4eb89a,  # soft sky-teal glow
        "G": 0xa8f2d4,  # bright daylight opening
        "s": (0x0e1410, 95),
        "S": (0x0e1410, 165),
    }

    # Frame 0 (x=0..15): Centered mossy root-framed Stairs Down into Grovelands lair
    stairs_down = [
        "................",
        "................",
        "................",
        "....oM3443Mo....",
        "..oML345543LMo..",
        ".oM32oovvoo23Mo.",
        ".oL2ovvvvvvvv2o.",
        ".oM2ovddddddv2o.",
        ".o21ovd1221dv1o.",
        ".oM2ovd2332dv2o.",
        ".oL1ov111111v1o.",
        ".o21ov234432v1o.",
        ".oM2ov112211v2o.",
        ".oL2ov345543vLo.",
        ".o12o12344321Mo.",
        ".o122234443221o.",
        "..o1122333221o..",
        "...o11122211o...",
        "...SSooooooSS...",
        "....ssssssss....",
        "................",
        "................",
        "................",
        "................",
    ]
    cv.stamp_ascii(0, 0, stairs_down, c_stair)

    # Frame 1 (x=16..31): Stepped mossy limestone Stairs Up opening to sunlit daylight crown
    stairs_up = [
        "................",
        ".....oooooo.....",
        "....oGGGGGGoo...",
        "...oMG5555GMo...",
        "...oL345543Lo...",
        "..oM22344322Mo..",
        "..o1112222111o..",
        "..oM34455443Mo..",
        ".oML22344322LMo.",
        ".o121112211121o.",
        ".oM3445555443Mo.",
        ".oL2233443322Lo.",
        ".o121112211121o.",
        "oM344555555443Mo",
        "oL223344443322Lo",
        "o12112233221121o",
        "o11111222211111o",
        ".SooooooooooooS.",
        "..ssssssssssss..",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]
    cv.stamp_ascii(16, 0, stairs_up, c_stair)

    # Frames 2..9 (x=32..159): 8 calm, seamless Grovelands lair floor tiles (ZERO diagonal striping!)
    base = 0x253028
    lo = 0x202a23
    hi = 0x2b372e
    moss_d = 0x2c422c
    moss_h = 0x3b5937
    root_d = 0x3a2e23
    root_h = 0x524030
    spore_d = 0x355c4e
    spore_h = 0x62a88a
    peb_d = 0x323b35
    peb_h = 0x454f48

    # Gentle organic asymmetric stone/loam mottling (non-periodic hash, very low contrast!)
    def floor_tone(tx, ty, seed):
        h = ((tx * 37 + ty * 91 + seed * 53) ^ ((tx * 13 - ty * 29 + seed * 17) >> 1)) & 31
        if h in (0, 1):
            return lo
        if h in (14, 15):
            return hi
        return base

    for idx in range(8):
        ox = (2 + idx) * 16
        for y in range(24):
            for x in range(16):
                cv.dot(ox + x, y, floor_tone(x, y, idx + 1))

        if idx in (0, 4):
            # Delicate buried root wisp
            pts = [(3, 6), (4, 6), (5, 7), (6, 7), (7, 8)] if idx == 0 else [(9, 14), (10, 13), (11, 13), (8, 15)]
            for px, py in pts:
                cv.dot(ox + px, py, root_d)
            cv.dot(ox + pts[1][0], pts[1][1] - 1, root_h)
        elif idx in (1, 5):
            # Soft subtle damp moss tuft
            cx, cy = (6, 13) if idx == 1 else (10, 7)
            for dx, dy in [(-1, 0), (0, 0), (1, 0), (0, 1), (1, 1)]:
                cv.dot(ox + cx + dx, cy + dy, moss_d)
            cv.dot(ox + cx, cy, moss_h)
        elif idx in (2, 6):
            # Understated bioluminescent Grovelands spore-cluster
            pts = [(5, 10), (7, 8), (8, 12)] if idx == 2 else [(10, 9), (12, 7), (8, 14)]
            for px, py in pts:
                cv.dot(ox + px, py + 1, spore_d)
                cv.dot(ox + px, py, spore_h)
        else:
            # Smooth recessed cavern pebble
            cx, cy = (11, 16) if idx == 3 else (4, 9)
            cv.dot(ox + cx, cy, peb_h)
            cv.dot(ox + cx + 1, cy, peb_d)
            cv.dot(ox + cx, cy + 1, peb_d)
            cv.dot(ox + cx + 1, cy + 1, lo)

    return cv


# ============================================================================
# 2. scorpion_sand.png (80x24 = 5 animation frames of 16x24)
#    Exact FlatBlinkAtlas eyes at top-down (x=6, py=15) & (x=9, py=15)!
#    Fluid 5-frame desert sand scorpion: animated pincers, scuttling legs,
#    swaying arched venom stinger with glinting cyan venom droplet!
# ============================================================================

def build_scorpion_sand() -> Canvas:
    cv = Canvas(80, 24)
    cmap = {
        "o": 0x3b1817,  # warm plum-mahogany outline (richer than flat black!)
        "d": 0x6b281c,  # deep burnt-sienna shell shadow
        "r": 0x993d21,  # rust carapace mid
        "a": 0xc96429,  # warm amber carapace
        "g": 0xeaa044,  # golden-ochre sunlit ridge
        "h": 0xfbe08c,  # crisp desert highlight
        "e": 0x9ef5dc,  # bright pale-turquoise eyes & venom glint!
        "v": 0x45b89a,  # venom droplet shadow
        "s": (0x2f1812, 70),   # soft sand ground shadow
        "S": (0x2f1812, 130),  # deeper under-body shadow
    }

    # Base body shared across frames (eyes locked at x=6,9 py=15!), with
    # articulated tail sway, pincer clack, and alternating 6-leg scuttle!
    frames = [
        # Frame 0: poised alert stance
        [
            "................",
            "......ooo.......",
            "....oogggoo.....",
            "...oohgaagho....",
            "...ogao..oago...",
            "...ovoo...ogo...",
            "....eo....ogo...",
            "..........ogo...",
            "....ooooooago...",
            "...odaaaaaddo...",
            ".oooodgggdoooo..",
            "oagdoarrradgaao.",
            ".oo.odgggdo.oo..",
            "oagdoarrradgaao.",
            ".oo.odgggd..oo..",
            "...ooaeaaeaoo...",
            ".oogooarraoogoo.",
            "oghoo.oooo.oohgo",
            "oaoo..SSSS..ooao",
            ".oo..ssssss..oo.",
            "................",
            "................",
            "................",
            "................",
        ],
        # Frame 1: tail coils forward, pincers widen, front legs step
        [
            "................",
            ".....oooo.......",
            "...ooggggoo.....",
            "..oohgaaggho....",
            "..ogao...oago...",
            "..ovoo....ogo...",
            "...eo.....ogo...",
            ".........oago...",
            "....oooooogo....",
            "...odaaaaaddo...",
            "oagoodgggdoogao.",
            ".oo.oarrrad.oo..",
            ".oo.odgggdo.oo..",
            "oagdoarrradgaao.",
            ".oo.odgggdo.oo..",
            "...ooaeaaeaoo...",
            "ogghooarraoohggo",
            "oaoo..oooo..ooao",
            "ooo...SSSS...ooo",
            ".....ssssss.....",
            "................",
            "................",
            "................",
            "................",
        ],
        # Frame 2: tail arched high (strike peak!), pincers snap inward!
        [
            ".....oooo.......",
            "...ooggggoo.....",
            "..oohgaaggho....",
            "..ogao...oago...",
            "..ovoo....ogo...",
            "...eo.....ogo...",
            "..........ogo...",
            ".........oago...",
            "....oooooogo....",
            "...odaaaaaddo...",
            ".oo.odgggdo.oo..",
            "oagdoarrradgaao.",
            "oagoodgggdoogao.",
            ".oo.oarrrad.oo..",
            "....odgggdo.....",
            "...ooaeaaeaoo...",
            ".oogooarraoogoo.",
            ".oghoooooooohgo.",
            "..ooo.SSSS.ooo..",
            ".....ssssss.....",
            "................",
            "................",
            "................",
            "................",
        ],
        # Frame 3: tail sweeps right-center, rear legs scuttle
        [
            "................",
            ".......ooo......",
            ".....oogggoo....",
            "....oohgaagho...",
            "....ogao..oago..",
            "....ovoo...ogo..",
            ".....eo....ogo..",
            "..........oago..",
            "....ooooooogo...",
            "...odaaaaaddo...",
            ".oooodgggdoooo..",
            "oagdoarrradgaao.",
            ".oo.odgggdo.oo..",
            ".oo.oarrrad.oo..",
            "oagoodgggdoogao.",
            "...ooaeaaeaoo...",
            ".oogooarraoogoo.",
            "oghoo.oooo.oohgo",
            "oaoo..SSSS..ooao",
            ".oo..ssssss..oo.",
            "................",
            "................",
            "................",
            "................",
        ],
        # Frame 4: settling back into alert stance
        [
            "................",
            "......ooo.......",
            ".....ogggoo.....",
            "....ohgaagho....",
            "...ogao..oago...",
            "...ovoo...ogo...",
            "....eo....ogo...",
            ".........oago...",
            "....oooooogo....",
            "...odaaaaaddo...",
            "oagoodgggdoogao.",
            ".oo.oarrrad.oo..",
            ".oooodgggdoooo..",
            "oagdoarrradgaao.",
            ".oo.odgggdo.oo..",
            "...ooaeaaeaoo...",
            ".oogooarraoogoo.",
            "oghoo.oooo.oohgo",
            ".ooo..SSSS..ooo.",
            ".....ssssss.....",
            "................",
            "................",
            "................",
            "................",
        ],
    ]

    for idx, f in enumerate(frames):
        # Verify exact eye coordinates (x=6, 9, py=15) before stamping!
        assert f[15][6] == "e" and f[15][9] == "e", f"Scorpion frame {idx} eye mismatch"
        cv.stamp_ascii(idx * 16, 0, f, cmap)
    return cv


# ============================================================================
# 3. cathedral-frost-vent.png (48x24 = 3 frames of 16x24)
#    Frames 0 & 1: Carved frosted basalt cathedral floor vents with crystalline
#                  hoarfrost rims and curling wisps of pale ice-blue vapor
#    Frame 2: Delicate crystalline rime-frost overlay for chilled floor tiles
# ============================================================================

def build_cathedral_frost_vent() -> Canvas:
    cv = Canvas(48, 24)
    cmap = {
        "o": 0x162230,  # deep icy-basalt outline
        "v": 0x0d1520,  # dark chasm inside vent slit
        "b": 0x26394e,  # cold basalt stone shadow
        "s": 0x415e78,  # carved basalt stone mid
        "h": 0x6c90ad,  # frost-dusted stone edge
        "i": 0x99cfe8,  # crystalline hoarfrost ice
        "w": 0xd8f3ff,  # specular ice glint
        "m": (0x9bd7f2, 155),  # crisp rising frost vapor
        "M": (0xd8f4ff, 195),  # bright mist core
        "f": (0x8ec9e8, 85),   # soft outer mist halo
        "g": (0x101c2a, 105),  # vent contact shadow
    }

    vent_a = [
        "................",
        "................",
        "................",
        ".......f........",
        "......fM........",
        ".......mf.......",
        ".....f.m........",
        ".....mM.........",
        "......mf...f....",
        "....f..m..fm....",
        "....mM....m.....",
        "...f.m..f.f.....",
        "...i.w..i..w....",
        "..oihssssshio...",
        ".osbvvvvvvvbso..",
        ".obvvvvoovvvbo..",
        ".osbvvvvvvvbso..",
        "..obsssssssbo...",
        "...oibbbbboo....",
        "...ggoiiogg.....",
        "....gggggg......",
        "................",
        "................",
        "................",
    ]
    vent_b = [
        "................",
        "................",
        "................",
        "........f.......",
        ".......Mf.......",
        "......fm........",
        ".......m..f.....",
        "........Mm......",
        ".....f.fm.......",
        "....mf..m..f....",
        ".....m...Mm.....",
        "....f..f.m......",
        "....w..i..w.i...",
        "..oihssssshio...",
        ".osbvvvvvvvbso..",
        ".obvvvvoovvvbo..",
        ".osbvvvvvvvbso..",
        "..obsssssssbo...",
        "...oobbbbboio...",
        "...gggiioogg....",
        "....gggggg......",
        "................",
        "................",
        "................",
    ]
    cold_overlay = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "....f........... ",
        "...fm.f.....f...",
        "..fMwf.....fm...",
        "...fm......fMw..",
        "....f...f...f...",
        ".......fm.......",
        "......fMwf......",
        "...f...fm.......",
        "..fm....f..f....",
        "...f......fm....",
        "...........f....",
        "................",
        "................",
    ]
    cold_overlay = [r[:16] for r in cold_overlay]

    cv.stamp_ascii(0, 0, vent_a, cmap)
    cv.stamp_ascii(16, 0, vent_b, cmap)
    cv.stamp_ascii(32, 0, cold_overlay, cmap)
    return cv


# ============================================================================
# 4. mirror-mucilage.png (64x24 = 4 frames of 16x24)
#    Frames 0 & 1: Glossy reflective teal-emerald mirror-mucilage pools
#    Frames 2 & 3: Evaporating/low-volume translucent dried mucilage sheen
# ============================================================================

def build_mirror_mucilage() -> Canvas:
    cv = Canvas(64, 24)
    cmap = {
        "o": 0x162624,  # deep teal-slate meniscus edge
        "d": 0x223b37,  # dark glossy mucilage rim
        "m": 0x31544d,  # rich mirror-teal liquid body
        "h": 0x4b786d,  # cool reflected mid sheen
        "s": 0x86b8ac,  # bright silver-teal reflection
        "w": 0xc8ebe0,  # crisp sky-mirror specular glint
        "g": (0x101c19, 95),   # soft pool contact shadow
        # Low-volume translucent glaze
        "a": (0x24342f, 165),
        "b": (0x364d46, 130),
        "c": (0x5d7d73, 145),
        "k": (0x9dc2b6, 160),
    }

    full_a = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        ".....oooooo.....",
        "...ooddddddoo...",
        "..odmmhhhhmmdo..",
        ".odmhsswwhmmmmo.",
        ".odmhswshmmmmdo.",
        ".odmmmmhhmmmdo..",
        "..odmhhmmmmddo..",
        "..ooddmmmmddo...",
        "...goooooooog...",
        "....gggggggg....",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]
    full_b = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "......ooooo.....",
        "...ooodddddoo...",
        "..odmmhhhmmmdo..",
        ".odmhsswhhhmmdo.",
        ".odmhshmmshmdo..",
        ".odmmmmhhhmmmdo.",
        "..odmmmhhmmmdo..",
        "..oodddmmdddoo..",
        "...ggooooooog...",
        "....gggggggg....",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]
    dry_a = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        ".....aaaaaa.....",
        "...aabbbbbbaa...",
        "..abbcckbbbba...",
        ".abbccbbbbbbba..",
        ".abbbbbbccbbba..",
        ".abbbbbbbbbba...",
        "..abbbbccbbba...",
        "...aabbbbbaa....",
        ".....aaaaaa.....",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]
    dry_b = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "......aaaaa.....",
        "...aaabbbbbaa...",
        "..abbbccbbbba...",
        ".abbbcckbbbbba..",
        ".abbbbbbbcbba...",
        ".abbbbccbbbba...",
        "..abbbbbbbbba...",
        "...aabbbbbaa....",
        ".....aaaaaa.....",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]

    cv.stamp_ascii(0, 0, full_a, cmap)
    cv.stamp_ascii(16, 0, full_b, cmap)
    cv.stamp_ascii(32, 0, dry_a, cmap)
    cv.stamp_ascii(48, 0, dry_b, cmap)
    return cv


# ============================================================================
# 5. conjured-flowers.png (32x24 = 2 frames of 16x24)
#    Lush swaying wild-blossom cluster: plum-to-rose backlit petals, warm gold
#    pollen centers, curved leafy stems, weathered root stone & soft shadow!
# ============================================================================

def build_conjured_flowers() -> Canvas:
    cv = Canvas(32, 24)
    cmap = {
        "o": 0x263b1e,  # deep leafy green shadow
        "g": 0x3b6129,  # stem & leaf mid
        "l": 0x5c8c38,  # sunlit leaf blade
        "h": 0x84b54c,  # bright leaf tip
        "d": 0x6b2256,  # royal-plum petal shadow
        "p": 0xa83b80,  # rich magenta petal
        "r": 0xd968ac,  # sunlit rose petal highlight
        "k": 0xf7b8dd,  # soft pale-pink petal rim
        "y": 0xd99b26,  # golden pollen shadow
        "Y": 0xfce068,  # bright warm pollen center
        "1": 0x6e5f4b,  # pebble shadow
        "2": 0x9c8b70,  # pebble mid
        "3": 0xc7b899,  # pebble sunlit cap
        "s": (0x1a2813, 95),  # ground contact shadow
    }

    fl_a = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "..rk......kr....",
        ".rYpd....dpYr...",
        ".pypp.rk.ppyp...",
        "..dgd.rYpdgd....",
        "...g..pyppg.....",
        "...gl..dglg.....",
        "..olg..g.glo....",
        "..og.32g..go....",
        ".olgo221olgo....",
        ".oggl111gggo....",
        "..ssssssssss....",
        "................",
        "................",
        "................",
        "................",
    ]
    # Frame 1: gentle breeze sway to the right!
    fl_b = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "...rk......kr...",
        "..rYpd....dpYr..",
        "..pypp.rk.ppyp..",
        "...dgd.rYpdgd...",
        "...g...pyppg....",
        "...gl...dglg....",
        "..olg..g..glo...",
        "..og.32g..go....",
        ".olgo221olgo....",
        ".oggl111gggo....",
        "..ssssssssss....",
        "................",
        "................",
        "................",
        "................",
    ]

    cv.stamp_ascii(0, 0, fl_a, cmap)
    cv.stamp_ascii(16, 0, fl_b, cmap)
    return cv


# ============================================================================
# 6. reedback-grazer.png (16x24, 1 frame)
#    Exact FlatBlinkAtlas eye at (x=2, py=14)!
#    Tawny-chestnut pastoral grazer with sculpted sprouting reed-stalk spine mane,
#    warm cream chest ruff, expressive eye, hooves & soft ground shadow.
# ============================================================================

def build_reedback_grazer() -> Canvas:
    cv = Canvas(16, 24)
    cmap = {
        "o": 0x3b2316,  # warm umber sel-out (lighter & cleaner than heavy black!)
        "d": 0x6e4225,  # deep chestnut belly/hind leg
        "b": 0x946235,  # warm tawny body (exact match to FlatBlinkAtlas lid!)
        "l": 0xbe8449,  # sunlit flank & shoulder
        "h": 0xdda96c,  # golden spine highlight
        "c": 0xe8d5a8,  # warm cream chest ruff
        "C": 0xf7eed3,  # bright cream cheek/throat
        "e": 0x1a1514,  # expressive dark eye at (2, 14)
        "k": 0x261a14,  # snout tip & hooves
        "r": 0x4b692b,  # sprouting reed-stalk shadow
        "R": 0x769940,  # sunlit reed blade
        "t": 0xc7bc6f,  # warm seed-plume tip!
        "s": (0x241910, 80),
        "S": (0x241910, 140),
    }

    # Lean, unmistakable 4-legged quadruped silhouette (snout left, reed-mane on arched back, 4 hooves!)
    grazer = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        ".......t........",
        "......rR..t.....",
        ".....rR.r.rR....",
        "....oRrRrrRro...",
        "...olhhhhllhbo..",
        "..obllbbbbbbboo.",
        ".keCbbbbbbbbbbo.",
        "kkCCbbbbbbdbbbko",
        "..oCCbdddddbbo.o",
        "...ob.b..b.bo...",
        "...ob.d..d.bo...",
        "...ok.k..k.ko...",
        "..ssSssssssSss..",
        "................",
        "................",
        "................",
    ]
    assert grazer[14][2] == "e", "Reedback grazer eye must stay at (2, 14)!"
    cv.stamp_ascii(0, 0, grazer, cmap)
    return cv


# ============================================================================
# 7. reedfrog.png (16x24, 1 frame)
#    Exact FlatBlinkAtlas 2x2 eyes at (4..5, 12..13) & (10..11, 12..13)!
#    Vibrant marsh leaf-green frog with golden-amber eyes, cream throat sac,
#    sculpted webbed hind legs & soft marsh shadow.
# ============================================================================

def build_reedfrog() -> Canvas:
    cv = Canvas(16, 24)
    cmap = {
        "o": 0x182b18,  # deep marsh-green sel-out (softer than flat black!)
        "d": 0x2c4d24,  # cool emerald-olive shadow
        "g": 0x4b7832,  # vibrant reed-green body (matches lid 0x527035!)
        "l": 0x72a343,  # sunlit dorsal frog back
        "h": 0x9ec95b,  # bright crown highlight
        "c": 0xc9d988,  # pale yellow-green belly
        "C": 0xedeeb8,  # cream throat sac highlight
        "y": 0xdba93b,  # golden frog iris
        "Y": 0xfcf09c,  # eye specular highlight
        "e": 0x161b17,  # glossy dark frog pupil
        "s": (0x122214, 90),  # ground contact shadow
    }

    frog = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "...ooo....ooo...",
        "..oYyoohoooyYo..",
        "..oyegllllgeyo..",
        ".odgllhhhhllgdo.",
        ".oglddddddddlgo.",
        ".ogddCccccCddgo.",
        ".odgdccccccdgdo.",
        ".odoodccccdoodo.",
        "..ogoo....oogo..",
        ".olgo......oglo.",
        "..oo.ssssss.oo..",
        "................",
        "................",
    ]
    # Verify 2x2 eye boxes at x=4..5 and x=10..11, py=12..13
    assert frog[12][4] == "y" and frog[13][4] == "e" and frog[12][11] == "y" and frog[13][11] == "e"
    cv.stamp_ascii(0, 0, frog, cmap)
    return cv


# ============================================================================
# 8. bandfrog.png (16x24, 1 frame)
#    Exact FlatBlinkAtlas diagonal 2x2 eyes at (9..10, 12..13) & (12..13, 13..14)!
#    Sleek dark slate-teal poison frog with striking vermilion-coral warning
#    bands, golden-cream eyes & coral-tipped webbed toes.
# ============================================================================

def build_bandfrog() -> Canvas:
    cv = Canvas(16, 24)
    cmap = {
        "o": 0x12191a,  # cool obsidian-slate outline
        "d": 0x202b2c,  # dark slate body (matches lid 0x252a29!)
        "m": 0x334547,  # cool teal-slate midtone
        "h": 0x526b6e,  # glossy damp skin highlight
        "r": 0xb83521,  # deep vermilion warning band
        "R": 0xe65532,  # bright coral-red dorsal band
        "k": 0xff8a54,  # sunlit coral specular
        "y": 0xd9b355,  # golden iris
        "Y": 0xfcf2b3,  # eye catchlight
        "e": 0x121718,  # dark pupil
        "s": (0x0f1718, 95),  # ground shadow
    }

    bfrog = [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        ".........ooo....",
        ".....ooooYyo....",
        "...ooRRddyeoYyo.",
        ".ooRkkRddmmmyeo.",
        ".orRRdmRRddmmdo.",
        ".odrrdmRkdmmddo.",
        ".odddmmrrddmdo..",
        "..odoodddoodo...",
        "..omdo....omdo..",
        ".oRdo......oRdo.",
        "..oo.ssssss.oo..",
        "................",
        "................",
    ]
    assert bfrog[12][9] == "Y" and bfrog[13][10] == "e" and bfrog[13][12] == "Y" and bfrog[14][13] == "e"
    cv.stamp_ascii(0, 0, bfrog, cmap)
    return cv


# ============================================================================
# 9. greatdew.png (16x24, 1 frame)
#    Gracefully arching mossy Greatdew stalk with basal fern fronds and
#    3 luminous, glass-shaded translucent dew-globules!
# ============================================================================

def build_greatdew() -> Canvas:
    cv = Canvas(16, 24)
    cmap = {
        "o": 0x1e3018,  # deep stem outline
        "d": 0x334f21,  # shaded stem & fern
        "g": 0x52782e,  # lush moss stem mid
        "l": 0x7da342,  # sunlit arching stalk
        "h": 0xa8c95e,  # bright tip highlight
        # Glassy luminous dew-globules
        "a": (0x2b6e5b, 225),  # dark emerald droplet meniscus
        "b": (0x5ab89b, 215),  # mid translucent seafoam body
        "c": (0x99ebd0, 235),  # bright backlit bottom refraction
        "w": (0xebfff9, 255),  # crisp white top-left specular sparkle
        "t": (0x5e8a3b, 180),  # fine suspending tendril
        "s": (0x162412, 85),   # soft root ground shadow
    }

    dew = [
        "................",
        "................",
        "................",
        "......oooo......",
        "....oolhlgdo....",
        "...olhgooodgo...",
        "..olgo..t..ogo..",
        "..ogo..awa..gd..",
        "..ogd..aba..gt..",
        "..ogd..bca.awa..",
        "..ogd...a..aba..",
        "...ogd.....bca..",
        "...ogd......a...",
        "...ogd......t...",
        "...ogd.....awa..",
        "....ogd....aba..",
        ".oo.ogd.oo.bca..",
        "olgo.gdoglo.a...",
        ".olgdgdglo......",
        "..odggddo.......",
        "...odddo........",
        "..sssssss.......",
        "................",
        "................",
    ]
    cv.stamp_ascii(0, 0, dew, cmap)
    return cv


# ============================================================================
# 10. sinkhole-lip.png (32x24 = 2 seamless frames of 16x24)
#     Mossy limestone sinkhole rim: lush overhanging moss cap, fractured pale
#     limestone strata, shaded undercut overhang & abyssal sinkhole drop-off!
# ============================================================================

def build_sinkhole_lip() -> Canvas:
    cv = Canvas(32, 24)
    cmap = {
        "T": 0x7aa84d,  # sunlit moss crest
        "H": 0x5c8a3b,  # mid moss cap
        "G": 0x426b2d,  # shaded moss overhang
        "D": 0x2b4a20,  # deep moss tuft underside
        "a": 0x242622,  # crisp under-moss AO
        "0": 0x3b3d37,  # deep fractured limestone shadow
        "1": 0x58594f,  # shadowed limestone bed
        "2": 0x737365,  # mid weathered limestone
        "3": 0x91907e,  # sunlit limestone ledge
        "4": 0xaea993,  # crisp pale rim highlight
        "c": 0x1a1c1a,  # undercut chasm recess
        "v": 0x111312,  # deep sinkhole drop
    }

    lip_a = [
        "HHTGGHTHGGHHTGGH",
        "GGHGHGGGHGHGGHGG",
        "GDDgGDDGGDDgGDDG",
        "aDaaDGGaaDaaDGGa",
        "1aa01aa11aa01aa1",
        "3432033432203432",
        "2321022321102321",
        "1110011100001110",
        "0000122234320000",
        "2321112223211232",
        "1210001112100121",
        "0000110000001000",
        "2232211223221122",
        "1121100112110011",
        "0010000001000000",
        "1100111000011100",
        "0000000000000000",
        "aaaa0aaaaaa0aaaa",
        "cccccccccccccccc",
        "cccccccccccccccc",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
    ]
    lip_b = [
        "TGGHHTGGHTHGGHHT",
        "HGGHGGGHGHGGHGHG",
        "DDgGDDGGDDgGDDgG",
        "aaDaaDGGaaDaaDGa",
        "11aa01aa11aa01aa",
        "2203432203343220",
        "1102321102232110",
        "0001110001110000",
        "2343200000001222",
        "2232112322321122",
        "1121001211210011",
        "0000100000001100",
        "2322112222322112",
        "1211001111211001",
        "0100000000100000",
        "0001110011001110",
        "0000000000000000",
        "aa0aaaaaa0aaaaaa",
        "cccccccccccccccc",
        "cccccccccccccccc",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
        "vvvvvvvvvvvvvvvv",
    ]
    # Add 'g' alias
    cmap["g"] = 0x355926
    cv.stamp_ascii(0, 0, lip_a, cmap)
    cv.stamp_ascii(16, 0, lip_b, cmap)
    return cv


# ============================================================================
# Comparison Sheet Compositors (Before vs. After at 6x Nearest Zoom!)
# ============================================================================

def make_strip_comparison(orig: Canvas, new: Canvas, bg_hex: int, scale: int = 6) -> Canvas:
    """Stack Original (top) vs. New Iteration (bottom) on a clean neutral backdrop."""
    pad = 4
    w = max(orig.w, new.w) + pad * 2
    h = orig.h + new.h + pad * 3 + 1
    out = Canvas(w, h)
    out.fill(0, 0, w, h, bg_hex)
    # Subtle divider line between Original (top) and Iteration (bottom)
    out.fill(pad, pad + orig.h + pad // 2, w - pad * 2, 1, 0x3b424d)
    out.blit(orig, pad, pad, blend=True)
    out.blit(new, pad, pad * 2 + orig.h + 1, blend=True)
    return out.scale_nearest(scale)


def make_grid_comparison(pairs, scale: int = 6) -> Canvas:
    """Compose a neat Before (top) vs. After (bottom) comparison board for compact sprites."""
    # Each entry: (name, orig_canvas, new_canvas, bg_hex)
    pad = 4
    cell_w = max(max(o.w, n.w) for _, o, n, _ in pairs) + pad * 2
    cell_h = max(o.h + n.h for _, o, n, _ in pairs) + pad * 3 + 1
    cols = 4
    rows = (len(pairs) + cols - 1) // cols
    gap = 3
    board = Canvas(cols * cell_w + (cols + 1) * gap, rows * cell_h + (rows + 1) * gap)
    board.fill(0, 0, board.w, board.h, 0x16191f)
    for idx, (_, orig, new, bg_hex) in enumerate(pairs):
        cx = gap + (idx % cols) * (cell_w + gap)
        cy = gap + (idx // cols) * (cell_h + gap)
        board.fill(cx, cy, cell_w, cell_h, bg_hex)
        # Subtle divider between Before (top) and After (bottom)
        div_y = cy + pad + orig.h + pad // 2
        board.fill(cx + 2, div_y, cell_w - 4, 1, 0x2b303a)
        ox = cx + (cell_w - orig.w) // 2
        board.blit(orig, ox, cy + pad, blend=True)
        nx = cx + (cell_w - new.w) // 2
        board.blit(new, nx, cy + pad * 2 + orig.h + 1, blend=True)
    return board.scale_nearest(scale)


def main():
    DROP_DIR.mkdir(parents=True, exist_ok=True)
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    specs = [
        ("grove-steps.png",          ROOT / "Assets/Resources/Sprites/Live16x24/grove-steps.png",          build_grove_steps(),          0x242e27),
        ("scorpion_sand.png",        ROOT / "Assets/Resources/Sprites/Environment/scorpion_sand.png",      build_scorpion_sand(),        0xb8864f),
        ("cathedral-frost-vent.png", ROOT / "Assets/Resources/Sprites/Live16x24/cathedral-frost-vent.png", build_cathedral_frost_vent(), 0x2f3b4a),
        ("mirror-mucilage.png",      ROOT / "Assets/Resources/Sprites/Live16x24/mirror-mucilage.png",      build_mirror_mucilage(),      0x344a2a),
        ("conjured-flowers.png",     ROOT / "Assets/Resources/Sprites/Live16x24/conjured-flowers.png",     build_conjured_flowers(),     0x4b7429),
        ("reedback-grazer.png",      ROOT / "Assets/Resources/Sprites/Live16x24/reedback-grazer.png",      build_reedback_grazer(),      0x4b7429),
        ("reedfrog.png",             ROOT / "Assets/Resources/Sprites/Live16x24/reedfrog.png",             build_reedfrog(),             0x455a30),
        ("bandfrog.png",             ROOT / "Assets/Resources/Sprites/Live16x24/bandfrog.png",             build_bandfrog(),             0x36472c),
        ("greatdew.png",             ROOT / "Assets/Resources/Sprites/Live16x24/greatdew.png",             build_greatdew(),             0x3c522c),
        ("sinkhole-lip.png",         ROOT / "Assets/Resources/Sprites/Live16x24/sinkhole-lip.png",         build_sinkhole_lip(),         0x262925),
    ]

    compact_pairs = []
    for fname, orig_path, new_cv, bg_hex in specs:
        orig_cv = read_png_canvas(orig_path)
        assert (orig_cv.w, orig_cv.h) == (new_cv.w, new_cv.h), (
            f"Size mismatch for {fname}: orig={orig_cv.w}x{orig_cv.h} vs new={new_cv.w}x{new_cv.h}"
        )
        out_path = DROP_DIR / fname
        new_cv.save(out_path)
        print(f"Created non-destructive iteration: {out_path.relative_to(ROOT)} ({new_cv.w}x{new_cv.h})")

        if new_cv.w >= 80:
            comp = make_strip_comparison(orig_cv, new_cv, bg_hex, scale=5)
            comp.save(OUT_DIR / f"{Path(fname).stem}-compare-5x.png")
        else:
            compact_pairs.append((fname, orig_cv, new_cv, bg_hex))

    # Combined Before (top) vs. After (bottom) comparison grid for all compact sprites (6x zoom)
    grid = make_grid_comparison(compact_pairs, scale=6)
    grid.save(OUT_DIR / "before-after-comparison-6x.png")
    print(f"Built before-after-comparison-6x.png ({grid.w}x{grid.h})")
    print("Done! Originals under Assets/Resources/Sprites/ were NOT modified.")


if __name__ == "__main__":
    main()
