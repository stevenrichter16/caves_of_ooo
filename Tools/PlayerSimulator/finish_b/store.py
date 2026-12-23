"""Separate evidence, with retained diagnostics included in every forecast."""

from contextlib import contextmanager

from player_sim.storage import BASE, canonical, digest, file_hash, require
from starter_b import store as original
from starter_b.store import admit_initial as admit_initial

from . import locks
from .account import Selected
from .inherit import reviewed

_source = reviewed("store")
NAMES = _source.NAMES = (*_source.NAMES, "stability")
Study = _source.Study
stop = _source.stop
stopped = _source.stopped


def fingerprint():
    files = [
        BASE / name
        for name in (
            "run_finish_b.py",
            "Docs/Campaign-2-Finish-B.md",
            "Review/b_interruption.py",
            "Review/b_review.py",
            "Review/b_behavior.py",
        )
    ]
    files.extend(
        p for p in (BASE / "finish_b").rglob("*") if p.suffix in (".py", ".cs", ".json", ".html")
    )
    return digest(
        canonical([original.fingerprint(), {str(p.relative_to(BASE)): file_hash(p) for p in files}])
    )


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (
        files,
        baseline,
        closed,
        old,
    ):
        st = Study(locks.HOME, files, Selected.historical(closed), enrollment=enrollment)
        st.baseline = baseline
        st.diagnostic_bytes = baseline.diagnostic_bytes
        require(
            st.roots == (locks.ACCOUNT, locks.GRANT, locks.HOME, locks.ASSIGNMENT),
            "bad lock roster",
        )
        yield st, closed, old
        st.validate(idle=True)


class Capacity(_source.Capacity):
    def check(self, label, additional=0, **kw):
        book = getattr(self, "book", None)
        if label != "shutdown" or not book or not book.fault:
            return super().check(label, additional, **kw)
        # Local observation of an already exited product only. No upload,
        # new key, launch, seal or retirement passes this narrower path.
        guard = self.guard
        try:
            self.guard = None
            return super().check(label, additional, **kw)
        finally:
            self.guard = guard

    def sample(self):
        totals, free = super().sample()
        totals["retained_diagnostics"] = getattr(self.store, "diagnostic_bytes", 0)
        return totals, free
