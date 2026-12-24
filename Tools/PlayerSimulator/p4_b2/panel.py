"""The stop link and independent stop command target only this grant."""

from . import plan
from .inherit import reviewed

_core = reviewed("panel")
STOP = _core.STOP = (
    ".local/astra-auth/bin/python3 -I -B run_p4_b2.py stop --study " + plan.STUDY
)
visible = _core.visible


class Controller(_core.Controller):
    def homepage(self):
        page = super().homepage()
        if isinstance(page, bytes):
            return page.replace(b"Starter A", b"Stage B v4")
        return page.replace("Starter A", "Stage B v4")


_core.Controller = Controller
