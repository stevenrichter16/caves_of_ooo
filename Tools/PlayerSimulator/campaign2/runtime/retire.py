"""Register batches against the Campaign 2 roster. All retirement uses the reviewed walker."""

from player_sim.storage import atomic, new_dir, require, uid
from sixway.retire import allowed
from sixway.retire import bind as bind
from sixway.store import identity

from .. import operations


def enroll_build(store, key, count):
    store.validate(idle=True)
    events = store.journal("cleanup")
    opened = [r["data"]["unit"] for r in events.items if r["kind"] == "register"]
    retired = [r["data"]["unit"] for r in events.items if r["kind"] == "retired"]
    require(
        key in operations.UNITS
        and count == operations.count(key)
        and opened == retired
        and list(operations.UNITS)[: len(opened) + 1] == [*opened, key]
        and not list((store.home / "quarantine").iterdir()),
        "unassigned, repeated or active export",
    )
    spec = dict(
        directory=("iso-" if key == "isolation" else "build-") + uid(),
        owner=store.owner,
        tokens=["s" + uid() for _ in range(count)],
        last="campaign 2 full replay",
    )
    spec["items"] = allowed(spec["tokens"])
    events.write("register", unit=key, spec=spec)
    folder = new_dir(store.home / spec["directory"])
    atomic(folder / "unit.json", spec)
    new_dir(folder / "scratch")
    events.write("created", unit=key, inode=identity(folder))
    return folder, spec["tokens"]
