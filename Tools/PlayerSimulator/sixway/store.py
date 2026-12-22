"""The only live store. Historical roots stay read-only, locked in chronological order."""

import os
from contextlib import ExitStack, contextmanager
from pathlib import Path

from player_sim.storage import (
    LEGACY,
    _exclusive,
    append,
    atomic,
    canonical,
    digest,
    new_dir,
    read,
    require,
    rows,
    safe,
    separate,
    uid,
)
from player_sim.storage import ROOT as PILOT

HOME = LEGACY.with_name("player-six-v4")
STUDY = "six-way-v4"


def identity(p):
    s = safe(p).lstat()
    require(s.st_uid == os.getuid(), "foreign owner")
    return [s.st_dev, s.st_ino, s.st_uid]


class Journal:
    """Fsync every entry and pin the length, inode and chain head separately.

    A torn or rolled-back publication needs private reconciliation, never a new allowance.
    """

    def __init__(self, home, name, owner, *, create=False):
        self.path = home / (name + ".jsonl")
        self.tip = home / (name + ".head")
        self.head = digest(canonical([STUDY, owner, name]))
        self.items = []
        if create:
            atomic(self.path, b"")
            atomic(self.tip, self._summary())
        for row in rows(self.path):
            require(
                row["previous"] == self.head and row["index"] == len(self.items),
                "broken journal chain",
            )
            self.head = digest(canonical(row))
            self.items.append(row)
        self._check()

    def _summary(self):
        return dict(
            length=len(self.items),
            head=self.head,
            inode=identity(self.path),
            size=self.path.stat().st_size,
        )

    def _check(self):
        require(read(self.tip) == self._summary(), "missing or changed journal")

    def write(self, kind, **data):
        self._check()
        item = append(self.path, previous=self.head, index=len(self.items), kind=kind, data=data)
        self.items.append(item)
        self.head = digest(canonical(item))
        atomic(self.tip, self._summary(), replace=True)
        return item


JOURNALS = ("finance", "cleanup", "assignments", "capacity")


class Store:
    def __init__(self, home, locks, *, enroll):
        self.home = home
        self.locks = locks
        header = home / "enrollment.json"
        if enroll:
            require({p.name for p in home.iterdir()} == {".owner", "lock"}, "already enrolled")
            owner = uid()
            # Persistent one-time sentinel. A missing journal is fatal even on first resume.
            atomic(header, dict(study=STUDY, owner=owner, root=identity(home)))
            new_dir(home / "quarantine")
            new_dir(home / "records")
        h = read(header)
        self.owner = h["owner"]
        require(h == dict(study=STUDY, owner=self.owner, root=identity(home)), "foreign enrollment")
        self.binding = h
        self.journals = {k: Journal(home, k, self.owner, create=enroll) for k in JOURNALS}
        self.validate()

    def validate(self, *, idle=False):
        require(
            self.locks
            and all(
                not f.closed
                and identity(Path(f.name))[:2]
                == [os.fstat(f.fileno()).st_dev, os.fstat(f.fileno()).st_ino]
                for f in self.locks
            ),
            "lost exclusive lock",
        )
        require(
            identity(self.home) == self.binding["root"]
            and read(self.home / "enrollment.json") == self.binding,
            "changed owner",
        )
        require(not self.home.stat().st_mode & 0o077, "study permissions changed")
        for f in self.locks:
            parent = Path(f.name).parent
            if idle or parent != self.home:
                require(not safe(parent / "active.json").exists(), "active lease")
        if idle:
            require(not safe(self.home / "worker.json").exists(), "active writer")

    def journal(self, name):
        return self.journals[name]


@contextmanager
def locked(*, enroll=False, _fixtures=None):
    """No runtime path override. Fixtures use three synthetic stores."""
    previous, pilot, home = _fixtures if _fixtures is not None else (LEGACY, PILOT, HOME)
    for a, b in ((previous, pilot), (previous, home), (pilot, home)):
        separate(a, b)
    with ExitStack() as stack:
        held = []
        for p in (previous, pilot):
            require(safe(p).is_dir(), "missing historical store")
            # Same BSD locks as the historical runners, open read only.
            import fcntl

            f = stack.enter_context(safe(p / "lock").open("rb"))
            require(os.fstat(f.fileno()).st_uid == os.getuid(), "foreign archive lock")
            try:
                fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError:
                require(False, "another simulator owns the common lock")
            require(not safe(p / "active.json").exists(), "active historical session")
            held.append(f)
        require(enroll == (not safe(home).exists()), "missing store or duplicate enrollment")
        if not enroll:
            require(safe(home / "lock").is_file(), "lost study lock")
        held.append(stack.enter_context(_exclusive(home)))
        result = Store(home, held, enroll=enroll)
        yield result
