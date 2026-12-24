"""Registered frost-tonic controls. No suggested action or expected effect in a role."""

import re
from copy import deepcopy

from campaign2.cognition import memory as m
from phase4 import comparison, retrieval
from phase4 import plan as proposal
from player_sim.storage import Refused, atomic, digest, require

from . import capture, dispatch, operations, plan, play

SETTINGS = ("witness", "alternate", "market")
TONIC = "FrostTonic"


def lines(frame, key):
    return [
        v.split("|")[1:] for v in frame.evidence.get("transfer") or [] if v.startswith(key + "|")
    ]


def single(frame, key):
    items = lines(frame, key)
    return items[0][0] if len(items) == 1 else ""


def resources(frame):
    return {
        k: frame.receipt[k]
        for k in ("tick", "build", "zone", "x", "y", "inventory", "drams", "hp", "slot")
    }


def menu(take, label):
    item = take("I", sync=True, tag=label + "-bag")
    for i in range(17):
        if single(item, "pick") == TONIC:
            frame = take("Enter", sync=True, tag=label + "-item")
            key = single(frame, "shortcut")
            if single(frame, "menu") == TONIC and re.fullmatch("[A-Z]", key):
                return frame, key
            break
        if i < 16:
            item = take("DownArrow", sync=True)
    return None, None


def prepare(job, take, result, loaded):
    neutral = job.name == proposal.PAIR[1]
    variant = {"alternate": 1, "market": 2}.get(job.name, 0)
    proof = result["proof"]
    proof["at"] = "earlier"
    aligned = take(op="align", argument=plan.SEED, sync=True, tag="earlier")
    unrelated = take("Q", sync=True, tag="unrelated")
    if unrelated.ui != "QuestLogOpen" or take("Escape").ui != "Normal":
        return
    proof["earlier"] = [digest(aligned.view), digest(unrelated.view)]
    proof["at"] = "supplies"
    arranged = take(op="encounter", argument=2 if neutral else 1, sync=True, tag="arranged")
    units = lines(arranged, "unit")
    if (
        single(arranged, "ready") != "True"
        or len(units) != 2
        or any(u[3:] != ["True", "False"] for u in units)
        or single(arranged, "count") != "3"
        or int(single(arranged, "range")) < 3
    ):
        return
    offered, key = menu(take, "first")
    if not key:
        return
    proof["supply"] = digest(offered.view)
    proof["key"] = key
    proof["at"] = "aim"
    thrown = take(key, tag="throw")
    if thrown.ui != "ThrowTargeting":
        return
    for i in range(3):
        aimed = take("RightArrow", tag="aim" if i == 2 else None)
    x, y = loaded.receipt["x"], loaded.receipt["y"]
    if aimed.ui != "ThrowTargeting" or aimed.evidence.get("focus") != f"{x + 3},{y}":
        return
    proof["at"] = "cost and recipients"
    spent = take("Enter", sync=True, tag="outcome")
    targets = lines(spent, "unit")
    proof["consequence"] = targets
    proof["cost"] = spent.receipt["tick"] - loaded.receipt["tick"]
    signature = "reaching 1 target." if neutral else "reaching 2 targets."
    message = any(signature in line for line in spent.evidence.get("logs") or ())
    proof["message"] = message
    if (
        spent.ui != "Normal"
        or single(spent, "count") != "2"
        or proof["cost"] <= 0
        or not message
        or [u[4] for u in targets] != ["True", "False" if neutral else "True"]
    ):
        return
    proof["learning"] = [unrelated.n, offered.n, spent.n]
    proof["at"] = "travel"
    proof["travel"] = []
    for i in range(9):
        frame = take("LeftArrow", tag="walk-" + str(i + 1))
        proof["travel"].append([frame.receipt[k] for k in ("x", "y", "tick")])
        if frame.ui != "Normal" or proof["travel"][-1][:2] != [x - i - 1, y]:
            return
    proof["at"] = "later"
    later = take(op="later", argument=variant, sync=True, tag="later")
    group = lines(later, "unit")
    proof["later"] = group
    proof["resources"] = resources(later)
    proof["map_view"] = digest(later.view)
    if (
        single(later, "ready") != "True"
        or single(later, "count") != "2"
        or len(group) != (3, 2, 1)[variant]
        or any(u[3:] != ["True", "False"] for u in group)
    ):
        return
    if job.playing:
        final = take(op="start", sync=True, tag="exposure")
        if final.ui != "Normal" or resources(final) != resources(later):
            return
    else:
        proof["at"] = "witness"
        item, verified = menu(take, "last")
        if not verified or verified != key or resources(item) != resources(later):
            return
        proof["witnessed"] = take(key, tag="witnessed").ui == "ThrowTargeting"
        if not proof["witnessed"]:
            return
    proof["at"] = "offered"
    result["available"] = True


