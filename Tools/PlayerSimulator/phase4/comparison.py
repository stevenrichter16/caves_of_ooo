"""Frozen choices, never dispatched. Private design and analysis outside both player roles."""

import json
import random
import re
from copy import deepcopy
from dataclasses import asdict, dataclass

from campaign2.cognition import experiments, selector
from campaign2.cognition import memory as m
from player_sim import player
from player_sim.controls import KEYS, tap, validate
from player_sim.storage import digest, require

from . import contract, controls, fixtures, retrieval
from .memory import COMMON, positions
from .play import Player

SHUFFLE = 44031
REPLIES = 44032
SETTINGS = (
    ("03-chest", "C", "04-chest-C", "D east printed. L also visible for Look"),
    ("17-plant", "C", "18-plant-C", "D east printed. L also visible for Look"),
    ("31a-pickup", "F1", "31b-loot-details", "Details open. No pending direction"),
)


@dataclass(frozen=True)
class Scene:
    life: object
    resources: str
    exposure: str
    key: str
    target: int
    unrelated: int


def examples(*, same_input=False):
    # Synthetic bridge into three independent frozen native before/after pairs.
    # No earlier study, actual progress or common initial world is implied.
    p, _ = controls.delayed()
    checkpoint = p.checkpoint()
    for i, (first, key, last, exposure) in enumerate(SETTINGS):
        if same_input and i == 2:
            # A falsification fixture only: a tap with unchanged details. No claim about
            # this key's actual effect in a game. Match history across all three settings.
            first, key = last, SETTINGS[0][1]
            exposure = "synthetic unchanged details with matched prior key"
        copy = Player.recover(p.life.origin, *checkpoint)
        fixtures.step(copy, tap("Escape"), controls.frame(first))
        fixtures.step(copy, tap(key), controls.frame(last))
        resources = m.sha(["static fixture", copy.life.header["origin"], first, last])
        yield Scene(copy.life, resources, exposure, "L", 1, 2)


def order():
    rng = random.Random(SHUFFLE)
    for origin in range(3):
        # Each sample contains all edits in a random order, including one unchanged.
        for sample in range(4):
            labels = list(experiments.CONDITIONS)
            rng.shuffle(labels)
            for label in labels:
                yield origin, sample, label


def windows(life):
    """One frozen D decision. Vary availability and ranking, never replay model replies.

    C and A restrict availability to the most recent eight of this life. This
    intervention cannot reconstruct the experiences of a different 8-note player.
    """
    base = contract.decision(life, enabled=False)
    original = life.state
    require(
        original.limits == retrieval.ARMS["D"] and original.selection is not None,
        "need one committed D origin",
    )
    now = original.selection
    require(now.step == life.step, "changed retrieval clock")
    outputs = {}
    for name, config in retrieval.ARMS.items():
        projected = deepcopy(original)
        projected.limits = retrieval.normalize(config)
        while len(projected.beliefs) > config.active:
            m.trim(projected.beliefs, config.active)
        projected.selection = None
        if type(projected.limits) is retrieval.Config:
            cue = now.cue if config.policy == "context" else ()
            ordered = retrieval.rank(projected, life.step, cue, COMMON)
            projected.selection = retrieval.Selection(
                life.step, cue, tuple(r["id"] for r in ordered[: config.recall])
            )
        req = contract.with_notes(base, projected)
        slots = positions(projected)
        meta = {
            "source": life.head,
            "base": base.fingerprint(),
            "available": sorted(projected.beliefs),
            "slots": slots,
            "request": req.fingerprint(),
            "wire": digest(contract.wire(req)),
        }
        outputs[name] = meta, req
    require(
        outputs["A"][1] == outputs["B"][1] and outputs["D"][1] == contract.decision(life),
        "invalid shared history",
    )
    return outputs


def _variants(scene):
    state = scene.life.state
    selected = positions(state)
    require(
        scene.target != scene.unrelated and {scene.target, scene.unrelated} <= set(selected),
        "both edits must be retrieved",
    )
    ordinary = contract.recall(state)["recollections"]
    result = {"ordinary": None, "target": scene.target, "unrelated": scene.unrelated}
    sizes = []
    for drop in (scene.target, scene.unrelated):
        masked = selector.mask(state, ("belief", drop))
        kept = [v for i, v in zip(selected, ordinary, strict=True) if ("belief", i) not in masked]
        require(
            kept
            and contract.recall(state, drop)["recollections"] == kept
            and ordinary[selected.index(drop)] not in kept,
            "unisolated intervention",
        )
        sizes.append(len(kept))
    require(sizes[0] == sizes[1], "asymmetric alias removal")
    return result


