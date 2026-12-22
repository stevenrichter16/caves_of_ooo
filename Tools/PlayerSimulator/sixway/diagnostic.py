"""One labeled static-only comparison. All pixels originate in the same fresh Unity life."""

import io
import time

from player_sim import displays, origins, pixels
from player_sim.controls import tap
from player_sim.storage import (
    atomic,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    safe,
)
from . import build_evidence, launcher
from .design import PLAN
from .space import LIFE

VIEW = launcher.VIEW
PANEL = (944, 0, 1280, 800)
WORLD = (0, 40, 940, 640)
STABLE = (
    "seed",
    "game",
    "character",
    "tick",
    "x",
    "y",
    "zone",
    "inventory",
    "pools",
    "hp",
    "drams",
)
PAUSE = {"kind": "pause", "keys": []}


def variants(pre, previous, current):
    """Strict motion check. Reconstruct an earlier static control from native pixels."""
    motion = displays.difference(previous, current)
    if (
        not motion["changed"]
        or motion["changed"] != displays.difference(previous, current, WORLD)["changed"]
    ):
        return None
    area = displays.difference(pre, current, PANEL)["changed"]
    if not area:
        return None
    # Reversible, diagnostic-only composition. Never export partial views or send
    # diagnostics to a live player. Keep the exact raw basis for both regions.
    prior = displays.raster(pre)
    onset = displays.raster(current)
    onset.paste(prior.crop(PANEL), PANEL)
    out = io.BytesIO()
    onset.save(out, "PNG", compress_level=3)
    first = out.getvalue()
    require(
        displays.difference(first, current)["changed"] == area
        and displays.difference(first, pre, PANEL)["changed"] == 0,
        "diagnostic spill",
    )
    result = dict(
        panel=list(PANEL),
        motion=list(WORLD),
        cue_pixels=area,
        movement=motion["changed"],
        motion_bounds=list(motion["bounds"]),
    )
    return (first, current, previous), result


def basis(run):
    launch, receipts, batches = build_evidence.driver(run)
    require(len(batches) == 12, "incomplete diagnostic series")
    seq = [(r[0]["kind"], r[0]["keys"]) for r in batches]
    require(
        seq
        == [("capture", []), ("tap", ["Enter"]), ("tap", ["C"])]
        + [("pause", [])] * 8
        + [("quit", [])],
        "wrong probe inputs",
    )
    folder = run / "investigator" / checked_id(launch["info"]["launch"])
    event = read(folder / "input.3")
    before = safe(folder / "before.3.png").read_bytes()
    require(digest(before) == event["before"]["sha256"], "wrong pre-key pixels")
    if event["before"]["ui"] != "Normal" or receipts[3]["ui"] != "AwaitingTalkDirection":
        return launch, None, "unexpected mode at first interaction"
    for n in range(3, 12):
        if any(receipts[n][k] != receipts[2][k] for k in STABLE):
            return launch, None, "state changed"
        if receipts[n]["ui"] != receipts[3]["ui"] or receipts[n]["visual"]["guide"]:
            return launch, None, "earlier cue or panel changed"
    if event["before"]["guide"]:
        return launch, None, "opening reminder still present"
    pre = pixels.normalize(before, VIEW)
    for n in range(4, 12):
        prior, current = batches[n - 2][2], batches[n - 1][2]
        candidate = variants(pre, prior, current)
        if candidate:
            frames, details = candidate
            details.update(current=n, motion_previous=n - 1, before=3)
            keys = ([tap("Enter"), tap("C")] + [PAUSE] * (n - 3))[-8:]
            return launch, (frames, current, details, keys), None
    return launch, None, "no motion-only native exposure"


def capture(store, space):
    build_evidence.check(store, "isolation")
    space.phase("diagnostic", builds=1, evidence=LIFE)
    build_evidence.open_unit(store, "diagnostic")
    _, apps = launcher.create(store, space, "diagnostic", 1)
    run = launcher.mac.new_run(store.home, "diagnostic")
    until = time.monotonic() + 180
    with launcher.game(space, apps[0], run, until=until) as (bridge, _):
        bridge.send(tap("Enter"))
        time.sleep(12)  # measurement only, let the unrelated opening reminder expire
        bridge.send(tap("C"))
        for _ in range(8):
            bridge.send(PAUSE)
    launch, candidate, error = basis(run)
    summary = dict(
        error=error,
        launch=launch["info"]["launch"],
        seals={},
        changes=None,
        journal=file_hash(run / "decisions.jsonl"),
        receipts=file_hash(run / "investigator/receipts.jsonl"),
    )
    if candidate:
        frames, current, spec, actions = candidate
        for name, prior in zip(PLAN["controlled"], frames, strict=True):
            public = origins.Public(prior, current, tuple(actions))
            source = dict(
                kind="constructed diagnostic",
                start=spec,
                launch=summary["launch"],
                batch=spec["current"],
                basis=pixels.fingerprint(prior),
            )
            summary["seals"][name] = origins.seal(
                store.home / "cases", name, public, VIEW, "curious", source
            )
        summary["changes"] = spec
    atomic(run / "outcome.json", summary)
    build_evidence.close(store, space, "diagnostic", summary)
    print("diagnostic", summary["changes"], error)


def audit(store):
    run = store.home / "diagnostic"
    launch, candidate, error = basis(run)
    summary = read(run / "outcome.json")
    require(
        error == summary["error"]
        and launch["info"]["launch"] == summary["launch"]
        and file_hash(run / "decisions.jsonl") == summary["journal"]
        and file_hash(run / "investigator/receipts.jsonl") == summary["receipts"],
        "diagnostic mismatch",
    )
    if candidate:
        frames, current, spec, actions = candidate
        require(summary["changes"] == spec, "different diagnostic region")
        for name, prior in zip(PLAN["controlled"], frames, strict=True):
            packet, info = displays.supplied(store.home / "cases", name)
            require(
                origins.load(store.home / "cases", name)[1] == summary["seals"][name]
                and packet.actions == tuple(actions)
                and packet.current == current
                and pixels.decode(packet.previous) == pixels.decode(prior),
                "diagnostic changed",
            )
    return [launch], summary
