"""Owner-bound private roots. No runtime override of live paths."""

import os
from contextlib import contextmanager
from dataclasses import asdict
from pathlib import Path

from player_sim.storage import BASE, atomic, canonical, digest, new_dir, read, require, safe, uid
from sixway import space
from sixway.store import Journal, identity
from sixway.store import Store as BaseStore
from subscription.network import Halt
from subscription.study import ENV

from . import locks, plan
from .account import Selected

NAMES = ("usage", "assignments", "capacity", "cleanup", "events", "readings", "review")
OUTPUTS = ("quarantine", "records", "blobs", "receipts", "seals")
STOP = "STOP"


def fingerprint():
    """Pin the executable and input definitions, independent of subsequent reports."""
    paths = [
        BASE / "run_campaign2.py",
        plan.PATH,
        BASE / "Docs/Campaign-2-Starter-A.md",
        BASE / "Docs/Campaign-2-Astra-Implementation-Prompt.md",
        BASE.parent / "PlayHarness/nohid.c",
    ]
    for folder in (
        "campaign2",
        "player_sim",
        "BuildOnly",
        "subscription",
        "sixway",
        "plans",
        "configs",
    ):
        paths.extend(
            p
            for p in (BASE / folder).rglob("*")
            if p.suffix in (".py", ".cs", ".json", ".m", ".c", ".html")
        )
    from player_sim.storage import file_hash

    return digest(canonical({str(p.relative_to(BASE.parent)): file_hash(p) for p in paths}))


def stopped(home):
    return safe(home / STOP).exists()


def stop(home=locks.HOME):
    registration = read(home / "enrollment.json")
    require(
        registration["root"] == identity(home)
        and registration["study"] == plan.STUDY
        and registration["grant"] == plan.GRANT
        and not home.stat().st_mode & 0o077,
        "foreign registration",
    )
    if not stopped(home):
        try:
            atomic(home / STOP, dict(study=plan.STUDY, stop=True))
        except FileExistsError:
            pass


class Study(BaseStore):
    def __init__(self, home, files, selected, *, enrollment=None):
        plan.check()
        self.home, self.locks, self.selected = home, files, selected
        self.roots = tuple(Path(f.name).parent for f in files[-4:])
        require(self.roots[2] == home and len(set(self.roots)) == 4, "wrong lock order")
        header = home / "enrollment.json"
        creating = enrollment is not None
        if creating:
            require({p.name for p in home.iterdir()} == {".owner", "lock"}, "already enrolled")
            atomic(header, self.header(uid(), enrollment))
            for folder in OUTPUTS:
                new_dir(home / folder)
        self.binding = read(header)
        self.owner = self.binding["owner"]
        self.enrollment = self.binding["frozen"]
        require(self.binding == self.header(self.owner, self.enrollment), "wrong enrollment")
        require(
            self.enrollment["credits"] is False
            and self.enrollment["cap"] == "at-most-10"
            and self.enrollment["source"] == "owner"
            and type(self.enrollment["ceiling"]) is int
            and 0 < self.enrollment["ceiling"] <= plan.LIMITS["attempts"],
            "missing launch controls",
        )
        seed = digest(canonical(self.binding))
        self.journals = {n: Journal(home, n, seed, create=creating) for n in NAMES}
        if creating:
            self.journal("assignments").write("enrolled", digest=seed)
        first = self.journal("assignments").items[0]
        require(first["kind"] == "enrolled" and first["data"] == dict(digest=seed), "unbound grant")
        self.validate(idle=True)

    def header(self, owner, frozen):
        return dict(
            study=plan.STUDY,
            grant=plan.GRANT,
            plan=plan.PIN,
            slots=plan.SLOT_HASH,
            root=identity(self.home),
            locks=[identity(p) for p in self.roots],
            owner=owner,
            selected=asdict(self.selected),
            frozen=frozen,
        )

    def validate(self, *, idle=False):
        super().validate(idle=idle)
        require(
            self.binding["locks"] == [identity(p) for p in self.roots]
            and all(not p.stat().st_mode & 0o077 for p in self.roots),
            "ownership drift",
        )

    def running(self):
        self.validate()
        if stopped(self.home):
            raise Halt("owner-stop")

    def blob(self, data):
        key = digest(data)
        path = self.home / "blobs" / (key + ".png")
        if not safe(path).exists():
            atomic(path, data)
        require(self.image(key) == data, "image collision")
        return key

    def image(self, key):
        require(
            isinstance(key, str) and len(key) == 64 and set(key) <= set("0123456789abcdef"),
            "invalid image key",
        )
        data = safe(self.home / "blobs" / (key + ".png")).read_bytes()
        require(digest(data) == key, "changed presented frame")
        return data


@contextmanager
def open_study(*, enrollment=None, readonly=False):
    require(not (readonly and enrollment), "offline enrollment forbidden")
    with locks.held(enroll=enrollment is not None, readonly=readonly) as (files, closed, old):
        study = Study(locks.HOME, files, Selected.historical(closed), enrollment=enrollment)
        yield study, closed, old
        study.validate(idle=True)


class Capacity(space.Capacity):
    def __init__(self, store, *, guard=None, **kwargs):
        super().__init__(store, **kwargs)
        self.guard = guard
        self.extra = [p for p in store.roots if p != store.home]
        self.env = sum(space.measure(safe(ENV)).values()) if ENV.exists() else 0
        for p in [*self.extra, BASE]:
            self.volumes.setdefault(str(p.stat().st_dev), p)
        self.persistent_baseline = None

    def sample(self):
        categories, available = super().sample()
        categories["environment"] = self.env
        categories["leases"] = sum(sum(space.measure(p).values()) for p in self.extra)
        return categories, available

    def check(self, label, additional=0, *, persistent=0, **kw):
        if self.guard:
            self.guard()
        self.store.running()
        total = super().check(label, additional, persistent=persistent, **kw)
        if self.known:
            require(
                total - sum(self.known.values()) + additional <= space.TARGET,
                "retained evidence growth limit",
            )
        elif self.persistent_baseline is None and not kw.get("monitor"):
            require(total + additional <= space.TARGET, "retention limit")
        return total

    def phase(self, label, *, builds, evidence, overhead=256 * space.MIB):
        from . import operations

        require(
            not self.known
            and self.persistent_baseline is None
            and evidence >= 0
            and overhead >= 0
            and (builds == 0 or (label in operations.UNITS and operations.count(label) == builds)),
            "unapproved builds",
        )
        retained = sum(self.sample()[0].values()) + evidence + overhead
        self.persistent_baseline = retained
        # One export at a time, one shared clone, up to six serial app products.
        extra = operations.freeze()["budgets"]["build_forecast_gib"] if builds else 0
        self.reserved = extra * space.GIB + evidence + overhead
        self.start = self.check(label, self.reserved, persistent=retained)

    def boundary(self, label):
        self.persistent_baseline = None
        return super().boundary(label)


def admit_initial():
    size = sum(space.measure(safe(ENV)).values()) if ENV.exists() else 0
    paths = (
        locks.HOME.parent,
        BASE,
        Path.home() / "Library",
        Path(os.getenv("TMPDIR", "/tmp")).resolve(),
    )
    free = {str(p.stat().st_dev): space.free(p) for p in paths}
    space.admit(free, size, 2 * space.BUILD + space.GIB, retained=size + space.GIB)
    return dict(available=free, installed=size)
