"""Read-only supplement for the single approved Starter B build reconciliation."""

import json
import os
import plistlib
import sys
from datetime import datetime
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
SNAPSHOT = BASE / "Review" / "test-b-recovery.py.txt"
PREFIX = "ca73be91a1a9ee1c78d2dc266d3d297454d9f76ae8c7521ef32e3c875a7dd3c4"
SOURCE = "0887c85b43382584135acebddc2f51859958c4eda786846333394c1074c8c1e8"
ORIGINAL = "266a52e9d5035bd9a78ec36293e012a1fbe3d5e12ae418764a6d865e1636bc47"


def verify(store, source):
    from finish_b import engine, plan
    from player_sim.storage import canonical, digest, file_hash, read, require, safe

    assignments = store.journal("assignments").items
    (entry,) = [v for v in assignments if v["kind"] == "prelaunch-reconciliation"]
    event = entry["data"]
    cut = entry["utc"]
    heads = {}
    for key, journal in store.journals.items():
        stamps = [v["utc"] for v in journal.items]
        require(stamps == sorted(stamps), "journal time")
        heads[key] = next((v["previous"] for v in journal.items if v["utc"] >= cut), journal.head)
    require(digest(canonical(heads)) == PREFIX == event["prior"], "other interruption")
    require(
        event["unit"] == "test-b"
        and event["owner_approved"] is True
        and event["unlaunched"] is True
        and event["proof"] == {"proc_exit": True, "exit_handler": True, "wait_status": None}
        and event["code"] == SOURCE == file_hash(source),
        "missing exception evidence",
    )
    records = store.home / "records"
    marker = records / "test-b-interrupted-worker.json"
    info = records / "test-b-original-info.plist"
    require(
        file_hash(marker) == event["marker"]
        and read(marker)["command"] == "Unity"
        and read(marker)["owner"] == store.binding["owner"]
        and file_hash(info) == ORIGINAL,
        "changed worker or application",
    )
    folder, spec = engine.registered(store, "test-b")
    builds = [read(folder / token / "build.json") for token in spec["tokens"]]
    first = builds[0]
    original = plistlib.loads(safe(info).read_bytes())
    report = folder / spec["tokens"][0] / "build.log"
    message = safe(report).read_text(errors="replace")
    require(
        original["CFBundleIdentifier"] == first["bundle"]
        and original["CFBundleName"] == first["product"]
        and not original.get("LSBackgroundOnly")
        and file_hash(report) == event["build_log"]
        and message.count("SIM_RESULT") == 1
        and f"SIM_RESULT {first['bundle']} Succeeded errors=0 " in message
        and "error CS" not in message,
        "different build",
    )
    begin, end = [v for v in store.journal("events").items if v["data"]["stage"] == "test-b"]
    bound, retired = [
        v
        for v in store.journal("cleanup").items
        if v["kind"] in ("bound", "retired") and v["data"]["unit"] == "test-b"
    ]
    starts = [v for v in assignments if v["kind"] == "launch" and v["data"]["unit"] == "test-b"]
    keys = [v["data"]["bundle"] for v in starts]
    seconds = (
        datetime.fromisoformat(bound["utc"]) - datetime.fromisoformat(begin["utc"])
    ).total_seconds()
    require(
        begin["kind"] == "begin"
        and end["kind"] == "done"
        and begin["utc"] < cut < bound["utc"] < starts[0]["utc"]
        and starts[-1]["utc"] < retired["utc"] < end["utc"]
        and len(set(keys)) == len(keys) == 6
        and keys == [v["bundle"] for v in builds]
        and 0 < seconds < plan.LIMITS["build_seconds"]
        and end["data"]["result"]["spent"] == 200
        and not any(begin["utc"] <= v["utc"] <= end["utc"] for v in store.journal("usage").items),
        "release order or use",
    )
    return {
        "interrupted_build_wait_status": None,
        "products": len(keys),
        "seconds_to_binding": seconds,
        "new_requests": 0,
        "prefix": PREFIX,
        "source": SOURCE,
    }


def main():
    if not sys.flags.isolated or not sys.dont_write_bytecode or sys.argv[1:] != ["--offline"]:
        raise SystemExit("Use python3 -I -B Review/check-build-recovery.py --offline")
    for key in tuple(os.environ):
        if key not in {"HOME", "USER", "LANG", "LC_ALL", "TMPDIR", "TZ"}:
            del os.environ[key]
    sys.path.insert(0, str(BASE))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    from finish_b import store

    with store.open_study(readonly=True) as (st, _, _):
        report = verify(st, SNAPSHOT)
    print(json.dumps(report, sort_keys=True))


if __name__ == "__main__":
    main()
