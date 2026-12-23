"""Read-only historical locks followed by account, grant, study and assignment."""

import fcntl
import os
from contextlib import ExitStack, contextmanager

from player_sim.storage import LEGACY, _exclusive, read, require, safe
from subscription import study

ACCOUNT = LEGACY.with_name("c2-account")
GRANT = LEGACY.with_name("c2-grant-a")
HOME = LEGACY.with_name("c2-a")
ASSIGNMENT = LEGACY.with_name("c2-a-lease")


@contextmanager
def private(folder, *, create=False, readonly=False):
    exists = safe(folder).is_dir()
    require(exists or create and not readonly, "missing lock root")
    if exists:
        require(safe(folder / "lock").is_file(), "lost lock")
    if not readonly:
        with _exclusive(folder) as fh:
            yield fh
        return
    require(
        folder.stat().st_uid == os.getuid()
        and not folder.stat().st_mode & 0o077
        and read(folder / ".owner") == dict(schema=1, path=str(folder), uid=os.getuid()),
        "foreign root",
    )
    with safe(folder / "lock").open("rb") as fh:
        fcntl.flock(fh, fcntl.LOCK_EX | fcntl.LOCK_NB)
        require(os.fstat(fh.fileno()).st_uid == os.getuid(), "foreign lock")
        yield fh


@contextmanager
def held(*, enroll=False, readonly=False, account_only=False):
    with study.inspect() as (closed, previous), ExitStack() as stack:
        files = [*closed.locks]
        if enroll:
            require(
                not any(safe(d).exists() for d in (GRANT, HOME, ASSIGNMENT)), "duplicate enrollment"
            )
        for folder in (ACCOUNT,) if account_only else (ACCOUNT, GRANT, HOME, ASSIGNMENT):
            files.append(stack.enter_context(private(folder, create=enroll, readonly=readonly)))
        yield files, closed, previous
        closed.validate(idle=True)
