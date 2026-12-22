"""Private reconciliation after the visible pass. Independent of the player policy."""

from . import observer, water
from .storage import checked_id, file_hash, read, require, rows, safe


def audit_driver(run):
    """Cross-check original bridge artifacts, without touching a process or current saves."""
    launches = rows(run / "launches.jsonl")
    require(
        len(launches) == 2
        and launches[0]["event"] == "start"
        and launches[1]["event"] == "exit"
        and launches[1]["code"] == 0
        and launches[0]["pid"] == launches[1]["pid"],
        "missing clean lifecycle",
    )
    start = launches[0]
    launch = checked_id(start["info"]["launch"])
    folder = safe(run / "investigator" / launch)
    require(
        start["run"] == run.name
        and start["keys"] == str(folder)
        and read(folder / "launch.json")
        == {k: v for k, v in start.items() if k not in ("pid", "event")}
        and read(folder / "ready") == dict(start["info"], pid=start["pid"])
        and safe(folder / "background").read_text() == f"{start['pid']} {launch}",
        "startup evidence mismatch",
    )
    journal = rows(run / "decisions.jsonl")
    selected = [r for r in journal if r["event"] == "selected"]
    completed = [r for r in journal if r["event"] == "driver_completed"]
    consumed = {r["batch"]: r for r in journal if r["event"] == "consumed"}
    require(
        selected
        and selected[0]["kind"] == "capture"
        and selected[-1]["kind"] == "quit"
        and len(selected) == len(completed)
        and {p.name for p in folder.glob("done.*")}
        == {f"done.{n}" for n in range(1, len(selected) + 1)}
        and {p.name for p in folder.glob("command.*")}
        == {f"command.{n}" for n in range(1, len(selected) + 1)}
        and {p.name for p in folder.glob("input.*")}
        == {f"input.{r['batch']}" for r in selected if r["keys"]},
        "incomplete raw sequence",
    )
    previous = 0
    result = {}
    for n, (choice, frame) in enumerate(zip(selected, completed, strict=True), 1):
        cmd = read(folder / f"command.{n}")
        r = read(folder / f"done.{n}")
        keys = choice["keys"]
        require(
            cmd == dict(launch=launch, batch=n, kind=choice["kind"], keys=keys)
            and choice["launch"] == r["launch"] == frame["launch"] == launch
            and choice["batch"] == r["batch"] == frame["batch"] == n
            and r["keys"] == keys
            and r["stable"]
            and r["clock"] >= previous
            and file_hash(folder / f"{n}.png") == r["sha256"] == frame["frame"],
            f"bridge divergence at batch {n}",
        )
        if keys:
            input_event = read(folder / f"input.{n}")
            require(
                input_event["launch"] == launch
                and input_event["batch"] == n
                and input_event["keys"] == keys
                and input_event["pressed"]
                and input_event["released"]
                and consumed[n]["down"] == input_event["down"]
                and consumed[n]["up"] == input_event["up"]
                and previous <= input_event["down"] <= input_event["up"] <= r["clock"],
                f"input disagreement at batch {n}",
            )
        previous = r["clock"]
        result[n] = r
    return result


def sources(run):
    """Join by launch and batch. A missing engine record is not a negative observation."""
    events = rows(run / "decisions.jsonl")
    frames = {r["batch"]: r for r in events if r["event"] == "driver_completed"}
    selected = {r["batch"]: r for r in events if r["event"] == "selected"}
    manifest = run / "manifest.json"
    built = manifest.is_file() and "sha256" in read(manifest).get("build", {})
    raw = audit_driver(run) if built or (run / "launches.jsonl").is_file() else None
    receipts = {}
    for row in rows(run / "investigator/receipts.jsonl"):
        n, r = row["batch"], row["receipt"]
        require(
            (raw is None or raw.get(n) == r)
            and n not in receipts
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


def timeline(sealed, records):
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
    sealed = observer.verify(run / "observer", sequence)
    records = sources(run)
    facts = timeline(sealed, records)
    manifest = read(run / "manifest.json")
    summary = dict(
        run=run.name,
        schema=1,
        evidence=manifest["evidence"],
        exit=manifest["exit"],
        actions=len(facts),
        unknown=sum(r["evidence"] == "unknown" for r in facts),
        usage=manifest.get("resources", {}),
        timeline=facts,
    )
    if manifest["mode"] == "guided" and (run / "investigator/operator.jsonl").exists():
        summary["water"] = water.evaluate(run, records, len(facts))
    return summary
