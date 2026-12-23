"""Recount the two closed Astra pairs from records outside the comparison tables."""

from collections import defaultdict
from datetime import datetime
from statistics import median

from player_sim import investigator, pixels
from player_sim.storage import checked_id, digest, read, require, rows, safe
from sixway.experiment import log
from subscription import plan


def timing(values):
    """Same nearest-rank p90 as v4, independently calculated."""
    if not values:
        return None
    ordered = sorted(values)
    return dict(
        n=len(values),
        median=round(median(values), 4),
        p90=round(ordered[-(len(values) // 10) - 1], 4),
    )


def changed_bands(choice_png, last_png):
    """Post-review visual check for the two observed dialogue layouts, never a label or gate."""
    view = (1280, 800)
    _, left = pixels.decode(choice_png, view)
    _, right = pixels.decode(last_png, view, delivered=False)
    bands = {"short": (500, 544), "tall": (622, 656)}
    result = []
    for name, (top, bottom) in bands.items():
        for y in range(top, bottom):
            line = slice(3 * (view[0] * y + 370), 3 * (view[0] * y + 570))
            if left[line] != right[line]:
                result.append(name)
                break
    return result


def revisits(choices, timeline):
    """Identical current PNGs can have different prior frames, histories and replies."""
    groups = defaultdict(list)
    for i in range(len(timeline)):
        groups[choices[i]["source"]].append(i)
    result = []
    for indices in groups.values():
        if len(indices) <= 1:
            continue
        earlier = {choices[i - 1]["source"] if i else None for i in indices}
        histories = {tuple(step["key"] for step in timeline[max(0, i - 8) : i]) for i in indices}
        result.append(
            dict(
                steps=[i + 1 for i in indices],
                keys=[timeline[i]["key"] for i in indices],
                distinct_prior_frames=len(earlier),
                distinct_histories=len(histories),
            )
        )
    return result


def check_life(home, assignment, measured, horizon):
    run = safe(home / checked_id(assignment["name"]))
    launches = rows(run / "launches.jsonl")
    start, finish = launches
    launches_s = (
        datetime.fromisoformat(finish["utc"]) - datetime.fromisoformat(start["utc"])
    ).total_seconds()
    folder = safe(run / "investigator" / checked_id(start["info"]["launch"]))
    choices = rows(run / "choices.jsonl")
    receipts = rows(run / "investigator/receipts.jsonl")
    timeline = measured["detail"]
    require(
        0 < len(choices) <= measured["cap"] == assignment["cap"]
        and len(timeline) + 2 == len(receipts)
        and len(choices) - len(timeline) in (0, 1)
        and start["event"] == "start"
        and finish["event"] == "exit"
        and finish["code"] == 0
        and launches_s >= 0,
        "inconsistent life endpoints",
    )
    pressed, generation, decisions = [], [], []
    valid = pauses = repeat = previous_move = consecutive_movement = 0
    last = None
    enters, quiet, bands = [], [], []
    for i, choice in enumerate(choices, 1):
        request = read(home / "requests" / (checked_id(choice["draw"]) + "-generate.json"))
        action = choice["action"]
        views = [q["source"] for q in choices[max(0, i - 2) : i]]
        require(
            request["request"]["views"] == views
            and choice["step"] == i
            and request["action"] == action
            and request["error"] == choice["error"]
            and choice["operation"] == "generate",
            "inconsistent action",
        )
        valid += int(not choice["error"])
        if choice["batch"] is None:
            require(
                i == len(choices) == len(timeline) + 1
                and (
                    choice["error"] or action["kind"] == "stop" or measured["stop"] == "resources"
                ),
                "unexpected nondelivery",
            )
            continue
        index = i + 1
        step = timeline[i - 1]
        timing_row = step["timing"]
        before = receipts[i - 1]["receipt"]
        after = receipts[i]["receipt"]
        moved = any(before[k] != after[k] for k in ("zone", "x", "y"))
        same = last == action
        effects = [item["kind"] for item in investigator.effects(before, after)]
        panels = [
            k for k in ("ui", "journal", "pause") if before["visual"][k] != after["visual"][k]
        ]
        candidate = same and not effects and not panels
        require(
            action
            and not choice["error"]
            and action["kind"] in ("pause", "tap")
            and before["batch"] == i
            and after["batch"] == choice["batch"] == index
            and action["keys"] == after["keys"]
            and step["step"] == i
            and step["key"] == ("+".join(action["keys"]) or "pause")
            and moved == step["moved"]
            and step["copy"] == same
            and step["effects"] == effects
            and step["panels"] == panels
            and step["repeated_quiet"] == candidate
            and timing_row["inference"] == request["elapsed"]
            and step["mode"] == before["ui"]
            and step["after"] == after["ui"],
            "inconsistent delivery",
        )
        repeat += int(same)
        consecutive_movement += int(same and moved and previous_move)
        if candidate:
            quiet.append(i)
        previous_move, last = moved, action
        if i <= horizon:
            generation.append(request["elapsed"])
            decisions.append(choice["elapsed"])
        if action["kind"] == "pause":
            require("age" not in timing_row, "unexpected pause key")
            pauses += 1
            continue
        event = read(folder / f"input.{index}")
        age = event["down"] - before["visual"]["at"]
        require(
            event["pressed"]
            and event["released"]
            and event["keys"] == action["keys"]
            and event["batch"] == index
            and age == timing_row["age"]
            and event["down"] - event["before"]["at"] == timing_row["pre_gap"]
            and age >= 0,
            "inconsistent physical delivery",
        )
        if i <= horizon:
            pressed.append(age)
        if action["keys"] == ["Enter"] and before["ui"] == "DialogueOpen":
            enters.append(i)
            observed = safe(run / "views" / (checked_id(choice["source"]) + ".png")).read_bytes()
            prior = safe(folder / f"before.{index}.png").read_bytes()
            require(
                digest(observed) == choice["source"] and digest(prior) == event["before"]["sha256"],
                "changed dialogue sample",
            )
            bands.append(dict(step=i, regions=changed_bands(observed, prior)))
    counts = measured["counters"]
    for k, v in dict(
        delivered=len(timeline),
        keys=len(timeline) - pauses,
        copy=repeat,
        repeat_move=consecutive_movement,
        repeated_quiet=len(quiet),
    ).items():
        require(counts.get(k, 0) == v, "changed repeat or delivery count")
    return (
        dict(
            attempts=len(choices),
            valid=valid,
            delivered=len(timeline),
            pressed=len(timeline) - pauses,
            pauses=pauses,
            undelivered=len(choices) - len(timeline),
            repeats=repeat,
            opportunities=max(0, len(timeline) - 1),
            dialogue_enter=enters,
            dialogue_band_changes=bands,
            quiet_steps=quiet,
            same_current_view=revisits(choices, timeline),
            launch_to_exit_s=round(launches_s, 3),
            timing_horizon=horizon,
            decision_s=timing(decisions),
            generation_s=timing(generation),
            age_s=timing(pressed),
        ),
        generation,
        pressed,
        decisions,
    )


def pair(store, measured, window):
    """Only after the visible observations and the measured join have been sealed."""
    require(len(log(store, "joined")) == 1, "missing comparison seal")
    lives = {}
    all_times = [[], [], []]
    for arm, record in measured.items():
        (assignment,) = [
            row for row in log(store, "life") if row["unit"] == plan.LIVES[arm][0].case
        ]
        horizon = window["lives"][arm]["planned"]
        require(0 < horizon <= record["cap"], "different horizon")
        lives[arm], *times = check_life(store.home, assignment, record, horizon)
        for pool, part in zip(all_times, times, strict=True):
            pool.extend(part)
    result = {"lives": lives}
    for name, values in zip(("inference_s", "age_s", "decision_s"), all_times, strict=True):
        result[name] = timing(values)
        if name != "decision_s":
            expected = window["latency"][name]
            require(
                result[name]
                == (None if expected is None else {k: expected[k] for k in ("n", "median", "p90")}),
                "pooled timing discrepancy",
            )
    return result
