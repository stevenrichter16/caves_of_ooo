"""Private reconciliation after the visible pass. Independent of the player policy."""

from itertools import groupby
from statistics import median

from . import observer, settlement, water
from .transport import keyboard
from .storage import canonical, checked_id, digest, file_hash, read, require, rows, safe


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
            cmd
            == dict(
                launch=launch,
                batch=n,
                kind=choice["kind"],
                keys=keys,
                **({"diagnostic": choice["diagnostic"]} if "diagnostic" in choice else {}),
            )
            and choice["launch"] == r["launch"] == frame["launch"] == launch
            and choice["batch"] == r["batch"] == frame["batch"] == n
            and r["status"] == "driver_completed"
            and r["keys"] == keys
            and r["stable"]
            and r["clock"] >= previous
            and file_hash(folder / f"{n}.png") == r["sha256"] == frame["frame"],
            f"bridge divergence at batch {n}",
        )
        if choice.get("protocol") == 2 or "wait" in r:
            settlement.settled(r)
            require(
                choice.get("protocol") == 2
                and frame.get("gate") == settlement.gate(r)
                and frame.get("readiness") == "settled"
                and frame.get("late") is False,
                f"wait mismatch at batch {n}",
            )
            if keys:
                info = start["info"]
                viewport = (info["width"], info["height"]) if "width" in info else None
                seen = keyboard(folder, launch, n, keys, viewport, previous, r["wait"]["start"])
                require(seen["before"]["sha256"] == consumed[n]["before"], "input view differs")
            if "width" in start["info"]:
                require(
                    "visual" in r and previous <= r["wait"]["start"],
                    "missing capture or stale clock",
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
        if "wait" in r or "gate" in frames.get(n, {}):
            settlement.settled(r)
            require(frames[n].get("gate") == settlement.gate(r), "receipt gate differs")
        require(
            (raw is None or raw.get(n) == r)
            and n not in receipts
            and n in frames
            and row["launch"] == r["launch"] == frames[n]["launch"]
            and row["choice"] == selected[n]["choice"]
            and row["key_ids"] == selected[n]["key_ids"]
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
    for field in ("ui", "slot"):
        if field in before and field in after and before[field] != after[field]:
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
            # Waiving a debt or granting credit is not evidence of payment.
            debit = event.get("drams_delta")
            if type(debit) is not int or debit >= 0 or after["drams"] - before["drams"] != debit:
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


def link_live(run, facts, records, manifest):
    """Link the launch and the two independent clocks without subtracting across them."""
    start = rows(run / "launches.jsonl")[0]
    info = start["info"]
    require(
        start["build"] == manifest["build"]
        and start["resume"] is None
        and start["build"]["game"] == manifest["game"] == manifest["config"]["game"]
        and start["build"]["bundle"] == info["bundle"]
        and info["muted"]
        and not info["batch"]
        and [info["width"], info["height"]] == manifest["viewport"],
        "manifest and actual launch differ",
    )
    if 1 in records:
        require(
            records[1]["seed"] == manifest["realized_seed"]
            and digest(canonical(records[1])) == manifest["starting_state"],
            "starting evidence mismatch",
        )
    folder = safe(run / "investigator" / checked_id(info["launch"]))
    calls = {r["step"]: r for r in rows(run / "calls.jsonl")}
    choices = {r["batch"]: r for r in rows(run / "decisions.jsonl") if r["event"] == "selected"}
    for item in facts:
        n = item["batch"]
        choice = choices[n]
        evidence = dict(
            launch=info["launch"], selected_utc=choice["utc"], key_ids=choice["key_ids"]
        )
        if item["step"] in calls:
            call = calls[item["step"]]
            evidence.update(
                presented_utc=call["presented"],
                latency=call["latency"],
                modeled_delay=call["modeled_delay"],
            )
        if choice["keys"]:
            event = read(folder / f"input.{n}")
            evidence.update(
                ui_before_queue=event["ui"],
                tick_before_queue=event["tick"],
                unity_down=event["down"],
                unity_up=event["up"],
            )
            if "before" in event:
                evidence.update(
                    pre_dispatch=event["before"], unity_queue=event["queued"], handler="unobserved"
                )
                if n - 1 in records and "wait" in records[n - 1]:
                    evidence["age_at_down"] = event["down"] - records[n - 1]["wait"]["captured"]
        if n in records:
            evidence.update(unity_capture=records[n]["clock"], ui_after=records[n]["ui"])
            if "wait" in records[n]:
                evidence.update(
                    unity_capture=records[n]["wait"]["captured"], wait=records[n]["wait"]
                )
        item["timing"] = evidence


def alternations(facts):
    """Report maximal ABAB sequences. These are flags for a reader, never player inputs."""
    result = []
    actions = [f["action"] for f in facts]
    for i in range(len(actions) - 3):
        if actions[i] == actions[i + 1] or (i and actions[i - 1] == actions[i + 1]):
            continue
        end = i + 2
        while end < len(actions) and actions[end] == actions[end - 2]:
            end += 1
        if end - i >= 4:
            result.append(
                dict(
                    first=facts[i]["step"],
                    last=facts[end - 1]["step"],
                    pattern=actions[i : i + 2],
                    count=end - i,
                )
            )
    return result


def diagnostics(run, facts, manifest):
    """Flag repeated choices for review. No judgment about success or intent."""
    calls = rows(run / "calls.jsonl")
    recent = []
    for action, group in groupby(facts, key=lambda r: r["action"]):
        chunk = list(group)
        if len(chunk) < 3:
            continue
        recent.append(
            dict(
                first=chunk[0]["step"],
                last=chunk[-1]["step"],
                action=action,
                count=len(chunk),
                unique_results=len({e["after"] for e in chunk}),
                missing=sum(e["evidence"] == "unknown" for e in chunk),
                observed_changes=sum(bool(e["effects"]) for e in chunk),
                position_changes=sum(
                    any(f["kind"] in ("zone", "x", "y") for f in e["effects"]) for e in chunk
                ),
                tick_advances=sum(
                    any(f["kind"] == "tick" and f["after"] > f["before"] for f in e["effects"])
                    for e in chunk
                ),
            )
        )
    result = dict(
        game=manifest["game"],
        simulator=manifest["simulator"],
        seed=manifest["realized_seed"],
        viewport=manifest["viewport"],
        profile=manifest["profile"],
        pauses=sum(e["action"]["kind"] == "pause" for e in facts),
        repeats=recent,
    )
    if manifest.get("layout") == "turns":
        result["layout"] = "turns"
    if "context" in manifest:
        result["context"] = manifest["context"]
    if "pilot_assignment" in manifest:
        result["alternations"] = alternations(facts)
    if calls:
        seconds = [r["latency"] for r in calls]
        result.update(
            model=manifest["config"]["model"],
            median_latency=median(seconds),
            max_latency=max(seconds),
            input_tokens=sum(r["usage"]["input"] for r in calls),
            output_tokens=sum(r["usage"]["output"] for r in calls),
        )
    return result


def examine(run, sequence):
    sealed = observer.verify(run / "observer", sequence)
    records = sources(run)
    facts = timeline(sealed, records)
    manifest = read(run / "manifest.json")
    if "sha256" in manifest.get("build", {}):
        link_live(run, facts, records, manifest)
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
    if "resources" in manifest:
        summary["diagnostics"] = diagnostics(run, facts, manifest)
    if "withheld" in manifest:
        summary["withheld"] = manifest["withheld"]
    if manifest["mode"] == "guided":
        if "study" in manifest:
            summary["study"] = manifest["study"]
        if "study" in manifest or (run / "investigator/operator.jsonl").exists():
            summary["water"] = water.evaluate(run, records, len(facts))
    return summary
