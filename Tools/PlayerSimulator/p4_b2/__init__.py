"""Scope the reviewed sources to this study's own imports, grant and product paths."""

from importlib.util import module_from_spec, spec_from_file_location
from sys import modules

from player_sim.storage import BASE, require

__path__.extend(
    str(BASE / d)
    for d in (
        "p4_stage_b_v2",
        "p4_stage_b",
        "phase4/live",
        "finish_b",
        "starter_b",
        "campaign2",
    )
)
_SOURCES = {
    "player": "p4_acquisition/player.py",
    "dispatch": "phase4/live/dispatch.py",
    "play": "phase4/live/play.py",
    "life": "p4_stage_b/play.py",
    "closeout": "p4_stage_b_v2/closeout.py",
    "carry": "p4_restart/carry.py",
    "predecessors": "p4_stage_b/carry.py",
    "registration": "phase4/live/registration.py",
    "cli": "phase4/live/cli.py",
    "store": "phase4/live/store.py",
    "scripts": "phase4/live/scripts.py",
}


def private(name):
    key = f"{__name__}._{name}"
    require(name in _SOURCES and key not in modules, "unexpected binding")
    spec = spec_from_file_location(key, BASE / _SOURCES[name])
    instance = module_from_spec(spec)
    modules[key] = instance
    spec.loader.exec_module(instance)
    return instance
