"""Repository-only synthetic fixtures. Never construct a real vault or network client."""

import copy
import tempfile
from contextlib import ExitStack, contextmanager
from pathlib import Path

from player_sim.storage import canonical, digest, new_dir, require
from sixway.store import Store
from subscription import study as prior

from . import locks, store
from .account import Selected
from .budget import Book, Clock


class Vault:
    def __init__(self):
        self.data = {}

    def put(self, name, data, *, create=False):
        require((name not in self.data) == create, "fake vault create mismatch")
        self.data[name] = copy.deepcopy(data)

    def get(self, name):
        return copy.deepcopy(self.data.get(name))


class FakeTime:
    def __init__(self):
        self.value = 1_000_000
        self.clock = Clock(self.now, self.now)

    def now(self):
        return self.value

    def advance(self, seconds):
        self.value += seconds


class Log:
    def __init__(self):
        self.head = digest(b"fake")
        self.items = []

    def write(self, kind, **data):
        row = dict(kind=kind, data=data, utc="2026-12-23T00:00:00+00:00")
        self.items.append(row)
        self.head = digest(canonical([self.head, row]))


class Memory:
    def __init__(self, owner="A", ceiling=499):
        self.owner = owner
        self.binding = dict(study="fixture", owner=owner)
        self.enrollment = dict(ceiling=ceiling)
        self.halt = False
        self.logs = {name: Log() for name in store.NAMES}

    def journal(self, name):
        return self.logs[name]

    def running(self):
        require(not self.halt, "fixture stop")

    def validate(self):
        require(self.binding["owner"] == self.owner, "wrong fixture owner")


def start(book):
    book.start()
    for i in range(2):
        book.checked(
            str(i),
            dict(
                model="gpt-6.3-astra",
                session="renewed" if i == 0 else "reused",
                browser_launches=0,
                inference=0,
                owner_action=None,
            ),
        )


def response(fault=None, tokens=3120):
    return dict(result=dict(fault=fault, usage=dict(total_tokens=tokens)), duration=3.0)


def base():
    clock = FakeTime()
    book = Book(Memory(), vault=Vault(), clock=clock.clock)
    start(book)
    return book, clock


def commit(book):
    s = book.next
    book.reserve(s, b"synthetic", {})
    book.settle(s, response())


@contextmanager
def folders():
    with tempfile.TemporaryDirectory(prefix="coo-c2-fixture-") as folder:
        root = Path(folder).resolve()
        new_dir(root / "Library")
        yield root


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
                credits=False, cap="at-most-10", source="owner", ceiling=499, revision="fixture"
            )
        )
        yield store.Study(roots[-2], files, selected, enrollment=registration)
