"""Frozen B save sources and witness pairs. Only new destinations can launch."""

from dataclasses import asdict, replace

from player_sim.storage import canonical, digest, require
from starter_b import operations as original
from starter_b.operations import CONTROLS as CONTROLS
from starter_b.operations import HABITS as HABITS
from starter_b.operations import LIVES as LIVES

from . import plan

UNITS = {u: original.UNITS[u] for u in ("isolation", *LIVES, *CONTROLS, *HABITS)}
# 284.35 s already measured in the interrupted life. Count the replay against the remainder.
TAIL = replace(original.UNITS["life-w1"][1], calls=30, seconds=3900)
UNITS["life-w1"] = (TAIL,)


def count(unit):
    return 2 if unit == "isolation" else len(UNITS[unit])


def order(unit):
    if unit == "isolation":
        return original.order(unit)
    return [j.name for j in UNITS[unit]]


def freeze():
    base = original.freeze()
    jobs = [j for group in UNITS.values() for j in group]
    require(
        len(jobs) == len({j.name for j in jobs}) == 52
        and len(UNITS) == 13
        and max(map(count, UNITS)) == 6
        and sum(j.calls for j in jobs) == 266
        and [j.name for j in jobs if j.playing]
        == list(
            dict.fromkeys(s.origin if s.block == 4 else s.cell for s in plan.SLOTS if s.block >= 3)
        ),
        "missing operation or changed order",
    )
    return dict(
        base,
        order=list(UNITS),
        units={k: list(map(asdict, v)) for k, v in UNITS.items()},
        budgets=dict(
            base["budgets"],
            exports=len(UNITS),
            applications=2 + len(jobs),
            launches=5 + len(jobs),
            scripted_and_player_actions=10 + sum(j.keys for j in jobs),
            extra_captures=5 + sum(j.observations for j in jobs),
            player_actions=sum(j.calls for j in jobs),
            startup_and_shutdown_captures=2 * (5 + len(jobs)),
        ),
    )


def signature():
    return digest(canonical(freeze()))
