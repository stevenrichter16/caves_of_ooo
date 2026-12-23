"""Independent clock, identity and zero-inference journals. No grant or credentials."""

import sys
import time
from contextlib import contextmanager

from campaign2 import locks as historical
from campaign2 import registration
from campaign2 import store as archive
from player_sim.storage import BASE, atomic, file_hash, new_dir, read, require, safe, uid
from sixway import space
from sixway.store import Journal, Store, identity
from subscription.study import ENV

from .. import domain
from . import instrument, locks, operations, plan

AUTH = BASE / "Docs/Campaign-2-Starter-B-Authorization.md"
APPROVAL = "b12bb18dc1e0afe973ea3fc70fd337abe6f413cceaced06a9975e9b34747a5bb"
NAMES = ("assignments", "cleanup", "capacity", "stability", "events")


def definition():
    require(file_hash(AUTH) == APPROVAL, "changed authorization")
    require(operations.signature() == plan.PIN, "unregistered test matrix")
    return dict(
        schema=1,
        study=plan.STUDY,
        grant=plan.GRANT,
        game=plan.PLAN["game"],
        limits=plan.LIMITS,
        matrix=operations.freeze(),
        approval=APPROVAL,
        signature=operations.signature(),
        source=archive.fingerprint(),
    )


def validate_time(start, reserve=0):
    wall = time.time() - start["wall"]
    ticks = time.monotonic() - start["ticks"]
    require(
        0 <= min(wall, ticks) and max(wall, ticks) + reserve < plan.LIMITS["seconds"],
        "diagnostic clock expired or reversed",
    )
    return max(wall, ticks)


def check_roster(unit, names, delay, prior, *, amended=False):
    keys = (*operations.OBSERVE, "cycles", "witness") if amended else operations.UNITS
    listing = operations.revised if amended else operations.order
    sequence = [(key, name) for key in keys for name in listing(key)]
    expected = [(g["unit"], item["run"]) for g, item, _ in prior] + [(unit, name) for name in names]
    require(
        sequence[: len(expected)] == expected and len(expected) <= plan.LIMITS["launches"],
        "unregistered diagnostic launch",
    )
    if delay is None:
        require(
            len(names) == 1 and (unit not in ("samples", "gaps") or names[0].startswith("solo-")),
            "unexpected single",
        )
    else:
        require(
            unit in ("samples", "gaps")
            and any(
                gap == delay and names == [j.name for j in operations.pair(tag)]
                for tag, gap in operations.GAPS.items()
            ),
            "unapproved paired measurement",
        )


class Lab(Store):
    def __init__(self, held, closed, *, enroll=None):
        self.home, self.locks = locks.HOME, held
        self.roots = (self.home,)
        header = self.home / "enrollment.json"
        common = dict(
            root=identity(self.home), protocol=definition(), archive=registration.heads(closed)
        )
        if enroll:
            require(
                {p.name for p in self.home.iterdir()} == {".owner", "lock"},
                "duplicate registration",
            )
            atomic(header, dict(**common, owner=uid(), frozen=enroll))
            for name in ("records", "quarantine"):
                new_dir(self.home / name)
            instrument.install(self.home, creating=True)
        self.binding = read(header)
        self.owner = self.binding["owner"]
        self.enrollment = self.binding["frozen"]
        require(
            self.binding == dict(**common, owner=self.owner, frozen=self.enrollment),
            "wrong diagnostic registration",
        )
        seed = domain.hashed(self.binding)
        self.journals = {n: Journal(self.home, n, seed, create=bool(enroll)) for n in NAMES}
        if enroll:
            self.journal("assignments").write("enrolled", digest=seed)
        require(self.journal("assignments").items[0]["data"] == dict(digest=seed), "unbound matrix")
        self.validate(idle=True)
        self.first = None
        for row in self.journal("events").items:
            if row["kind"] == "clock":
                require(not self.first, "restarted diagnostics")
                self.first = row["data"]

    def running(self):
        self.validate()
        require(not safe(self.home / "STOP").exists(), "owner stop")
        require(
            not any(r["kind"] in ("halt", "closed") for r in self.journal("events").items),
            "diagnostics closed",
        )
        if self.first:
            validate_time(self.first)

    def start(self):
        self.running()
        if self.first is None:
            require(
                not self.journal("cleanup").items and not self.journal("events").items,
                "clock missing",
            )
            self.first = dict(wall=time.time(), ticks=time.monotonic())
            self.journal("events").write("clock", **self.first)
        return self.first

    def admit_launch(self, unit, names, delay, prior):
        self.running()
        require(
            self.first
            and self.journal("events").items[-1]["kind"] == "begin"
            and self.journal("events").items[-1]["data"]["unit"] == unit,
            "unauthorized session",
        )
        check_roster(unit, names, delay, prior)
        validate_time(self.first, 90 * len(names))


class Capacity(archive.Capacity):
    def __init__(self, st):
        super().__init__(st)
        if hasattr(st, "inactive_domains"):
            self.external.update(st.inactive_domains())

    def phase(self, label, *, builds, evidence, overhead=256 * space.MIB):
        require(
            not self.known
            and self.persistent_baseline is None
            and evidence >= 0
            and overhead >= 0
            and label in operations.UNITS
            and operations.count(label) == builds,
            "unregistered capacity",
        )
        retained = sum(self.sample()[0].values()) + evidence + overhead
        self.persistent_baseline = retained
        self.reserved = (
            operations.freeze()["budgets"]["build_forecast_gib"] * space.GIB + evidence + overhead
        )
        self.start = self.check(label, self.reserved, persistent=retained)


@contextmanager
def opened(*, enroll=False, readonly=False):
    require(not (enroll and readonly), "read-only registration")
    with archive.open_study(readonly=True) as (old, _, _):
        controls = None
        if enroll:
            require(
                sys.platform == "darwin" and ENV.is_dir() and not safe(locks.HOME).exists(),
                "existing diagnostics",
            )
            controls = dict(revision=registration.current(), capacity=archive.admit_initial())
        with historical.private(locks.HOME, create=enroll, readonly=readonly) as fh:
            st = Lab([*old.locks, fh], old, enroll=controls)
            yield st
            st.validate(idle=True)


def stop():
    binding = read(locks.HOME / "enrollment.json")
    require(
        binding["root"] == identity(locks.HOME)
        and binding["protocol"] == definition()
        and not locks.HOME.stat().st_mode & 0o077,
        "foreign study",
    )
    flag = locks.HOME / "STOP"
    if not safe(flag).exists():
        atomic(flag, dict(stop=True, owner=binding["owner"]))
