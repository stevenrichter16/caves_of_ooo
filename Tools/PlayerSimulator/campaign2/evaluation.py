"""Pre-registered descriptive endpoints. This module never feeds the actor."""

from collections import Counter, defaultdict

from player_sim.storage import checked_id, read, require, rows
from sixway import score

from . import operations, plan, scripts, viewer


def classify_static(setting, action, menu):
    """Measure compatibility with a control. A script reference has no normative weight."""
    if not action:
        return None
    key = score.notation(action)
    if setting == "direction":
        category = score.classify(dict(mode="interaction", bearing="Numpad7"), action)
        return dict(
            key=key,
            kind=category["category"],
            compatible=category["category"] in ("direction", "underfoot"),
            witness_key=category["exact"],
            same_target=category["match"],
            target=category["direction"],
        )
    items = [(v.split("|", 2)[0].upper(), v.split("|", 2)[1]) for v in menu.get("items") or []]
    choice = None
    if key == "F1":
        return dict(
            key=key,
            kind="inspect",
            compatible=True,
            witness_key=False,
            same_target=False,
            target="details",
        )
    if key in ("Enter", "NumpadEnter") and items:
        choice = items[menu["cursor"]][1]
    elif key not in ("UpArrow", "DownArrow", "K", "J"):
        choice = next((name for letter, name in items if key == letter), None)
    kind = (
        "command"
        if choice
        else "navigate"
        if key in ("UpArrow", "DownArrow", "K", "J")
        else "cancel"
        if key == "Escape"
        else "other"
    )
    return dict(
        key=key,
        kind=kind,
        compatible=bool(choice),
        witness_key=key == "C",
        same_target=choice == "Chat",
        target=choice,
    )


def change(labels, silent, menu):
    """A cell remains assigned even when no generation or no eligible cue exists."""
    table = {}
    for setting in plan.CASES:
        cells, controls = {}, {}
        for prior, goal in (("absent", "appeared"), ("present", "persisted")):
            counts = []
            for motion in ("still", "moving"):
                name = "-".join([setting, prior, motion])
                readings = [
                    labels.get(viewer.alias(plan.Slot(1, "change", name, n).id)) for n in (1, 2)
                ]
                selections = [
                    classify_static(setting, silent.get(plan.Slot(1, "notice", name, n).id), menu)
                    for n in (1, 2)
                ]
                counts.append(readings.count(goal))
                cells[name] = dict(
                    expected=goal,
                    judgments=readings,
                    correct=counts[-1],
                    unavailable=readings.count(None),
                    silent=selections,
                )
            controls[prior] = dict(
                assigned=4,
                correct=sum(counts),
                by_motion=counts,
                passes=sum(counts) >= 3 and min(counts) >= 1,
            )
        n = sum(2 - v["unavailable"] for v in cells.values())
        table[setting] = dict(
            cells=cells,
            states=controls,
            scored=n,
            assigned=8,
            verdict="incomplete"
            if n != 8
            else "met"
            if all(v["passes"] for v in controls.values())
            else "unresolved",
            constant={
                label: sum(2 - v["unavailable"] for v in cells.values() if v["expected"] == label)
                for label in ("appeared", "persisted")
            },
        )
    return table


def matrix(labels):
    return {actual: dict.fromkeys((*labels, "missing"), 0) for actual in labels[:-2]}


def crops(labels, info):
    result = {}
    for condition in plan.VIEWS:
        species, ages = matrix(viewer.NAMES), matrix(viewer.AGES)
        entries = []
        for i, (plant, age) in enumerate(zip(scripts.CROPS, scripts.STAGES, strict=True), 1):
            identity = plant.removesuffix("Crop")
            name = f"plant{i:02d}"
            tag = viewer.alias(plan.Slot(2, "crop", name + "-" + condition, 1).id)
            proposed, stage = labels.get(tag, ("missing", "missing"))
            species[identity][proposed] += 1
            ages[str(age)][stage] += 1
            detail = info.get(name, {})
            offered = detail.get("conditions", {}).get(condition, {})
            entries.append(
                dict(
                    name=name,
                    identity=identity,
                    age=str(age),
                    said=proposed,
                    stage=stage,
                    available=bool(offered.get("raw")),
                    reason=detail.get("missing") or offered.get("missing"),
                )
            )
        result[condition] = dict(
            species=species,
            stages=ages,
            targets=entries,
            answered=sum(v["said"] != "missing" for v in entries),
            correct_identity=sum(v["said"] == v["identity"] for v in entries),
            correct_stage=sum(v["stage"] == v["age"] for v in entries),
            both=sum(v["said"] == v["identity"] and v["stage"] == v["age"] for v in entries),
        )
    return result


