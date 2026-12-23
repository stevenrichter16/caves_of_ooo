"""Pilot is already spent and verified. The first new position can be unavailable."""

from player_sim.storage import require

from . import plan
from .inherit import reviewed

_core = reviewed("budget")
Clock = _core.Clock
WATERMARK = _core.WATERMARK


class Book(_core.Book):
    def apply(self, kind, d):
        if kind != "skip" or self.index or d["reason"] not in {"unmatched", "unavailable"}:
            return super().apply(kind, d)
        require(
            self.started
            and not self.closure
            and not self.fault
            and not self.pending
            and len(self.preflights) == 2
            and not self.skips
            and not self.attempts
            and d["at"] >= self.last
            and d["ticks"] >= self.last_mono
            and d["slot"] == plan.SLOTS[0].id,
            "unexpected initial exclusion",
        )
        self.skips[d["slot"]] = d["reason"]
        self.index = 1
        self.last, self.last_mono = d["at"], d["ticks"]
