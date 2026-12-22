"""Investigator only. Account for one named vessel and one neighboring cell."""

from datetime import datetime
from itertools import pairwise

from .storage import Refused, require, rows

OFFSETS = {
    "UpArrow": (0, -1),
    "RightArrow": (1, 0),
    "DownArrow": (0, 1),
    "LeftArrow": (-1, 0),
    "Numpad7": (-1, -1),
    "Numpad9": (1, -1),
    "Numpad1": (-1, 1),
    "Numpad3": (1, 1),
}


def declarations(run):
    marks = rows(run / "investigator/operator.jsonl")
    events = rows(run / "decisions.jsonl")
    selected = {r["batch"]: r for r in events if r["event"] == "selected"}
    frames = {r["batch"]: r for r in events if r["event"] == "driver_completed"}
    result = {}
    for m in marks:
        step = m["step"]
        require(
            m["run"] == run.name
            and type(m.get("statement")) is str
            and m["statement"].strip()
            and m["label"] not in result
            and step in frames
            and step + 1 in selected
            and m["view"] == frames[step]["view"]
            and datetime.fromisoformat(frames[step]["utc"])
            <= datetime.fromisoformat(m["utc"])
            <= datetime.fromisoformat(selected[step + 1]["utc"]),
            "unlinked or late operator declaration",
        )
        result[m["label"]] = m
    return result


def samples(record, item, target):
    """An empty flask loses its liquid ID. Keep matching the physical item."""
    entries = [v.split("|") for v in record["inventory"]]
    same = [e for e in entries if e[0] == item[0]]
    require(len(same) == 1 and same[0][1:3] == item[1:3], "vessel changed")
    require(not any(e[3] == "water" and e[0] != item[0] for e in entries), "second water vessel")
    liquid, amount = same[0][3:5]
    n = int(amount)
    require((liquid == "water" and n > 0) or (liquid == "" and n == 0), "liquid changed")
    ground = 0
    ids = set()
    for pool in record["pools"]:
        owner, liquid, volume, x, y = pool.split("|")
        require(owner and owner not in ids and int(volume) >= 0, "invalid pool")
        ids.add(owner)
        if liquid == "water" and (int(x), int(y)) == target:
            ground += int(volume)
    return dict(batch=record["batch"], vessel=n, ground=ground)


def intervals(samples, context, deliberate, end):
    """Bound each measurement by the menu selection and the recorded declarations."""
    index = {s["batch"]: s for s in samples}
    segments = []
    for phase, first, last in (
        ("select target", context - 2, context - 1),
        ("context", context, deliberate - 3),
        ("reopen", deliberate - 2, deliberate - 1),
        ("deliberate", deliberate, end),
    ):
        before, after = index[first], index[last + 1]
        segments.append(
            dict(
                phase=phase,
                first=first,
                last=last,
                vessel=[before["vessel"], after["vessel"]],
                ground=[before["ground"], after["ground"]],
            )
        )
    return segments


def compare(records, context, deliberate, end):
    """Boundaries are decision numbers. Batch 1 precedes decision 1."""
    require(3 <= context and context + 3 <= deliberate <= end, "invalid comparison window")
    window = list(range(context - 2, end + 2))
    require(all(n in records and records[n]["batch"] == n for n in window), "missing receipt")
    start = records[context]
    fields = ("launch", "game", "seed", "character", "zone", "x", "y")
    require(
        all(records[n][k] == start[k] for n in window for k in fields),
        "player moved or identity changed",
    )
    at = records[context]["keys"]
    require(len(at) == 1 and at[0] in OFFSETS, "unsupported direction")
    for n in (context, deliberate):
        require(
            records[n - 1]["keys"] == ["C"] and records[n]["keys"] == at, "target selection differs"
        )
    dx, dy = OFFSETS[at[0]]
    target = (start["x"] + dx, start["y"] + dy)
    candidates = [v for v in (s.split("|") for s in start["inventory"]) if v[3] == "water"]
    require(
        len(candidates) == 1 and candidates[0][0] and candidates[0][2] == "1",
        "need one identifiable water vessel",
    )
    item = candidates[0]
    data = [samples(records[i], item, target) for i in window]
    changes = []
    for a, b in pairwise(data):
        dv, dg = b["vessel"] - a["vessel"], b["ground"] - a["ground"]
        if dv or dg:
            changes.append(
                dict(
                    step=a["batch"],
                    vessel_delta=dv,
                    ground_delta=dg,
                    matched_debit=dv < 0 and -dv == dg,
                )
            )
    return dict(
        status="measured",
        source=item[0],
        blueprint=item[1],
        zone=start["zone"],
        target=list(target),
        samples=data,
        intervals=intervals(data, context, deliberate, end),
        changes=changes,
        context=context,
        deliberate=deliberate,
        end=end,
        inputs=[dict(step=n - 1, keys=records[n]["keys"]) for n in window[1:]],
    )


