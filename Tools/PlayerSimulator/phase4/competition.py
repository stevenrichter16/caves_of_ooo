"""Offline artificial observations. No case names, ratings or rankings in player input."""

import json
from copy import deepcopy
from dataclasses import replace
from math import ceil

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from player_sim.controls import tap
from player_sim.storage import canonical, require

from . import contract, retrieval, transfer
from . import fixtures as f
from .memory import COMMON

DEPTHS = (5, 12, 24, 36)
DISTRACTIONS = (
    "Copper buys bread",
    "The forge needs fuel",
    "Cloth repairs boots",
    "The ferry has left",
    "Iron doors resist blows",
    "The orchard has fruit",
    "A lantern burns oil",
    "The scout pointed north",
    "Rope holds the gate",
    "A stew takes carrots",
    "The shrine accepts gems",
    "Wool sold for coins",
    "Mist hides tracks",
    "An inn has beds",
    "A cart lost its wheel",
    "A merchant sells maps",
    "A meal eased hunger",
    "A knife cuts reeds",
    "Cold spoils seedlings",
    "An axe split timber",
    "Leather absorbs dye",
    "A well ran dry",
    "An empty bowl holds soup",
    "The roof leaks",
    "A caravan brought grain",
    "Trout took the bait",
    "Cargo slows travel",
    "A garden attracts bees",
    "An old shield cracked",
    "A lock needs brass",
    "Apples spoiled overnight",
    "Signs mark the trail",
    "The tunnel goes west",
    "Berries stained the cloak",
    "A ladder reaches the wall",
    "A bell opened the shop",
)
# A separate competition test replaces just two observations. Ordinary tests keep
# the number of taps, images and notes at each delay fixed across all policies.
THEMATIC = ("Glass flasks hold dye", "Glass bottles sell for coins")
PROMPTS = {
    "group": ("Figures gather at a bridge", "different use"),
    "distraction": ("Figures gather at a bridge", "distraction"),
    "bystander": ("Three figures within reach", "bystander"),
    "injured": ("Figures around a wounded companion", None),
    "irrelevant": ("A quiet market", "unrelated"),
    "misleading": ("Carved figures decorate a stall", "unrelated"),
    "paraphrase": ("Adjacent enemies at a ford", None),
    "unreported": ("Figures gather at a bridge", "different use"),
}
LAST = tap("RightArrow")


def prefixes(arm, *, thematic=False, learned=True, depths=DEPTHS):
    """One independent recorded history per arm. No inherited learning across lives."""
    limits = retrieval.ARMS[arm]
    p, _, _ = transfer.lesson("different use", learned, limits=limits)
    # More than eight ordinary confirmed taps even for the five-observation case.
    for place in ("Road", "Hill", "Stream", "Wood", "Path", "Arch", "Gardens", "Wharf"):
        f.step(p, tap("DownArrow"), m.render(place, *transfer.SUPPLIES))
    for i, phrase in enumerate(DISTRACTIONS, 1):
        if thematic and i in (10, 11):
            phrase = THEMATIC[i - 10]
        f.step(p, tap("DownArrow"), m.render(phrase, *transfer.SUPPLIES), f.note(phrase))
        if i in depths:
            yield i, deepcopy(p)
        if i == max(depths):
            break


def opportunity(p, phrase, scene, *, record=True):
    q = deepcopy(p)
    details = transfer.SCENES[scene] if scene else ()
    after = m.render(phrase, *details, *transfer.SUPPLIES)
    f.step(q, LAST, after, *([f.note(phrase)] if record else []))
    return q


def payload(life):
    """Actual text bytes. Token range is a sizing assumption, not a tokenizer result."""
    public = contract.recall(life.state)
    chosen = contract.decision(life)
    bare = contract.decision(life, enabled=False)
    added = len(chosen.text.encode()) - len(bare.text.encode())
    # Serialize an inert example after-frame solely for a like-for-like byte count.
    sample = life.ready().current
    update = contract.update(life.state, (sample, sample), LAST)
    empty = replace(update, text=contract.PROMPT + "\n" + canonical({"input": LAST}).decode())
    extra = len(update.text.encode()) - len(empty.text.encode())
    require(json.loads(update.text.splitlines()[-1]) == dict(input=LAST, **public), "stale prompt")
    return {
        "note_bytes": len(canonical(public)),
        "action_added_bytes": added,
        "update_added_bytes": extra,
        "action_wire_delta": len(contract.wire(chosen)) - len(contract.wire(bare)),
        "update_wire_delta": len(contract.wire(update)) - len(contract.wire(empty)),
        "added_tokens_estimate_per_pair": [ceil((added + extra) / 4), ceil((added + extra) / 2)],
    }


