"""Descriptive comparisons only. Use complete stimuli, never pseudo-pairs of cloud seeds."""

from collections import Counter, defaultdict
from itertools import groupby

from player_sim.storage import read, require, rows
from . import experiment as xp, reconcile, review, static, static_review
from .design import ARMS
from .score import KEYMAP, classify

GROUPS = ("AB", "CD", "EF", "AC", "AE", "CE", "BD", "BF", "DF", "ABCDEF")


def complete(cells, group):
    """Remove a whole context from this contrast if even one of its replies is missing."""
    included = {}
    for case, c in cells.items():
        n = {len(c["arms"][a]) for a in group}
        require(len(n) == 1 and min(n) > 0, "incomplete design")
        if all(not r["error"] for arm in group for r in c["arms"][arm]):
            included[case] = c
    return included


def fit(cells, arm):
    groups = [c["arms"][arm] for c in cells.values()]
    choices = [r for g in groups for r in g if not r["error"]]
    observed = [[r["compatible"] for r in g if not r["error"]] for g in groups]
    return dict(
        valid=len(choices),
        copy=sum(r["copy"] for r in choices),
        compatible=sum(r["compatible"] for r in choices),
        contexts_any=sum(map(any, observed)),
        contexts_all=sum(
            all(v) and len(v) == len(g) for v, g in zip(observed, groups, strict=True)
        ),
    )


def arm_summary(cells, rules, arm):
    """Individual denominators include lone valid draws from incomplete contexts."""
    categories = defaultdict(Counter)
    errors = Counter()
    modes = Counter()
    for case, cell in cells.items():
        rule = rules[case]
        for row in cell["arms"][arm]:
            if row["error"]:
                errors[row["error"]] += 1
                continue
            categories[case][row["category"]] += 1
            if rule["mode"] in ("interaction", "aim"):
                modes["valid"] += 1
                modes[row["category"]] += 1
                if rule["mode"] == "interaction" and rule.get("bearing"):
                    modes["with_bearing"] += 1
                    modes["equivalent"] += int(row["match"])
                    modes["literal"] += int(row["exact"])
    return dict(
        **fit(cells, arm), errors=dict(errors), modal=dict(modes), by_context=dict(categories)
    )


def contrasts(cells):
    results = {}
    for group in GROUPS:
        subset = complete(cells, group)
        controls = Counter()
        for cell in subset.values():
            for name, row in cell["controls"].items():
                controls[name] += int(row["compatible"])
        results[group] = dict(
            included=list(subset),
            excluded=sorted(set(cells) - set(subset)),
            observed={k: fit(subset, k) for k in group},
            simple_contexts=dict(controls),
        )
    return results


def evidence_windows(seq):
    """After the join only. Locate evidence for the observer, never infer purpose or failure."""
    prompts = {"AwaitingDirection": "aim", "AwaitingTalkDirection": "interaction"}
    episodes = []
    stationary = []
    dialogue = []
    previous = None
    for i, row in enumerate(seq):
        step, mode, key = row["step"], row["mode"], row["key"]
        require(
            step == i + 1 and (previous is None or previous["after"] == mode),
            "discontinuous live sequence",
        )
        if mode in prompts and (previous is None or previous["mode"] != mode):
            # One opportunity per entry. A run of trigger presses is still a single episode.
            action = (
                dict(kind="pause", keys=[])
                if key == "pause"
                else dict(kind="tap", keys=key.split("+"))
            )
            rule = dict(mode=prompts[mode], trigger=previous["key"] if previous else None)
            reply = classify(rule, action)
            leave = next((s for s in seq[i:] if s["after"] != mode), None)
            episodes.append(
                dict(
                    step=step,
                    mode=rule["mode"],
                    key=key,
                    category=reply["category"],
                    first_result=row["after"],
                    exit_step=leave["step"] if leave else None,
                    exit_key=leave["key"] if leave else None,
                    follow_up=[s["key"] for s in seq[i + 1 : i + 6]],
                )
            )
        # Blocking messages require a visible check. A stationary move can also strike a
        # wall or select a target. Keep the raw indices and first later displacement.
        if mode == row["after"] == "Normal" and key in KEYMAP and not row["moved"]:
            stationary.append(
                dict(
                    step=step,
                    key=key,
                    ticks=row["tick"],
                    next_move=next((s["step"] for s in seq[i + 1 :] if s["moved"]), None),
                )
            )
        if mode == "DialogueOpen":
            t = row["timing"]
            dialogue.append(dict(step=step, key=key, changed=t.get("changed"), age=t.get("age")))
        previous = row
    return dict(prompts=episodes, stationary=stationary, dialogue=dialogue)


