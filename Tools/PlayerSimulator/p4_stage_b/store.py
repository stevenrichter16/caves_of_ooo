"""Independent Stage B roots and release, shared verified study writer."""

from contextlib import contextmanager
from pathlib import Path

from p4_restart import store as previous
from player_sim.storage import BASE, canonical, digest, file_hash, require

from . import locks, private

_impl = private("store")
Study, Capacity = _impl.Study, _impl.Capacity
admit_initial, stop, stopped = _impl.admit_initial, _impl.stop, _impl.stopped


def fingerprint():
    paths = [
        BASE / "run_p4_stage_b.py",
        BASE / "Docs/Phase-4-Stage-B.md",
        BASE / "Docs/Phase-4-Acquisition-Repair.md",
        BASE / "Review/p4_restart_report.py",
    ]
    for folder in (Path(__file__).parent, BASE / "p4_acquisition"):
        paths.extend(folder.rglob("*.py"))
    return digest(
        canonical(
            [
                previous.fingerprint(),
                {str(p.relative_to(BASE)): file_hash(p) for p in paths},
            ]
        )
    )


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (
        files,
        closed,
        old,
        restart,
    ):
        st = Study(locks.HOME, files, restart.selected, enrollment=enrollment)
        require(st.roots == (locks.ACCOUNT, *locks.ROOTS), "wrong Stage B roots")
        st.prior, st.restart = restart.prior, restart
        yield st, closed, old
        st.validate(idle=True)
