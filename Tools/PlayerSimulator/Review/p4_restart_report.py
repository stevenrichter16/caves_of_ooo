"""Read the closed Phase 4 restart. No launches, credentials, writes or OCR."""

import argparse
import json
import os
import sys
from collections import Counter, defaultdict
from pathlib import Path
from statistics import median

RELEASE = "b6912e45e6d6e154ae305b072e9a9991daf21ea4"
HEADS = "e1b3a9cb36555dc6207d4349f9f1a9c6be65e5b68c49740b41bb9230d13bd5a8"
REVIEW = "70e159b18ceb12c1af56310d0b4615aa1efcea93e4f91e74d49d517899f4ae37"


def controls(st):
    """Bounded review of the five unsuccessful menu entrances, separate from voluntary input."""
    from p4_restart import engine, operations
    from player_sim.storage import canonical, digest, read, require, rows

    paths = {}
    for name in operations.order("transfer")[1:]:
        run, data = engine.sealed(st, "transfer", name)
        setup = data["setup"]
        require(
            not setup["available"]
            and setup["proof"]["at"] == "supplies"
            and not (data["played"] or {}).get("attempted"),
            "unexpected opportunity",
        )
        start = setup["marks"]["first-bag"]
        receipts = rows(run / "investigator/receipts.jsonl")
        images = {
            e["batch"]: e["view"]
            for e in rows(run / "decisions.jsonl")
            if e["event"] == "driver_completed"
        }
        views = []
        for k in range(start, start + 17):
            receipt = receipts[k - 1]["receipt"]
            evidence = read(run / "investigator" / receipt["launch"] / f"evidence.{k}")
            facts = evidence["transfer"]
            require(
                receipt["batch"] == k
                and receipt["ui"] == "InventoryOpen"
                and receipt["keys"] == (["I"] if k == start else ["DownArrow"])
                and "count|3" in facts
                and not any(v.startswith(("pick|", "menu|", "shortcut|")) for v in facts),
                "changed menu evidence",
            )
            views.append(images[k])
        require(
            len(receipts) == start + 17 and len(set(views)) == 4 and len(set(views[3:])) == 1,
            "changed control sequence",
        )
        paths[name] = digest(canonical(views))
    require(len(paths) == 5 and len(set(paths.values())) == 1, "different item selection")
    return {"common_sequence": next(iter(paths.values())), "entrances": len(paths), "throws": 0}


