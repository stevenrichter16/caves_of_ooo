"""Offline acquisition successor. No grant, account, native launcher or enrollment command."""

from importlib.util import module_from_spec, spec_from_file_location
from sys import modules

from p4_stage_b import operations
from player_sim.storage import BASE, require

__all__ = ["operations"]

# Like the earlier controllers, bind reviewed source to private relative imports.
# Do not alter any module or fingerprint used by an enrolled reader.
_SOURCES = {
    "budget": "campaign2/budget.py",
    "player": "p4_acquisition/player.py",
    "dispatch": "phase4/live/dispatch.py",
    "play": "phase4/live/play.py",
    "life": "p4_stage_b/play.py",
}


def private(name):
    key = f"{__name__}._{name}"
    require(name in _SOURCES and key not in modules, "unexpected controller")
    spec = spec_from_file_location(key, BASE / _SOURCES[name])
    instance = module_from_spec(spec)
    modules[key] = instance
    spec.loader.exec_module(instance)
    return instance
