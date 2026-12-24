"""Reuse the loopback-only stop control with a study-specific title and command."""

from . import plan
from .inherit import reviewed

_core = reviewed("panel")
STOP = _core.STOP = "python3 -I -B run_p4_restart.py stop --study " + plan.STUDY
visible, recover = _core.visible, _core.recover


class Controller(_core.Controller):
    def homepage(self):
        page = super().homepage()
        if isinstance(page, bytes):
            return page.replace(b"Starter A", b"Phase 4 v2")
        return page.replace("Starter A", "Phase 4 v2")


_core.Controller = Controller