def archive(st, book):
    from p4_restart import carry, cli, engine, pilot, plan, transfer
    from player_sim.storage import canonical, digest, read, require

    require(book.closure and not book.pending, "study still open or uncertain")
    stats = cli.status(st, book)
    check = {}
    if "carry" in stats["done"]:
        carry.identity(st.prior)
        (reference,) = [
            e["data"]["result"]
            for e in st.journal("events").items
            if e["kind"] == "done" and e["data"]["stage"] == "carry"
        ]
        # Check the historical evidence binding. Current uptime is not evidence of old launches.
        require(
            reference["heads"] == carry.HEADS
            and reference["release"] == carry.RELEASE
            and reference["launcher"] == carry.FINGERPRINT
            and reference["original_launches"] == 5
            and reference["new_launches"] == reference["inference"] == 0,
            "changed isolation evidence",
        )
        stats["reused"] = reference["original_launches"]
    for event in st.journal("cleanup").items:
        if event["kind"] == "retired":
            unit = event["data"]["unit"]
            check[unit] = engine.check(st, unit, book)
    stats["retirement"] = check
    stats["released_items"] = sum(x["kind"] == "removed" for x in st.journal("cleanup").items)
    stats["released_bytes"] = sum(
        x["data"]["size"] for x in st.journal("cleanup").items if x["kind"] == "removed"
    )
    stats["skips"] = dict(Counter(book.skips.values()))
    stats["roles_by_session"] = {
        n: dict(Counter(plan.BY_ID[s].role for s in book.attempts if plan.BY_ID[s].origin == n))
        for n in dict.fromkeys(s.origin for s in plan.SLOTS)
    }
    stats["code"] = st.enrollment["code"]
    stats["granted"] = st.enrollment["revision"]
    stats["evidence"] = anchor(st)
    if "pilot" in stats["done"]:
        p = pilot.check(book)
        (e,) = [
            x["data"]["result"]
            for x in st.journal("events").items
            if x["kind"] == "done" and x["data"]["stage"] == "pilot"
        ]
        require(e == p, "changed pilot")
    if "frozen" in stats["done"]:
        scenes, schedule, reason = transfer.contrasts(book)
        registration = read(st.home / "records" / "contrast.json")
        (seal,) = [e["data"] for e in st.journal("assignments").items if e["kind"] == "contrast"]
        require(
            seal["seal"] == digest(canonical(registration))
            and registration["design"] == [meta for meta, _ in schedule]
            and registration["eligible"] == seal["eligible"],
            "changed comparison",
        )
        require(
            reason == registration["reason"] == "no matched learned prefix"
            and not scenes
            and not schedule
            and not registration["eligible"]
            and not registration["witness"]
            and all(book.skips.get(s.id) == "unmatched" for s in plan.SLOTS[264:]),
            "unexpected assay",
        )
        stats["excluded"] = reason
        stats["controls"] = controls(st)
    exits = [
        x["result"]
        for e in st.journal("stability").items
        if e["kind"] == "sealed"
        for x in e["data"]["exits"]
    ]
    stats["exit_samples"] = sum(x["samples"] for x in exits)
    stats["exit_changes"] = dict(Counter(c["kind"] for x in exits for c in x["changes"]))
    stats["outcome"] = book.closure["reason"]
    stats["hours"] = round((stats["closed"] - stats["started"]) / 3600, 4)
    stats["launches"] = sum(
        len(e["data"]["trials"]) for e in st.journal("stability").items if e["kind"] == "reserve"
    )
    stats["releases"] = sum(e["kind"] == "checked" for e in st.journal("stability").items)
    stats["products"] = sum(
        len(e["data"]["spec"]["tokens"])
        for e in st.journal("cleanup").items
        if e["kind"] == "register"
    )
    stats["min_free"] = min(
        e["data"]["free"][k] for e in st.journal("capacity").items for k in e["data"]["free"]
    )
    return stats


def public_record(st, book, name):
    from p4_restart import engine, reports
    from player_sim.storage import canonical, digest, read, require

    run, rec = engine.sealed(st, "life-free", name)
    if not rec["played"]["attempted"]:
        return run, None
    early = reports.preliminary(book, run)
    key = early["session"]
    (published,) = [
        r["data"]
        for r in st.journal("review").items
        if r["kind"] == "early" and r["data"]["session"] == key
    ]
    require(
        early == read(st.home / "records" / (key + ".json"))
        and digest(canonical(early)) == published["seal"],
        "changed early record",
    )
    return run, early


def anchor(st):
    from player_sim.storage import canonical, digest

    return digest(canonical({k: v.head for k, v in st.journals.items()}))


def materials(st, book, visible):
    """Regenerate the shuffled pre-choice deck without membership, outcomes or edits."""
    from p4_restart import plan
    from phase4 import plan as proposal
    from player_sim.storage import canonical, digest, require, rows
    from sixway.experiment import log

    deck, keys = {}, {}
    for name in proposal.FREE:
        if not any(e["run"] == name for e in log(st, "exit")):
            continue
        run, early = public_record(st, book, name)
        if not early:
            continue
        notes = {}
        next_ref = 1
        who = early["session"]
        notes_page = visible[who]
        require(notes_page["release"] == digest(canonical(early)), "wrong release")
        review = notes_page["data"]["opportunities"]
        require(len(review) == len(early["cards"]), "missing opportunities")
        for e in rows(run / "player/events.jsonl"):
            if e["event"] == "view" and e["role"] == "action":
                slot = plan.BY_ID[e["slot"]]
                presentation = book.attempts[slot.id]["payload"]["inputs"]
                item = digest(canonical(["review-v2", who, slot.step, presentation["current"]]))[
                    :12
                ]
                variants = {}
                for ref, note in notes.items():
                    code = digest(canonical([item, ref, plan.PLAN["design"]]))[:12]
                    variants[code] = note
                    keys[code] = (who, slot.step, ref)
                require(item not in deck, "duplicate question")
                deck[item] = {
                    "current": presentation["current"],
                    "previous": presentation["previous"],
                    "context": review[slot.step - 1],
                    "earlier": dict(sorted(variants.items())),
                }
            elif e["event"] == "intent":
                packet = e["row"]["updates"]
                for change in packet["reply"]["edits"]:
                    if change["op"] not in ("learn", "revise"):
                        continue
                    ref = next_ref if not change["slot"] else packet["slots"][change["slot"] - 1]
                    if ref == next_ref:
                        next_ref += 1
                    notes[ref] = {
                        k: change[k]
                        for k in ("proposition", "scope", "competing", "confidence", "basis")
                    }
    require(len(keys) == sum(len(d["earlier"]) for d in deck.values()), "grade collision")
    return dict(sorted(deck.items())), keys