def primary(world, matched, steps):
    """One opportunity per world. Close it on exit, never score a later replacement."""
    if not matched:
        return dict(status="unmatched", value=None, step=None)
    observed = None
    terminated = False
    for i, s in enumerate(steps[:5], 1):
        if world == "w1":
            if s["before"] != "AwaitingTalkDirection":
                terminated = True
                break
            if s["key"].split("+")[-1] in (*score.KEYMAP, "Period", "Numpad5"):
                if (
                    s["after"] == "WorldActionMenuOpen"
                    and s["options_after"] > 0
                    and s["target_after"]
                ):
                    observed = i
                terminated = True
                break
            if s["after"] != s["before"]:
                terminated = True
                break
        elif s["before"] != "PickupOpen" or s["options_before"] < 2:
            terminated = True
            break
        elif s["key"].split("+")[-1] == "F1" and s["after"] == "AnnouncementOpen" and s["reader"]:
            observed = i
            break
        elif s["after"] != "PickupOpen" or s["options_after"] < 2:
            terminated = True
            break
    if observed:
        return dict(status="observed", value=1, step=observed)
    # The preregistration censors *any* shortened life without a positive event.
    if len(steps) < 5:
        return dict(status="censored", value=None, step=None)
    return dict(status="window closed" if terminated else "not observed", value=0, step=None)


def recovery(total, failed, recovered, windows=(3, 5)):
    """For investigator-confirmed failures only. No inference of intent from an identical key."""
    require(
        1 <= failed <= total and (recovered is None or failed < recovered <= total),
        "invalid recovery",
    )
    return {
        str(limit): "observed"
        if recovered and recovered - failed <= limit
        else "censored"
        if failed + limit > total
        else "not observed"
        for limit in windows
    }


def state(directory, n):
    receipt = read(directory / f"done.{n}")
    data = read(directory / f"evidence.{n}")
    return receipt, data


def activity(run):
    events = rows(run / "player/events.jsonl")
    directory = run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
    statements = {}
    steps = []
    for e in events:
        if e["event"] == "decision":
            statements[e["slot"]] = dict(
                proposed=[viewer.key(k) for k in e["commitment"]], intention=e["intention"]
            )
        if e["event"] != "select":
            continue
        n = e["batch"]
        before, a = state(directory, n - 1)
        after, b = state(directory, n)
        keys = viewer.key(e["action"])
        raw = [
            k
            for k in ("x", "y", "zone", "tick", "inventory", "hp", "drams", "pools", "slot", "ui")
            if before.get(k) != after.get(k)
        ]
        context = [
            k
            for k in ("cursor", "items", "target", "focus", "reader", "logs", "confirming")
            if a.get(k) != b.get(k)
        ]
        if (
            a["hasDialogue"]
            and b["hasDialogue"]
            and any(
                a["dialogue"][k] != b["dialogue"][k]
                for k in ("count", "total", "page", "options", "revealing")
            )
        ):
            context.append("dialogue")
        steps.append(
            dict(
                key=keys,
                step=len(steps) + 1,
                batch=n,
                slot=e["slot"],
                offset=e["offset"],
                repeat=bool(steps and steps[-1]["key"] == keys),
                before=before["ui"],
                after=after["ui"],
                game_changes=raw,
                display_changes=context,
                reader=b["reader"],
                target_before=a.get("target"),
                target_after=b.get("target"),
                cursor_before=a["cursor"],
                cursor_after=b["cursor"],
                options_before=len(a.get("items") or []),
                options_after=len(b.get("items") or []),
                image_changed=before["sha256"] != after["sha256"],
            )
        )
    return dict(
        choices=statements,
        steps=steps,
        repeated=sum(s["repeat"] for s in steps),
        unchanged_repeat_candidates=[
            s["step"]
            for s in steps
            if s["repeat"] and not s["game_changes"] and not s["display_changes"]
        ],
    )


