"""No opportunistic extra products. Each child receives a new product and save domain."""

from dataclasses import asdict

from campaign2.operations import Launch
from phase4.plan import FREE, PAIR
from player_sim.storage import canonical, digest

UNITS = {
    "isolation": (),
    "life-free": (
        Launch("opening", None, "controls", 20, 14, seconds=450),
        *(Launch(n, "opening", "autonomous", 60, 65, calls=56, seconds=4200) for n in FREE),
    ),
    "transfer": (
        Launch("supply", None, "supply", 12, 12, seconds=450),
        Launch("witness", "supply", "witness", 64, 30, seconds=600),
        Launch(PAIR[0], "supply", "exposed", 80, 38, calls=8, seconds=1200),
        Launch(PAIR[1], "supply", "neutral", 80, 38, calls=8, seconds=1200),
        Launch("alternate", "supply", "different", 64, 30, seconds=600),
        Launch("market", "supply", "market", 64, 30, seconds=600),
    ),
}


def order(unit):
    if unit == "isolation":
        return [f"{i}-{label}" for i, label in enumerate("ABABA", 1)]
    return [j.name for j in UNITS[unit]]


def count(unit):
    return 2 if unit == "isolation" else len(UNITS[unit])


def freeze():
    return {
        "order": list(UNITS),
        "units": {k: list(map(asdict, v)) for k, v in UNITS.items()},
        "budgets": {
            "exports": 3,
            "applications": 11,
            "launches": 14,
            "parallel_players": 1,
            "build_forecast_gib": 30,
            "retained_forecast_gib": 4,
        },
    }


def signature():
    return digest(canonical(freeze()))
