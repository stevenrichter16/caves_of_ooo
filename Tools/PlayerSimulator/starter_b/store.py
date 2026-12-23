"""Private B store. Charge the retained diagnostic data once on every forecast."""

from contextlib import contextmanager

from campaign2 import store as original
from player_sim.storage import BASE, canonical, digest, file_hash, require
from sixway import space

from . import locks
from .account import Selected
from .inherit import reviewed
from .lab import store as lab

_source = reviewed("store")
NAMES = _source.NAMES = (*_source.NAMES, "stability")
Study = _source.Study
stop = _source.stop
stopped = _source.stopped


def fingerprint():
    files = [BASE / "run_starter_b.py", BASE / "run_shutdown.py", BASE / "Review/stop_audit.py"]
    files.extend(
        BASE / "Docs" / ("Campaign-2-Starter-B-" + suffix + ".md")
        for suffix in ("Authorization", "Revision", "Protocol")
    )
    files.extend(
        p for p in (BASE / "starter_b").rglob("*") if p.suffix in (".py", ".cs", ".json", ".html")
    )
    return digest(
        canonical([original.fingerprint(), {str(p.relative_to(BASE)): file_hash(p) for p in files}])
    )


def diagnostic_bytes(diag):
    totals, _ = lab.Capacity(diag).sample()
    totals.pop("environment")
    return sum(totals.values())


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (
        files,
        a,
        diag,
        closed,
        old,
    ):
        st = Study(locks.HOME, files, Selected.historical(closed), enrollment=enrollment)
        st.diagnostic = diag
        st.interrupted = a
        st.diagnostic_bytes = diagnostic_bytes(diag)
        require(
            st.roots == (locks.ACCOUNT, locks.GRANT, locks.HOME, locks.ASSIGNMENT),
            "bad lock roster",
        )
        yield st, closed, old
        st.validate(idle=True)


class Capacity(_source.Capacity):
    def sample(self):
        totals, free = super().sample()
        totals["retained_diagnostics"] = getattr(self.store, "diagnostic_bytes", 0)
        return totals, free


def admit_initial(retained):
    initial = original.admit_initial()
    current = initial["installed"] + retained
    space.admit(initial["available"], current, 31 * space.GIB, retained=current + 4 * space.GIB)
    return dict(**initial, diagnostics=retained)
