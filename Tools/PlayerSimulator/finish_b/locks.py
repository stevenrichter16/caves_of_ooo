"""Hold every predecessor read-only, then acquire only this grant's new roots."""

from contextlib import ExitStack, contextmanager
from pathlib import Path

from campaign2.locks import ACCOUNT, private
from player_sim.storage import LEGACY, require, safe
from starter_b import store as archive

GRANT = LEGACY.with_name("c2-grant-f")
HOME = LEGACY.with_name("c2-f")
ASSIGNMENT = LEGACY.with_name("c2-f-lease")


def prior():
    return archive.open_study(readonly=True)


@contextmanager
def held(*, enroll, readonly):
    require(not (enroll and readonly), "offline enrollment")
    with prior() as (baseline, closed, old), ExitStack() as stack:
        (account,) = [f for f in baseline.locks if Path(f.name).parent == ACCOUNT]
        files = [f for f in baseline.locks if f is not account] + [account]
        roots = (GRANT, HOME, ASSIGNMENT)
        if enroll:
            require(not any(safe(p).exists() for p in roots), "duplicate grant")
        files.extend(
            stack.enter_context(private(p, create=enroll, readonly=readonly)) for p in roots
        )
        yield files, baseline, closed, old
