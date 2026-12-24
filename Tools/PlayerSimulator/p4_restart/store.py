"""Reuse the reviewed writer and verifier with a new release and evidence boundary."""

from contextlib import contextmanager
from pathlib import Path

from phase4.live import store as first
from player_sim.storage import BASE, canonical, digest, file_hash, require

from . import frozen, locks

_registered = frozen("store")
Study, Capacity = _registered.Study, _registered.Capacity
admit_initial = _registered.admit_initial
stop, stopped = _registered.stop, _registered.stopped


def fingerprint():
    files = [
        BASE / "run_p4_restart.py",
        BASE / "Docs/Phase-4-Restart.md",
        BASE / "Review/phase4_first.py",
    ]
    files.extend(Path(__file__).parent.rglob("*.py"))
    return digest(
        canonical([first.fingerprint(), {str(p.relative_to(BASE)): file_hash(p) for p in files}])
    )


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (
        files,
        closed,
        old,
        prior,
    ):
        st = Study(locks.HOME, files, prior.selected, enrollment=enrollment)
        require(st.roots == (locks.ACCOUNT, *locks.ROOTS), "wrong roots")
        st.prior = prior
        yield st, closed, old
        st.validate(idle=True)
