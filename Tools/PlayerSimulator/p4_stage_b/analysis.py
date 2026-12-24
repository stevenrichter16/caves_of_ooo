"""After closure only. Attribution is a separate human review of the public frames."""

import json
from collections import Counter

from player_sim.storage import canonical, digest, read, require, rows

from . import plan


def receipt(book, slot):
    attempt = book.attempts[slot.id]
    item = read(book.store.home / "receipts" / (slot.id + ".json"))
    require(
        digest(canonical(item)) == book.receipts[slot.id]["hash"]
        and item["packet"] == attempt["payload"]
        and item["result"]["fault"] is None,
        "unsealed role",
    )
    return item["packet"]["request"], item["result"][slot.role]


def timeline(book, run):
    require(
        book.closure and book.closure["reason"] == "complete" and not book.pending,
        "open study",
    )
    tape = rows(run / "player/events.jsonl")
    events = {(e["event"], e["slot"]): e for e in tape}
    require(len(events) == len(tape), "duplicate event")
    notes = {}
    active = {}
    choices = []
    counts = Counter()
    changes = []
    for s, t in zip(plan.SLOTS[2::2], plan.SLOTS[3::2], strict=True):
        if s.id not in book.attempts:
            continue
        move, response = receipt(book, s)
        view = events["view", s.id]
        state = view["decision"]
        shown = view["turn"]["choice"]["slots"]
        slots = [active[i] for i in state["shown"]]
        require(
            shown == [[i, active[i][1]] for i in state["shown"]]
            and sorted(active) == state["active"]
            and response == events["decision", s.id]["action"]
            and state["choice"] == move["views"][-1],
            "unbound projection",
        )
        supplied = (
            json.loads(move["text"].splitlines()[-1])["recollections"] if slots else []
        )
        require(
            len(supplied) == len(slots)
            and all(
                notes[k]["proposition"] == text["proposition"]
                and notes[k]["basis"] == text["basis"]
                for k, text in zip(slots, supplied, strict=True)
            ),
            "different supplied text",
        )
        choice = {
            "step": s.step,
            "active": list(active.values()),
            "shown": slots,
            "history": view["history"],
            "action": response,
            "views": move["views"],
            "settled": state["settled"],
            "presented_at": state["choice_at"],
            "settled_at": state["settled_at"],
            "edits": [],
            "delayed_candidates": [],
        }
        for key in active.values():
            record = notes[key]
            if key not in slots:
                record["displaced"].append(s.step)
                continue
            if record["supplied"] and record["supplied"][-1] != s.step - 1:
                record["reappeared"].append(s.step)
            record["supplied"].append(s.step)
            gap = choices[record["since"] :]
            taps = sum(c["action"]["kind"] == "tap" for c in gap)
            if taps >= 9:
                # A lower bound on distance alone never establishes unrelated
                # inputs or the absence of semantic re-exposure. Inspect both views.
                choice["delayed_candidates"].append(
                    {
                        "assertion": key,
                        "taps": taps,
                        "intervening": dict(
                            Counter(
                                e["op"]
                                for c in gap
                                for e in c["edits"]
                                if e["id"] is not None
                            )
                        ),
                        "original_frame_repeated": bool(
                            set(record["source_views"]) & set(move["views"])
                        ),
                    }
                )
        choices.append(choice)
        if response["kind"] == "stop":
            continue
        update, raw = receipt(book, t)
        intent = events["intent", t.id]["row"]
        packet = intent["updates"]
        after = events["memory", t.id]["after"]
        require(
            update["views"] == [move["views"][-1], intent["after"]]
            and intent["action"] == response
            and packet["raw"] == raw
            and packet["choice"]["slots"] == shown
            and after["settled"] == intent["after"],
            "different experience",
        )
        choice["after"] = intent["after"]
        current = {a["id"]: (a["id"], a["version"]) for a in after["assertions"]}
        for i, old in active.items():
            if current.get(i) != old:
                notes[old]["exit"] = "superseded" if i in current else "evicted"
                notes[old]["until"] = s.step
        if not packet["edits"]:
            counts["empty"] += 1
        for edit, result in zip(packet["edits"], packet["results"], strict=True):
            ref = result["id"]
            op = edit["op"]
            counts["attempted " + op] += 1
            changes.append(
                {
                    "step": s.step,
                    "op": op,
                    "id": ref,
                    "version": current[ref][1] if ref else None,
                    "basis": edit.get("basis"),
                    "reason": result["reason"],
                }
            )
            choice["edits"].append(changes[-1])
            if ref is None:
                counts["omitted"] += 1
                continue
            counts["applied " + op] += 1
            key = current[ref]
            if key not in notes:
                require(op != "use", "unknown assertion")
                notes[key] = {
                    "id": ref,
                    "version": key[1],
                    "since": s.step,
                    "basis": edit["basis"],
                    "proposition": edit["proposition"],
                    "source_views": update["views"],
                    "supplied": [],
                    "displaced": [],
                    "reappeared": [],
                    "uses": [],
                    "revisions": [],
                    "exit": "stored",
                    "until": None,
                }
            if op == "use":
                notes[key]["uses"].append(s.step)
            if op == "revise":
                notes[key]["revisions"].append(s.step)
        active = current
    return {
        "choices": choices,
        "assertions": list(notes.values()),
        "counts": dict(counts),
    }
