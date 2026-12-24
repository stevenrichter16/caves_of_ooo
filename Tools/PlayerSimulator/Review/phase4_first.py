"""Verify only the closed first Phase 4 grant on its collection Mac. No live mode."""

import json
import os
import sys
from pathlib import Path

RELEASE = "1accfec2048c19b76b8088019b74bdb0386c2705"
HEADS = "0927aa5b90b33a1a4f2945b3945b3c706ddf1f5ff984665523de5b188760df60"
JOURNALS = (
    "events",
    "usage",
    "assignments",
    "cleanup",
    "stability",
    "capacity",
    "readings",
    "review",
)


def verify_pilot(book):
    from campaign2.owner import fault
    from phase4.live import pilot, plan
    from player_sim.controls import tap
    from player_sim.storage import Refused, read, require

    st = book.store
    ids = [s.id for s in plan.SLOTS[:2]]
    require(list(book.attempts) == list(book.receipts) == ids, "unexpected roles")
    action, update = [read(st.home / "receipts" / (k + ".json")) for k in ids]
    packet = update["packet"]["request"]
    data = json.loads(packet["text"].splitlines()[-1])
    _, touch = packet["response_format"]["properties"]["edits"]["items"]["anyOf"]
    rule = touch["properties"]["slot"]
    expected = [{"op": "use", "slot": n} for n in (1, 2, 3)]
    require(
        action["result"]["action"] == tap("Enter")
        and data == {"input": tap("Enter")}
        and (rule["minimum"], rule["maximum"]) == (1, 3)
        and "use" in touch["properties"]["op"]["enum"]
        and update["result"]["update"] == {"edits": expected},
        "changed pilot evidence",
    )
    # No runner. Rebuild the two pairs and tickets and verify the sent bytes,
    # stored image bytes and receipts before applying the original update.
    last = st.journal("events").items[-1]
    try:
        pilot.check(book)
    except Refused as error:
        require(
            str(error) == "unavailable recall slot"
            and last["kind"] == "halt"
            and last["data"] == dict(stage="pilot", **fault(error)),
            "different halt",
        )
    else:
        raise Refused("replay accepted an absent slot")
    return {
        "synthetic_choice": action["result"]["action"]["keys"],
        "shown": len(data.get("recollections", [])),
        "requested": [e["slot"] for e in expected],
        "first_rejected": 1,
        "matched_halt": True,
    }


def verify():
    from phase4.live import budget, cli, engine, registration, store
    from player_sim.storage import canonical, digest, require

    with store.open_study(readonly=True) as (st, closed, old):
        registration.verify(st, closed, old, live=False)
        heads = {name: st.journal(name).head for name in JOURNALS}
        require(
            st.enrollment["revision"] == RELEASE and digest(canonical(heads)) == HEADS,
            "wrong release or journal",
        )
        book = budget.Book(st)
        report = cli.status(st, book)
        usage = report["usage"]
        require(
            usage["closed"]
            and usage["stop"] == "infrastructure"
            and usage["spent"] == usage["successes"] == 2
            and usage["outstanding"] == usage["unknown"] == usage["remaining"] == 0
            and usage["unfilled"] == 298
            and usage["known_tokens"] == 5960
            and usage["api_usd"] == 0
            and not usage["credits"]
            and report["done"] == ["preflight-1", "preflight-2", "isolation"]
            and report["active"] == "pilot"
            and not st.journal("review").items,
            "unexpected grant status",
        )
        require(engine.check(st, "isolation", book) == "verified before removal", "isolation")
        (unit,) = [r["data"] for r in st.journal("assignments").items if r["kind"] == "closed"]
        checks = [r["data"] for r in st.journal("usage").items if r["kind"] == "check"]
        require(
            unit["unit"] == "isolation"
            and unit["results"]["pass"]
            and unit["results"]["sequence"] == "ABABA"
            and [c["session"] for c in checks] == ["renewed", "reused"]
            and all(c["browser_launches"] == c["inference"] == 0 for c in checks),
            "changed preflight or isolation",
        )
        exits = [
            e
            for row in st.journal("stability").items
            if row["kind"] == "sealed"
            for e in row["data"]["exits"]
        ]
        removed = [r["data"]["size"] for r in st.journal("cleanup").items if r["kind"] == "removed"]
        return {
            "study": usage["study"],
            "closed": usage["closed"],
            "stop": usage["stop"],
            "elapsed_seconds": round(report["closed"] - report["started"], 3),
            "spent": usage["spent"],
            "unfilled": usage["unfilled"],
            "remaining": usage["remaining"],
            "known_tokens": usage["known_tokens"],
            "roles": report["roles"],
            "api_usd": usage["api_usd"],
            "credits": usage["credits"],
            "pilot": verify_pilot(book),
            "isolation": unit["results"]["sequence"],
            "exit_samples": [e["result"]["samples"] for e in exits],
            "cold_returns": sum(e["receipt"]["restored"] is not None for e in exits),
            "removed_items": len(removed),
            "removed_bytes": sum(removed),
            "peak_bytes": report["peak"],
            "current_retained_bytes": report["retained"],
            "min_free_bytes": min(
                min(r["data"]["free"].values()) for r in st.journal("capacity").items
            ),
        }


def main():
    if not (sys.flags.isolated and sys.dont_write_bytecode and sys.argv[1:] == ["--offline"]):
        return "Use python3 -I -B Review/phase4_first.py --offline"
    for key in list(os.environ):
        if key not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    try:
        print(json.dumps(verify(), sort_keys=True))
    except Exception:  # noqa: BLE001 - no private paths or receipt contents in diagnostics
        return "Verification withheld. Check the release, private evidence and collection host."
    return 0


if __name__ == "__main__":
    sys.exit(main())
