"""One fresh study, with every enrolled source fingerprint included transitively."""

from contextlib import contextmanager
from pathlib import Path

from p4_stage_b import store as prior
from player_sim.storage import BASE, canonical, digest, file_hash, require

from . import locks, private

_impl = private("store")
Study, Capacity, admit_initial = _impl.Study, _impl.Capacity, _impl.admit_initial
stop, stopped = _impl.stop, _impl.stopped


def fingerprint():
    files = [
        BASE / "run_p4_b2.py",
        BASE / "Docs/Phase-4-Stage-B2.md",
        BASE / "Review/p4_stage_b.py",
    ]
    for root in (Path(__file__).parent, BASE / "p4_stage_b_v2"):
        files.extend(root.rglob("*.py"))
    return digest(
        canonical(
            [
                prior.fingerprint(),
                {str(p.relative_to(BASE)): file_hash(p) for p in files},
            ]
        )
    )


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (
        files,
        closed,
        old,
        prev,
    ):
        st = Study(locks.HOME, files, prev.selected, enrollment=enrollment)
        require(st.roots == (locks.ACCOUNT, *locks.ROOTS), "wrong grant locks")
        st.previous, st.restart, st.prior = prev, prev.restart, prev.prior
        yield st, closed, old
        st.validate(idle=True)
