"""Sanitized aggregate from independently verified launches, without private identifiers."""

from collections import Counter
from itertools import combinations

from player_sim.storage import read, rows
from sixway.space import GIB

from .. import shutdown
from . import engine, runner, scripts


def rendering(st):
    proofs = {}
    for unit in ("samples", "gaps", "witness", "contexts", "render-check"):
        if unit not in runner.closed(st):
            continue
        folder, _ = engine.registered(st, unit)
        for job in engine.operations.UNITS[unit]:
            if unit in ("samples", "gaps"):
                data = read(folder / job.name / "setup.json")
            else:
                data = read(folder / job.name / "record.json")["setup"]
            group = ("original" if unit in ("samples", "gaps") else unit) + "-" + job.scenario
            proofs.setdefault(group, []).append(data)
    result = {}
    for k, v in proofs.items():
        counts = Counter()
        for lft, rgt in combinations(v, 2):
            diff = scripts.witnesses(lft, rgt)
            if not diff["available"]:
                counts["unavailable"] += 1
            elif diff["matched"]:
                counts["exact"] += 1
            else:
                for field in diff["differences"]:
                    a, b = lft["proof"].get(field), rgt["proof"].get(field)
                    if field == "suffix":
                        for i, (left, right) in enumerate(zip(a, b, strict=True)):
                            counts.update(
                                f"suffix{i + 1}.{key}" for key in scripts.differing(left, right)
                            )
                    elif isinstance(a, dict) and isinstance(b, dict):
                        counts.update(field + "." + key for key in scripts.differing(a, b))
                    else:
                        counts[field] += 1
        result[k] = dict(
            available=sum(r["available"] for r in v),
            copies=len(v),
            comparisons=len(v) * (len(v) - 1) // 2,
            differences=dict(counts),
        )
    return result


def table(st):
    _, trials = shutdown.recover(st.journal("stability"))
    lines = []
    for index, (group, job, exit) in enumerate(trials):
        stamp = exit["stamp"]["exit"]
        series = rows(shutdown.sample_path(st, exit["receipt"]))
        result = exit["result"]
        next_gap = (
            trials[index + 1][2]["stamp"]["start"]["mono"] - stamp["mono"]
            if index + 1 < len(trials)
            else None
        )
        first = series[0]["state"]["pref"]
        observed = []
        for row in series:
            if "state" in row:
                pref = row["state"]["pref"]
                observed.append(
                    dict(
                        by=round(row["at"], 4),
                        bytes=pref and pref["size"],
                        fields=len(pref["fields"]) if pref else 0,
                        mtime_offset=pref and round((pref["mtime"] - stamp["wall"]) / 1e9, 4),
                    )
                )
        lines.append(
            dict(
                unit=group["unit"],
                run=job["run"],
                cold=bool(job["resume"]),
                alone=not next_gap or next_gap >= result["seconds"],
                gap=round(next_gap, 4) if next_gap else None,
                target=group["delay"] if group["trials"][0] == job else None,
                first=bool(first),
                observations=observed,
                changes=[
                    {**d, "by": round(d["by"], 4), "after": round(d["after"], 4)}
                    for d in result["changes"]
                ],
                count=result["samples"],
                largest=round(result["max_gap"], 4),
                span=round(result["seconds"], 3),
            )
        )
    return lines


def summary(st):
    lines = table(st)
    intervals = [d for r in lines for d in r["changes"]]
    capacity = st.journal("capacity").items
    removed = [e["data"] for e in st.journal("cleanup").items if e["kind"] == "removed"]
    return dict(
        status=runner.status(st),
        changes=dict(Counter(d["kind"] for d in intervals)),
        late_alone=sum(bool(r["changes"]) and r["alone"] for r in lines),
        last_observed=max((c["by"] for c in intervals), default=0),
        largest_gap=max((r["largest"] for r in lines), default=0),
        samples=sum(r["count"] for r in lines),
        minimum_free=min((min(e["data"]["free"].values()) / GIB for e in capacity), default=None),
        removed_items=len(removed),
        removed_bytes=sum(e["size"] for e in removed),
        rendering=rendering(st),
        trials=lines,
    )
