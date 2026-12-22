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
