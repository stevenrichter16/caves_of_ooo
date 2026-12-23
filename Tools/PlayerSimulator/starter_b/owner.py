"""Run only the next contiguous group. Setup and play are each used twice."""

from itertools import takewhile

from player_sim.storage import require

from . import registration
from .inherit import reviewed

_core = reviewed("owner")
_original_phases = _core.phases


def phases(cmd, next_stage, unit=None):
    names = _original_phases(cmd, next_stage, unit)
    remaining = registration.ORDER[registration.ORDER.index(next_stage) :]
    return tuple(takewhile(lambda stage: stage in names, remaining))


_core.phases = phases


def run(options):
    require(options.cmd != "disconnect", "preserve simulator registration")
    return _core.run(options)
