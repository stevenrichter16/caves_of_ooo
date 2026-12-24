"""Acquire legacy, six-way, subscription, account and study locks before any operation."""

from contextlib import ExitStack, contextmanager

from campaign2.locks import ACCOUNT, private
from player_sim.storage import LEGACY, require, safe
from subscription import study

GRANT = LEGACY.with_name("c2-grant-p4-1")
HOME = LEGACY.with_name("c2-p4-1")
ASSIGNMENT = LEGACY.with_name("c2-p4-1-lease")
ROOTS = (GRANT, HOME, ASSIGNMENT)


@contextmanager
def held(*, enroll=False, readonly=False):
    require(not (enroll and readonly), "invalid lock mode")
    # inspect already acquires the old read-only roots in order. Never open any
    # predecessor's spending vault or move a previous assignment into this grant.
    with study.inspect() as (closed, previous), ExitStack() as stack:
        account = stack.enter_context(private(ACCOUNT, readonly=True))
        if enroll:
            require(not any(safe(d).exists() for d in ROOTS), "duplicate grant")
        files = [*closed.locks, account]
        files.extend(
            stack.enter_context(private(d, create=enroll, readonly=readonly)) for d in ROOTS
        )
        yield files, closed, previous
        closed.validate(idle=True)
