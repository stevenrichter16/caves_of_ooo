"""Read-only evidence for the scripted timing and presentation controls."""

import json
from datetime import datetime
from pathlib import Path

from . import (
    build_review,
    checkpoints,
    design,
    instruments,
    investigator,
    origins,
    pilot,
    pixels,
    replay,
    settlement,
)
from .controls import tap, validate
from .diagnostic_controls import validate_schedule
from .staging import STATE
from .storage import (
    canonical,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
    tree_hash,
)

VIEW = instruments.VIEW


def exposure(run, batch):
    """Assemble just the keys before a choice and the last two presented views."""
    launch = next(safe(run / "investigator").glob("*/launch.json")).parent
    current = read(launch / f"done.{batch}")
    require(current["batch"] == batch and current["launch"] == launch.name, "wrong source batch")
    settlement.settled(current)
    actions = []
    prior = None
    with safe(run / "exposures.jsonl").open("rb") as stream:
        for n in range(2, batch + 1):
            event = json.loads(stream.readline())
            require(event["batch"] == n, "missing earlier control")
            if event["action"] is not None:
                actions.append(validate(event["action"]))
                prior = event["view"]
    with safe(run / "decisions.jsonl").open("rb") as stream:
        for line in stream:
            frame = json.loads(line)
            require(frame["batch"] <= batch, "source cutoff crossed")
            if frame["event"] == "driver_completed" and frame["batch"] == batch:
                break
        else:
            require(False, "missing pre-action view")
    require(
        frame["launch"] == launch.name
        and frame["frame"] == current["sha256"]
        and file_hash(launch / f"{batch}.png") == frame["frame"],
        "source frame mismatch",
    )
    public = origins.Public(
        replay.image(run, prior) if prior else None,
        replay.verified_view(run, frame, VIEW),
        tuple(actions[-8:]),
    )
    source = dict(
        kind="operator-staged",
        run=run.name,
        step=batch,
        batch=batch,
        launch=launch.name,
        start={k: current[k] for k in STATE},
        receipt=file_hash(launch / f"done.{batch}"),
    )
    return public, source


def timings(previous, event, after, exposure):
    """Report offsets from a Unity onset. Keep host durations in a different field."""
    schedule = validate_schedule(exposure["diagnostic"], "tap")
    origin = previous["visual"]
    onset = origin[schedule["anchor"] + "Since"]
    pre = event["before"]
    t = [
        origin["at"],
        pre["at"],
        event["queued"],
        event["down"],
        event["up"],
        after["visual"]["at"],
    ]
    host = [exposure["host_presentation"], exposure["host_reply"]]
    require(
        t == sorted(t) and host == sorted(host) and all(settlement.valid_time(x) for x in t + host),
        "invalid timing order",
    )
    anchored = 0 <= onset <= t[0] and onset == event["anchorAt"]
    labels = ("capture", "before", "queued", "down", "up", "result")
    return dict(
        run_batch=event["batch"],
        anchor=schedule["anchor"],
        target=schedule["age"],
        onset=onset if anchored else None,
        age=dict(zip(labels, [v - onset if anchored else None for v in t], strict=True)),
        host_response=host[1] - host[0],
        handler=None,
        guide=[origin["guide"], pre["guide"]],
        mode=[origin["ui"], pre["ui"]],
        journal=[origin["journal"], pre["journal"], after["visual"]["journal"]],
        result=after["ui"],
        dispatch_gap=t[3] - t[1],
    )


def renderings(directory, result):
    frames = {"A": result["visual"]}
    for code, sample in zip("BCDR", result["variants"], strict=True):
        raw = safe(directory / f"variant.{result['batch']}.{code}.png").read_bytes()
        require(digest(raw) == sample["sha256"] and sample["stable"], "corrupt alternative")
        pixels.decode(raw, VIEW, delivered=False)
        frames[code] = sample
    require(
        [s["at"] for s in frames.values()] == sorted(s["at"] for s in frames.values()),
        "render order differs",
    )
    stable = ("tick", "ui", "guide", "journal", "pause", "wet", "effect", "saving", "readyTurn")
    return dict(
        batch=result["batch"],
        stable=all(all(s[k] == frames["A"][k] for k in stable) for s in frames.values()),
        wet=frames["A"]["wet"],
        drops=[s["drops"] for s in frames.values()],
        phases=[s["phase"] for s in frames.values()],
        ambient=[s["ambient"] for s in frames.values()],
        replay_identical=frames["A"]["sha256"] == frames["R"]["sha256"],
    )


