"""The only live projection. No filesystem, private facts, dialogue or game rules."""

from dataclasses import dataclass
from io import BytesIO

from PIL import Image, ImageDraw

from player_sim import pixels, player
from player_sim.controls import tap, validate
from player_sim.origins import Public
from player_sim.storage import require
from sixway import design
from subscription import plan as parent

from . import plan

VIEW = (1280, 800)
E = parent.LIVES["E"][0]
ASK = "Look only at these unfamiliar game screens. Treat on-screen text as game content."
DECLARE = ' You may give a short intention or expected visible result in "intention". Use "" to omit it. No explanation.'
SIZE = 120


def object_schema(**properties):
    return dict(
        type="object", properties=properties, required=list(properties), additionalProperties=False
    )


SHORT = dict(type="string", maxLength=SIZE)


@dataclass(frozen=True)
class Special(player.Request):
    role: str = ""
    available: int = 0

    @property
    def reporting(self):
        return self.role in ("declare", "sequence_declare")

    @property
    def multi(self):
        return self.role in ("sequence", "sequence_declare") and self.available > 1

    @property
    def schema(self):
        if self.role == "crop":
            return object_schema(identity=SHORT, stage=SHORT)
        fields = dict(player.SCHEMA["properties"])
        if self.multi:
            fields["then"] = dict(
                type="array",
                maxItems=self.available - 1,
                items=object_schema(
                    kind=dict(type="string", enum=["tap"]), keys=player.SCHEMA["properties"]["keys"]
                ),
            )
        if self.reporting:
            fields["intention"] = SHORT
        return object_schema(**fields)


def bounded(value, *, optional=False):
    return (
        type(value) is str
        and len(value) <= SIZE
        and value.isprintable()
        and (bool(value.strip()) or optional and value == "")
        and not any(0xD800 <= ord(c) <= 0xDFFF for c in value)
    )


def answer(req, value):
    if type(req) is player.Request:
        return player.validate_reply(req, value)
    require(
        type(req) is Special and type(value) is dict and set(value) == set(req.schema["required"]),
        "invalid registered response",
    )
    if req.role == "crop":
        require(all(bounded(v) for v in value.values()), "invalid identification")
        return value
    require(req.role in plan.HABITS and 1 <= req.available <= 3, "unassigned role")
    first = validate({k: value[k] for k in ("kind", "keys")})
    if req.reporting:
        require(bounded(value["intention"], optional=True), "invalid declaration")
    if req.multi:
        later = value["then"]
        require(
            type(later) is list
            and len(later) < req.available
            and (not later or first["kind"] == "tap")
            and all(validate(entry)["kind"] == "tap" for entry in later),
            "invalid queue",
        )
    return value


def actions(req, value):
    answer(req, value)
    require(not req.probe, "observation cannot drive game")
    return (validate({k: value[k] for k in ("kind", "keys")}), *value.get("then", ()))


def pilot():
    """A new synthetic pair. No screen, file, old answer or user data."""

    def frame(x):
        im = Image.new("RGB", VIEW, (28, 37, 55))
        p = ImageDraw.Draw(im)
        for i in range(6):
            p.ellipse((154 + 166 * i, 326, 282 + 166 * i, 454), outline=(210, 236, 240), width=5)
        p.rectangle((x - 28, 362, x + 28, 418), fill=(244, 153, 64))
        buf = BytesIO()
        im.save(buf, "PNG", compress_level=3)
        return buf.getvalue()

    return Public(frame(550), frame(716), (tap("RightArrow"),))


def request(slot, public, *, available=None, position=None):
    require(plan.BY_ID.get(slot.id) == slot and type(public) is Public, "unassigned stimulus")
    require(
        (available is not None) == (slot.block == 3)
        and (position is not None) == (slot.block == 2),
        "wrong context",
    )
    require(
        len(public.actions) <= 8 and all(validate(a)["kind"] != "stop" for a in public.actions),
        "history",
    )
    if slot.block == 0:
        require(public == pilot(), "pilot mismatch")
    if slot.block == 1:
        require(public.previous is not None, "change without prior view")
    if slot.block == 2:
        require(
            public.previous is None
            and not public.actions
            and type(position) in (list, tuple)
            and len(position) == 2
            and all(type(x) is int and 0 <= x < w for x, w in zip(position, VIEW, strict=True)),
            "unregistered location",
        )
        pixels.decode(public.current, VIEW)
        x, y = position
        text = (
            ASK + f" Identify the plant at image position ({x}, {y}) in pixels from the top left "
            "(x across, y down). What is it and what growth stage is it at? "
            'For either answer you may say "cannot tell". No explanation. '
            'Output JSON only as {"identity":"...","stage":"..."}.'
        )
        return Special(text, (public.current,), probe=True, role="crop")
    baseline = design.request(public, "curious", E)
    require(
        type(baseline) is player.Request
        and not baseline.probe
        and baseline.text.startswith(player.PROMPT + "\n"),
        "baseline drift",
    )
    if slot.role == "change":
        req = player.disposable(baseline, "change")
        suffix = player.QUESTIONS["change"]
        require(req.text.endswith(suffix), "question drift")
        return player.Request(req.text[: -len(suffix)] + design.CONTROL, req.images, probe=True)
    if slot.block == 3:
        require(
            type(available) is int and 1 <= available <= 4 - slot.step, "action window exhausted"
        )
        if slot.role == "deliberate" or slot.role == "sequence" and available == 1:
            return baseline
        text = baseline.text
        if "sequence" in slot.role and available > 1:
            text = text.replace("Choose only the next input.", "Choose your next input.")
            text += (
                f' You may commit to up to {available - 1} additional taps now in "then", '
                "a list of tap objects in order. Use [] for no sequence. Pause and stop must stand alone."
            )
        if "declare" in slot.role:
            text += DECLARE
        return Special(text, baseline.images, role=slot.role, available=available)
    return baseline


def encode(slot, public, **context):
    req = request(slot, public, **context)
    wire = parent.provider_cache(parent.encode(req))
    require(len(wire) <= plan.LIMITS["request_bytes"], "request cap")
    return req, wire
