"""Private study enrollment, monotone safety controls, and shared read-only locks."""

import fcntl
import os
from contextlib import contextmanager
from pathlib import Path

from player_sim.storage import (
    BASE,
    LEGACY,
    ROOT,
    _exclusive,
    atomic,
    canonical,
    digest,
    new_dir,
    read,
    require,
    safe,
    separate,
    uid,
)
from sixway import space
from sixway import store as previous
from sixway.experiment import log
from sixway.store import Journal, identity

from . import archive, plan
from .network import Halt

HOME = LEGACY.with_name("player-astra-plan-v1")
STUDY = plan.PLAN["study"]
JOURNALS = ("usage", "assignments", "capacity", "cleanup")
ENV = BASE / ".local/astra-auth"
STOP = "STOP"


def stopped(home):
    return safe(home / STOP).exists()


def stop(home=HOME):
    header = read(home / "enrollment.json")
    require(header["study"] == STUDY and header["root"] == identity(home), "foreign root")
    if not stopped(home):
        try:
            atomic(home / STOP, {"stop": True})
        except FileExistsError:
            pass


class Store(previous.Store):
    """Reuse the v4 inode/lease checker and journal format with a new seed and no finance file."""

    def __init__(self, home, locks, *, enrollment=None):
        self.home = home
        self.locks = locks
        header = home / "enrollment.json"
        creating = enrollment is not None
        if creating:
            require({f.name for f in home.iterdir()} == {".owner", "lock"}, "already initialized")
            atomic(header, dict(study=STUDY, plan=plan.PIN, root=identity(home), owner=uid()))
            for folder in ("quarantine", "records", "requests"):
                new_dir(home / folder)
        self.binding = read(header)
        self.owner = self.binding["owner"]
        require(
            self.binding == dict(study=STUDY, plan=plan.PIN, root=identity(home), owner=self.owner),
            "foreign registration",
        )
        seed = digest(canonical([STUDY, self.owner, plan.PIN]))
        self.journals = {k: Journal(home, k, seed, create=creating) for k in JOURNALS}
        if creating:
            atomic(home / "reference.json", enrollment)
            self.journal("assignments").write("enrolled", reference=digest(canonical(enrollment)))
        self.validate()
        (row,) = log(self, "enrolled")
        self.reference = read(home / "reference.json")
        require(row == {"reference": digest(canonical(self.reference))}, "reference changed")

    def running(self):
        self.validate()
        if stopped(self.home):
            raise Halt("user-stop")

    def bind(self, account, setting):
        self.running()
        require(account.enabled and setting in ("10", "unavailable"), "invalid app controls")
        events = log(self, "controls")
        require(
            not events or all(row["binding"] == account.binding for row in events),
            "cannot switch accounts",
        )
        require(not self.journal("usage").items, "assignment already started")
        self.journal("assignments").write(
            "controls", binding=account.binding, label=account.label, credits=False, limit=setting
        )

    def authorized(self, account):
        self.running()
        controls = log(self, "controls")
        if not controls:
            raise Halt("check-controls")
        last = controls[-1]
        if not (
            account.enabled
            and all(e["binding"] == account.binding for e in controls)
            and account.label == last["label"]
            and last["credits"] is False
            and last["limit"] in ("10", "unavailable")
        ):
            raise Halt("account-changed")


class Capacity(space.Capacity):
    def __init__(self, store, **kwargs):
        super().__init__(store, **kwargs)
        self.installed = sum(space.measure(safe(ENV)).values()) if ENV.exists() else 0
        if ENV.exists():
            self.volumes.setdefault(str(ENV.stat().st_dev), ENV)

    def sample(self):
        categories, volumes = super().sample()
        categories["optional_environment"] = self.installed
        return categories, volumes

    def check(self, label, *args, **kwargs):
        if label in ("child-start", "export", "build-poll", "compiler-poll", "input", "upload"):
            self.store.running()
        return super().check(label, *args, **kwargs)


@contextmanager
def local(*, old=None, enrollment=None):
    plan.preflight()
    for p in (LEGACY, ROOT, previous.HOME):
        separate(p, HOME)
    creating = enrollment is not None
    require(creating == (not safe(HOME).exists()), "missing or duplicate study")
    if not creating:
        require(safe(HOME / "lock").is_file(), "lost study lock")
    with _exclusive(HOME) as held:
        result = Store(HOME, [*(old.locks if old else []), held], enrollment=enrollment)
        result.validate(idle=True)
        yield result


@contextmanager
def locked():
    with archive.locked() as old, local(old=old) as study:
        yield study, old


def enroll():
    plan.preflight()
    require(not safe(HOME).exists(), "already enrolled")
    with archive.locked() as old:
        reference = archive.historical(old)
        env = sum(space.measure(safe(ENV)).values()) if ENV.exists() else 0
        volumes = {
            str(p.stat().st_dev): space.free(p)
            for p in (HOME.parent, BASE, Path.home() / "Library", Path(os.getenv("TMPDIR", "/tmp")))
        }
        space.admit(volumes, env, 64 * space.MIB, retained=env + 64 * space.MIB)
        with local(old=old, enrollment=reference) as study:
            Capacity(study).boundary("enrolled")
            print("Enrolled once. Verified 160 historical choices and 34 fixed opportunities.")


@contextmanager
def inspect():
    """Read-only study audit. Does not create missing files or a lock."""
    with archive.locked() as old, safe(HOME / "lock").open("rb") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        study = Store(HOME, [*old.locks, lock])
        study.validate(idle=True)
        yield study, old
