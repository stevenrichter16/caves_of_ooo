"""Keep the predecessor's evidence locked read-only while using three new roots."""

from contextlib import ExitStack, contextmanager

from campaign2.locks import ACCOUNT, private
from phase4.live import store as first
from player_sim.storage import LEGACY, require, safe

GRANT = LEGACY.with_name("c2-grant-p4-2")
HOME = LEGACY.with_name("c2-p4-2")
ASSIGNMENT = LEGACY.with_name("c2-p4-2-lease")
ROOTS = (GRANT, HOME, ASSIGNMENT)


@contextmanager
def held(*, enroll=False, readonly=False):
    require(not (enroll and readonly), "invalid lock mode")
    with first.open_study(readonly=True) as (prior, closed, old), ExitStack() as stack:
        if enroll:
            require(not any(safe(d).exists() for d in ROOTS), "duplicate enrollment")
        files = [*prior.locks[:-3]]
        require(files[-1].name == str(ACCOUNT / "lock"), "different account lock")
        files.extend(
            stack.enter_context(private(d, create=enroll, readonly=readonly)) for d in ROOTS
        )
        yield files, closed, old, prior
