"""Offline investigation of the actual failed fixtures. No scripted key is dispatched."""

import json
import sys
from pathlib import Path


def review():
    from p4_acquisition import transfer as t
    from p4_restart import budget, engine, operations, registration, store
    from phase4 import plan
    from player_sim.storage import Refused, digest, read, require, rows
    from Review import p4_restart_report as original

    def data(run, receipts, n):
        receipt = receipts[n - 1]["receipt"]
        require(receipt["batch"] == n, "wrong batch")
        return read(run / "investigator" / receipt["launch"] / f"evidence.{n}")

    with store.open_study(readonly=True) as (st, c, o):
        registration.verify(st, c, o, live=False)
        book = budget.Book(st)
        require(
            book.closure
            and not book.pending
            and original.anchor(st) == original.HEADS
            and st.enrollment["revision"] == original.RELEASE,
            "not the closed restart",
        )
        old = original.controls(st)
        pages = entrances = unseen = 0
        for name in operations.order("transfer")[1:]:
            run, record = engine.sealed(st, "transfer", name)
            events = rows(run / "decisions.jsonl")
            frames = {e["batch"]: e for e in events if e["event"] == "driver_completed"}
            receipts = rows(run / "investigator/receipts.jsonl")
            start = record["setup"]["marks"]["first-bag"]

            def png(n, frames=frames, run=run):
                h = frames[n]["view"]
                image = (run / "views" / (h + ".png")).read_bytes()
                require(digest(image) == h, "view changed")
                return image

            prior, arranged = (data(run, receipts, n) for n in (start - 2, start - 1))
            (pre,) = [
                e for e in events if e["event"] == "consumed" and e["batch"] == start
            ]
            require(
                prior["map"] != arranged["map"]
                and sum(
                    x.startswith("unit|") and x.endswith("|True|False")
                    for x in arranged["transfer"]
                )
                == 2
                and frames[start - 2]["frame"]
                == frames[start - 1]["frame"]
                == pre["before"]
                and png(start - 2) == png(start - 1),
                "different setup",
            )
            try:
                # Even a claimed positive assessment cannot qualify unchanged pixels.
                view = png(start - 1)
                t.encounter(
                    view,
                    view,
                    view,
                    t.Visible(digest(view), "map", ("a", "b"), False, False),
                    ("a", "b"),
                )
            except Refused:
                unseen += 1
            last = record["setup"]["controls"][-1]["batch"]
            require(
                last == start + 16
                and any(
                    e.get("kind") == "quit" and e["batch"] == last + 1 for e in events
                ),
                "wrong menu boundary",
            )
            for n in range(start, last + 1):
                require(t.panel(png(n)) == "Equipment", "unexpected historical tab")
                pages += 1
            requested = []

            def recorded(key, requested=requested, start=start, png=png):
                requested.append(key)
                if len(requested) > 1:
                    raise StopIteration
                return t.Page(png(start), "InventoryOpen", "Equipment")

            try:
                t.menu(recorded, (t.ITEM, "not-selected"))
            except StopIteration:
                require(requested == ["I", "Tab"], "repeated blind navigation")
                entrances += 1
        require(entrances == unseen == old["entrances"], "unreconciled controls")
        samples = []
        for name in plan.FREE:
            run, _ = engine.sealed(st, "life-free", name)
            receipts = rows(run / "investigator/receipts.jsonl")
            samples.append([data(run, receipts, i) for i in (3, 4, 5)])
        first = [rows[0] for rows in samples]
        return {
            "equipment": pages,
            "stopped_for_missing_tab_frame": entrances,
            "unchanged_render_refused": unseen,
            "historical_throws": old["throws"],
            "unequal_opening_rng": first[0]["rng"] != first[1]["rng"],
            "changed_log_positions": [
                sum(i != j for i, j in zip(a["logs"], b["logs"], strict=True))
                for a, b in zip(*samples, strict=True)
            ],
        }


if __name__ == "__main__":
    if (
        not sys.flags.isolated
        or not sys.flags.dont_write_bytecode
        or sys.argv[1:] != ["--offline"]
    ):
        raise SystemExit("Use python3 -I -B Review/p4_transfer.py --offline")
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    print(json.dumps(review(), sort_keys=True))
