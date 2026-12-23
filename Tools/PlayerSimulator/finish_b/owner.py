"""First two independent catalog checks, then isolated gameplay before the fixed tasks."""

import os
from itertools import takewhile

from player_sim.storage import require
from sixway.space import MIB

from . import access, registration, store, usage
from .inherit import reviewed

_core = reviewed("owner")
_original_phases = _core.phases
_original_perform = _core.perform


def perform(book, stage, runner, layout):
    if stage.startswith("preflight"):
        store.Capacity(book.store).check("account-preflight", 8 * MIB)
        info = access.preflight(book)
        book.checked(str(os.getpid()), info)
        return info
    if stage == "life-w1":
        usage.reading(book.store, "before-resumption")
    return _original_perform(book, stage, runner, layout)


_core.perform = perform
_core.connect = access.connect


def phases(cmd, next_stage, unit=None):
    names = _original_phases(cmd, next_stage, unit)
    remaining = registration.ORDER[registration.ORDER.index(next_stage) :]
    return tuple(takewhile(lambda stage: stage in names, remaining))


_core.phases = phases


def run(options):
    require(options.cmd not in ("disconnect", "pilot"), "preserve simulator registration")
    return _core.run(options)
