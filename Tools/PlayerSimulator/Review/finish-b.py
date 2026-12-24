"""Retrospective Starter B tables. Requires the sealed join and prior full verification."""

import json
import os
import sys
from collections import Counter
from pathlib import Path

METRICS = "d6d674df996ffe93e32f21ab2f0ca636f3a0d67fee7040e5b0b9d508846b2995"
REVIEW = "0f3b3396387eefc1b8367af85315b2804ee392546a661d3f7a1a79b496f245c0"


def comparison(a, b):
    from finish_b import attention, engine, stimuli
    from player_sim.storage import checked_id, read, require
    from Review import b_behavior, stop_screen

    left, right = [read(run / "record.json")["setup"] for run in (a, b)]

    def public_prefix(v):
        return {
            k: x
            for k, x in v.items()
            if k != "suffix" or ("suffix" in left["proof"] and "suffix" in right["proof"])
        }

    same = engine.remove_images(public_prefix(left["proof"])) == engine.remove_images(
        public_prefix(right["proof"])
    )
    require(left["available"] and right["available"] and same, "mismatch beyond images")
    rows_out = {}
    for key, offset in (("aligned", 0), ("exposure", 0), ("suffix1", 1), ("suffix2", 2)):
        if offset and "suffix" not in public_prefix(left["proof"]):
            continue
        marks = [r["marks"]["exposure" if offset else key] + offset for r in (left, right)]
        frames = [stimuli.frame(run, n) for run, n in zip((a, b), marks, strict=True)]
        rasters = [attention.decode(f.view) for f in frames]
        raw = [f.receipt["sha256"] for f in frames]
        diff = stop_screen.mask(*rasters)
        pixel = stop_screen.sample(diff)
        later = [
            run / "investigator" / checked_id(f.receipt["launch"]) / f"before.{n + 1}.png"
            for (run, f, n) in zip((a, b), frames, marks, strict=True)
        ]
        last = None
        if all(p.exists() for p in later) and pixel["different"]:
            last = b_behavior.swapped(*rasters, *(b_behavior.raw(path) for path in later))
        rows_out[key] = {
            "raw_same": raw[0] == raw[1],
            "different": pixel["different"],
            "bounds": pixel["bounds"],
            "maximum": pixel["maximum"],
            "last": last,
        }
    return rows_out


def screens(st, index):
    from finish_b import viewer

    original = viewer.launch_index(st.baseline)
    pairs = {"w2-lives": (index["w2-limited"], index["w2-full"])}
    for role in ("limited", "full"):
        for side in ("a", "b"):
            pairs["w2-" + role + "-" + side] = (
                index["w2-" + role],
                original["test-" + side + "-w2"],
            )
    for scene in ("conversation", "neighbor", "list"):
        pairs[scene] = (index["test-a-" + scene], index["test-b-" + scene])
    return {k: comparison(a, b) for k, (a, b) in pairs.items()}


def movement(run, steps):
    from finish_b import evaluation
    from player_sim.storage import checked_id, require, rows
    from Review import b_behavior

    folder = run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
    changes, tiles = [], []
    moves, repeats = [], []
    for s in steps:
        i, n = s["step"], s["batch"]
        a, _ = evaluation.state(folder, n - 1)
        b, _ = evaluation.state(folder, n)
        if not tiles:
            tiles.append((a["x"], a["y"]))
        require(
            tiles[-1] == (a["x"], a["y"]) and b["stable"] and not b["pending"], "trajectory gap"
        )
        tiles.append((b["x"], b["y"]))
        if tiles[-1] != tiles[-2]:
            moves.append(i)
        if i > 1 and s["key"] == steps[i - 2]["key"]:
            repeats.append(i)
        changes.append(b_behavior.timing(folder, n))
    return {
        "moves": len(moves),
        "distinct_including_start": len(set(tiles)),
        "repeats": len(repeats),
        "repeated_moves": len(set(moves).intersection(repeats)),
        "stationary_repeats": sorted(set(repeats) - set(moves)),
        "untracked": [
            s["step"] for s in steps if not s["game_changes"] and not s["display_changes"]
        ],
        "pre_key_pixel_changes": sum(bool(v["different"]) for v in changes),
        "pre_key_fields": Counter(k for v in changes for k in v["changed"]),
        "end_tick": b["tick"],
        "end_hp": b["hp"],
    }


def crop_names(book, stats):
    """Only the four documented display-name substitutions. Keep the registered table intact."""
    from finish_b import evaluation, plan, viewer
    from player_sim.storage import read, require

    root = book.store.home
    info = read(root / "records/stimuli.json")["details"]["crops"]
    labels = read(root / "seals/observations.json")["answers"]
    before = evaluation.crops(labels, info)
    require(before == stats["comparisons"]["crops"], "changed sealed table")
    revised = labels.copy()
    corrected = []
    for slot in plan.SLOTS:
        if slot.role != "crop":
            continue
        name = viewer.alias(slot.id)
        identity = viewer.result(book, slot)["result"]["action"]["identity"].strip().casefold()
        if identity in ("gladroot", "gladroot crop"):
            require(labels[name][0] == "other", "unexpected coding")
            corrected.append(slot.id)
            revised[name] = ["CandyCarrot", labels[name][1]]
    require(len(corrected) == 4, "changed alias count")
    after = evaluation.crops(revised, info)
    fields = ("correct_identity", "correct_stage", "both")
    return {
        "reclassified": sorted(corrected),
        "columns": fields,
        "sealed": {k: [v[f] for f in fields] for k, v in before.items()},
        "display_names": {k: [v[f] for f in fields] for k, v in after.items()},
    }


def review(st):
    from finish_b import budget, viewer
    from player_sim.storage import file_hash, read, require

    path = st.home / "records/metrics.json"
    seal = st.journal("review")
    require(seal.head == REVIEW and seal.items[-1]["kind"] == "join", "unrecognized review")
    require(
        seal.items[-1]["data"]["files"]["records/metrics.json"] == METRICS == file_hash(path),
        "other metrics",
    )
    m = read(path)
    require(m["budget"]["closed"] and m["clock"]["reason"] == "complete", "open study")
    book = budget.Book(st)
    index = viewer.launch_index(st)
    actors = m["comparisons"]["arms"]
    exits = [
        e["result"]
        for r in st.journal("stability").items
        if r["kind"] == "sealed"
        for e in r["data"]["exits"]
    ]
    events = [x for e in exits for x in e["changes"]]
    return {
        "study": "finish-b",
        "review": REVIEW,
        "exits": len(exits),
        "samples": sum(e["samples"] for e in exits),
        "preference_events": Counter(x["kind"] for x in events),
        "lives": {
            name: movement(index[name], actors[name]["steps"]) for name in ("w2-full", "w2-limited")
        },
        "paired": m["comparisons"]["paired_full_minus_limited"],
        "reference_pixels": screens(st, index),
        "crops": crop_names(book, m),
    }


def main():
    if not sys.flags.isolated or not sys.dont_write_bytecode or sys.argv[1:] != ["--offline"]:
        raise SystemExit("Use python3 -I -B Review/finish-b.py --offline")
    for key in tuple(os.environ):
        if key not in {"HOME", "USER", "LANG", "LC_ALL", "TMPDIR", "TZ"}:
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    from finish_b import store

    with store.open_study(readonly=True) as (st, _, _):
        data = review(st)
    print(json.dumps(data, sort_keys=True, indent=2))


if __name__ == "__main__":
    main()