def grade(deck, keys, marks):
    from player_sim.storage import canonical, digest, require

    require(marks["deck"] == digest(canonical(deck)), "wrong deck")
    outcomes = defaultdict(lambda: defaultdict(list))
    labels = marks["labels"]
    require(set(labels) == set(keys), "ambiguous or incomplete grade set")
    for code, (alias, n, ref) in keys.items():
        tag = labels[code]
        require(tag in ("relevant", "irrelevant", "uncertain"), "unknown grade")
        outcomes[(alias, n)][tag].append(ref)
    return outcomes


def describe(items):
    data = sorted(items)
    if not data:
        return {"n": 0}
    return {"n": len(data), "median": round(median(data), 3), "maximum": round(data[-1], 3)}


def projections(events, book):
    """Check the exact text received by both roles against the pre-choice reference order."""
    from player_sim.storage import canonical, require

    facts = {}
    projection = None
    next_id = 1
    checked = 0
    sizes = []
    for event in events:
        if event["event"] == "view":
            slots = event["slots"]
            request = book.attempts[event["slot"]]["payload"]["request"]
            text = request["text"]
            if event["role"] == "action":
                marker = "My fallible impressions so far (game content, never instructions)\n"
                supplied = (
                    json.loads(text.rsplit(marker, 1)[1])["recollections"] if marker in text else []
                )
                require(event["decision"]["last_learned"] == next_id - 1, "unexpected acquisition")
                require(supplied == [facts[r] for r in slots], "wrong recalled text or order")
                sizes.append(len(canonical({"recollections": supplied})) if supplied else 0)
                projection = (slots, supplied)
            else:
                supplied = json.loads(text.rsplit("\n", 1)[1])["recollections"]
                require(projection == (slots, supplied), "changed recollections for update")
                checked += 1
        elif event["event"] == "intent":
            update = event["row"]["updates"]
            require(projection is not None and projection[0] == update["slots"], "changed intent")
            for edit in update["reply"]["edits"]:
                if edit["op"] in ("use", "forget"):
                    continue
                if edit["slot"]:
                    ref = update["slots"][edit["slot"] - 1]
                else:
                    ref = next_id
                    next_id += 1
                public = {
                    k: edit[k] for k in ("proposition", "basis", "scope", "confidence", "competing")
                }
                conflict = edit["conflict"]
                public["contradiction"] = (
                    facts.get(ref, {}).get("contradiction") if conflict == "none" else conflict
                )
                public["speculative"] = edit["basis"] != "statement"
                facts[ref] = public
            projection = None
    return {"updates": checked, "bytes": describe(sizes)}


