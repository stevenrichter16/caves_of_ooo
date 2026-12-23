"""The original pilot was replayed under the previous study’s own binding."""

from player_sim.storage import require
from sixway.experiment import log

from . import dispatch
from .inherit import reviewed

_core = reviewed("stimuli")
SLOTS, frozen, role_proof = _core.SLOTS, _core.frozen, _core.role_proof


def __getattr__(name):
    return getattr(_core, name)


def audit(book):
    checked = []
    if not log(book.store, "stimuli"):
        require(not any(s.id in book.attempts for s in SLOTS), "unregistered objective")
        return checked
    data = frozen(book.store)
    for s in SLOTS:
        if s.id in book.attempts:
            item = data[s.origin]
            dispatch.replay(book, s, item.public, **item.context)
            checked.append(s.id)
        elif s.id in book.skips:
            require(s.origin not in data and book.skips[s.id] == "unavailable", "invalid exclusion")
    for stamp in log(book.store, "fixed"):
        order = [s for s in SLOTS if s.role == stamp["role"]]
        require(order and role_proof(book, order) == stamp["seal"], "fixed response order")
    return checked
