"""Use the existing synthetic authority with the smaller enrollment ceiling."""

from contextlib import ExitStack, contextmanager

from player_sim.storage import digest
from sixway.store import Store
from subscription import study as prior

from . import locks, plan, store
from .account import Selected
from .inherit import reviewed

_core = reviewed("fixtures")
Vault, FakeTime, Memory = _core.Vault, _core.FakeTime, _core.Memory
folders, start, commit, response = _core.folders, _core.start, _core.commit, _core.response


@contextmanager
def study(root, *, create=True, readonly=False):
    roots = [
        root / name
        for name in ("v1", "v15", "six", "subscription", "account", "grant", "study", "lease")
    ]
    selected = Selected("account-1", digest(b"fixture"))
    with ExitStack() as stack:
        files = [
            stack.enter_context(locks.private(p, create=create, readonly=readonly)) for p in roots
        ]
        if create:
            Store(roots[2], files[:3], enroll=True)
            prior.Store(roots[3], files[:4], enrollment={"synthetic": True})
        registration = (
            None
            if not create
            else dict(
                credits=False,
                cap="at-most-10",
                source="owner",
                ceiling=plan.LIMITS["attempts"],
                revision="fixture",
            )
        )
        yield store.Study(roots[-2], files, selected, enrollment=registration)
