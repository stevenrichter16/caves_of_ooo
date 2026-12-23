"""Independent, source-first accounting. This module neither plays nor rebuilds requests."""

import math
from collections import Counter, defaultdict
from datetime import datetime
from statistics import median

from player_sim.storage import canonical, checked_id, digest, file_hash, read, require, rows, safe

from . import history, plan


def spread(values):
    data = sorted(values)
    require(all(math.isfinite(x) and x >= 0 for x in data), "invalid interval")
    return dict(
        n=len(data),
        median=median(data) if data else None,
        p90=data[math.ceil(0.9 * len(data)) - 1] if data else None,
    )


def host(start, end):
    return (
        datetime.fromisoformat(end["utc"]) - datetime.fromisoformat(start["utc"])
    ).total_seconds()


def calls(st):
    """Read the disk journals without importing the grant controller."""
    attempts = {}
    skipped = {}
    results = {}
    order = []
    totals = Counter()
    by = defaultdict(Counter)
    samples = defaultdict(list)
    pending = None
    stages = rows(st.home / "usage.jsonl")
    for event in stages:
        kind = event["kind"]
        d = event["data"]
        if kind not in ("intent", "receipt", "skip"):
            continue
        slot = plan.BY_ID[d["slot"]]
        s = slot.id
        if kind != "receipt":
            require(
                len(order) < len(plan.SLOTS) and slot == plan.SLOTS[len(order)] and pending is None,
                "assignment order",
            )
            order.append(s)
        if kind == "skip":
            skipped[s] = d["reason"]
        elif kind == "intent":
            attempts[s] = d
            by[slot.role]["attempted"] += 1
            pending = s
        else:
            require(pending == s and s not in results, "orphan receipt")
            pending = None
            r = read(st.home / "receipts" / (s + ".json"))
            v = r["result"]
            total = (v.get("usage") or {}).get("total_tokens")
            require(
                digest(canonical(r)) == d["hash"]
                and r["packet"] == attempts[s]["payload"]
                and total == d["tokens"]
                and v["fault"] == d["fault"]
                and math.isclose(r["duration"], r["completed"] - r["dispatched_check"])
                and math.isclose(r["decision_seconds"], r["completed"] - r["started"])
                and r["started"] <= r["dispatched_check"] <= r["completed"],
                "recount mismatch",
            )
            bucket = by[slot.role]
            if total is None:
                bucket["unknown"] += 1
            else:
                bucket["tokens"] += total
            bucket["failed" if v["fault"] else "successful"] += 1
            samples[slot.role].append(r["duration"])
            results[s] = r
    if pending:
        by[plan.BY_ID[pending].role]["unknown"] += 1
    for values in by.values():
        totals.update(values)
    require(
        {p.name for p in (st.home / "receipts").iterdir()} == {s + ".json" for s in results},
        "unbound receipt file",
    )
    detail = {
        role: dict(
            assigned=limit,
            attempted=by[role]["attempted"],
            success=by[role]["successful"],
            failed=by[role]["failed"],
            unknown=by[role]["unknown"],
            known_tokens=by[role]["tokens"],
            inference=spread(samples[role]),
        )
        for role, limit in plan.PLAN["roles"].items()
    }
    return (
        dict(
            spent=len(attempts),
            skipped=len(skipped),
            outstanding=int(pending is not None),
            failures=totals["failed"],
            successes=totals["successful"],
            unfilled=len(plan.SLOTS) - len(order),
            known_tokens=totals["tokens"],
            unknown=totals["unknown"],
            roles=detail,
        ),
        results,
    )


def binding(key, record):
    if not record:
        return None
    return history.binding(
        key,
        record["options"],
        record["cursor"],
        record["revealing"],
        first=record["offset"],
        visible=record["visible"],
        offer=record["offer"],
        reviewing=record["review"],
        esc=record["escape"],
        page=record["page"] + 1,
        pages=record["pages"],
    )


def press(directory, n):
    pre = read(directory / f"done.{n - 1}")
    final = read(directory / f"done.{n}")
    cmd = read(directory / f"command.{n}")
    details = read(directory / f"evidence.{n}")
    require(
        cmd["keys"] == final["keys"]
        and cmd["batch"] == n
        and cmd["launch"] == final["launch"] == pre["launch"] == details["launch"],
        "event order",
    )
    intervals = dict(settlement=final["wait"]["captured"] - final["wait"]["start"])
    dialog = None
    if cmd["kind"] == "tap":
        p = read(directory / f"input.{n}")
        require(
            p["keys"] == cmd["keys"]
            and p["pressed"]
            and p["released"]
            and p["launch"] == cmd["launch"]
            and p["batch"] == n
            and p["before"]["sha256"] == file_hash(directory / f"before.{n}.png"),
            "press receipt",
        )
        start = pre["visual"]["at"]
        intervals.update(
            capture_to_key=p["down"] - start,
            pre_key_gap=p["down"] - p["before"]["at"],
            capture_to_last_sample=p["before"]["at"] - start,
            press=p["up"] - p["down"],
            key_to_result=final["visual"]["at"] - p["down"],
        )
        if n > 2:
            initial = read(directory / f"evidence.{n - 1}")
            if initial["hasDialogue"] or details["hasHandler"]:
                viewed = initial.get("dialogue") if initial["hasDialogue"] else None
                handled = details.get("handler") if details["hasHandler"] else None
                key = cmd["keys"][-1]
                before = binding(key, viewed)
                effective = binding(key, handled)
                status = history.classify(before, effective, sample=bool(viewed and handled))
                dialog = dict(
                    key="+".join(cmd["keys"]),
                    before=before,
                    effective=effective,
                    classification=status,
                    viewed_revealing=viewed and viewed["revealing"],
                    handler_revealing=handled and handled["revealing"],
                    remaining_glyphs=(viewed["total"] - viewed["count"]) if viewed else None,
                    display=pre["ui"],
                    last_sample=p["before"]["ui"],
                    result=final["ui"],
                    at_handler=handled["at"] - start if handled else None,
                )
    require(all(v >= 0 and math.isfinite(v) for v in intervals.values()), "negative timing")
    return cmd, intervals, dialog