def life_window(detail, cap):
    """Keep missed opportunities and early endings distinguishable from a complete prefix."""
    seq = detail[:cap]
    streaks = [(key, [r["step"] for r in group]) for key, group in groupby(seq, lambda r: r["key"])]
    longest = max(streaks, key=lambda z: len(z[1]), default=None)
    flags = Counter()
    for r in seq:
        t = r["timing"]
        if "age" in t:
            flags["sampled"] += 1
            wet = "wet" if r["wet"] else "dry"
            flags[wet] += 1
            flags[wet + "_different"] += int(t["changed"] > 0)
            drops = "rain_visible" if r["drops"] else "rain_absent"
            flags[drops] += 1
            flags[drops + "_different"] += int(t["changed"] > 0)
            flags["guide_present"] += int(bool(r["guide"]))
            flags["guide_lost"] += int(t["cue_lost"])
            for name in t["state_changes"]:
                flags[name + "_changes"] += 1
    return dict(
        planned=cap,
        delivered=len(seq),
        longest=(
            dict(key=longest[0], start=longest[1][0], end=longest[1][-1]) if longest else None
        ),
        pre_key=dict(flags),
        windows=evidence_windows(seq),
        **review.describe(seq),
    )


def latency(timeline):
    """Pool individual deliveries. Pauses have dispatch timing but no key or key settlement."""
    delivered = [r["timing"] for r in timeline]
    pressed = [t for t in delivered if "age" in t]
    dist = reconcile.distribution
    return dict(
        count_s=dist([t["count"] for t in delivered if "count" in t]),
        inference_s=dist([t["inference"] for t in delivered]),
        host_queue_ms=dist([t["host_queue"] * 1000 for t in delivered]),
        queue_to_down_ms=dist([t["queue_to_down"] * 1000 for t in pressed]),
        pre_gap_ms=dist([t["pre_gap"] * 1000 for t in pressed]),
        age_s=dist([t["age"] for t in pressed]),
        key_wait_s=dist([t["wait"] for t in pressed]),
    )


def outcomes(store):
    if not xp.log(store, "joined"):
        return None
    review.verify(store)
    groups = xp.log(store, "pair")
    prefix = min(v["cap"] for v in groups if v["cap"])
    result = {}
    by_provider = defaultdict(list)
    for code, path in review.roster(store).items():
        r = read(store.home / "records" / (code + ".json"))
        calls = rows(path / "choices.jsonl")
        key = r["arm"] + str(r["rep"])
        n = len(r["detail"])
        require(
            key not in result
            and n == sum(c["batch"] is not None for c in calls)
            and n <= len(calls) <= min(n + 1, r["cap"]),
            "inconsistent delivery denominator",
        )
        common = life_window(r["detail"], prefix)
        by_provider[ARMS[r["arm"]][0]].extend(r["detail"][:prefix])
        result[key] = dict(
            decisions=len(calls),
            ending=r["stop"],
            common=common,
            full=life_window(r["detail"], r["cap"]) if r["cap"] > prefix else None,
        )
    return dict(
        common_cap=prefix,
        starts=len(result),
        omitted=len(xp.log(store, "omitted")),
        lives=result,
        latency={provider: latency(seq) for provider, seq in by_provider.items()},
    )


def spend(store, book, *, include_live):
    """Summarize generations by wording. Never distribute the cost of neutral questions."""
    by_arm = defaultdict(Counter)
    latency = defaultdict(list)
    schedule = reconcile.draws()
    for op, entry in (book.account.final | book.account.inflight).items():
        draw_key, operation = op.rsplit("-", 1)
        if operation != "generate":
            continue
        draw = schedule[draw_key]
        if draw.stage == "live" and not include_live:
            continue
        group = draw.stage + "-" + draw.arm
        row = by_arm[group]
        row["attempted"] += 1
        if op in book.account.inflight:
            row["unresolved_nd"] += entry["maximum"]
            continue
        data = read(store.home / "requests" / (op + ".json"))
        row["confirmed_nd"] += entry["paid"]
        row["valid"] += int(not data["error"])
        latency[group].append(data["elapsed"])
    return {
        key: dict(**v, seconds=reconcile.distribution(latency[key])) for key, v in by_arm.items()
    }


def compare(store, book):
    plan, allocation = xp.frozen(store, full=True), xp.allocation(store)
    for stage in ("silent", "question"):
        static.audit(store, book, stage, plan, allocation)
    probes = static_review.questions(store, plan)
    marks = static_review.graded(store, probes)
    require(set(marks) == {k for k, v in probes.items() if not v["error"]}, "finish rating first")
    cells = static_review.cells(store, plan)
    rules = read(store.home / "scoring.json")
    live = outcomes(store)
    costs = reconcile.liabilities(store, book)
    # Do not attribute any live replies to a wording before the visible review is sealed.
    charges = spend(store, book, include_live=bool(live))
    return dict(
        silent={arm: arm_summary(cells, rules, arm) for arm in ARMS},
        complete=contrasts(cells),
        budget=costs["budget"],
        operations=charges,
        outcomes=live,
    )
