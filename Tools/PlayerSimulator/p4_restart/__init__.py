"""Second Phase 4 release. Load the reviewed implementation with private relative imports."""

from importlib.util import module_from_spec, spec_from_file_location
from sys import modules

from player_sim.storage import BASE, require

SOURCE = BASE / "phase4/live"
__path__.extend(str(BASE / name) for name in ("phase4/live", "finish_b", "starter_b", "campaign2"))


def frozen(name):
    """Only rebind our private instances. Never modify the historical module objects."""
    key = f"{__name__}._first_{name}"
    require(
        name in ("cli", "dispatch", "panel", "registration", "store") and key not in modules,
        "unknown or repeated binding",
    )
    spec = spec_from_file_location(key, SOURCE / (name + ".py"))
    instance = module_from_spec(spec)
    modules[key] = instance
    spec.loader.exec_module(instance)
    return instance
