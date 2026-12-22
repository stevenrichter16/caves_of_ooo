"""Wait for build-side compiler handles. Never signal an unidentified daemon.

The isolation export can be adopted only before *any* player launch or domain.
This preserves the original private launcher and both exact application hashes.
"""

import time
from contextlib import contextmanager
from datetime import UTC, datetime
from player_sim.storage import checked_id, read, require, Refused, safe
from . import launcher, retire
from .space import MIB, GIB, measure
from .design import PLAN


def wait_idle(guard, store, folder, space, deadline):
    waiting = False
    while True:
        try:
            guard(store, folder)
            return
        except Refused as exc:
            if str(exc) != "build artifacts may still be open":
                raise
        if not waiting:
            print("Waiting for remaining compiler handles under the private export", flush=True)
            waiting = True
        space.check("compiler-poll", monitor=True)
        require(time.monotonic() + 10 < deadline, "compiler still owns export")
        time.sleep(10)


@contextmanager
def compiler_barrier(space):
    """The original no-open-files predicate must pass, including on the last poll."""
    guard = launcher.guard_workers
    deadline = time.monotonic() + PLAN["limits"]["build_seconds"]

    def wait(store, folder):
        wait_idle(guard, store, folder, space, deadline)

    launcher.guard_workers = wait
    try:
        yield
    finally:
        launcher.guard_workers = guard


def unused_pair(store):
    store.validate(idle=True)
    folder, spec = retire.registered(store, "isolation")
    rows = store.journal("assignments").items
    require(
        [r["kind"] for r in rows] == ["enrolled", "opened", "builder_tmp"]
        and rows[1]["data"]["unit"] == "isolation"
        and rows[2]["data"]["parent"] == folder.name
        and [r["kind"] for r in store.journal("cleanup").items] == ["register", "created"]
        and not store.journal("finance").items
        and not safe(launcher.mac.isolation_key(launcher.CFG)).exists(),
        "isolation no longer unused",
    )
    names = {v.split("/")[0] for v in spec["items"]}
    require(
        len(spec["tokens"]) == 2 and {p.name for p in folder.iterdir()} == names | {"unit.json"},
        "unexpected isolation artifacts or previous launch",
    )
    tmp = safe(store.home / checked_id(rows[2]["data"]["directory"]))
    require(tmp.is_dir(), "missing registered temporary folder")
    return folder, spec, tmp


def resume_before_launch(store, space):
    folder, spec, tmp = unused_pair(store)
    (reservation,) = [r for r in space.log.items if r["kind"] == "isolation"]
    start = datetime.fromisoformat(reservation["utc"])
    remaining = PLAN["limits"]["build_seconds"] - (datetime.now(UTC) - start).total_seconds()
    require(remaining > 0, "build time exhausted")
    deadline = time.monotonic() + remaining
    space.start = reservation["data"]["used"]
    space.reserved = reservation["data"]["additional"]
    space.check("isolation-reconcile", GIB, monitor=True, announce=True)
    for directory in (folder, tmp):
        wait_idle(launcher.guard_workers, store, directory, space, deadline)
    checked = {}
    apps = []
    for token in spec["tokens"]:
        app = read(folder / token / "build.json")
        require(app["bundle"] == launcher.build.PREFIX + token, "changed isolation domain")
        launcher.build.fresh(app["bundle"], app["product"])
        launcher.build_review.inspect(app, launcher.CFG, checked)
        apps.append(app)
    unused_pair(store)
    launcher.guard_workers(store, folder)
    launcher.guard_workers(store, tmp)
    space.check("manifest", 128 * MIB)
    retire.bind(store, "isolation")
    for item in read(folder / "retire.json")["items"]:
        p = folder / item["path"]
        if p.is_dir():
            space.known[p] = sum(measure(p).values()) + max(
                p.stat().st_blocks * 512, p.stat().st_size
            )
    space.check("built", GIB, announce=True)

    def supply(owner, meter, key, count):
        require(
            owner is store and meter is space and key == "isolation" and count == 2,
            "unexpected build consumer",
        )
        return folder, apps

    def prior(label, *, builds, evidence):
        require((label, builds, evidence) == ("isolation", 2, GIB), "phase changed")
        space.check("isolation-adopt", GIB, monitor=True, announce=True)

    store.journal("assignments").write("unlaunched_verified", apps=[a["sha256"] for a in apps])
    # Reuse just the export and its active allocation, never a launch or command.
    create = launcher.create
    launcher.create, space.phase = supply, prior
    try:
        return launcher.isolate(store, space)
    finally:
        launcher.create = create
        del space.phase