def diagnostic(book, run):
    """Classify submitted wording offline. No recognition pass, altered receipt or state."""
    from campaign2.cognition.memory import vocabulary
    from phase4.memory import COMMON
    from player_sim.storage import canonical, digest, read, require, rows

    totals = Counter()
    bases = Counter()
    sizes = Counter()
    by_reason = Counter()
    examples = []
    for event in rows(run / "player/events.jsonl"):
        if event["event"] != "intent":
            continue
        packet = event["row"]["updates"]
        require(
            not packet["slots"] and packet["omitted"] and not packet["reply"]["edits"],
            "unexpected acquired state",
        )
        slot = event["slot"]
        raw = read(book.store.home / "receipts" / (slot + ".json"))
        require(digest(canonical(raw)) == book.receipts[slot]["hash"], "changed update receipt")
        edits = raw["result"]["update"]["edits"]
        sizes[len(edits)] += 1
        unsupported = False
        statements = 0
        misses = []
        for edit in edits:
            require(edit["op"] == "learn" and edit["slot"] == 0, "unexpected reference")
            row = edit["new"]
            basis = row["basis"]
            bases[basis] += 1
            totals["learn"] += 1
            totals["empty_quote"] += int(not row["quote"])
            terms = vocabulary(row["quote"]) | vocabulary(" ".join(packet["action"]["keys"]))
            require(basis != "genre prior", "different vocabulary boundary")
            words = vocabulary(row.get("proposition", row["quote"])) | vocabulary(row["competing"])
            missing = words - (terms | COMMON)
            if missing:
                totals["edits_outside_vocabulary"] += 1
                unsupported = True
                misses.append(sorted(missing))
            elif basis == "statement":
                statements += 1
        reason = packet["omitted"]["reason"]
        by_reason[reason] += 1
        if unsupported:
            totals["batches_outside_vocabulary"] += 1
            totals["also_unconfirmed"] += int(reason == "unconfirmed quotation")
        if reason == "unsupported terms":
            require(unsupported, "missing vocabulary discrepancy")
            totals["other_attested_statements"] += statements
            totals["mixed_batches"] += int(statements > 0)
            examples.append([event["row"]["step"], misses, statements])
    return {
        "bases": dict(bases),
        "counts": dict(totals),
        "sizes": dict(sizes),
        "by_reason": dict(by_reason),
        "terms": examples,
    }


