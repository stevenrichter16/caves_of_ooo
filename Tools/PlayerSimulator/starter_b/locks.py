"""Historical read locks, then this study's own grant, root and assignment lease."""

from contextlib import ExitStack, contextmanager
from pathlib import Path

from campaign2 import store as archive
from campaign2.locks import ACCOUNT, private
from player_sim.storage import LEGACY, require, safe

from .lab import continuation
from .lab import store as diagnostics
from .lab.locks import HOME as LAB

GRANT = LEGACY.with_name("c2-grant-b")
HOME = LEGACY.with_name("c2-b")
ASSIGNMENT = LEGACY.with_name("c2-b-lease")


@contextmanager
def prior():
    with archive.open_study(readonly=True) as (a, closed, old), private(LAB, readonly=True) as fh:
        failed = diagnostics.Lab([*a.locks, fh], a)
        verified = continuation.Evidence(failed)
        yield a, verified, closed, old
        verified.validate(idle=True)


@contextmanager
def held(*, enroll, readonly):
    require(not (enroll and readonly), "offline enrollment")
    with prior() as (a, diagnostic, closed, old), ExitStack() as stack:
        # The account is already held by the historical reader. Do not reopen
        # its lock. Supply its existing descriptor to the common study header.
        (account,) = [f for f in a.locks if Path(f.name).parent == ACCOUNT]
        files = [f for f in diagnostic.locks if f is not account] + [account]
        roots = (GRANT, HOME, ASSIGNMENT)
        if enroll:
            require(not any(safe(p).exists() for p in roots), "duplicate grant")
        files.extend(
            stack.enter_context(private(p, create=enroll, readonly=readonly)) for p in roots
        )
        yield files, a, diagnostic, closed, old
