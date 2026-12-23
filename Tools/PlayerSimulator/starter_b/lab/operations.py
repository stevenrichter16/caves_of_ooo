"""Prospective matrix. At most 59 fresh starts, including all cold resumes."""

from dataclasses import asdict, replace

from campaign2 import operations as historical
from player_sim.storage import canonical, digest, require

from . import plan

ORIGINAL = historical.UNITS
GAPS = {"immediate": 0, "short": 2, "medium": 6, "long": 12}
SAMPLE = {"minimum": 18, "quiet": 6, "timeout": 45, "step": 0.20, "max_gap": 1.5}
ALTERNATE = "AB" * 10
OBSERVE = ("isolation", "parents", "samples", "gaps")


def pair(tag):
    return tuple(replace(j, name=tag + "-" + j.scenario) for j in ORIGINAL["test-a"][:2])


UNITS = {
    "isolation": (),
    "parents": ORIGINAL["parents"],
    "samples": (*pair("solo"), *pair("immediate"), *pair("short")),
    "gaps": (*pair("medium"), *pair("long")),
    "cycles": (),
    "witness": tuple(j for i in range(1, 4) for j in pair("pair" + str(i))),
    "contexts": tuple(j for side in ("test-a", "test-b") for j in ORIGINAL[side][2:]),
    "fixtures": (
        ORIGINAL["controls"][-1],
        ORIGINAL["field-a"][0],
        ORIGINAL["harvest"][0],
        ORIGINAL["clock-a"][1],
    ),
    # Optional, solely if render compatibility fails. Fresh source version required.
    "render-check": tuple(j for i in range(1, 4) for j in pair("render" + str(i))),
}


def count(unit):
    return 2 if unit in ("isolation", "cycles") else len(UNITS[unit])


def order(unit):
    if unit in ("isolation", "cycles"):
        letters = "ABABA" if unit == "isolation" else ALTERNATE
        return [f"{n}-{label}" for n, label in enumerate(letters, 1)]
    return [j.name for j in UNITS[unit]]


def revised(unit):
    """Prospective roster only. The original frozen schedule is never re-encoded."""
    require(unit in (*OBSERVE, "cycles", "witness"), "superseded trial")
    return order(unit)[:6] if unit == "cycles" else order(unit)


def freeze():
    jobs = [j for v in UNITS.values() for j in v]
    launches = sum(len(order(unit)) for unit in UNITS)
    require(
        len({j.name for j in jobs}) == len(jobs)
        and all(j.calls == 0 for j in jobs)
        and launches == 59 <= plan.LIMITS["launches"]
        and max(map(count, UNITS)) == 6,
        "diagnostic limits",
    )
    return dict(
        order=list(UNITS),
        units={u: list(map(asdict, v)) for u, v in UNITS.items()},
        trials={u: order(u) for u in UNITS},
        gaps=GAPS,
        sampling=SAMPLE,
        observations=list(OBSERVE),
        scenario_seeds=historical.freeze()["scenario_seeds"],
        limits=plan.LIMITS,
        budgets=dict(
            launches=launches,
            required=launches - 6,
            build_forecast_gib=30,
            peak_exports=1,
            active_players=1,
            requests=0,
        ),
    )


def signature():
    return digest(canonical(freeze()))
