"""Private reconciliation after the visible pass. Independent of the player policy."""

from . import observer
from .storage import read, require, rows


def sources(run):
    """Join by launch and batch. A missing engine record is not a negative observation."""
    events = rows(run / "decisions.jsonl")
    frames = {r["batch"]: r for r in events if r["event"] == "driver_completed"}
    selected = {r["batch"]: r for r in events if r["event"] == "selected"}
    receipts = {}
    for row in rows(run / "investigator/receipts.jsonl"):
        n, r = row["batch"], row["receipt"]
        require(
            n not in receipts
            and n in frames
            and row["launch"] == r["launch"] == frames[n]["launch"]
            and row["choice"] == selected[n]["choice"]
            and n == r["batch"]
            and r["sha256"] == frames[n]["frame"]
            and r["keys"] == selected[n]["keys"]
            and r["status"] == "driver_completed"
            and r["stable"],
            "receipt mismatch",
        )
        receipts[n] = r
    return receipts


def volume(r):
    items = [x.split("|") for x in r["inventory"]]
    pools = [x.split("|") for x in r["pools"]]
    return dict(
        flask=sum(int(x[4] or 0) for x in items if x[3] == "water"),
        skin=sum(int(x[5] or 0) for x in items),
        local_water=sum(int(x[2]) for x in pools if x[1] == "water"),
    )


def effects(before, after):
    if before is None or after is None:
        return []
    if not all(before[k] == after[k] for k in ("game", "seed", "character")):
        return [{"kind": "identity_change"}]
    changes = []
    for field in ("drams", "hp", "tick", "zone", "x", "y"):
        if before[field] != after[field]:
            changes.append(dict(kind=field, before=before[field], after=after[field]))
    a, b = volume(before), volume(after)
    for field in a:
        if a[field] != b[field]:
            changes.append(dict(kind=field, before=a[field], after=b[field]))
    if before["inventory"] != after["inventory"]:
        changes.append(dict(kind="inventory_change"))
    # Event causes require an explicit event receipt. Never infer a killer from HP.
    for event in after.get("events", []):
        if event["kind"] == "debt_settled":
            if after["drams"] - before["drams"] != event["drams_delta"]:
                continue
        changes.append(event)
    return changes


def timeline(run, sequence):
    sealed = observer.verify(run / "observer", sequence)
    records = sources(run)
    result = []
    for item in sealed["evidence"]:
        n = item["batch"]
        before, after = records.get(n - 1), records.get(n)
        changes = effects(before, after)
        payment = any(e["kind"] == "debt_settled" for e in changes)
        complete = before is not None and after is not None
        result.append(
            dict(
                **item,
                evidence="verified" if complete else "unknown",
                effects=changes,
                receipt_batches=[n - 1, n] if complete else [],
                conclusion="payment confirmed, intent unknown" if payment else "",
                tick=after["tick"] if complete else None,
            )
        )
    return result


def examine(run, sequence):
    facts = timeline(run, sequence)
    manifest = read(run / "manifest.json")
    return dict(
        run=run.name,
        schema=1,
        evidence=manifest["evidence"],
        exit=manifest["exit"],
        actions=len(facts),
        unknown=sum(r["evidence"] == "unknown" for r in facts),
        usage=manifest.get("resources", {}),
        timeline=facts,
    )
