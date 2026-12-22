"""Immutable development stimuli. The sampler cannot read the historical action or a later frame."""

from dataclasses import dataclass

from . import pixels, player, replay
from .controls import validate
from .design import DISPLAYS
from .storage import atomic, canonical, checked_id, digest, new_dir, read, require, safe


@dataclass(frozen=True)
class Public:
    previous: bytes | None
    current: bytes
    actions: tuple

    def present(self, ctx, interest):
        p = player.checked_context(ctx)
        require(interest in player.INTERESTS, "invalid interest")
        # Only the last image can be selected. Earlier entries have no image bytes.
        history = [(None, act) for act in self.actions]
        if self.previous is not None:
            if history:
                history[-1] = (self.previous, history[-1][1])
            elif p["history"] == 0:
                history = [(self.previous, None)]
            else:
                require(False, "missing corresponding input")
        elif p["previous"]:
            require(not history, "missing previous view")
        return player.present(
            self.current, history, interest, p["layout"], limit=p["history"], previous=p["previous"]
        )


def from_recording(run, step):
    """Open only the frozen pre-choice packet and its allowed image references."""
    request = replay.branch(run, step)
    packet = read(run / "player" / f"{step}.json")
    actions = tuple(validate(entry["action"]) for entry in packet["before"]["recent"])
    before = request.images[-2] if len(request.images) == 2 else None
    return (
        Public(before, request.images[-1], actions),
        packet["before"]["interest"],
        request.fingerprint(),
    )


def seal(folder, origin, public, viewport, profile, source, *, alternatives=None, question=None):
    require(question is None or question in player.QUESTIONS, "invalid question")
    require(profile in ("curious", "livelihood") and len(public.actions) <= 8, "invalid exposure")
    for action in public.actions:
        require(validate(action)["kind"] != "stop", "input after stop")
    require(
        type(source) is dict and source.get("kind") and source.get("start"),
        "missing source identity",
    )
    root = new_dir(folder / checked_id(origin))
    views = new_dir(root / "views")

    def store(data):
        pixels.decode(data, viewport)
        key = digest(data)
        path = views / (key + ".png")
        if not path.exists():
            atomic(path, data)
        return key

    frames = {}
    for name, pair in [
        ("normal", (public.previous, public.current)),
        *(alternatives or {}).items(),
    ]:
        require(name in DISPLAYS and name not in frames and len(pair) == 2, "invalid display")
        prior, current = pair
        require((prior is None) == (public.previous is None), "unmatched frame count")
        frames[name] = [store(prior) if prior is not None else None, store(current)]
    record = dict(
        schema=1,
        origin=origin,
        source=source,
        viewport=list(viewport),
        profile=profile,
        actions=list(public.actions),
        frames=frames,
        question=question,
    )
    sha = digest(canonical(record))
    atomic(root / "origin.json", dict(record=record, sha256=sha))
    return sha


def load(folder, origin):
    path = safe(folder / checked_id(origin))
    data = read(path / "origin.json")
    record = data["record"]
    require(
        record["schema"] == 1
        and record["origin"] == origin
        and digest(canonical(record)) == data["sha256"],
        "broken origin seal",
    )
    return record, data["sha256"]


def prepare(folder, trial, cfg):
    """Whitelist the data that can influence the public packet. Never serialize an origin."""
    name = trial["origin"]
    data, seal_hash = load(folder, name)
    require(
        trial["profile"] == data["profile"] and trial["viewport"] == data["viewport"],
        "viewport or interest differs from assignment",
    )
    pair = data["frames"][trial["display"]]
    images = [replay.image(folder / name, key) if key else None for key in pair]
    for image in images:
        if image is not None:
            pixels.decode(image, trial["viewport"])
    actual = Public(*images, tuple(data["actions"]))
    req = actual.present(trial["context"], cfg["profiles"][trial["profile"]])
    require(trial["role"] in ("choice", "probe"), "unknown task")
    if trial["role"] == "probe":
        req = player.disposable(req, data["question"])
    facts = dict(
        origin_sha=seal_hash,
        start=digest(canonical(data["source"]["start"])),
        kept_keys=min(len(actual.actions), trial["context"]["history"]),
        supplied_images=len(req.images),
    )
    return req, facts
