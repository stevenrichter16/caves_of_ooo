"""Nest the new locks after the complete, read-only predecessor chain."""

from contextlib import ExitStack, contextmanager

from campaign2.locks import ACCOUNT, private
from p4_stage_b import store as prior
from player_sim.storage import LEGACY, require, safe

HOME = LEGACY.with_name("c2-p4-b2")
GRANT = LEGACY.with_name("c2-grant-p4-b2")
ASSIGNMENT = LEGACY.with_name("c2-p4-b2-lease")
ROOTS = (GRANT, HOME, ASSIGNMENT)


@contextmanager
def held(*, enroll=False, readonly=False):
    require(not (enroll and readonly), "invalid lock mode")
    with (
        prior.open_study(readonly=True) as (previous, closed, old),
        ExitStack() as stack,
    ):
        if enroll:
            require(not any(safe(p).exists() for p in ROOTS), "duplicate enrollment")
        files = list(previous.locks[:-3])
        require(files[-1].name == str(ACCOUNT / "lock"), "wrong account lock")
        files.extend(
            stack.enter_context(private(p, create=enroll, readonly=readonly))
            for p in ROOTS
        )
        yield files, closed, old, previous