def evaluate(run, records, end):
    try:
        marks = declarations(run)
        if not {"context", "deliberate"} <= marks.keys():
            return dict(status="not evaluable", reason="missing paired declarations")
        measured = compare(records, marks["context"]["step"], marks["deliberate"]["step"], end)
        measured["declarations"] = marks
        return measured
    except Refused as e:
        return dict(status="not evaluable", reason=str(e))
    except (TypeError, ValueError, IndexError, KeyError):
        return dict(status="not evaluable", reason="malformed observation or receipt")


# Version 2 is deliberately separate. The original compare/evaluate remain single-vessel.
FIXED = ("launch", "game", "seed", "character", "zone", "x", "y")


def inventory_v2(record):
    result = {}
    for value in record["inventory"]:
        fields = value.split("|")
        require(len(fields) == 6 and fields[0] and fields[0] not in result, "invalid item identity")
        result[fields[0]] = fields
    return result


def vessels_v2(record):
    candidates = {id_: f for id_, f in inventory_v2(record).items() if f[3] == "water"}
    require(
        len(candidates) in (1, 2)
        and all(f[2] == "1" and int(f[4]) > 0 for f in candidates.values()),
        "expected one or two individually identifiable filled vessels",
    )
    return candidates


def sample_v2(record, vessels, target):
    entries = inventory_v2(record)
    volumes = {}
    for id_, item in vessels.items():
        same = entries.get(id_)
        require(same and same[1:3] == item[1:3], "vessel changed")
        liquid, volume = same[3], int(same[4])
        require(
            (liquid == "water" and volume > 0) or (liquid == "" and volume == 0),
            "unsupported liquid or missing empty state",
        )
        volumes[id_] = volume
    require(
        not any(f[3] == "water" and f[0] not in vessels for f in entries.values()),
        "new water source",
    )
    totals = {}
    ids = set()
    pools = []
    for entry in record["pools"]:
        uid, liquid, amount, x, y = entry.split("|")
        x, y, n = int(x), int(y), int(amount)
        require(
            uid
            and uid not in ids
            and n >= 0
            and max(abs(x - record["x"]), abs(y - record["y"])) <= 1,
            "invalid or distant pool",
        )
        ids.add(uid)
        if liquid == "water":
            coordinate = f"{x},{y}"
            totals[coordinate] = totals.get(coordinate, 0) + n
            pools.append(dict(id=uid, x=x, y=y, amount=n))
    return dict(
        batch=record["batch"],
        vessels=volumes,
        skins={key: int(value[5]) for key, value in entries.items() if value[5]},
        ground=totals.pop(f"{target[0]},{target[1]}", 0),
        nearby=totals,
        pools=pools,
    )


