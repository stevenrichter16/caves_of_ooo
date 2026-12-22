"""RGB8 v1. The byte identity of a PNG and the pixels it represents are distinct."""

import io
import struct
import zlib

from PIL import Image

from .storage import Refused, digest, require

VERSION = "png-rgb8-v1"
MAX_BYTES = 6_000_000
SIGNATURE = b"\x89PNG\r\n\x1a\n"


def _check(data, viewport, delivered):
    require(len(data) <= MAX_BYTES and data.startswith(SIGNATURE), "invalid or oversize PNG")
    offset = 8
    size = None
    compressed = bytearray()
    ended = False
    while offset < len(data):
        require(offset + 12 <= len(data), "short PNG chunk")
        length, kind = struct.unpack_from(">I4s", data, offset)
        start, end = offset + 8, offset + 8 + length
        require(end + 4 <= len(data), "truncated PNG")
        require(
            zlib.crc32(data[offset + 4 : end]) == int.from_bytes(data[end : end + 4]), "PNG CRC"
        )
        offset = end + 4
        if size is None:
            require(kind == b"IHDR" and length == 13, "missing PNG header")
            w, h, depth, color, compression, filtering, interlace = struct.unpack_from(
                ">IIBBBBB", data, start
            )
            size = (w, h)
            require(0 < w <= 4096 and 0 < h <= 4096 and w * h <= 4_194_304, "unsafe PNG dimensions")
            require(viewport is None or size == tuple(viewport), "wrong viewport")
            require(
                depth == 8
                and (color == 2 or (not delivered and color == 6))
                and compression == filtering == interlace == 0,
                "unsupported PNG channels or encoding",
            )
        elif kind == b"IDAT":
            require(not ended, "discontinuous image data")
            compressed.extend(data[start:end])
        elif kind == b"IEND":
            require(not length and offset == len(data) and compressed, "PNG end or trailing bytes")
            break
        else:
            # Private raw screenshots may have ancillary chunks. No animation, even one frame.
            require(
                not delivered and kind[0] & 32 and kind not in (b"acTL", b"fcTL", b"fdAT"),
                "PNG animation, metadata or unexpected chunk",
            )
            ended = bool(compressed)
    else:
        raise Refused("missing PNG end")
    expected = h * (1 + w * (3 if color == 2 else 4))
    stream = zlib.decompressobj()
    require(
        len(stream.decompress(compressed, expected + 1)) == expected
        and stream.eof
        and not stream.unused_data
        and not stream.unconsumed_tail,
        "invalid PNG scanlines",
    )
    return size


def decode(data, viewport=None, *, delivered=True):
    """Decode row-major RGB. Ignore raw alpha without compositing or color correction."""
    try:
        size = _check(data, viewport, delivered)
        with Image.open(io.BytesIO(data), formats=["PNG"]) as im:
            require(
                im.size == size and im.n_frames == 1 and (not delivered or im.mode == "RGB"),
                "unexpected decoded PNG",
            )
            return size, im.convert("RGB").tobytes()
    except (OSError, ValueError, SyntaxError, zlib.error, struct.error) as e:
        raise Refused("invalid PNG") from e


def fingerprint(data):
    size, rgb = decode(data)
    return digest(VERSION.encode() + b"\0" + struct.pack(">II", *size) + rgb)


def verify(raw, view, viewport, *, version=VERSION):
    require(version == VERSION, "unknown image transformation")
    require(
        decode(raw, viewport, delivered=False) == decode(view, viewport),
        "RGB pixel mismatch",
    )


def normalize(png, viewport):
    """Only encode at capture. Never reconstruct a provider payload by re-encoding."""
    size, rgb = decode(png, viewport, delivered=False)
    output = io.BytesIO()
    Image.frombytes("RGB", size, rgb).save(output, "PNG", compress_level=3)
    return output.getvalue()