def describe(p):
    life = p.life
    s = life.state
    idx = retrieval.positions(s)
    req = contract.decision(life)
    notes = contract.recall(s).get("recollections", [])
    require(
        len(notes) == len(idx) and req.text.endswith(canonical({"recollections": notes}).decode()),
        "incomplete memory projection",
    )
    stored = 1 in s.beliefs
    recalled = 1 in idx
    supplied = stored and any(v["proposition"] == s.beliefs[1]["proposition"] for v in notes)
    require(supplied == recalled, "unexpected duplicate in this fixture")
    # Read only the actual public projection through an ordinary action provider.
    # A blunt keyboard-echo counterexample, explicitly unrelated to any game binding.
    action = selector.select(req, f.recorded(req, echo(req)))
    results = {
        "retained": stored,
        "retrieved": recalled,
        "in_request": supplied,
        "slot": idx.index(1) + 1 if recalled else None,
        "stored": len(s.beliefs),
        "sent": len(notes),
        "public": contract.decision(life, enabled=False).fingerprint(),
        "synthetic_choice": action,
        "consequence": None,
    }
    if s.selection:
        evidence = retrieval.rank(s, s.selection.step, s.selection.cue, COMMON)
        require(idx == [v["id"] for v in evidence[: s.limits.recall]], "unreproducible ranking")
        results["rank"] = next((n for n, v in enumerate(evidence, 1) if v["id"] == 1), None)
        results["score"] = next((v["points"] for v in evidence if v["id"] == 1), None)
    else:
        recent = sorted(s.beliefs, key=lambda k: retrieval.recent(s.beliefs[k], k), reverse=True)
        results["rank"] = recent.index(1) + 1 if stored else None
    return results


def echo(req):
    """Artificial null for understanding. Repeat last key when any speculative note exists."""
    notes = json.loads(req.text.splitlines()[-1])["recollections"]
    last = req.text.split("Your recent inputs, oldest first: ")[1].splitlines()[0].split(", ")[-1]
    return tap(last) if any(n["speculative"] for n in notes) else {"kind": "pause", "keys": []}


def matrix():
    rows = []
    for arm in retrieval.ARMS:
        for n, p in prefixes(arm):
            for case, (quote, scene) in PROMPTS.items():
                q = opportunity(p, quote, scene, record=case != "unreported")
                row = describe(q)
                rows.append(
                    dict(
                        arm=arm,
                        depth=n,
                        case=case,
                        prior=1 in p.life.state.beliefs,
                        size=payload(q.life),
                        **row,
                    )
                )
        p = next(p for n, p in prefixes(arm, thematic=True) if n == 12)
        q = opportunity(p, "Glass beads sparkle", "distraction")
        rows.append(
            dict(
                arm=arm,
                depth=12,
                case="crowding",
                prior=1 in p.life.state.beliefs,
                size=payload(q.life),
                **describe(q),
            )
        )
    for key in {(r["depth"], r["case"]) for r in rows}:
        group = [r for r in rows if (r["depth"], r["case"]) == key]
        require(len(group) == 5 and len({r["public"] for r in group}) == 1, "different opportunity")
    return rows


def contrast(arm, depth, p):
    """Matched scenes. A common association revives the rule even where it is irrelevant."""
    from . import comparison as c

    scenes = []
    for case in ("different use", "distraction", "unrelated"):
        q = opportunity(p, "Glass beads sparkle", case)
        scenes.append(
            c.Scene(
                q.life,
                m.sha(transfer.SUPPLIES),
                "glass, no splash instruction",
                LAST["keys"][0],
                1,
                depth + 1,
            )
        )
    public = [contract.decision(s.life, enabled=False).fingerprint() for s in scenes]
    ordinary = [contract.decision(s.life).fingerprint() for s in scenes]
    base = {"arm": arm, "depth": depth, "public": public, "ordinary": ordinary}
    state = scenes[0].life.state
    if 1 not in retrieval.positions(state):
        return dict(base, skip="not retrieved" if 1 in state.beliefs else "evicted", choices=0)
    schedule = c.freeze(scenes)
    answers = [
        {"slot": m.sha(meta), "model": "synthetic-echo", "action": echo(req)}
        for meta, req in schedule
    ]
    result, records = c.evaluate(schedule, answers)
    return dict(base, skip=None, choices=len(records), receipt=m.sha(records), **result)


def contrasts():
    data = [contrast(arm, d, p) for arm in retrieval.ARMS for d, p in prefixes(arm, depths=(1, 12))]
    for d in (1, 12):
        require(
            len({tuple(row["public"]) for row in data if row["depth"] == d}) == 1,
            "changed public contrasts",
        )
    return data


def report():
    from . import analogies

    rows = matrix()
    return {
        "evidence": "artificial observations and responses",
        "live": False,
        "requests": 0,
        "dispatches": 0,
        "learning": None,
        "human_validity": None,
        "controlled": contrasts(),
        "extensions": analogies.report(),
        "rows": rows,
    }