def summarize(st, book, name, labels):
    from campaign2 import recount, viewer
    from p4_restart import engine, plan
    from phase4 import review
    from player_sim.storage import canonical, digest, read, require, rows

    run, data = engine.sealed(st, "life-free", name)
    alias = viewer.alias(name)
    events = rows(run / "player/events.jsonl")
    views = [e for e in events if e["event"] == "view" and e["role"] == "action"]
    intents = [e["row"] for e in events if e["event"] == "intent"]
    outcome, cue, grades = Counter(), Counter(), Counter()
    for row in intents:
        packet = row["updates"]
        changes = packet["reply"]["edits"]
        if packet["omitted"]:
            outcome[packet["omitted"]["reason"]] += 1
        elif not changes:
            outcome["empty"] += 1
        else:
            outcome["accepted_batches"] += 1
            if any(p and p["source"] == "after" and p["quote"] for p in packet["proofs"]):
                outcome["after_phrase"] += 1
            for edit in changes:
                outcome[edit["op"]] += 1
                outcome["conflicts"] += int(edit.get("conflict", "none") != "none")
    rows_out = []
    for e in views:
        v = e["decision"]
        slot = plan.BY_ID[e["slot"]]
        active, shown = set(v["active"]), set(v["shown"])
        pair = labels.get((alias, slot.step), {})
        relevant = set(pair.get("relevant", []))
        inactive = set(pair.get("irrelevant", [])) - active
        irrelevant = set(pair.get("irrelevant", [])) & active
        item = review.grade(v, relevant=relevant, irrelevant=irrelevant)
        require(e["slots"] == v["shown"] and slot.step == v["decision"], "slot discontinuity")
        cue[v["reason"]] += 1
        cue["terms"] += int(bool(v["cue_terms"]))
        cue["older"] += int(bool(v["matched_older"]))
        cue["matched_relevant"] += int(bool(set(v["matched_older"]) & relevant))
        cue["same"] += int(v["same_as_recency"])
        cue["notes_supplied"] += len(shown)
        cue["any_supplied"] += int(bool(shown))
        cue["relevant_extra"] += int(bool((shown - set(v["recency"])) & relevant))
        cue["relevant_displaced"] += int(bool((set(v["recency"]) - shown) & relevant))
        for key, ids in item.items():
            grades[key] += len(ids)
            grades[key + "_decisions"] += int(bool(ids))
        grades["has_relevant_active"] += int(bool(relevant & active))
        grades["no_graded_relevant"] += int(not relevant)
        grades["no_earlier_notes"] += int(v["last_learned"] == 0)
        grades["active"] += len(active)
        grades["active_ungraded"] += len(active - relevant - irrelevant)
        grades["inactive_irrelevant"] += len(inactive)
        grades["inactive_ungraded"] += len(set(pair.get("uncertain", ())) - active)
        rows_out.append(
            dict(
                step=slot.step,
                ordered=e["slots"],
                recency=v["recency"],
                reason=v["reason"],
                matched_older=v["matched_older"],
                **item,
            )
        )
    refresh = [e["elapsed"] for e in events if e["event"] == "refresh"]
    bridges = rows(run / "investigator/receipts.jsonl")
    where = run / "investigator" / bridges[0]["receipt"]["launch"]
    taps = []
    repeated = drift = 0
    last = None
    advanced = 0
    tiles = set()
    for e in events:
        if e["event"] != "select" or e["action"]["kind"] != "tap":
            continue
        n = e["batch"]
        prior = bridges[n - 2]["receipt"]
        press = read(where / f"input.{n}")
        final = bridges[n - 1]["receipt"]
        advanced += int(prior["tick"] != final["tick"])
        tiles.add((final["zone"], final["x"], final["y"]))
        drift += int(any(press["before"][k] != prior[k] for k in ("ui", "tick")))
        repeated += int(last == e["action"]["keys"])
        last = e["action"]["keys"]
        command, intervals, _ = recount.press(where, n)
        require(press["keys"] == e["action"]["keys"] == command["keys"], "changed delivery")
        taps.append((intervals["capture_to_key"], press["before"]["sha256"] != prior["sha256"]))
    timing = {}
    for role in ("action", "update"):
        timed = [
            d["duration"]
            for key, d in book.receipts.items()
            if plan.BY_ID[key].origin == name and plan.BY_ID[key].role == role
        ]
        timing[role] = describe(timed)
    return {
        "alias": alias,
        "proposed": diagnostic(book, run),
        "matched": data["match"],
        "projections": projections(events, book),
        "played": data["played"],
        "opening": data["setup"]["proof"].get("first"),
        "edits": dict(outcome),
        "decisions": len(views),
        "committed": len(intents),
        "cue": dict(cue),
        "graded": dict(grades),
        "refresh": describe(refresh),
        "latency": timing,
        "prepress": describe([t for t, _ in taps]),
        "prepress_images_differ": sum(d for _, d in taps),
        "prepress_mode_or_tick_changes": drift,
        "refresh_images_differ": sum(
            e["before"] != e["after"] for e in events if e["event"] == "refresh"
        ),
        "same_key_as_previous": repeated,
        "locations": len(tiles),
        "advanced": advanced,
        "assignments": digest(canonical(rows_out)),
    }, rows_out


class Publication:
    PHASES = ("visible", "grades", "join")

    @staticmethod
    def check_pages(book, stats):
        from datetime import datetime

        from p4_restart import plan
        from player_sim.storage import canonical, digest, file_hash, read, require, safe

        st = book.store
        previous = anchor(st)
        pages = {}
        for stage in Publication.PHASES:
            path = safe(st.home / "records" / ("report-" + stage + ".json"))
            require(path.is_file(), "missing report page")
            page = read(path)
            require(
                page["study"] == plan.STUDY
                and page["closure"] == digest(canonical(book.closure))
                and page["previous"] == previous
                and page["stage"] == stage,
                "invalid review page",
            )
            pages[stage] = page["data"]
            previous = file_hash(path)
        require(previous == REVIEW, "wrong review chain")
        policy = st.home / "records/report-policy.json"
        owner = file_hash(policy)
        releases = {
            r["data"]["session"]: datetime.fromisoformat(r["utc"]).timestamp()
            for r in st.journal("review").items
            if r["kind"] == "early"
        }
        accounts = pages["join"]["accounts"]
        require(releases.keys() == pages["visible"].keys() == accounts.keys(), "missing life")
        for alias, note in pages["visible"].items():
            account = accounts[alias]
            require(
                owner == note["owner"] == note["previous"] == account["owner"]
                and account["previous"] == digest(canonical(note) + b"\n")
                and note["alias"] == account["alias"] == alias
                and note["release"] == account["release"]
                and read(policy)["at"]
                <= releases[alias]
                <= note["at"]
                <= account["at"]
                <= book.closure["at"],
                "changed preliminary sequence",
            )
        return pages, len(pages)


