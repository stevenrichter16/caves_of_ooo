"""Recording Mac only. Never write, reseal, launch, call a model or grant approval."""

import argparse
import fcntl
import hashlib
import json
import os
import stat
from collections import Counter
from pathlib import Path
from statistics import median

from player_sim.storage import read, require, rows, safe

ARCHIVE = Path.home() / "coo-verification/player-simulator-v1"


def inventory(root):
    """Hash sorted path, mode, size, mtime_ns and content. Don't follow symlinks."""
    summary = hashlib.sha256()
    files = total = entries = 0

    def visit(folder):
        nonlocal files, total, entries
        for p in sorted(folder.iterdir()):
            st = p.lstat()
            mode = st.st_mode
            data = None
            if stat.S_ISLNK(mode):
                data = os.readlink(p)
            elif stat.S_ISREG(mode):
                with p.open("rb") as f:
                    data = hashlib.file_digest(f, "sha256").hexdigest()
                files += 1
                total += st.st_size
            elif not stat.S_ISDIR(mode):
                data = "special"
            record = [p.relative_to(root).as_posix(), mode, st.st_size, st.st_mtime_ns, data]
            summary.update((json.dumps(record, separators=(",", ":")) + "\n").encode())
            entries += 1
            if stat.S_ISDIR(mode):
                visit(p)

    visit(root)
    return dict(entries=entries, files=files, bytes=total, sha256=summary.hexdigest())


def inspect_run(run):
    records = rows(run / "investigator/receipts.jsonl")
    events = rows(run / "decisions.jsonl")
    calls = rows(run / "calls.jsonl")
    samples = []
    previous = None
    for n, record in enumerate(records, 1):
        receipt = record["receipt"]
        group = [r for r in events if r.get("batch") == n]
        first, end = group[0], group[-1]
        directory = run / "investigator" / record["launch"]
        require(
            receipt == read(directory / f"done.{n}")
            and first["batch"] == n == receipt["batch"]
            and first["keys"] == receipt["keys"]
            and first["launch"] == receipt["launch"] == end["launch"]
            and receipt["sha256"] == end["frame"]
            and end["event"] == receipt["status"] == "driver_completed",
            f"broken batch {n}",
        )
        here = (receipt["zone"], receipt["x"], receipt["y"])
        age = None
        if first["keys"]:
            key = read(directory / f"input.{n}")
            require(
                key["pressed"]
                and key["released"]
                and key["launch"] == first["launch"]
                and key["batch"] == n
                and key["keys"] == first["keys"]
                and previous["clock"] <= key["down"] <= key["up"] <= receipt["clock"],
                f"keyboard/clock mismatch {n}",
            )
            age = round(key["down"] - previous["clock"], 3)
        if first["kind"] in ("pause", "tap"):
            samples.append(
                dict(
                    step=n - 1,
                    keys=first["keys"],
                    age=age,
                    ui=receipt["ui"],
                    tick=receipt["tick"],
                    moved=here != (previous["zone"], previous["x"], previous["y"]),
                    crossed=here[0] != previous["zone"],
                    mode_changed_before_press=bool(first["keys"] and key["ui"] != previous["ui"]),
                )
            )
        previous = receipt
    ages = [s["age"] for s in samples if s["age"] is not None]
    return dict(
        receipts=len(records),
        unstable=sum(r["receipt"]["stable"] is not True for r in records),
        pending=sum(r["receipt"]["pending"] is not False for r in records),
        blocking_ui=sum(r["receipt"]["ui"] == "WaitingForFxResolution" for r in records),
        new_wait_status="unavailable in legacy evidence",
        attempts=len(calls),
        replies=sum("action" in c for c in calls),
        latency_median=round(median(c["latency"] for c in calls), 3) if calls else None,
        keys=len(ages),
        elapsed_median=median(ages) if ages else None,
        steps=len(samples),
        samples=samples,
    )


def audit(root):
    campaign = root / "functional-v1"
    spent = Counter(r["run"] for r in rows(campaign / "budget.jsonl") if r["event"] == "call")
    runs = {r["run"]: inspect_run(campaign / r["run"]) for r in rows(campaign / "roster.jsonl")}
    expected = Counter({name: data["attempts"] for name, data in runs.items()})
    expected.update(r["run"] for r in rows(campaign / "preflight.jsonl"))
    require(spent == expected, "unmatched reservations")
    return dict(reservations=spent.total(), attempts=runs)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--inventory", action="store_true", help="hash the whole archive instead")
    args = parser.parse_args()
    with safe(ARCHIVE / "lock").open("rb") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        print(json.dumps((inventory if args.inventory else audit)(ARCHIVE), indent=2))


if __name__ == "__main__":
    main()
