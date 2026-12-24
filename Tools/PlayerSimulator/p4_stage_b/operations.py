"""One fresh Classic opening and one cold, independent A product."""

from dataclasses import asdict, replace

from phase4.live import operations as old
from player_sim.storage import canonical, digest

from . import plan

parent, original = old.UNITS["life-free"][:2]
child = replace(
    original, calls=plan.DECISIONS, keys=plan.DECISIONS + 1, observations=plan.DECISIONS
)
UNITS = {"life-free": (parent, child)}


def order(unit):
    return [j.name for j in UNITS[unit]]


def count(unit):
    return len(UNITS[unit])


def freeze():
    return {
        "order": list(UNITS),
        "units": {k: list(map(asdict, v)) for k, v in UNITS.items()},
        "budgets": dict(old.freeze()["budgets"], exports=1, applications=2, launches=2),
    }


def signature():
    return digest(canonical(freeze()))
