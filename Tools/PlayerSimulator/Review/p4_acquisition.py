"""One-way diagnostics of sealed Phase 4 pairs. No study writes or signed-in operations."""

import argparse
import json
import os
import re
import shutil
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GRADES = ROOT / ".local/stage-a-v1/grades.json"
LABEL_SEAL = "853a0a897b98319a38f9df6abc5f26ef76020c9bde205b1fffcc7637af3755b2"
CORPUS = "7b801d442f586fcf58415ccc7733f2dce444348a9703bcf50a4e000a58569f4d"


def split(cards):
    """Connected components across either PNG and normalized nonempty text, whole turns."""
    groups = []
    for key, row in cards.items():
        tokens = set(row["views"])
        for edit in row["raw"]:
            for field in ("quote", "proposition"):
                text = re.sub("[^a-z0-9]", "", edit["new"].get(field, "").lower())
                if text:
                    tokens.add(text)
        ids = {key}
        for words, index in groups[:]:
            if words & tokens:
                tokens |= words
                ids |= index
                groups.remove((words, index))
        groups.append((tokens, ids))
    return max((index for _, index in groups), key=len)


def sources(binary):
    from p4_restart import budget, pilot, plan, registration, store
    from phase4 import plan as design
    from player_sim.storage import canonical, digest, file_hash, read, require
    from Review import p4_restart_report as reader

    cards, images = {}, {}
    with store.open_study(readonly=True) as (st, closed, old):
        registration.verify(st, closed, old, live=False)
        book = budget.Book(st)
        require(
            book.closure
            and not book.pending
            and reader.anchor(st) == reader.HEADS
            and st.enrollment["revision"] == reader.RELEASE,
            "wrong closure",
        )
        require(
            file_hash(Path(binary).resolve()) == st.enrollment["ocr"], "changed OCR"
        )
        require(pilot.check(book)["applied"] == 1, "different pilot")
        from p4_restart import engine
        from player_sim.storage import rows

        historical = {}
        for arm, name in zip("AD", design.FREE, strict=True):
            run, _ = engine.sealed(st, "life-free", name)
            historical.update(
                {
                    arm + str(e["row"]["step"]): e["row"]["updates"]["omitted"][
                        "reason"
                    ]
                    for e in rows(run / "player/events.jsonl")
                    if e["event"] == "intent"
                }
            )
            for s in plan.SLOTS:
                if s.origin != name or s.role != "update":
                    continue
                packet = book.attempts[s.id]["payload"]["request"]
                body = json.loads(packet["text"].splitlines()[-1])
                require(
                    body["recollections"] == [] and body["input"]["kind"] == "tap",
                    "different starting condition",
                )
                for sha in packet["views"]:
                    if sha not in images:
                        images[sha] = st.image(sha)
                reply = read(st.home / "receipts" / (s.id + ".json"))
                require(
                    digest(canonical(reply)) == book.receipts[s.id]["hash"], "receipt"
                )
                cards[arm + str(s.step)] = {
                    "views": packet["views"],
                    "key": body["input"]["keys"],
                    "raw": reply["result"]["update"]["edits"],
                }
    require(digest(canonical(cards)) == CORPUS, "different review deck")
    return cards, images, historical


