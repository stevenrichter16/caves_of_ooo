"""Compare complete NUnit names and replay traces. This does not drive the game."""
from collections import Counter, defaultdict
from pathlib import Path
import argparse
import csv
import json
import xml.etree.ElementTree as ET


def audit(path):
    xml = ET.parse(path).getroot()
    records = defaultdict(list)
    total = Counter()
    for case in xml.iter("test-case"):
        name = case.get("fullname")
        message = (case.findtext("failure/message") or case.findtext("reason/message") or "")
        result = case.get("result")
        total[result] += 1
        records[name].append([result, " ".join(message.split())])
    assert xml.get("total") == str(sum(total.values())) and total
    return {"counts": dict(total), "cases": dict(sorted(records.items()))}


def diff(first, second):
    rows = []
    for name in sorted(set(first) | set(second)):
        old = sorted(first.get(name, []))
        new = sorted(second.get(name, []))
        if old != new:
            rows.append({"name": name, "before": old, "after": new})
    return rows


def trace(folder):
    for path in sorted(Path(folder).glob("*.tsv")):
        with path.open() as stream:
            rows = csv.DictReader(stream, delimiter="\t")
            if rows.fieldnames[0] != "frame":
                continue
            trace = [(int(r["frame"]),r["command"],r["zone"],int(r["x"]),int(r["y"]),
                      int(r["level"]),int(r["tick"])) for r in rows]
            turns = [(b,a) for b,a in zip(trace, trace[1:]) if b[-1] != a[-1]]
            moving = sum(b[2:6] != a[2:6] for b,a in turns)
            yield dict(name=path.stem, frames=len(trace), turns=len(turns), moving=moving,
                       first=trace[0], last=trace[-1],
                       transitions=[(b,a) for b,a in turns if b[2] != a[2] or b[5] != a[5]])


def report(args):
    if args.mode == "test":
        before = audit(args.first)
        if not args.second:
            return {"counts": before["counts"], "other": {k:v for k,v in before["cases"].items()
                     if any(r[0] != "Passed" for r in v)}}
        after = audit(args.second)
        changes = diff(before["cases"], after["cases"])
        return {"before":before["counts"], "after":after["counts"],
                "changes": [item for item in changes if item["before"] or
                            any(r[0] != "Passed" for r in item["after"])],
                "newPasses":[item["name"] for item in changes if not item["before"]
                             and all(r[0]=="Passed" for r in item["after"])]}
    first = {p.name:p.read_bytes() for p in Path(args.first).glob("*.tsv")}
    if not first:
        raise ValueError("Missing capture data")
    other = {p.name:p.read_bytes() for p in Path(args.second).glob("*.tsv")} if args.second else first
    return {"files": len(first), "differences": sorted(name for name in set(first)|set(other)
            if first.get(name) != other.get(name)), "takes": list(trace(args.first))}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["test","replay"])
    parser.add_argument("first")
    parser.add_argument("second", nargs="?")
    result = report(parser.parse_args())
    print(json.dumps(result,indent=2))
    if result.get("differences") or result.get("changes"):
        raise SystemExit(1)
