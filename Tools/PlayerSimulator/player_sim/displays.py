"""Isolated diagnostic stimuli. Never used by live player sessions."""

import io

from PIL import Image, ImageChops, ImageDraw, ImageFont

from . import origins, pixels, replay
from .storage import digest, file_hash, read, require, safe


def supplied(folder, name):
    record, _ = origins.load(folder, name)
    pair = record["frames"]["normal"]
    p = origins.Public(
        *(replay.image(folder / name, key) if key else None for key in pair),
        tuple(record["actions"]),
    )
    return p, record


def raster(data):
    size, rgb = pixels.decode(data)
    return Image.frombytes("RGB", size, rgb)


def difference(a, b, box=None):
    """Compare decoded channels, never compressed size or a perceptual threshold."""
    x, y = raster(a), raster(b)
    require(x.size == y.size, "different dimensions")
    if box is not None:
        require(
            len(box) == 4 and 0 <= box[0] < box[2] <= x.width and 0 <= box[1] < box[3] <= x.height,
            "invalid display bounds",
        )
        x, y = x.crop(box), y.crop(box)
    delta = ImageChops.difference(x, y)
    mask = delta.convert("L", (0, 0, 0, 0))
    for plane in delta.split():
        mask = ImageChops.lighter(mask, plane)
    return dict(changed=mask.width * mask.height - mask.histogram()[0], bounds=mask.getbbox())


def verify_cue(original, alternate, box):
    x = raster(original)
    change = difference(original, alternate)
    require(
        change["changed"] > 0
        and change["changed"] == difference(original, alternate, box)["changed"],
        "cue outside registered region or missing",
    )
    require(len(x.crop(box).getcolors(1) or []) == 1, "cue would cover existing content")
    return change


def mockup(original, box, *, copy=None, label=None, font=None, size=None, color=None):
    """One diagnostic rendering on previously blank space. Never change the source."""
    x = raster(original)
    left, top, right, bottom = box
    region = x.crop(box)
    require((copy is None) != (label is None), "ambiguous cue")
    spec = dict(kind="diagnostic mock-up", region=list(box), original=digest(original))
    if copy is not None:
        require(
            len(copy) == 4
            and 0 <= copy[0] < copy[2] <= x.width
            and 0 <= copy[1] < copy[3] <= x.height,
            "invalid source bounds",
        )
        source = x.crop(copy)
        require(source.size == region.size, "cue would resize")
        x.paste(source, (left, top))
        spec.update(copy=list(copy))
    else:
        require(type(label) is str and label and label.isprintable() and font, "missing label")
        face = ImageFont.truetype(str(font), size=size)
        painter = ImageDraw.Draw(x)
        rect = painter.textbbox((left, top), label, font=face, anchor="lt")
        require(
            rect[0] >= left and rect[1] >= top and rect[2] <= right and rect[3] <= bottom,
            "cue text exceeds blank area",
        )
        painter.text((left, top), label, font=face, fill=color, anchor="lt")
        spec.update(label=label, font_sha256=file_hash(font), size=size, color=list(color))
    out = io.BytesIO()
    x.save(out, "PNG", compress_level=3)
    rendered = out.getvalue()
    spec.update(alternate=digest(rendered), difference=verify_cue(original, rendered, box))
    return rendered, spec


def still(directory, batch, viewport, code):
    record = read(directory / f"done.{batch}")
    require(record["launch"] == directory.name and record["batch"] == batch, "different burst")
    require(code in ("A", "B", "C", "D", "R"), "invalid variant")
    if code == "A":
        sample = record["visual"]
        file = directory / f"{batch}.png"
    else:
        sample = record["variants"]["BCDR".index(code)]
        file = directory / f"variant.{batch}.{code}.png"
    raw = safe(file).read_bytes()
    require(sample["sha256"] == digest(raw) and sample["stable"], "missing or changed render")
    image = pixels.normalize(raw, viewport)
    pixels.verify(raw, image, viewport)
    return image, sample


def refresh(directory, batch, viewport):
    event = read(directory / f"input.{batch}")
    raw = safe(directory / f"before.{batch}.png").read_bytes()
    require(
        event["launch"] == directory.name
        and event["batch"] == batch
        and digest(raw) == event["before"]["sha256"]
        and event["before"]["stable"],
        "unconfirmed pre-dispatch exposure",
    )
    image = pixels.normalize(raw, viewport)
    pixels.verify(raw, image, viewport)
    return image