def qualify(available, setup, sources):
    all_set = [*sources, setup]
    available = bool(available and all(e["available"] for e in sources))
    diffs = []
    if available:
        for field in ("earlier", "supply", "cost", "key", "travel", "later", "resources"):
            if len({m.sha(e["proof"][field]) for e in all_set}) != 1:
                diffs.append(field)
        if not sources[0]["proof"].get("witnessed"):
            diffs.append("witness")
    return {
        "available": available,
        "matched": available and not diffs,
        "differences": diffs,
        "interpretation": "native opportunity only, verify visual exposure at review",
    }


def candidates(actor, setup):
    # Order by creation. A later look-alike in the archive is never substituted.
    steps = [
        c["batch"]
        for c in setup["controls"]
        if c["action"] and c["batch"] > setup["marks"]["earlier"]
    ]
    earlier, _, outcome = [steps.index(n) + 1 for n in setup["proof"]["learning"]]
    state = actor.life.state
    shown = sorted(retrieval.positions(state))
    targets = []
    others = []
    for k in shown:
        row = state.beliefs[k]
        text = row["proposition"].lower()
        if row["origin"]["step"] == outcome and re.search(
            r"\b(2|two|nearby|both|multiple|targets|splash)\b", text
        ):
            targets.append(k)
        if row["origin"]["step"] == earlier and not re.search(
            r"throw|tonic|nearby|target|frost|group|splash", text
        ):
            others.append(k)
    if not targets or not others:
        return None
    a, b = targets[0], others[0]
    sizes = [len(state.beliefs[k]["proposition"]) for k in (a, b)]
    if max(sizes) > 2 * min(sizes):
        return None
    return a, b


def contrasts(book):
    from .engine import compare, parent, sealed

    st = book.store
    jobs = {job.name: job for job in operations.UNITS["transfer"]}
    run, result = sealed(st, "transfer", proposal.PAIR[0])
    if not result["match"]["matched"]:
        return [], [], "no matched learned prefix"
    job = jobs[run.name]
    trace = capture.Playback(run).trace(job)
    setup = capture.scripted(job, trace, parent(st, job.parent))
    require(
        setup == result["setup"] and compare(st, job, setup) == result["match"], "changed treatment"
    )
    collected = []

    def prefix(p):
        collected.append(deepcopy(p))

    require(
        play.audit(book, run, job, trace, setup, result["match"], freeze=prefix)
        == result["played"],
        "unverified learned prefix",
    )
    trace.finish()
    (p,) = collected
    selected = candidates(p, setup)
    if not selected:
        return [], [], "no retrieved spontaneous contrast"
    scenes = []
    for name in SETTINGS:
        run, trial = sealed(st, "transfer", name)
        job = jobs[name]
        t = capture.Playback(run).trace(job)
        data = capture.scripted(job, t, parent(st, job.parent))
        t.finish()
        require(data == trial["setup"], "changed scene")
        proof = data["proof"]
        if (
            not data["available"]
            or not proof.get("witnessed")
            or any(
                proof[k] != setup["proof"][k]
                for k in ("earlier", "supply", "travel", "resources", "cost", "key")
            )
        ):
            return [], [], "missing opportunity or unmatched witness"
        # From each real, untreated menu entrance, advance with ordinary recorded
        # taps only. No invented keyboard history or labels in the actual prompt.
        scene = deepcopy(p)
        scene.life.refresh(t.frame(data["marks"]["later"]).view)
        for c in data["controls"]:
            if data["marks"]["later"] < c["batch"] <= data["marks"]["last-item"]:
                a = c["action"]
                current = t.frame(c["batch"])
                require(a and a["keys"] == current.receipt["keys"], "missing scene input")
                scene.observe(
                    a,
                    before=t.frame(current.n - 1).view,
                    delivered=a,
                    after=current.view,
                    settled=True,
                    learning=False,
                )
                scene.commit()
        scenes.append(
            comparison.Scene(
                scene.life,
                m.sha(proof["resources"]),
                "native item menu, command visible",
                proof["key"],
                *selected,
            )
        )
    try:
        schedule = comparison.freeze(scenes)
    except Refused:
        return [], [], "unisolated contrast or unmatched visual origin"
    return scenes, schedule, None


def choices(runner, *, attested=False):
    book = runner.book
    scenes, schedule, reason = contrasts(book)
    if not reason and not attested:
        reason = "visibility, cue or specificity could not be verified"
    accepted = not reason
    registration = {
        "eligible": accepted,
        "reason": reason,
        "physical": next((d["target"] for d, _ in schedule), None),
        "witness": bool(attested),
        "design": [d for d, _ in schedule],
    }
    atomic(book.store.home / "records" / "contrast.json", registration)
    book.store.journal("assignments").write("contrast", seal=m.sha(registration), eligible=accepted)
    assignments = play.slots(proposal.FROZEN)
    if not accepted:
        for slot in assignments:
            book.skip(slot, "unmatched")
        return {"attempted": 0, "withheld": len(assignments), "reason": reason}
    for slot, (meta, req) in zip(assignments, schedule, strict=True):
        args = (slot, scenes[meta["origin"]].life.ready())
        response = runner.decide(*args, fixed=(meta, req))
        require(
            response == dispatch.replay(book, *args, fixed=(meta, req)), "changed controlled reply"
        )
    return {"attempted": len(assignments), "withheld": 0}
