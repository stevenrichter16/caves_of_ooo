"""Separate registered store and monotone capacity monitor. No live path arguments."""

from contextlib import contextmanager

from finish_b.store import fingerprint as previous_code
from player_sim.storage import BASE, canonical, digest, file_hash, require
from sixway import space

from . import locks
from .account import Selected
from .inherit import reviewed

_core = reviewed("store")
_core.NAMES = (*_core.NAMES, "stability")
Study = _core.Study
stop, stopped = _core.stop, _core.stopped


def fingerprint():
    files = [
        BASE / "run_phase4_live.py",
        BASE / "Docs/Phase-4-Live-Plan.md",
        BASE / "Docs/Phase-4-First-Protocol.md",
        BASE / "Review/life.py",
        BASE / "Review/recovery.py",
    ]
    files.extend(p for p in (BASE / "phase4").rglob("*") if p.suffix in (".py", ".cs", ".json"))
    return digest(
        canonical([previous_code(), {str(p.relative_to(BASE)): file_hash(p) for p in files}])
    )


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (files, closed, old):
        st = Study(locks.HOME, files, Selected.historical(closed), enrollment=enrollment)
        require(st.roots == (locks.ACCOUNT, *locks.ROOTS), "incorrect lease set")
        yield st, closed, old
        st.validate(idle=True)


class Capacity(_core.Capacity):
    def check(self, label, additional=0, **kw):
        # A request failure cannot disable measurement of an already exiting product.
        book = getattr(self, "book", None)
        if label not in ("shutdown", "seal") or not book or not book.fault:
            return super().check(label, additional, **kw)
        guard = self.guard
        try:
            self.guard = None
            return super().check(label, additional, **kw)
        finally:
            self.guard = guard


def admit_initial():
    initial = _core.admit_initial()
    space.admit(
        initial["available"],
        initial["installed"],
        32 * space.GIB,
        retained=initial["installed"] + 4 * space.GIB,
    )
    return initial