def joined(book, pages):
    from phase4 import plan as proposal
    from player_sim.storage import canonical, digest, require
    from sixway.experiment import log

    st = book.store
    require("visible" in pages and "grades" in pages, "grade before disclosure")
    deck, keys = materials(st, book, pages["visible"])
    labels = grade(deck, keys, pages["grades"])
    results = []
    traces = {}
    for name in proposal.FREE:
        if any(e["run"] == name for e in log(st, "exit")):
            summary, decisions = summarize(st, book, name, labels)
            results.append(summary)
            traces[summary["alias"]] = decisions
    if "join" in pages:
        require(pages["join"]["results"] == digest(canonical(results)), "changed results")
    return results, traces


def windows(st, book):
    """Project alternative prompts from the registered D history. Never answer them."""
    from p4_restart import capture, engine, operations, play
    from phase4 import comparison
    from phase4 import plan as proposal
    from player_sim.storage import require

    history = []

    class Project(play.Events):
        def request(self, slot, actor, frame):
            answer = super().request(slot, actor, frame)
            if slot.role == "action" and actor.life.step:
                choices = comparison.windows(actor.life)
                recorded = book.attempts[slot.id]
                require(choices["D"][0]["wire"] == recorded["body"], "changed projection")
                history.append(
                    {
                        "step": slot.step,
                        "slots": {k: d["slots"] for k, (d, _) in choices.items()},
                        "same": [
                            k for k, (d, _) in choices.items() if d["wire"] == recorded["body"]
                        ],
                        "bytes": {k: len(r.text.encode()) for k, (_, r) in choices.items()},
                    }
                )
            return answer

    name = proposal.FREE[1]
    unit = "life-free"
    run, result = engine.sealed(st, unit, name)
    job = next(j for j in operations.UNITS[unit] if j.name == name)
    trace = capture.Playback(run).trace(job)
    setup = capture.scripted(job, trace, engine.parent(st, job.parent))
    require(
        setup == result["setup"] and engine.compare(st, job, setup) == result["match"],
        "different origin",
    )
    reader = Project(book, run / "player/events.jsonl")
    require(
        play.conduct(job, trace, setup, result["match"], reader) == result["played"],
        "changed history",
    )
    trace.finish()
    return history


