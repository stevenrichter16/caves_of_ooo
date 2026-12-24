"""Hold the complete previous lock chain read-only, then acquire three fresh locks."""

from contextlib import ExitStack, contextmanager

from campaign2.locks import ACCOUNT, private
from p4_restart import store as restart
from player_sim.storage import LEGACY, require, safe

HOME = LEGACY.with_name("c2-p4-b1")
GRANT = LEGACY.with_name("c2-grant-p4-b1")
ASSIGNMENT = LEGACY.with_name("c2-p4-b1-lease")
ROOTS = (GRANT, HOME, ASSIGNMENT)


@contextmanager
def held(*, enroll=False, readonly=False):
    require(not (enroll and readonly), "invalid mode")
    with (
        restart.open_study(readonly=True) as (prior, closed, old),
        ExitStack() as stack,
    ):
        if enroll:
            require(not any(safe(p).exists() for p in ROOTS), "duplicate enrollment")
        files = list(prior.locks[:-3])
        require(files[-1].name == str(ACCOUNT / "lock"), "wrong account lock")
        files.extend(
            stack.enter_context(private(p, create=enroll, readonly=readonly))
            for p in ROOTS
        )
        yield files, closed, old, prior