def original(arm, before, after, action, raw):
    """Original decoder, native checks, empty reducer and next choice. No backfill."""
    from campaign2.cognition import memory as m
    from p4_restart.actor import Actor
    from p4_restart.cognition import contract, memory
    from phase4 import fixtures, plan
    from player_sim.storage import require

    def attempt(edits):
        p = Actor(plan.FREE["AD".index(arm)], before)
        choice = p.choose(fixtures.recorded(p.reserve(), action))
        p.confirm(before=before, delivered=choice, after=after, settled=True)
        ticket, req = p.reserve_update()
        decoded = contract.decode(req, {"edits": edits})
        p.receive(ticket, decoded, native=True)
        p.commit()
        omitted = p.life.records[-2]["updates"]["omitted"]
        if not omitted:
            require(
                len(p.life.state.beliefs) == len(edits)
                and json.loads(p.reserve().text.splitlines()[-1])
                == contract.first.recall(p.life.state),
                "old projection",
            )
        return omitted["reason"] if omitted else "accepted", decoded["edits"]

    batch, _ = attempt(raw)
    outcome = []
    for line in raw:
        verdict, (edit,) = attempt([line])
        terms = m.vocabulary(edit["quote"]) | m.vocabulary(" ".join(action["keys"]))
        outside = bool(
            (m.vocabulary(edit["proposition"]) | m.vocabulary(edit["competing"]))
            - (terms | memory.COMMON)
        )
        invalid = verdict == "unconfirmed quotation"
        outcome.append(
            ("both" if outside else "quotation")
            if invalid
            else ("vocabulary" if outside else "accepted")
        )
        require(
            (verdict == "accepted") == (outcome[-1] == "accepted"), "old validation"
        )
    return batch, outcome


def delay(p, key):
    """Isolated synthetic continuation of one admitted pair. No recorded future frames."""
    from campaign2.cognition import memory as m
    from p4_acquisition import contract
    from player_sim.controls import tap
    from player_sim.storage import require

    original = p.life.records[0]
    ids = {
        i: b["proposition"]
        for i, b in p.life.state.beliefs.items()
        if b["basis"] == "inference"
    }
    if not ids:
        return {}
    filler = tap("Space") if key != tap("Space") else tap("B")
    for i in range(9):
        ticket, req = p.reserve()
        k = p.choose(ticket, filler)
        p.confirm(
            ticket,
            before=req.images[-1],
            delivered=k,
            after=m.render(f"Corridor {i}"),
            at=i + 2,
            settled=True,
        )
        ticket, _ = p.reserve_update()
        p.receive(ticket, {"edits": []})
        p.commit()
    _, req = p.reserve()
    require(
        req.images == (m.render("Corridor 7"), m.render("Corridor 8"))
        and not {original["before"], original["after"]}.intersection(
            req.record()["views"]
        )
        and p.life.ready().actions == (filler,) * 8,
        "cue leaked",
    )
    payload = json.loads(contract.wire(req))
    offered = json.loads(payload["input"][0]["content"][0]["text"].splitlines()[-1])[
        "recollections"
    ]
    supplied = {
        ref: note["proposition"]
        for (ref, _), note in zip(p.turn["choice"]["slots"], offered, strict=True)
    }
    require(
        all(supplied.get(ref) == value for ref, value in ids.items()),
        "missing delayed projection",
    )
    return {"synthetic_taps": 9, "inferences": len(ids), "request": req.fingerprint()}


def compare(binary, mode):
    from player_sim.storage import digest, file_hash, read, require

    cards, images, historical = sources(binary)
    development = split(cards)
    labels = None
    if mode != "baseline":
        require(file_hash(GRADES) == LABEL_SEAL, "changed private evaluation")
        page = read(GRADES)
        labels = page["labels"]
        require(page["inputs"] == CORPUS and set(labels) == set(cards), "wrong labels")
    rows = {}
    for name, row in cards.items():
        arm = name[0]
        before, after = (images[k] for k in row["views"])
        action = {"kind": "tap", "keys": row["key"]}
        batch, old = original(arm, before, after, action, row["raw"])
        require(batch == historical[name], "historical discrepancy in " + name)
        entries = [
            {"kind": e["new"]["basis"], "old": reason}
            for e, reason in zip(row["raw"], old, strict=True)
        ]
        projection = {}
        if labels:
            from p4_acquisition.player import diagnostic

            dispositions, case = diagnostic(name, before, after, action, row["raw"])
            projection = delay(case, action)
            for ent, code, result in zip(
                entries, labels[name], dispositions, strict=True
            ):
                ent.update(quote=code[0], grade=code[1], result=result)
        previous = cards.get(arm + str(int(name[1:]) - 1))
        rows[name] = {
            "delay": projection,
            "batch": batch,
            "changed_view": previous is not None
            and previous["views"][-1] != row["views"][0],
            "accepted_statements": [
                digest(edit["new"]["quote"].encode())
                for edit, reason in zip(row["raw"], old, strict=True)
                if reason == "accepted" and edit["new"]["basis"] == "statement"
            ],
            "edits": entries,
            "group": "dev" if name in development else "held",
        }
    return rows