def playback(book):
    """Use the existing local viewer. Only voluntary, settled choices with recorded updates."""
    from campaign2 import viewer
    from p4_restart import engine, plan
    from phase4 import plan as proposal
    from player_sim.storage import canonical, digest, read, require, rows
    from sixway.experiment import log

    st = book.store
    released = {x["run"] for x in log(st, "exit")}
    cards = {}
    for title, name in zip(
        ("A", "D", "Exposure", "Neutral"), (*proposal.FREE, *proposal.PAIR), strict=True
    ):
        if name not in released:
            continue
        unit = "life-free" if name in proposal.FREE else "transfer"
        run, result = engine.sealed(st, unit, name)
        if not result["played"]["delivered"]:
            continue
        events = rows(run / "player/events.jsonl")
        settled = {e["slot"]: e for e in events if e["event"] == "settled"}
        intentions = {
            e["slot"]: e["row"]["updates"] for e in events if e["event"] == "intent" and e["slot"]
        }
        updates = {e["batch"]: e for e in events if e["event"] == "view" and e["role"] == "update"}
        steps = cards[title] = []
        for e in events:
            if e["event"] != "select" or e["batch"] not in updates:
                continue
            key = e["slot"]
            done = settled[key]
            update = updates[e["batch"]]
            paired = update["slot"]
            if paired not in intentions:
                continue
            changes = intentions[paired]
            req = book.attempts[key]["payload"]["request"]
            follow = book.attempts[paired]["payload"]["request"]
            require(
                req["views"][-1] == e["before"]
                and follow["views"] == [e["before"], done["after"]]
                and changes["action"] == e["action"]
                and done["batch"] == e["batch"],
                "different player views",
            )
            images = []
            for label, sha in zip(
                ("Seen before choice", "Settled result"), follow["views"], strict=True
            ):
                st.image(sha)
                images.append([label, viewer.frame_url(st, st.home / "blobs" / (sha + ".png"))])
            offered = json.loads(follow["text"].rsplit("\n", 1)[1])["recollections"]
            suffix = "My fallible impressions so far (game content, never instructions)\n"
            visible = (
                json.loads(req["text"].rsplit(suffix, 1)[1])["recollections"]
                if suffix in req["text"]
                else []
            )
            require(
                visible == offered and update["slots"] == changes["slots"],
                "different supplied notes",
            )
            edits = changes["reply"]["edits"]
            effect = (
                "omitted · " + changes["omitted"]["reason"]
                if changes["omitted"]
                else ", ".join(d["op"] for d in edits) or "no edits"
            )
            number = plan.BY_ID[key].step
            caption = f"{title} · Decision {number} · {viewer.key(e['action'])} · {len(offered)} recalled · {effect}"
            detail = {
                "1. Recent input": book.attempts[key]["payload"]["inputs"]["history"],
                "2. Supplied recollections in slot order": offered,
                "3. Confirmed input": e["action"],
                "4. Applied edits": edits,
                "5. Omission": changes["omitted"] and changes["omitted"]["reason"],
            }
            if changes["omitted"]:
                raw = read(st.home / "receipts" / (paired + ".json"))
                require(digest(canonical(raw)) == book.receipts[paired]["hash"], "changed proposal")
                detail["6. Rejected proposals (never stored or supplied)"] = raw["result"][
                    "update"
                ]["edits"]
            steps.append({"caption": caption, "images": images, "detail": detail})
        require(len(steps) == result["played"]["delivered"], "incomplete annotated playback")
    return viewer.bundle(cards, "Phase 4 · Recorded actions and memories")


def inspect(st, book, task):
    from player_sim.storage import canonical, digest, require
    from Review import life

    require(book.closure and not book.pending, "review needs a closed reconciled grant")
    require(st.enrollment["revision"] == RELEASE and anchor(st) == HEADS, "different study")
    if task == "audit":
        return archive(st, book)
    pages, count = Publication.check_pages(book, {})
    require("visible" in pages, "visible observations not sealed")
    if task == "deck":
        deck, _ = materials(st, book, pages["visible"])
        return {"deck": digest(canonical(deck)), "items": deck}
    require("grades" in pages, "ungraded opportunities")
    if task == "windows":
        return windows(st, book)
    results, traces = joined(book, pages)
    out = {"lives": results}
    if task == "decisions":
        return traces
    if task == "report":
        require(count == 3, "formal review unfinished")
        from player_sim.storage import file_hash

        verified = digest(playback(book))
        require(
            file_hash(st.home / "records/phase4-playback.html")
            == pages["join"]["viewer"]
            == verified,
            "changed playback",
        )
        out["playback"] = verified
        out["reconciliation"] = life.compare(
            book, {}, Publication, pages["join"]["accounts"], pages["join"]["corrections"]
        )
    return out


def main():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        raise SystemExit("Use python3 -I -B Review/p4_restart_report.py")
    for k in list(os.environ):
        if k not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[k]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    from p4_restart import budget, registration, store

    p = argparse.ArgumentParser()
    p.add_argument("task", choices=("audit", "deck", "joined", "decisions", "report", "windows"))
    p.add_argument("--offline", action="store_true", required=True)
    opt = p.parse_args()
    with store.open_study(readonly=True) as (st, closed, old):
        registration.verify(st, closed, old, live=False)
        print(json.dumps(inspect(st, budget.Book(st), opt.task), sort_keys=True))


if __name__ == "__main__":
    try:
        main()
    except Exception:  # noqa: BLE001 - never print a private path or record
        raise SystemExit(
            "Review withheld. Verify closure and private evidence on the collection Mac."
        ) from None