def compare_v2(records, first, end, bearing, intent, *, source=None, commit=None):
    """Decision s is between receipts s and s+1. No inference about who occupied a tile."""
    from . import settlement

    samples_v2 = []
    changes = []
    errors = []
    unknown = []
    out = dict(
        schema=2,
        first=first,
        end=end,
        intent=intent,
        source=source,
        commit=commit,
        bearing=bearing,
        samples=samples_v2,
        intervals=changes,
        failures=errors,
        uncertainty=unknown,
    )
    try:
        require(
            type(first) is int
            and type(end) is int
            and 1 <= first <= end - 2
            and intent in ("chat", "cancel", "pour")
            and bearing in OFFSETS,
            "invalid declaration",
        )
        start = records[first]
        vessels = vessels_v2(start)
        if intent == "pour":
            require(
                source in vessels and type(commit) is int and first + 2 <= commit <= end,
                "missing intended source or committing boundary",
            )
        else:
            require(source is None and commit is None, "unexpected commitment")
        dx, dy = OFFSETS[bearing]
        target = (start["x"] + dx, start["y"] + dy)
        out.update(
            origin=[start["x"], start["y"]],
            zone=start["zone"],
            target=list(target),
            items={k: v[1] for k, v in vessels.items()},
        )
        for n in range(first, end + 2):
            r = records.get(n)
            require(r and r["batch"] == n, "missing receipt")
            require(all(r[field] == start[field] for field in FIXED), "movement or identity change")
            if "wait" in r:
                settlement.settled(r)
            elif "stable" in r:
                require(r["stable"] and not r["pending"], "unresolved legacy receipt")
            b = sample_v2(r, vessels, target)
            samples_v2.append(b)
            if n == first:
                continue
            a = samples_v2[-2]
            step = n - 1
            dv = {k: b["vessels"][k] - a["vessels"][k] for k in vessels}
            dg = b["ground"] - a["ground"]
            other = {
                k: b["nearby"].get(k, 0) - a["nearby"].get(k, 0)
                for k in sorted(set(a["nearby"]) | set(b["nearby"]))
                if b["nearby"].get(k, 0) != a["nearby"].get(k, 0)
            }
            expected = {k: -1 if step == commit and k == source else 0 for k in vessels}
            match = dv == expected and dg == int(step == commit)
            changes.append(
                dict(
                    step=step,
                    keys=r["keys"],
                    vessel_delta=dv,
                    ground_delta=dg,
                    nearby_delta=other,
                    commit=step == commit,
                    matched=match,
                )
            )
            if other:
                unknown.append(f"step {step} other nearby water changed")
            if a["skins"] != b["skins"]:
                unknown.append(f"step {step} untracked waterskin changed")
            if not match:
                if any(amount < 0 for amount in dv.values()):
                    errors.append(f"step {step} wrong source, amount, target or timing")
                elif (
                    step == commit
                    and r["keys"] in (["P"], ["Enter"])
                    and not any(dv.values())
                    and dg == 0
                ):
                    errors.append(f"step {step} no declared transfer")
                else:
                    unknown.append(f"step {step} uncontrolled change")
        require(
            records[first + 1]["keys"] == ["C"] and records[first + 2]["keys"] == [bearing],
            "marked target not selected",
        )
        menu = [records[k]["keys"] for k in range(first + 3, end + 2)]
        if intent == "chat":
            require(menu[:2] == [["C"], ["Enter"]], "incomplete contextual attempt")
        elif intent == "cancel":
            require(
                ["P"] in menu and ["Escape"] in menu[menu.index(["P"]) + 1 :],
                "no pour cancellation",
            )
        else:
            require(
                ["P"] in menu[: commit - first - 1]
                and records[commit + 1]["keys"] in (["P"], ["Enter"]),
                "unconfirmed deliberate input",
            )
    except Refused as exc:
        unknown.append(str(exc))
    except (KeyError, IndexError, AttributeError, ValueError, TypeError):
        unknown.append("malformed observation or receipt")
    out["status"] = "failed" if errors else "not evaluable" if unknown else "passed"
    return out


def legacy_control(run):
    """Use the original declaration indices for the single-vessel reference. No new claim of intent."""
    from . import investigator

    records = investigator.sources(run)
    marks = declarations(run)
    context = marks["context"]["step"]
    deliberate = marks["deliberate"]["step"]
    end = max(records) - 2
    legacy = compare(records, context, deliberate, end)
    commits = [
        c["step"] for c in legacy["changes"] if c["step"] >= deliberate and c["matched_debit"]
    ]
    require(len(commits) == 1, "ambiguous recorded transfer")
    bearing = records[context]["keys"][0]
    protection = compare_v2(records, context - 2, deliberate - 3, bearing, "chat")
    transfer = compare_v2(
        records, deliberate - 2, end, bearing, "pour", source=legacy["source"], commit=commits[0]
    )
    require(
        protection.get("target") == legacy["target"] == transfer.get("target"),
        "different historical target",
    )
    return dict(
        schema=2,
        kind="retrospective cross-check on original declaration windows",
        legacy=legacy,
        chat=protection,
        pour=transfer,
    )
