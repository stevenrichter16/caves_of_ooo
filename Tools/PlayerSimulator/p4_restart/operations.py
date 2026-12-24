"""Only new products. No dummy isolation unit or synthetic launch entries."""

from phase4.live import operations as first
from player_sim.storage import canonical, digest, require

UNITS = {k: first.UNITS[k] for k in ("life-free", "transfer")}


def count(unit):
    require(unit in UNITS, "unexpected build")
    return len(UNITS[unit])


def order(unit):
    require(unit in UNITS, "unexpected unit")
    return first.order(unit)


def freeze():
    doc = first.freeze()
    doc["order"] = list(UNITS)
    del doc["units"]["isolation"]
    doc["budgets"].update(exports=2, applications=9, launches=9)
    return doc


def signature():
    return digest(canonical(freeze()))
