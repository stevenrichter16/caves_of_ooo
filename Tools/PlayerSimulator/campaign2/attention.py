"""Causal public-image transforms. Never consume future images or private receipts."""

from collections import deque
from io import BytesIO

from PIL import Image, ImageChops, ImageStat

from player_sim import pixels
from player_sim.controls import validate
from player_sim.origins import Public
from player_sim.storage import canonical, digest, require

from .contract import VIEW
from .plan import SEED

VERSION = "attention-1"
GRID = (8, 5)
TILE = 160
REGION = (384, 256)
SCALE = 4
DIRECTIONS = {"RightArrow": (1, 0), "LeftArrow": (-1, 0), "UpArrow": (0, -1), "DownArrow": (0, 1)}


def decode(data):
    return Image.frombytes("RGB", VIEW, pixels.decode(data, VIEW)[1])


def png(im):
    f = BytesIO()
    im.save(f, "PNG", compress_level=3)
    return f.getvalue()


def distance(a, b):
    return abs(a[0] - b[0]) + abs(a[1] - b[1])


def rectangle(cell):
    def edge(x, bound, size):
        return min(bound - size, max(0, x * TILE + TILE // 2 - size // 2))

    x, y = [edge(*args) for args in zip(cell, VIEW, REGION, strict=True)]
    return [x, y, x + REGION[0], y + REGION[1]]


def center_shift(history):
    shift = (0, 0)
    if history and history[-1]["keys"]:
        key = history[-1]["keys"][-1]
        shift = DIRECTIONS.get(key, shift)
    return shift


def masked(im, boxes):
    """Use a common full-size canvas and exactly two native rectangles."""
    result = im.resize(tuple(n // SCALE for n in VIEW), Image.Resampling.BOX).resize(
        VIEW, Image.Resampling.NEAREST
    )
    for box in boxes:
        result.paste(im.crop(box), box)
    return result


class Attention:
    def __init__(self, limited):
        require(type(limited) is bool, "attention policy")
        self.limited = limited
        self.presented = self.recent = None
        self.centers = []
        self.visits = deque(maxlen=8)
        self.cooldown = 0
        self.index = 0

    def view(self, raw, delivered):
        history = tuple(delivered[-8:])
        require(
            all(validate(a)["kind"] != "stop" for a in history)
            and (self.presented is None) == (len(history) == 0),
            "presentation order",
        )
        if self.limited:
            image = decode(raw)
            boxes, change = self.choose(image, history)
            data = png(masked(image, boxes))
        else:
            pixels.decode(raw, VIEW)
            data, boxes, change = raw, [], "off"
        public = Public(self.presented, data, history)
        self.index += 1
        self.presented = data
        return public, dict(
            version=VERSION,
            seed=SEED,
            boxes=boxes,
            shift=change,
            step=self.index,
            raw=digest(raw),
            presented=digest(data),
            previous=digest(public.previous) if public.previous else None,
        )

    def choose(self, image, history):
        # Low-resolution preview is the only new information used for region choice.
        preview = image.convert("L").resize((320, 200), Image.Resampling.BOX)
        delta = ImageChops.difference(preview, self.recent) if self.recent is not None else None
        dx, dy = center_shift(history)
        tiles = {}
        scores = {}
        changes = {}
        for y in range(GRID[1]):
            for x in range(GRID[0]):
                loc = (x, y)
                box = (40 * x, 40 * y, 40 * x + 40, 40 * y + 40)
                tile = preview.crop(box)
                key = digest(tile.tobytes())
                tiles[loc] = key
                familiarity = sum(t[loc] == key for t in self.visits)
                contrast = int(ImageStat.Stat(tile).stddev[0])
                changes[loc] = (
                    int(ImageStat.Stat(delta.crop(box)).mean[0]) if delta is not None else 0
                )
                proximity = abs(2 * x - (GRID[0] - 1 + dx)) + abs(2 * y - (GRID[1] - 1 + dy))
                score = 2 * contrast + 3 * min(80, changes[loc]) - 5 * proximity - 4 * familiarity
                scores[loc] = (score, digest(canonical([SEED, self.index, loc])))
        last_pause = history and history[-1]["kind"] == "pause"
        strongest = max(changes.values())
        interrupt = not self.cooldown and (last_pause or strongest >= 45)
        selected = []
        reason = "initial" if not self.centers else "bounded"
        for i in range(2):
            choices = [p for p in scores if all(distance(p, q) >= 2 for q in selected)]
            if self.centers:
                old = self.centers[i]
                if interrupt and i == 1:
                    reason = "pause" if last_pause else "change"
                else:
                    choices = [p for p in choices if distance(p, old) <= 1]
                    if not choices:
                        choices = [old]
            selected.append(max(choices, key=scores.get))
        self.cooldown = 3 if reason in ("pause", "change") else max(0, self.cooldown - 1)
        self.centers = selected
        self.visits.append(tiles)
        self.recent = preview
        return [rectangle(p) for p in selected], reason


def interruption(before, after):
    """Queue-1. Detect coherent changes, with a translation control for scrolling.

    Returns a measurement of public pixels only. It cannot cancel the first tap.
    """

    def small(data):
        return decode(data).convert("L").resize((320, 200), Image.Resampling.BOX)

    a, b = small(before), small(after)
    delta = ImageChops.difference(a, b)
    mask = delta.point(lambda x: 255 if x >= 24 else 0)
    pixels_changed = mask.histogram()[255]
    # Clustered glyphs, bars and overlay panels. Dispersed flicker usually fails.
    cells = mask.resize((40, 25), Image.Resampling.BOX)
    dense = sum(cells.histogram()[28:])
    raw = sum(i * n for i, n in enumerate(delta.histogram()))
    scroll = False
    if dense >= 3 and raw:
        for amount in (2, 3, 4, 5, 6, 8, 10, 12, 16):
            for x, y in (
                (amount, 0),
                (0, amount),
                (-amount, 0),
                (0, -amount),
                (amount, amount),
                (-amount, -amount),
                (amount, -amount),
                (-amount, amount),
            ):
                diff = ImageChops.difference(a, ImageChops.offset(b, x, y))
                if sum(i * n for i, n in enumerate(diff.histogram())) * 10 < 6 * raw:
                    scroll = True
                    break
            if scroll:
                break
    changed = pixels_changed >= 48 and dense >= 3 and not scroll
    return dict(
        version="queue-1", pixels=pixels_changed, dense=dense, translation=scroll, interrupt=changed
    )
