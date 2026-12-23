"""Use reviewed controllers with private relative imports, never edit A's module globals."""

from importlib.util import module_from_spec, spec_from_file_location
from sys import modules

from player_sim.storage import BASE, require


def reviewed(name):
    key = f"{__package__}._original_{name}"
    require(
        name
        in (
            "store",
            "engine",
            "panel",
            "owner",
            "registration",
            "evaluation",
            "rehearsal",
            "play",
            "budget",
            "capture",
            "stimuli",
            "fixtures",
            "recount",
        )
        and key not in modules,
        "unexpected controller",
    )
    spec = spec_from_file_location(key, BASE / "campaign2" / (name + ".py"))
    m = module_from_spec(spec)
    modules[key] = m
    spec.loader.exec_module(m)
    return m


def baseline(name):
    key = f"{__package__}._baseline_{name}"
    require(name in ("engine", "instrument") and key not in modules, "unexpected baseline")
    spec = spec_from_file_location(key, BASE / "starter_b" / (name + ".py"))
    m = module_from_spec(spec)
    modules[key] = m
    spec.loader.exec_module(m)
    return m