def native_run(run, results):
    """Count from original commands, separate the public prefix from controlled setup."""
    start, end = rows(run / "launches.jsonl")
    require(end["code"] == 0 and start["pid"] == end["pid"], "unclean launch")
    directory = safe(run / "investigator" / checked_id(start["info"]["launch"]))
    n = len(list(directory.glob("command.*")))
    delivered, planned, dialogs = [], [], []
    scripted = 0
    handoff = None
    for i in range(2, n):
        cmd, timing, d = press(directory, i)
        path = directory / f"setup.{i}"
        if path.exists():
            require(not handoff, "scripting after exposure")
            if read(path)["kind"] == "start":
                handoff = i
            scripted += int(cmd["kind"] == "tap")
        else:
            require(handoff and cmd["kind"] in ("pause", "tap"), "unassigned dispatch")
            delivered.append(dict(batch=i, kind=cmd["kind"], keys=cmd["keys"], intervals=timing))
        if d:
            dialogs.append(dict(batch=i, scripted=not handoff or i <= handoff, **d))
    if not handoff:
        return dict(scripted=scripted, dialogue=dialogs, delivered=0, physical=0, pauses=0, stops=0)
    decisions = rows(run / "player/events.jsonl")
    intervals = defaultdict(list)
    calls = []
    control = []
    stops = 0
    interruptions = 0
    position = 0
    for event in decisions:
        name = event["event"]
        if name == "view":
            slot = event["slot"]
            require(
                slot in results
                and results[slot]["packet"]["inputs"]["history"] == event["history"],
                "missing call association",
            )
            calls.append(slot)
            begin = event
            intervals["inference"].append(results[slot]["duration"])
        elif name == "decision":
            answer = results[event["slot"]]["result"]["action"]
            selected = [dict(kind=answer["kind"], keys=answer["keys"]), *answer.get("then", [])]
            require(
                event["commitment"] == selected and answer.get("intention") == event["intention"],
                "commitment changed",
            )
            planned.extend(selected)
            control = selected.copy()
            intervals["total_decision"].append(host(begin, event))
        elif name == "select":
            require(control.pop(0) == event["action"], "unexpected selection")
            actual = delivered[position]
            position += 1
            require(
                actual["batch"] == event["batch"]
                and actual["keys"] == event["action"]["keys"]
                and actual["kind"] == event["action"]["kind"],
                "dispatch and selected key differ",
            )
            actual["matched"] = True
            for k, v in actual["intervals"].items():
                intervals[k].append(v)
        elif name == "stop":
            require(control == [dict(kind="stop", keys=[])], "unrecorded stop")
            stops += 1
        elif name == "interrupt":
            require(control == event["discarded"], "discarded tail")
            interruptions += 1
            control = []
    require(all(x.get("matched") for x in delivered), "extra key")
    values = [(results[s]["result"].get("usage") or {}).get("total_tokens") for s in calls]
    return dict(
        scripted=scripted,
        dialogue=dialogs,
        attempts=len(calls),
        calls=calls,
        delivered=len(delivered),
        physical=sum(x["kind"] == "tap" for x in delivered),
        pauses=sum(x["kind"] == "pause" for x in delivered),
        stops=stops,
        elapsed_seconds=host(start, end),
        selected=len(planned),
        interruptions=interruptions,
        usage_known=sum(v for v in values if v is not None),
        unknown=sum(v is None for v in values),
        intervals={k: spread(v) for k, v in intervals.items()},
    )


def accounting(st, book):
    data, results = calls(st)
    summary = book.summary()
    require(all(v == summary[k] for k, v in data.items() if k != "roles"), "counts disagree")
    counted = []
    runs = {}
    bundles = []
    total = 0
    commands = 0
    for event in rows(st.home / "cleanup.jsonl"):
        if event["kind"] != "register":
            continue
        spec = event["data"]["spec"]
        bundles.extend(spec["tokens"])
        base = st.home / checked_id(spec["directory"])
        for path in sorted(base.glob("*/launches.jsonl")):
            run = path.parent
            total += 1
            if event["data"]["unit"] == "isolation":
                commands += len(
                    [e for e in rows(run / "decisions.jsonl") if e["event"] == "consumed"]
                )
                continue
            require(run.name not in runs, "duplicate run")
            counted_run = native_run(run, results)
            rec = read(run / "record.json")
            if rec["played"] is not None:
                p = rec["played"]
                require(
                    all(counted_run[k] == p[k] for k in ("delivered", "physical", "pauses"))
                    and counted_run.get("attempts", 0) == p["attempted"]
                    and (p["end"] == "voluntary-stop") == bool(counted_run["stops"]),
                    "life totals disagree",
                )
                counted.extend(counted_run.get("calls", []))
            commands += counted_run["scripted"] + counted_run["physical"]
            runs[run.name] = counted_run
    dynamic = {k for k in book.attempts if plan.BY_ID[k].block >= 3}
    require(
        len(set(bundles)) == len(bundles)
        and len(counted) == len(set(counted))
        and set(counted) == dynamic,
        "unassigned call or reused app",
    )
    return dict(usage=data, runs=runs, launches=total, products=len(bundles), physical=commands)
