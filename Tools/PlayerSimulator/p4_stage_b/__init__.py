"""Stage B uses isolated copies of the established private launcher and controls."""

from importlib.util import module_from_spec, spec_from_file_location
from sys import modules

from player_sim.storage import BASE, require

__path__.extend(
    str(BASE / name) for name in ("phase4/live", "finish_b", "starter_b", "campaign2")
)


def private(name):
    """Use study-local relative imports. Never patch a historical module."""
    key = f"{__name__}._reviewed_{name}"
    require(
        name in ("carry", "cli", "dispatch", "play", "registration", "store", "scripts")
        and key not in modules,
        "invalid controller binding",
    )
    path = BASE / ("p4_restart" if name == "carry" else "phase4/live") / (name + ".py")
    spec = spec_from_file_location(key, path)
    module = module_from_spec(spec)
    modules[key] = module
    spec.loader.exec_module(module)
    return module
