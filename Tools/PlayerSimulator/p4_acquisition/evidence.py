"""Candidate-only corroboration. Never return alternate readings to a player."""

import itertools
import os
import re
import shutil
import subprocess
from functools import lru_cache
from io import BytesIO

from PIL import Image, ImageOps

from campaign2.cognition import memory as m
from player_sim.storage import Refused, digest, require

# Fixed original-detail 1280x800 UI only. Log entries start with two visible
# markers in a reserved gutter. Continuation rows have an empty gutter. Neither
# pixel proximity nor Tesseract's paragraph guess is evidence of a shared message.
LOG = (989, 1269)
GRID = 10
BULLET = (4, 8, 16, 16)
RECEIPT = "message-v1"


def normalize(value):
    """Only collapse horizontal ASCII spaces. Preserve case, keys and all punctuation."""
    return " ".join(part for part in value.split(" ") if part)


def _log_regions(frame):
    ink = frame.point(lambda value: 255 if value >= 110 else 0)
    current = []
    for top in range(298, 779, 20):
        gutter = ink.crop((959, top, LOG[0], top + 20))
        mark = gutter.getbbox()
        cell = ink.crop((LOG[0], top, LOG[1], top + 20))
        bounds = cell.getbbox()
        if mark or not bounds:
            if current and (mark == BULLET or (not mark and not bounds)):
                yield current
            current = []
        if not bounds or (mark != BULLET and (mark or not current)):
            continue
        if bounds[0] >= GRID or bounds[1] < 4 or bounds[3] > 19:
            current = []
            continue
        width = (bounds[2] + GRID - 1) // GRID
        # Use the real spaces in the raster independently of OCR. A dropped
        # word or a missed qualifier must not expose a suffix as a new message.
        occupied = [
            bool(cell.crop((i * GRID, 0, (i + 1) * GRID, 20)).getbbox())
            for i in range(width)
        ]
        current.append(((LOG[0], top + 3, LOG[0] + width * GRID, top + 21), occupied))
    # A partial message at the bottom edge cannot qualify.


def _labels(gray):
    """A visual pointer only. Recognize one entire name field, never a sentence.

    Require the displayed [x,y] bracket, comma and gap in the focus grid.
    No entity lookup. An unrecognized layout cannot supply an anchor.
    """
    ink = gray.point(lambda value: 255 if value >= 110 else 0)
    for y in (198, 238):

        def cell(i, y=y):
            x = 959 + GRID * i
            return ink.crop((x, y, x + GRID, y + 20))

        left = cell(0)
        if left.getbbox() != (2, 5, 8, 18) or left.crop((0, 6, 10, 16)).getbbox() != (
            2,
            0,
            4,
            10,
        ):
            continue
        for end in (4, 5, 6):
            right = cell(end)
            if (
                right.getbbox() != (2, 5, 8, 18)
                or right.crop((0, 6, 10, 16)).getbbox() != (6, 0, 8, 10)
                or cell(end + 1).getbbox()
            ):
                continue
            inside = [cell(i).getbbox() for i in range(1, end)]
            if (
                inside.count((2, 14, 6, 18)) != 1
                or not all(inside)
                or not any(v == (2, 14, 6, 18) for v in inside[1:-1])
            ):
                continue
            yield [((959 + GRID * (end + 2), y, 1270, y + 20), None)]


def _heading(frame):
    # A single framed heading, bounded above and below by the visible accent
    # stripe. No stitching of adjacent menu rows or free-standing text lines.
    for x in (18, 42):
        accent = [y for y in range(40, 677) if frame.getpixel((x, y)) == (247, 196, 85)]
        if len(accent) in (61, 62, 63, 64) and accent[-1] - accent[0] + 1 == len(
            accent
        ):
            box = (x + 12, accent[0] + 3, 940 - x - 12, accent[-1] - 2)
            if (
                frame.crop(box)
                .convert("L")
                .point(lambda v: 255 if v > 115 else 0)
                .getbbox()
            ):
                yield [(box, None)]


@lru_cache(maxsize=16)
def _read(png):
    binary = shutil.which("tesseract")
    require(binary and os.path.isabs(binary), "no local OCR")
    try:
        raw = subprocess.run(
            [binary, "stdin", "stdout", "--psm", "7", "-l", "eng"],
            input=png,
            stdout=subprocess.PIPE,
            stderr=subprocess.DEVNULL,
            check=True,
            env={"OMP_THREAD_LIMIT": "1", "LC_ALL": "C"},
            timeout=10,
        ).stdout
    except (OSError, subprocess.SubprocessError) as exc:
        raise Refused("text check unavailable") from exc
    rows = raw.decode("utf8").splitlines()
    return rows[0] if len(rows) == 1 else ""