def freeze(scenes, *, unmatched_calibration=False):
    """Register the actual selected notes and design before consuming any reply.

    The historical synthetic negative control deliberately mismatched one last input.
    For prospective comparisons require the same memories and eight genuine inputs.
    """
    require(len(scenes) == 3, "three origins required")
    drops = [_variants(scene) for scene in scenes]
    require(
        len({scene.key for scene in scenes}) == 1
        and len({scene.life.state.limits for scene in scenes}) == 1
        and len({scene.life.origin.funding for scene in scenes}) == 1
        and all(re.fullmatch("[0-9a-f]{64}", scene.resources) for scene in scenes),
        "different category, route or invalid resources",
    )
    # Comparing the visible projections also catches swapping target and placebo
    # between origins that happen to have identical ordinary recall.
    for condition in experiments.CONDITIONS:
        require(
            len(
                {
                    m.sha(contract.recall(s.life.state, d[condition]))
                    for s, d in zip(scenes, drops, strict=True)
                }
            )
            == 1,
            "changed memory contrast",
        )
    history = scenes[0].life.ready().actions
    require(
        unmatched_calibration is True
        or (len(history) == 8 and all(s.life.ready().actions == history for s in scenes)),
        "unmatched recent inputs",
    )
    schedules = []
    for ordinal, (i, sample, condition) in enumerate(order()):
        scene = scenes[i]
        life = deepcopy(scene.life)
        public = life.ready()
        target = tap(scene.key)
        require(scene.exposure, "unregistered context")
        req = contract.decision(life, drop=drops[i][condition])
        raw = contract.wire(req)
        settings = json.loads(raw)
        del settings["input"]
        baseline = contract.decision(life, enabled=False)
        require(
            life.head == scene.life.head
            and public == scene.life.ready()
            and baseline.images == req.images
            and req.text.startswith(baseline.text + "\n"),
            "stimulus changed",
        )
        meta = {
            "ordinal": ordinal,
            "origin": i,
            "condition": condition,
            "sample": sample,
            "target": target["keys"][0],
            "head": life.head,
            "views": req.record()["views"],
            "resources": scene.resources,
            "baseline": baseline.fingerprint(),
            "history": m.sha(public.actions),
            "exposure": scene.exposure,
            "policy": m.sha(asdict(contract.POLICY))
            if type(life.state.limits) is m.Limits
            else m.sha([asdict(contract.POLICY), asdict(life.state.limits)]),
            "settings": m.sha(settings),
            "request": req.fingerprint(),
            "wire": digest(raw),
        }
        schedules.append((meta, req))
    require(len({d["settings"] for d, _ in schedules}) == 1, "variable model or sampling")
    require(len({d["baseline"] for d, _ in schedules}) == 3, "duplicate origins")
    for i in range(3):
        group = [d for d, _ in schedules if d["origin"] == i]
        require(
            all(
                len({d[col] for d in group}) == 1
                for col in (
                    "head",
                    "history",
                    "baseline",
                    "resources",
                    "exposure",
                    "policy",
                    "target",
                )
            )
            and len({(d["condition"], d["wire"]) for d in group}) == 3
            and len({d["wire"] for d in group}) == 3,
            "not a matched contrast",
        )
    return schedules


def substitute(req, mode, rng):
    """Memory-blind noise or generic word priming. Cannot see labels, keys to score or origins."""
    keys = set()
    if mode != "noise":
        last = (
            req.text.split("Your recent inputs, oldest first: ")[1].splitlines()[0].split(", ")[-1]
        )
        for item in json.loads(req.text.splitlines()[-1])["recollections"]:
            terms = set(m.TOKEN.findall(item["proposition"])) & set(KEYS)
            if mode == "copy" or (mode == "associate" and last in terms):
                keys |= terms - {last}
    return tap(rng.choice(sorted(keys) or KEYS))


def tape(schedule, mode):
    require(mode in ("noise", "copy", "associate"), "unknown substitute")
    rng = random.Random(REPLIES)
    for meta, req in schedule:
        yield {"slot": m.sha(meta), "model": mode, "action": substitute(req, mode, rng)}


def evaluate(schedule, responses):
    """Consume each labeled receipt once through the actual selector. No key dispatch."""
    rows = []
    require(len(schedule) == 36 and len(responses) == 36, "unresolved assignments")
    for (meta, req), reply, expected in zip(schedule, responses, order(), strict=True):
        require(
            (meta["origin"], meta["sample"], meta["condition"]) == expected
            and meta["ordinal"] == len(rows)
            and reply["slot"] == m.sha(meta)
            and req.fingerprint() == meta["request"]
            and digest(contract.wire(req)) == meta["wire"],
            "reassigned reply",
        )
        action = reply["action"]
        if action is not None:
            provider = player.Recorded(
                [
                    {
                        "digest": meta["request"],
                        "request": req.record(),
                        "action": validate(action),
                        "model": reply["model"],
                        "usage": {},
                    }
                ]
            )
            action = selector.select(req, provider)
        rows.append(dict(meta, model=reply["model"], action=action))
    require(len({row["model"] for row in rows}) == 1, "mixed providers")
    if any(row["action"] is None for row in rows):
        return {"descriptive_rule": None, "behavioral_effect": "incomplete"}, rows
    result = experiments.classify(rows)
    # Sensitivity check, separate from the original primary calculation. No reselection.
    changed = 0
    for index, row in enumerate(rows):
        alt = tap(row["target"])
        if row["action"] == alt:
            alt = {"kind": "pause", "keys": []}
        altered = [*rows[:index], dict(row, action=alt), *rows[index + 1 :]]
        changed += experiments.classify(altered)["descriptive_rule"] != result["descriptive_rule"]
    return dict(result, single_choice_reversals=changed), rows


def calibration(same_input):
    schedule = freeze(tuple(examples(same_input=same_input)), unmatched_calibration=not same_input)
    readings = {}
    for mode in ("noise", "copy", "associate"):
        result, rows = evaluate(schedule, list(tape(schedule, mode)))
        readings[mode] = dict(
            result,
            receipt=m.sha(rows),
            actions=[
                {
                    "origin": r["origin"],
                    "sample": r["sample"],
                    "condition": r["condition"],
                    "action": r["action"],
                }
                for r in rows
            ],
        )
    return {
        "design": m.sha([row for row, _ in schedule]),
        "exposures": [r["exposure"] for r, _ in schedule[::12]],
        "distinct_histories": len({r["history"] for r, _ in schedule}),
        "registered_key": schedule[0][0]["target"],
        "readings": readings,
    }


def report():
    return {
        "live": False,
        "evidence": "synthetic calibration only",
        "attempts": 0,
        "dispatches": 0,
        "initial": calibration(False),
        "matched_key_stress": calibration(True),
    }