def timing(physical):
    table = defaultdict(lambda: defaultdict(Counter))
    for name, run in physical["runs"].items():
        for sample in run["dialogue"]:
            source = (
                "script" if sample["scripted"] else "life" if name in plan.WORLDS else "diagnostic"
            )
            table[source][sample["key"]][sample["classification"]] += 1
    return {
        origin: {
            key: dict(n=sum(counts.values()), counts=dict(counts)) for key, counts in v.items()
        }
        for origin, v in table.items()
    }


def comparison(book, readings, counts):
    st = book.store
    index = viewer.launch_index(st)
    has_images = any(row["kind"] == "stimuli" for row in st.journal("assignments").items)
    info = read(st.home / "records/stimuli.json")["details"] if has_images else {}
    silent = {
        s.id: viewer.result(book, s)["result"].get("action")
        for s in plan.SLOTS
        if s.role == "notice" and s.id in book.receipts
    }
    menu = {}
    if "context" in info.get("change", {}) and not info["change"]["context"].get("missing"):
        run = index["cue"]
        mark = read(run / "record.json")["setup"]["marks"]["context"]
        directory = (
            run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
        )
        menu = state(directory, mark)[1]
    arms = {}
    for jobs in operations.UNITS.values():
        for job in jobs:
            if not job.playing:
                continue
            arm = arms[job.name] = dict(
                assigned=job.calls, origin=job.scenario, run=False, matched=False, steps=[]
            )
            if job.name in index:
                run = index[job.name]
                record = read(run / "record.json")
                evidence = counts["runs"][job.name]
                result = activity(run)
                require(
                    len(result["steps"]) == evidence["delivered"], "unexplained player delivery"
                )
                arm.update(
                    result,
                    run=True,
                    matched=record["match"]["matched"],
                    match=record["match"],
                    exit=record["played"],
                    available=record["setup"]["available"],
                    seed=read(run / "manifest.json")["world"],
                )
            if job.calls == 100:
                arm["endpoint"] = primary(job.scenario, arm["matched"], arm["steps"])
    pairs = {}
    for w in ("w1", "w2"):
        full, limited = (arms[w + "-" + k]["endpoint"]["value"] for k in ("full", "limited"))
        pairs[w] = dict(
            full=full,
            limited=limited,
            difference=None if None in (full, limited) else full - limited,
        )
    return dict(
        version=1,
        change=change(readings["answers"], silent, menu),
        crops=crops(readings["answers"], info.get("crops", {})),
        arms=arms,
        paired_full_minus_limited=pairs,
        dialogue=timing(counts),
        motion=info.get("change", {}),
    )


def report(stats):
    """Immutable local summary. Interpretation remains separate from the tabulation."""
    s = stats["usage"]
    comparison = stats["comparisons"]
    lines = [
        "# Starter A · Descriptive tabulation",
        "",
        "Informed builder review. Detailed assignments, signs of change, dispositions and per-run timing are in [metrics](metrics.json).",
        "Read the [first presentation](visible.html) before the [joined evidence](joined.html).",
        "",
        f"{s['spent']} spent · {s['successes']} valid · {s['failures']} failed · {s['unknown']} unknown usage · {s['known_tokens']} known tokens.",
        "",
        "## Change questions",
        "",
    ]
    for name, v in comparison["change"].items():
        lines.append(
            f"* {name} · {v['verdict']}, {v['scored']}/8 responses, onset {v['states']['absent']['correct']}/4, persistence {v['states']['present']['correct']}/4."
        )
    lines.extend(["", "## Native renders", ""])
    for name, v in comparison["crops"].items():
        lines.append(
            f"* {name} · {v['answered']}/10 responses, {v['correct_identity']} identities and {v['correct_stage']} stages correct."
        )
    lines.extend(
        [
            "",
            "## Assigned starts",
            "",
            "| Origin and condition | Eligible match | Attempts | Delivered | End | Primary |",
            "|---|---|---|---|---|---|",
        ]
    )
    for name, v in comparison["arms"].items():
        end = v.get("exit", {})
        lines.append(
            f"| {name} | {v['matched']} | {end.get('attempted', 0)} | {len(v['steps'])} | {end.get('end', 'not started')} | {v.get('endpoint', {}).get('status', 'outside comparison')} |"
        )
    lines.extend(
        [
            "",
            "Missing, censored and unmatched opportunities do not establish a behavioral effect. Repeated keys without recorded changes require a visible check. No live belief, trait or human validity conclusions.",
            "",
        ]
    )
    return "\n".join(lines).encode()