def _match(frame, message, quote, kind, saved):
    expected = normalize(quote)
    rows = [frame.crop(box) for box, _ in message]
    if kind == "heading":
        # A full line can still lose "not" in recognition. Count visible word
        # gaps independently on this fixed heading font. Reject clipping,
        # stacked lines and rows with fewer/more words than the candidate.
        ink = rows[0].point(lambda v: 255 if v > 115 else 0)
        left, top, right, bottom = ink.getbbox()
        columns, lines = ink.getprojection()
        gaps = [
            len(list(group))
            for on, group in itertools.groupby(columns[left:right])
            if not on
        ]
        if (
            left == 0
            or right == ink.width
            or top == 0
            or bottom == ink.height
            or bottom - top > 32
            or not all(lines[top:bottom])
            or sum(g >= 6 for g in gaps) != expected.count(" ")
        ):
            return None
    if kind == "log":
        shape = " ".join(
            "".join("x" if bit else " " for bit in line) for _, line in message
        )
        # A genuine continuation could not have fit its next word on the
        # previous row. Refuse arbitrary newlines, even with a blank gutter.
        for (_, previous), (_, following) in itertools.pairwise(message):
            first_space = (
                following.index(False) if False in following else len(following)
            )
            if len(previous) + 1 + first_space <= (LOG[1] - LOG[0]) // GRID:
                return None
        if normalize(shape) != "".join(" " if c == " " else "x" for c in expected):
            return None
    if kind == "label":
        if not re.fullmatch("[A-Za-z]{3,20}", expected):
            return None
        ink = rows[0].point(lambda value: 255 if value >= 110 else 0)
        occupied = [
            i
            for i in range(ink.width // GRID + 1)
            if ink.crop((i * GRID, 0, (i + 1) * GRID, 20)).getbbox()
        ]
        if occupied != list(range(len(expected))):
            return None
        raster = ImageOps.invert(rows[0])
    else:
        raster = Image.new(
            "L", (sum(r.width + GRID for r in rows), rows[0].height), 255
        )
        offset = 0
        for row in rows:
            raster.paste(ImageOps.invert(row), (offset, 0))
            offset += row.width + GRID
    raster = ImageOps.expand(raster, border=10, fill=255)
    variants = [raster]
    if kind == "log" and len(rows) > 1:
        # A second fixed aspect for the tall pixel font. No case folding,
        # spelling repair, lexical substitution or confidence from fragments.
        variants.append(
            raster.resize(
                (raster.width, round(raster.height * 0.8)), Image.Resampling.BICUBIC
            )
        )
    for v in variants:
        data = BytesIO()
        v.save(data, "PNG")
        if saved is not None:
            if saved["raster"] != digest(data.getvalue()):
                continue
            result = saved["recognized"]
        else:
            result = _read(data.getvalue())
        if normalize(result) == expected:
            return {
                "method": kind,
                "boxes": [list(box) for box, _ in message],
                "size": list(v.size),
                "raster": digest(data.getvalue()),
                "recognized": result,
                "normalized": expected,
                "rule": RECEIPT,
            }
    return None


def verify(frame, quote, *, interpretation, _saved=None):
    rgb = Image.frombytes("RGB", m.VIEW, m.rgb(frame))
    gray = rgb.convert("L")
    for kind, groups in (("log", _log_regions(gray)), ("heading", _heading(rgb))):
        for region in groups:
            if match := _match(gray, region, quote, kind, _saved):
                return match
    if interpretation:
        for region in _labels(gray):
            if match := _match(gray, region, quote, "label", _saved):
                return match
    return None


def substantiate(edit, pair, *, saved=None):
    """Image hashes prove presentation only. No dictionary gate on interpretations."""
    if edit["op"] == "use":
        return None, None
    quote, source = edit["quote"], edit["source"]
    if source == "prior":
        # Keep the v2 bounded generic prior separate from perceived experience.
        proof = {"source": "prior", "quote": "", "index": -1}
        return proof, None if m.vocabulary(
            edit["proposition"]
        ) <= m.WORDS else "specific prior"
    frame = pair[int(source == "after")]
    proof = {"image": digest(frame), "source": source, "quote": quote, "index": -1}
    if not quote:
        return dict(proof, method="visual"), None
    if saved is None:
        match = verify(frame, quote, interpretation=edit["basis"] != "statement")
    else:
        # Only from the authenticated checkpoint. Replay never runs OCR, even
        # for a failed quotation. Recheck normalization and the cited regions.
        match = None
        if saved.get("match"):
            match = verify(
                frame,
                quote,
                interpretation=edit["basis"] != "statement",
                _saved=saved["match"],
            )
            require(match == saved["match"], "different quotation receipt")
    if match is None:
        return dict(
            proof, method="unverified", rule=RECEIPT, normalized=normalize(quote)
        ), "unconfirmed message"
    return dict(proof, method="message", match=match, index=match["boxes"][0][1]), None
