"""Read the one frozen Stage B halt. No live entry point or repair operation."""

import json
import os
import sys
from pathlib import Path

RELEASE = "f6752ac3f81ec4bcae4570c234dae2273b8f5028"
HEADS = "67c1af69d83daa04fe4a8c25fc15c80fdfd4c6f4bc56c51f8cf93ea8496d8d58"


def verify():
    from p4_stage_b import budget, engine, pilot, plan, registration, store
    from p4_stage_b_v2.closeout import stopped_prefix
    from player_sim.storage import Refused, canonical, digest, read, require, rows
    from sixway.experiment import log

    with store.open_study(readonly=True) as (st, closed, old):
        heads = {name: st.journal(name).head for name in st.journals}
        require(
            st.enrollment["revision"] == RELEASE
            and digest(canonical(heads)) == HEADS
            and st.binding["study"] == "c2-p4-stage-b-v1"
            and not log(st, "post-exit"),
            "wrong release or changed archive",
        )
        # The v1 verifier must still fail at its original final gate. Only this
        # exact pinned archive may expose a partial report for that missing record.
        try:
            registration.verify(st, closed, old, live=False)
        except Refused as exc:
            require(str(exc) == "missing launch release", "different gate failed")
        else:
            raise Refused("unexpected historical release")
        book = budget.Book(st)
        report = stopped_prefix(book, engine, pilot)
        status = book.summary()
        require(
            book.fault == "invalid"
            and status["outstanding"] == status["unknown"] == 0
            and status["api_usd"] == 0
            and not status["credits"]
            and status["failures"] == 1
            and status["spent"] == 6
            and report["failed_role"] == "update",
            "unexpected accounting",
        )
        run, _ = engine.sealed(st, "life-free", plan.LIFE)
        tape = rows(run / "player/events.jsonl")
        (commit,) = [e["row"] for e in tape if e["event"] == "intent"]
        observations = {
            d["id"]: r
            for r, d in zip(
                commit["updates"]["edits"], commit["updates"]["results"], strict=True
            )
            if d["id"] is not None
        }
        displayed = [e["turn"]["choice"]["slots"] for e in tape if e["event"] == "view"]
        action, last = [
            read(st.home / "receipts" / (s.id + ".json")) for s in plan.SLOTS[4:6]
        ]
        exposure = [
            json.loads(item["packet"]["request"]["text"].splitlines()[-1])[
                "recollections"
            ]
            for item in (action, last)
        ]
        require(
            displayed == [[], [], [[2, 1], [1, 1]], [[2, 1], [1, 1]]]
            and exposure[0] == exposure[1]
            and len(observations) == 2
            and all(
                observations[i]["basis"] == note["basis"] == "observation"
                and observations[i]["proposition"] == note["proposition"]
                for (i, _), note in zip(displayed[2], exposure[0], strict=True)
            )
            and last["result"]["phase"] == "player-grammar"
            and "update" not in last["result"],
            "unexpected acquisition or failure",
        )
        require(
            heads == {name: st.journal(name).head for name in st.journals},
            "changed archive",
        )
        return dict(
            report,
            release=RELEASE,
            post_exit="missing",
            unfilled=status["unfilled"],
            acquired=len(observations),
            supplied=len(exposure[0]),
            exact_cause="unknown",
        )


def main():
    if not (
        sys.flags.isolated and sys.dont_write_bytecode and sys.argv[1:] == ["--offline"]
    ):
        return "Use python3 -I -B Review/p4_stage_b.py --offline"
    for key in list(os.environ):
        if key not in (
            "HOME",
            "USER",
            "LOGNAME",
            "PATH",
            "TMPDIR",
            "LANG",
            "LC_ALL",
            "TZ",
        ):
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    try:
        print(json.dumps(verify(), sort_keys=True))
    except Exception:  # noqa: BLE001 - never disclose paths, requests or private failures
        return "Verification withheld. Check the original collection host and the evidence."
    return 0


if __name__ == "__main__":
    sys.exit(main())
