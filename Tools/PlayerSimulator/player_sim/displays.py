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
    mask = Image.new("L", delta.size, 0)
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


def weather_pair(directory, batch, viewport, public, *, split_x, changed):
    """Match the previous rain phase to the native current exposure, never retouch pixels."""
    require(0 < split_x < viewport[0], "invalid HUD boundary")
    left, right = (read(directory / f"done.{n}") for n in (batch - 1, batch))
    state = ("game", "character", "seed", "zone", "tick", "x", "y", "inventory", "pools", "hp")
    require(
        all(left[k] == right[k] for k in state) and (left["ui"] != right["ui"]) is changed,
        "unmatched world state or prompt",
    )
    hud = (split_x, 0, viewport[0], viewport[1])
    world = (0, 0, split_x, viewport[1])
    native = (public.previous, public.current)
    samples = []
    for i, n in enumerate((batch - 1, batch)):
        frames = {}
        for code in "ABCDR":
            frames[code] = still(directory, n, viewport, code)
            image, s = frames[code]
            require(
                s["wet"]
                and s["drops"] == (code != "C")
                and s["phase"] >= 0
                and all(
                    s[k] == frames["A"][1][k]
                    for k in (
                        "tick",
                        "ui",
                        "pause",
                        "journal",
                        "guide",
                        "saving",
                        "effect",
                        "readyTurn",
                    )
                )
                and not difference(native[i], image, hud)["changed"],
                "changed panel state, weather, or sidebar",
            )
        require(
            not difference(native[i], frames["A"][0])["changed"]
            and not difference(native[i], frames["R"][0])["changed"],
            "nonrepeatable render",
        )
        samples.append(frames)
    start, end = samples
    phase = end["A"][1]["phase"]
    require(
        start["A"][1]["phase"] != phase
        and all(frames[k][1]["phase"] == phase for k in "BCD" for frames in samples),
        "missed phase target",
    )
    # The original current frame already has the target phase. Sharing it keeps the two
    # exposures identical even if a subsequent render has unrelated idle animation.
    arms = dict(
        fixed=(start["B"][0], public.current),
        hidden=(start["C"][0], end["C"][0]),
        ambient=(start["D"][0], end["D"][0]),
    )
    for frames in arms.values():
        require(not difference(*frames, box=world)["changed"], "movement outside the prompt")
        require(bool(difference(*frames, box=hud)["changed"]) == changed, "incorrect cue change")
    require(
        difference(native[0], arms["fixed"][0])["changed"] > 0
        and difference(arms["fixed"][0], arms["hidden"][0])["changed"] > 0,
        "empty rain treatment",
    )
    details = dict(
        original_phases=[start["A"][1]["phase"], phase],
        explicit_renders=dict(normal="AA", fixed="BA", hidden="CC", ambient="DD"),
        unused_fixed_current_drift=difference(public.current, end["B"][0])["changed"],
        ambient_equals_fixed=all(
            difference(a, b)["changed"] == 0
            for a, b in zip(arms["fixed"], arms["ambient"], strict=True)
        ),
        changed=changed,
        split_x=split_x,
        between={k: difference(*v)["changed"] for k, v in {"normal": native, **arms}.items()},
    )
    return arms, details
