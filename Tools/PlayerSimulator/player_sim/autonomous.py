"""Two ordinary starts. Assignment IDs never become player context or world seeds."""

from . import design, pilot, resources, session
from .storage import ROOT, exclusive, require, rows

STARTS = ("a01", "a02")


def plan(cfg, registered, key):
    require(key in STARTS and cfg["campaign"] == resources.PILOT, "unregistered start")
    source = next(g for g in registered["groups"] if g["id"] == key)
    limits = design.allocation(registered["plan"], key)
    proposed = session.dry_plan(
        cfg, source["profile"], limits.decisions, viewport=source["viewport"]
    )
    require(
        proposed["context"] == source["context"]
        and proposed["mode"] == source["mode"] == "silent"
        and source["presentation"] == "normal"
        and source["timing"] == "live"
        and limits.builds == 1
        and proposed["inference_calls"] == limits.calls == limits.decisions
        and not cfg["profiles"][proposed["profile"]],
        "different autonomous baseline",
    )
    return dict(
        proposed,
        pilot_assignment=key,
        pilot_plan=registered["sha256"],
        sampling_seed=source["sampling_base"],
    )


def run(cfg, key):
    with exclusive():
        spec = pilot.approval(cfg)
        proposed = plan(cfg, spec, key)
        journal = rows(ROOT / (resources.PILOT + "-capacity.jsonl"))
        charged = resources.review(cfg, journal)["attempts"]
        require(
            [k for k in charged if k in STARTS] == list(STARTS[: STARTS.index(key)]),
            "out of order or already started",
        )
        with resources.allocate(
            cfg, key, design.allocation(spec["plan"], key), root=ROOT
        ) as window:
            return session.play(cfg, proposed, window=window)
