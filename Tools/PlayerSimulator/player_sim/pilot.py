"""Pilot entry points. No offline operation can fall through to a live provider."""

import io
import tempfile
from collections import Counter
from contextlib import redirect_stdout
from pathlib import Path

from . import design, local, mac, origins, player, replay, resources, trials
from .controls import tap
from .storage import (
    ROOT,
    atomic,
    exclusive,
    git,
    new_dir,
    read,
    require,
    rows,
    safe,
)


def fixture(cfg):
    """Run a miniature shuffled trial twice, including duplicate, unmatched and absent members."""
    run = replay.FIXTURES / "r07"
    frames = replay.playback(run)
    view = replay.image(run, frames[0].before)
    previous = replay.image(run, frames[0].after)
    exposure = origins.Public(previous, view, (tap("Z"),))
    plan = read(design.PLAN)
    first = next(r for r in design.assignments(plan, "g01") if r["arm"] == "a")
    first.update(viewport=[320, 180], profile="curious")
    other = dict(first, id=first["id"][:-1] + "b", arm="b", context=player.context(history=1))
    # A single retained key makes 1 and 8 identical. A third condition actually changes the wire.
    third = dict(first, id=first["id"][:-1] + "c", arm="c", context=player.context(history=0))
    with tempfile.TemporaryDirectory() as d, redirect_stdout(io.StringIO()):
        root = Path(d).resolve()
        folder = new_dir(root / "origins")
        origins.seal(
            folder,
            first["origin"],
            exposure,
            [320, 180],
            "curious",
            dict(kind="synthetic", start={"tick": 0}),
        )
        result = []
        for name, order in (("x", [other, first, third]), ("y", [third, first, other])):
            registry = trials.freeze(folder, "g01", order, cfg, "synthetic", "scripted", {})
            dest = new_dir(root / name)
            with resources.allocate(
                cfg, name, resources.Allocation(3, 3, 0, 10, 16), root
            ) as window:
                trials.run(
                    dest,
                    folder,
                    cfg,
                    registry,
                    lambda options, timeout: player.Scripted([tap("X")]),
                    window,
                )
            facts = trials.verify(dest, folder, cfg, registry)
            labels = {k: v["action"] == tap("X") for k, v in facts.items()}
            result.append((labels, trials.compare(facts, "g01", "choice", labels)))
        require(result[0] == result[1] and window.calls == 2, "synthetic outcomes diverged")
        missing = trials.compare({first["id"]: facts[first["id"]]}, "g01", "choice", labels)
        facts[third["id"]]["start"] = "different"
        unmatched = trials.compare(facts, "g01", "choice", labels)
        require(
            missing["ac"]["missing"] == 1 and unmatched["ac"]["unmatched"] == 1,
            "unmatched cases leaked into paired estimate",
        )
        return dict(
            synthetic=True,
            model_calls=0,
            orders=2,
            unique_packets=2,
            complete=result[0][1]["ac"],
            duplicate=result[0][1]["ab"],
            absent=missing["ac"],
            different_start=unmatched["ac"],
        )


def clean():
    require(
        not git("status", "--porcelain", "--", "Tools/PlayerSimulator"), "commit simulator first"
    )
    return git("rev-parse", "HEAD")


def register(cfg):
    with exclusive():
        spec = design.expand(cfg, read(design.PLAN))
        proof = mac.require_isolated(cfg)
        ledger = resources.review(cfg, rows(ROOT / (resources.PILOT + "-capacity.jsonl")))
        require(ledger["attempts"] == ["c01"] and not ledger["calls"], "prior pilot exposure")
        record = dict(revision=clean(), isolation=proof["sha256"], design=spec)
        folder = new_dir(design.STUDY)
        new_dir(folder / "origins")
        atomic(folder / "plan.json", record)
        return dict(
            folder=str(folder),
            revision=record["revision"],
            isolation=record["isolation"],
            plan=spec["sha256"],
            maximum=spec["maximum"],
        )


def registered(cfg):
    frozen = read(design.STUDY / "plan.json")
    require(frozen["design"] == design.expand(cfg, read(design.PLAN)), "changed pilot design")
    return frozen


def approval(cfg):
    frozen = registered(cfg)
    proof = mac.require_isolated(cfg)
    require(frozen["isolation"] == proof["sha256"], "new launch proof")
    clean()
    return frozen["design"]


def registry(cfg, spec, group, provider):
    require(group in design.GROUPS, "unknown study")
    folder = safe(design.STUDY / "origins" / group)
    members = next(g["members"] for g in spec["groups"] if g["id"] == group)
    allowed = {t["origin"] for t in members}
    require(
        folder.is_dir() and {f.name for f in folder.iterdir()} <= allowed | {"excluded.json"},
        "unregistered material",
    )
    missing = read(folder / "excluded.json") if (folder / "excluded.json").exists() else {}
    require(not any((folder / name).exists() for name in missing), "both exposed and missing")
    return trials.freeze(folder, group, members, cfg, spec["sha256"], provider, missing)


def sample(cfg, group):
    with exclusive():
        spec = approval(cfg)
        limit = design.allocation(spec["plan"], group)
        destination = safe(design.STUDY / group)
        require(not destination.exists(), "existing trial")
        # Verify and freeze all assignments before connecting to a server.
        frozen = registry(cfg, spec, group, "ollama-local")
        with resources.allocate(cfg, group, limit) as window:
            new_dir(destination)
            atomic(
                destination / "environment.json",
                dict(
                    revision=clean(),
                    version=local.verify_local(cfg),
                    model=local.VERSION,
                    resize="unknown",
                    clock="UTC and host monotonic",
                    max_usd=0,
                ),
            )
            trials.run(
                destination,
                design.STUDY / "origins" / group,
                cfg,
                frozen,
                lambda options, timeout: local.LocalVision(cfg, options, timeout),
                window,
            )
        return dict(group=group, calls=window.calls, directory=str(destination))


def verify(cfg, group):
    spec = registered(cfg)["design"]
    frozen = registry(cfg, spec, group, "ollama-local")
    destination = design.STUDY / group
    require(read(destination / "environment.json")["model"] == local.VERSION, "model changed")
    facts = trials.verify(destination, design.STUDY / "origins" / group, cfg, frozen, live=True)
    log = rows(ROOT / (resources.PILOT + "-capacity.jsonl"))
    resources.review(cfg, log, closed=False)
    charged = [e["ref"] for e in log if e["id"] == group and e["event"] == "call"]
    require(charged == [k for k, r in facts.items() if "wire" in r], "unmatched charges")
    return facts


def execute(cfg, a):
    if a.operation == "sample":
        require(
            a.live_model and not a.offline and a.group, "use an explicit group and --live-model"
        )
        return sample(cfg, a.group)
    require(a.offline and not a.live_model, "offline only")
    if a.operation == "review":
        from . import trial_review

        return trial_review.check(cfg, a.group)
    if a.operation == "verify":
        require(a.group, "missing group")
        facts = verify(cfg, a.group)
        return dict(group=a.group, counts=Counter(r["status"] for r in facts.values()), new_calls=0)
    require(not a.group, "unexpected group")
    if a.operation == "register":
        return register(cfg)
    require(a.operation == "fixture", "unknown operation")
    return fixture(cfg)