def journal(run, app):
    recordings = investigator.sources(run)
    launch = rows(run / "launches.jsonl")[0]
    require(launch["build"] == app, "different build")
    directory = safe(run / "investigator" / checked_id(launch["info"]["launch"]))
    events = rows(run / "decisions.jsonl")
    selected = {e["batch"]: e for e in events if e["event"] == "selected"}
    frames = {e["batch"]: e for e in events if e["event"] == "driver_completed"}
    require(len(frames) == len(recordings) == len(selected), "incomplete receipt journal")
    views = rows(run / "exposures.jsonl")
    require(len(views) == len(recordings) - 2, "operator count mismatch")
    for f in frames.values():
        replay.verified_view(run, f, VIEW)
    samples, bursts = [], []
    for n, e in enumerate(views, 2):
        item, done, prev = selected[n], recordings[n], recordings[n - 1]
        action = (
            validate(e["action"]) if e["action"] is not None else {"kind": "capture", "keys": []}
        )
        require(
            e["batch"] == n
            and action == dict(kind=item["kind"], keys=item["keys"])
            and e["view"] == frames[n - 1]["view"]
            and e["diagnostic"] == item.get("diagnostic")
            and e["host_presentation"] <= e["host_reply"]
            and datetime.fromisoformat(e["presented"])
            <= datetime.fromisoformat(e["utc"])
            <= datetime.fromisoformat(item["utc"]),
            "operator sequence differs",
        )
        if e["diagnostic"]:
            control = validate_schedule(e["diagnostic"], action["kind"])
            if control.get("variants"):
                bursts.append(renderings(directory, done))
            else:
                samples.append(timings(prev, read(directory / f"input.{n}"), done, e))
        else:
            require(not done.get("variants"), "unexpected intervention")
    return dict(timings=samples, bursts=bursts, delivery=settlement.counts(events)), recordings


def review_group(cfg, group):
    require(group in ("r01", "r02"), "unknown operator group")
    root = design.STUDY / group
    closed = read(root / "closed.json")
    assignment = read(root / "assignment.json")
    app = read(root / "build.json")
    spec = pilot.registered(cfg)["design"]
    lim = design.allocation(spec["plan"], group)
    require(
        closed["sessions"] == file_hash(root / "sessions.jsonl")
        and closed["assignment"] == file_hash(root / "assignment.json")
        and closed["build"] == digest(canonical(app))
        and assignment["plan"] == spec["sha256"]
        and assignment["id"] == group
        and Path(app["app"]).parent.parent == Path(assignment["build"])
        and assignment["viewport"] == VIEW
        and closed["calls"] <= lim.calls
        and closed["batches"] <= lim.decisions,
        "operator record differs",
    )
    build = build_review.inspect(app, cfg, {})
    sessions, raw = {}, {}
    for r in rows(root / "sessions.jsonl"):
        label = checked_id(r["run"])
        run = safe(root / label)
        require(
            label not in sessions
            and r["launches"] == file_hash(run / "launches.jsonl")
            and r["journal"] == file_hash(run / "decisions.jsonl")
            and r["receipts"] == file_hash(run / "investigator/receipts.jsonl")
            and r["exposures"] == file_hash(run / "exposures.jsonl"),
            "broken session seal",
        )
        sessions[label], raw[label] = journal(run, app)
        require(r["batches"] == len(raw[label]), "session length differs")
    require(sum(map(len, raw.values())) == closed["batches"], "total batches differ")
    return dict(sessions=sessions, build=build, closed=closed), raw


def review_timing(cfg):
    root = design.STUDY / "r01"
    report, raw = review_group(cfg, "r01")
    spec = read(instruments.TIMING)
    saved = read(root / "snapshot.json")
    require(
        spec == read(root / "assignment.json")["protocol"]
        and list(raw) == ["setup", *[f"time-{a:02d}" for a in spec["ages"]], "display"]
        and saved["sha256"] == tree_hash(root / "setup/snapshot")
        and saved["state"] == checkpoints.identity(raw["setup"][len(raw["setup"]) - 1]),
        "timing snapshot mismatch",
    )
    for run in list(raw)[1:]:
        require(
            rows(root / run / "launches.jsonl")[0]["resume"] == saved
            and checkpoints.identity(raw[run][2]) == saved["state"],
            "timing starts differ",
        )
        if run == "display":
            continue
        age = int(run[-2:])
        actions = rows(root / run / "exposures.jsonl")
        require(
            len(actions) == len(spec["repeat"])
            and checkpoints.identity(raw[run][len(raw[run]) - 1]) == saved["state"],
            "different timed end",
        )
        for item, e in zip(spec["repeat"], actions, strict=True):
            expected = dict(age=age, anchor=item["anchor"]) if "anchor" in item else None
            require(
                e["action"] == tap(item["key"]) and e["diagnostic"] == expected,
                "timing script changed",
            )
    return report
