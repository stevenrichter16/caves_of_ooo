"""Descriptive checks after the first reading. No reward, inference, new trial or match waiver."""

from collections import Counter
from itertools import combinations

from PIL import Image, ImageChops

from player_sim import pixels
from player_sim.storage import checked_id, read, require, rows
from starter_b import attention, engine, evaluation, recount, stimuli

from . import stop_screen


def before_key(folder, n):
    """Return the last independent image before dispatch. No input can intervene."""
    event = read(folder / f"input.{n}")
    origin = read(folder / f"done.{n - 1}")["visual"]
    last = event["before"]
    require(origin["at"] <= last["at"] <= event["queued"] <= event["down"], "late pre-key sample")
    fields = (
        "ui",
        "tick",
        "guide",
        "phase",
        "drops",
        "wet",
        "effect",
        "saving",
        "stable",
        "readyTurn",
    )
    return raw(folder / f"before.{n}.png"), dict(
        seconds=last["at"] - origin["at"], changed=[k for k in fields if origin[k] != last[k]]
    )


def raw(path):
    size, rgb = pixels.decode(path.read_bytes(), attention.VIEW, delivered=False)
    return Image.frombytes("RGB", size, rgb)


def swapped(left, right, last_left, last_right):
    """Only count original disagreements. Equality can arise on either or both sides."""
    initial = stop_screen.mask(left, right)
    residual = ImageChops.darker(
        stop_screen.mask(left, last_right), stop_screen.mask(right, last_left)
    )
    unresolved = ImageChops.darker(initial, residual)
    return dict(
        changed_to_other=sum(initial.histogram()[1:]) - sum(unresolved.histogram()[1:]),
        last_difference=sum(stop_screen.mask(last_left, last_right).histogram()[1:]),
    )


def witness_pixels(st, actors):
    result = {}
    for world, witness in engine.worlds(st).items():
        a, b = engine.witnesses(st, world)
        pair = {
            side: engine.record(st, "test-a", "test-" + side + "-" + world)[0]
            for side in ("a", "b")
        }
        require(
            witness["available"]
            and not witness["matched"]
            and engine.remove_images(a["proof"]) == engine.remove_images(b["proof"]),
            "unexpected pair",
        )
        if world == "w1":
            pair.update(actors)
        comparisons = {}
        for n in range(a["marks"]["aligned"], a["marks"]["exposure"] + 3):
            frames = {
                k: stimuli.frame(run, n)
                for k, run in pair.items()
                if k not in actors or n <= a["marks"]["exposure"]
            }
            snapshots = {k: attention.decode(f.view) for k, f in frames.items()}
            later = {}
            if n <= a["marks"]["exposure"] + 1:
                later = {
                    k: before_key(pair[k] / "investigator" / checked_id(f.receipt["launch"]), n + 1)
                    for k, f in frames.items()
                }
            for (x, left), (y, right) in combinations(frames.items(), 2):
                diff = stop_screen.mask(snapshots[x], snapshots[y])
                values = stop_screen.sample(diff)
                values["over_one"] = sum(diff.histogram()[2:])
                values["same_file"] = left.receipt["sha256"] == right.receipt["sha256"]
                if values["different"] and later:
                    values["before_dispatch"] = dict(
                        samples=[later[x][1], later[y][1]],
                        **swapped(snapshots[x], snapshots[y], later[x][0], later[y][0]),
                    )
                comparisons[f"{n} {x} {y}"] = values
        result[world] = dict(
            matched=False, exposure=a["marks"]["exposure"], comparisons=comparisons
        )
    return result


def timing(folder, n):
    """Compare both raw rasters. Unchanged menu names do not establish stable input bindings."""

    image, meta = before_key(folder, n)
    delta = stop_screen.mask(raw(folder / f"{n - 1}.png"), image)
    return dict(**stop_screen.sample(delta), **meta)


def glyphs(record):
    return (record["count"], record["total"], record["page"] + 1, record["revealing"])


def rollout(run):
    evidence = evaluation.activity(run)
    steps = evidence["steps"]
    views = [x for x in rows(run / "player/events.jsonl") if x["event"] == "view"]
    directory = run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
    start = read(run / "handoff.json")
    require(
        start["match"]["exploratory"] and not start["match"]["matched"], "unexpected comparison"
    )
    exposure = start["setup"]["marks"]["exposure"]
    inputs = []
    delays = []
    dialogue = {}
    calls = []
    mask = []
    for i, step in enumerate(steps):
        k = step["batch"]
        event = views[i]
        require(
            k == exposure + step["step"] == event["batch"] + 1 and event["slot"] == step["slot"],
            "step gap",
        )
        initial, a = evaluation.state(directory, k - 1)
        final, b = evaluation.state(directory, k)
        cmd, measure, observed = recount.press(directory, k)
        boxes = event["attention"]["boxes"]
        mask.append(boxes)
        if cmd["kind"] == "tap":
            delays.append(dict(step=i + 1, **timing(directory, k)))
        if a["hasDialogue"]:
            dialogue[i + 1] = dict(
                key=step["key"],
                decision=glyphs(a["dialogue"]),
                handler=glyphs(b["handler"]) if b["hasHandler"] else None,
                after=glyphs(b["dialogue"]) if b["hasDialogue"] else None,
                classification=observed["classification"] if observed else None,
                handler_s=observed["at_handler"] if observed else None,
                pause_s=None if observed else measure["settlement"],
            )
        if not step["game_changes"] and not step["display_changes"]:
            inputs.append([i + 1, step["key"], step["before"]])
        calls.append(
            [
                i + 1,
                step["key"],
                final["x"],
                final["y"],
                final["tick"],
                final["ui"],
                final["stable"] and not final["pending"],
                initial["visual"]["drops"],
            ]
        )
    moves = [s["step"] for s in steps if {"x", "y"}.intersection(s["game_changes"])]
    repeated = [s["step"] for s in steps if s["repeat"]]
    return dict(
        primary=evaluation.primary("w1", start["match"]["matched"], steps),
        delivered=len(steps),
        movement=len(moves),
        repeats=len(repeated),
        repeated_in_place=[n for n in repeated if n not in moves],
        inventory=[s["step"] for s in steps if "inventory" in s["game_changes"]],
        unchanged_tracked=inputs,
        immediate_repeat_without_tracked_change=evidence["unchanged_repeat_candidates"],
        direction_contexts=[
            (s["step"], s["key"], s["target_after"], s["options_after"])
            for s in steps
            if s["before"] == "AwaitingTalkDirection"
        ],
        unstable_results=[x[0] for x in calls if not x[-2]],
        drop_views=[x[0] for x in calls if x[-1]],
        dialogue=dialogue,
        pre_key=dict(
            samples=len(delays),
            different=sum(v["different"] > 0 for v in delays),
            over_eight=sum(v["over_eight"] > 0 for v in delays),
            changes=dict(Counter(k for v in delays for k in v["changed"])),
        ),
        trajectory=[x[:-2] for x in calls],
        geometry=mask,
    )


def analyze(st, actors):
    return dict(
        witnesses=witness_pixels(st, actors),
        exploratory={name: rollout(path) for name, path in actors.items()},
    )
