"""One-way physical reconstruction from the immutable interrupted B recording.

The investigator can veto a different path. The projection consumes only the
fresh normalized frames and the public actions which produced them.
"""

import time
from datetime import datetime

from player_sim.checkpoints import identity
from player_sim.storage import canonical, checked_id, digest, read, require, rows, safe, tree_hash
from starter_b.locks import HOME as BASELINE

from . import attention, contract, plan, scripts

LENGTH = 69
OPENING = 4
FINAL = OPENING + LENGTH


def archive():
    from starter_b.capture import Playback

    from Review.b_interruption import TAIL

    (item,) = [
        r["data"]["spec"]
        for r in rows(BASELINE / "cleanup.jsonl")
        if r["kind"] == "register" and r["data"]["unit"] == "life-w1"
    ]
    run = safe(BASELINE / checked_id(item["directory"]) / "w1-limited")
    require(tree_hash(run) == TAIL, "changed reconstruction source")
    source = Playback(run)
    events = rows(run / "player/events.jsonl")
    selected = [v for v in events if v["event"] == "select"]
    require(
        len(selected) == LENGTH
        and len(source.recorded) == FINAL + 1
        and events[-1]["event"] == "withheld"
        and events[-1]["batch"] == FINAL
        and events[-1]["slot"] == plan.original.SLOTS[170].id
        and all(
            v["slot"] == plan.original.SLOTS[n + 101].id
            and v["batch"] == OPENING + n + 1
            and v["action"] == source.recorded[v["batch"]][0]
            for n, v in enumerate(selected)
        ),
        "changed action source",
    )
    (failed,) = [
        v["data"]
        for v in rows(BASELINE / "usage.jsonl")
        if v["kind"] == "intent" and v["data"]["slot"] == events[-1]["slot"]
    ]
    return source, failed["body"]


def observed(receipt, evidence):
    """Compare the world and the meaning at dispatch. Keep animation clocks separate."""
    state = dict(
        identity(receipt),
        pools=receipt["pools"],
        keys=receipt["keys"],
        pending=receipt["pending"],
        turn=receipt["turn"],
        ui=receipt["ui"],
    )
    state.update(
        {
            k: evidence[k]
            for k in (
                "cursor",
                "target",
                "focus",
                "modal",
                "confirming",
                "reader",
                "items",
                "death",
                "boot",
                "logs",
                "hasDialogue",
                "hasHandler",
            )
        }
    )
    state["alignment"] = evidence["seed"]
    for field, flag in (("dialogue", "hasDialogue"), ("handler", "hasHandler")):
        ignore = ("at", "count", "revealing") if field == "dialogue" else ("at", "count")
        state[field] = (
            {k: v for k, v in evidence[field].items() if k not in ignore}
            if evidence[flag]
            else None
        )
    return state


def measurement(source, frame):
    n = frame.n
    old = source.receipts[n]
    before = observed(old, read(source.directory / f"evidence.{n}"))
    after = observed(frame.receipt, frame.evidence)
    return dict(
        batch=n,
        original=digest(canonical(before)),
        copied=digest(canonical(after)),
        differences=scripts.differing(before, after),
        raw_equal=old["sha256"] == frame.receipt["sha256"],
        normalized_equal=source.recorded[n][2] == frame.view,
    )


def views(trace, result):
    restore = result["reconstruction"]
    actions = restore["actions"]
    require(
        len(actions) == LENGTH
        and result["marks"]["exposure"] == FINAL
        and restore["complete"]
        and trace.frozen,
        "incomplete reconstruction",
    )
    state = attention.Attention(True)
    for i in range(len(actions) + 1):
        public, meta = state.view(trace.frame(OPENING + i).view, actions[:i])
    return state, actions.copy(), public, meta


def replay(source, failed_body, trace, result):
    require(
        result["marks"]["exposure"] == trace.index == OPENING and not trace.frozen,
        "invalid reconstruction boundary",
    )
    tests = [measurement(source, trace.frame(OPENING))]
    actions = []
    info = result["reconstruction"] = dict(complete=False, checks=tests, actions=actions)
    result["marks"]["original_exposure"] = OPENING
    result["available"] = False
    for n in range(OPENING + 1, FINAL + 1):
        if tests[-1]["differences"]:
            break
        action = source.recorded[n][0]
        require(action is not None and action["kind"] in ("tap", "pause"), "invalid prefix")
        interval = (
            datetime.fromisoformat(source.selected[n]["utc"])
            - datetime.fromisoformat(source.completed[n - 1]["utc"])
        ).total_seconds()
        require(0 <= interval < plan.LIMITS["operation_seconds"], "unregistered delay")
        if trace.recorded is None:
            time.sleep(interval)
        last = n == FINAL
        op = "start" if last else "observe"
        frame = trace.take(action, op, 0, last)
        require(frame.n == n, "missing reconstruction receipt")
        actions.append(action)
        result["controls"].append(
            dict(batch=n, action=action, operation=op, argument=0, matched=last)
        )
        tests.append(measurement(source, frame))
        result["marks"]["exposure"] = n
        if trace.recorded is None and (len(actions) % 20 == 0 or last):
            print("Reconstructed", len(actions), "of", LENGTH, "without inference", flush=True)
    if tests[-1]["differences"]:
        if trace.recorded is None:
            print(
                "Reconstruction withheld at",
                tests[-1]["batch"],
                tests[-1]["differences"],
                flush=True,
            )
        return result
    info["complete"] = True
    _, _, public, _ = views(trace, result)
    # A physically new capture must not silently resend the prior failed wire.
    _, wire = contract.encode(plan.SLOTS[0], public)
    info["distinct"] = digest(wire) != failed_body
    result["available"] = info["distinct"]
    return result