def summary(rows):
    stats = defaultdict(Counter)
    stats["old counts"]["distinct statements"] = len(
        {h for row in rows.values() for h in row["accepted_statements"]}
    )
    for key, row in rows.items():
        edits = row["edits"]
        if row["changed_view"]:
            stats["different next view"][key[0]] += 1
        failures = {e["old"] for e in edits}
        q = bool(failures & {"quotation", "both"})
        v = bool(failures & {"vocabulary", "both"})
        stats["old independent batch checks"][
            "both"
            if q and v
            else "quotation"
            if q
            else "vocabulary"
            if v
            else "neither"
        ] += 1
        stats["batch"][row["batch"]] += 1
        stats["split"][row["group"]] += 1
        for edit in edits:
            stats["original " + edit["kind"]][edit["old"]] += 1
        if row["delay"]:
            stats["synthetic delay"]["inferences"] += row["delay"]["inferences"]
        if "result" in edits[0]:
            stats["joint batches"][
                ("old+" if any(e["old"] == "accepted" for e in edits) else "old-")
                + (" new+" if any(e["result"]["id"] for e in edits) else " new-")
            ] += 1
            for e in edits:
                stats["joint " + e["kind"]][
                    ("old+" if e["old"] == "accepted" else "old-")
                    + (" new+" if e["result"]["id"] else " new-")
                ] += 1
                if e["result"]["id"]:
                    stats["evidence"][
                        e["result"]["proof"].get("match", {}).get("method", "visual")
                    ] += 1
        for run in ("original", "successor"):
            if run == "successor" and "result" not in edits[0]:
                continue
            total = 0
            for e in edits:
                passed = (
                    e["old"] == "accepted"
                    if run == "original"
                    else e["result"]["id"] is not None
                )
                if "grade" in e:
                    category = ("kept " if passed else "lost ") + e["grade"]
                    stats[run + " semantic"][category] += 1
                    stats[run + " " + e["kind"] + " labels"][category] += 1
                    stats[run + " " + row["group"]][category] += 1
                    stats[run + " fidelity"][
                        ("kept " if passed else "lost ") + e["quote"]
                    ] += 1
                if passed:
                    stats[run + " passed"][e["kind"]] += 1
                    stats[run + " passed"][key[0]] += 1
                    total += 1
            stats[run + " batches"][
                "full" if total == len(edits) else "some" if total else "none"
            ] += 1
            if "grade" in edits[0]:
                grades = {e["grade"] for e in edits}
                group = (
                    "positive"
                    if grades & {"S", "P"}
                    else "ambiguous"
                    if "?" in grades
                    else "unsupported"
                )
                stats[run + " batch labels"][
                    group + (" any" if total else " none")
                ] += 1
    return dict(stats)


def main():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        raise SystemExit("Use python3 -I -B Review/p4_acquisition.py")
    sys.path.insert(0, str(ROOT))
    from run_campaign2 import readonly

    binary = shutil.which("tesseract")
    if not binary or not Path(binary).is_absolute():
        raise SystemExit("Requires original local OCR")

    def offline(event, args):
        if event == "open" and args[0] == os.devnull:
            return
        if (
            event == "subprocess.Popen"
            and args[0] == binary
            and args[1][:3] == [binary, "stdin", "stdout"]
        ):
            return
        if event == "open" and type(args[0]) is int:
            import stat

            if stat.S_ISFIFO(os.fstat(args[0]).st_mode):
                return
        readonly(event, args)

    sys.addaudithook(offline)
    parser = argparse.ArgumentParser()
    parser.add_argument("--offline", action="store_true", required=True)
    parser.add_argument("mode", choices=("baseline", "summary", "private"))
    mode = parser.parse_args().mode
    rows = compare(binary, mode)
    print(json.dumps(rows if mode == "private" else summary(rows), sort_keys=True))


if __name__ == "__main__":
    main()
