"""Only regroup the two witness exports. Each named launch still owns a fresh product."""

from dataclasses import asdict

from campaign2 import operations as original
from player_sim.storage import canonical, digest, require

from . import plan

PREREQUISITES = ("parents", "test-a")
LIVES = ("life-w1", "life-w2")
CONTROLS = ("test-b", "clock-a", "clock-b", "controls", "field-a", "field-b", "harvest")
HABITS = tuple("fork-" + c for c in plan.CONTEXTS)
UNITS = {u: original.UNITS[u] for u in ("isolation", *PREREQUISITES, *LIVES, *CONTROLS, *HABITS)}
WITNESSES = UNITS["test-a"] + UNITS["test-b"]
UNITS["test-a"] = tuple(j for j in WITNESSES if j.scenario in ("w1", "w2"))
UNITS["test-b"] = tuple(j for j in WITNESSES if j.scenario in plan.CONTEXTS)


def count(unit):
    return 2 if unit == "isolation" else len(UNITS[unit])


def order(unit):
    if unit == "isolation":
        return [f"{n}-{label}" for n, label in enumerate("ABABA", 1)]
    return [j.name for j in UNITS[unit]]


def freeze():
    entries = original.freeze()
    jobs = [j for group in UNITS.values() for j in group]
    originals = [j for group in original.UNITS.values() for j in group]
    require(
        len(jobs) == len(set(jobs)) == len(originals)
        and set(jobs) == set(originals)
        and max(map(count, UNITS)) == 6
        and len(UNITS) == len(original.UNITS)
        and [j.name for j in jobs if j.playing]
        == list(
            dict.fromkeys(s.origin if s.block == 4 else s.cell for s in plan.SLOTS if s.block >= 3)
        ),
        "missing operation or changed order",
    )
    return dict(
        entries, order=list(UNITS), units={k: list(map(asdict, v)) for k, v in UNITS.items()}
    )


def signature():
    return digest(canonical(freeze()))
