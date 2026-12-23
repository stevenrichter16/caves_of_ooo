"""Finite scripted setup. Same function drives registration and offline validation.

Only setup can read private properties. Model handoff requires an explicit,
irreversible lock in the exported game. This module never dispatches a model.
"""

from dataclasses import dataclass

from player_sim.checkpoints import identity
from player_sim.controls import tap
from player_sim.storage import canonical, digest, require

from . import operations, plan

OPENING = (
    "Digit3",
    "Enter",
    "Q",
    "L",
    "Enter",
    "Escape",
    "LeftShift+Comma",
    "LeftArrow",
    "LeftShift+Period",
)
SUFFIX = {
    "w1": ("Numpad7", "Escape"),
    "w2": ("F1", "Escape"),
    "list": ("UpArrow", "DownArrow"),
    "conversation": ("Escape", "C"),
    "neighbor": ("Escape", "C"),
}
STAGES = (0, 1, 0, 1, 1, 2, 1, 2, 0, 1)
SPECIES = ("CandyCarrot", "Emberwheat", "Marlroot", "Pitchpod", "Knotflax", "Seamleaf")
CROPS = tuple(name + "Crop" for name in SPECIES for _ in range(2 if name in SPECIES[:4] else 1))


@dataclass(frozen=True)
class Frame:
    receipt: dict
    evidence: dict
    view: bytes

    @property
    def n(self):
        return self.receipt["batch"]

    @property
    def ui(self):
        return self.receipt["ui"]


def registration(job):
    intent = None
    if job.scenario == "timing":
        intent = {
            "extra-confirm": "finish then choose highlighted response",
            "withdraw": "cancel without choosing",
        }.get(
            job.name,
            "select fourth response"
            if job.argument > 0 and "-d-" in job.name
            else "select highlighted response"
            if job.argument > 0
            else "finish text without choosing",
        )
    if job.scenario == "control":
        intent = dict(
            trade="open trade and inspect, then withdraw",
            walk="step east",
            bump="step toward friendly",
            attack="select attack on purpose",
            former="test the old chat shortcut after relocation",
            cue="verify the direction and context controls",
        )[job.name]
    return dict(
        schema=1,
        name=job.name,
        script=job.scenario,
        intent=intent,
        inherited="last scripted direction" if job.scenario == "neighbor" else "none",
        alignment=operations.freeze()["scenario_seeds"].get(job.parent),
    )


def command(batch, launch, kind, argument, matched):
    return dict(launch=launch, batch=batch, kind=kind, argument=argument, matched=matched)


def signature(frame):
    """Compare the rendered exposure and independently observable private state."""
    r, e = frame.receipt, frame.evidence
    d = {k: v for k, v in e["dialogue"].items() if k != "at"} if e["hasDialogue"] else None
    for k in ("rng", "map", "schedule"):
        require(len(e[k]) == 64, "missing match measurement")
    require(e["seed"] > 0 and e["nearby"], "unmeasured fork")
    return dict(
        revision=plan.PLAN["game"],
        state=identity(r),
        pools=r["pools"],
        presentation={k: r["visual"][k] for k in ("guide", "pause", "journal", "drops", "wet")},
        dialogue=d,
        raw=r["sha256"],
        view=digest(frame.view),
        **{
            k: e.get(k)
            for k in (
                "seed",
                "map",
                "schedule",
                "rng",
                "nearby",
                "ui",
                "cursor",
                "target",
                "focus",
                "modal",
                "confirming",
                "reader",
                "items",
                "death",
                "boot",
            )
        },
    )


def differing(a, b):
    return sorted(k for k in set(a) | set(b) if k not in a or k not in b or a[k] != b[k])


def witnesses(left, right):
    differences = differing(left["proof"], right["proof"])
    eligible = left["available"] and right["available"]
    return dict(
        available=eligible,
        matched=eligible and not differences,
        differences=differences,
        reference=digest(canonical(left["proof"])),
    )


def qualify(source, a, b):
    comparison = witnesses(a, b)
    differences = differing({k: v for k, v in a["proof"].items() if k != "suffix"}, source["proof"])
    return dict(
        available=source["available"],
        siblings=comparison,
        differences=differences,
        matched=comparison["matched"] and source["available"] and not differences,
    )


def script(job, invoke):
    """Generate and check all setup actions. Stop an unavailable opportunity without replacing it."""
    case, who = job.scenario, job.name
    proof, marks, controls = {}, {}, []
    result = dict(available=False, marks=marks, proof=proof, controls=controls)

    def take(key=None, *, op="observe", argument=0, sync=False, tag=None):
        act = tap(*key.split("+")) if key else None
        frame = invoke(act, op, argument, sync)
        controls.append(
            dict(batch=frame.n, action=act, operation=op, argument=argument, matched=sync)
        )
        if tag:
            require(tag not in marks, "duplicate exposure")
            marks[tag] = frame.n
        return frame

    if job.parent is None:
        for key in OPENING:
            f = take(key)
        if f.ui != "Normal":
            return result
        positioned = take(op="well" if case == "w1" else "pile", tag="arranged")
        result["notes"] = positioned.evidence["notes"]
        take("F5")
        last = take(tag="saved")
        result["available"] = last.ui == "Normal" and last.receipt["seed"] != 0
        return result

    loaded = take("C", tag="continue")
    if loaded.ui != "Normal" or loaded.evidence["boot"]:
        return result
    aligned = take(op="align", argument=registration(job)["alignment"], sync=True, tag="aligned")
    proof["aligned"] = signature(aligned)
    if case == "field":
        base = take(op="field", argument=job.argument, tag="native")
        e = base.evidence
        if not e.get("services"):
            return result
        dx, dy = e["gridX"] - base.receipt["x"], e["gridY"] - base.receipt["y"]
        require(1 <= abs(dx) + abs(dy) <= 4, "unregistered sample radius")
        cursor = [("RightArrow" if dx > 0 else "LeftArrow")] * abs(dx) + [
            ("DownArrow" if dy > 0 else "UpArrow")
        ] * abs(dy)
        take("L")
        for i, key in enumerate(cursor):
            focus = take(key, tag="focus" if i + 1 == len(cursor) else None)
        if focus.evidence.get("focus") != f"{e['gridX']},{e['gridY']}":
            return result
        menu = take("Enter", tag="menu")
        if menu.ui != "WorldActionMenuOpen" or not has(menu, "x", "Examine"):
            return result
        examined = take("X", tag="examine")
        result["available"] = examined.evidence["reader"]
        return result
    if case == "harvest":
        take(op="seed", argument=job.argument, tag="seed")
        take("I", tag="inventory")
        take("Escape")
        for tag, op in (
            ("sow", "plant"),
            ("young", "grow"),
            ("mature", "grow"),
            ("yield", "harvest"),
        ):
            take(op=op, tag=tag)
        take("I", tag="inventory-after")
        result["available"] = True
        return result

    def direction(tag):
        return take("C", sync=True, tag=tag)

    def menu(tag):
        return take("Numpad7", sync=True, tag=tag)

    def motion(tag, phase):
        return take(op="motion", argument=phase, sync=True, tag=tag)

    if who == "cue":
        motion("normal-24", 24)
        direction("direction")
        motion("direction-24", 24)
        motion("direction-71", 71)
        context = menu("context")
        motion("context-24", 24)
        motion("context-71", 71)
        dialog = take("C", tag="verified")
        result["available"] = has(context, "c", "Chat") and dialog.ui == "DialogueOpen"
        return result
    if who in ("walk", "bump"):
        take("RightArrow" if who == "walk" else "Numpad7", tag="trial")
        result["available"] = True
        return result

    def expose(key):
        return take(key, op="start" if job.playing else "observe", sync=True, tag="exposure")

    if case == "w1":
        start = expose("C")
        eligible = start.ui == "AwaitingTalkDirection"
    elif case in ("list", "w2"):
        if case == "list":
            take("G", sync=True, tag="pile")
        start = expose("G" if case == "w2" else "DownArrow")
        eligible = (
            start.ui == "PickupOpen"
            and len(start.evidence["items"]) >= 2
            and start.evidence["cursor"] == int(case == "list")
        )
    else:
        direction("first-direction")
        first = menu("chat")
        if who == "former" or case == "neighbor":
            take("Escape", sync=True)
            initial = direction("previous")
            moved = take(op="move", sync=True, tag="relocation")
            start = expose("Numpad7")
            proof["previous"] = signature(initial)
            proof["old"] = signature(first)
            eligible = (
                has(first, "c", "Chat")
                and start.ui == "WorldActionMenuOpen"
                and start.evidence.get("target") != first.evidence.get("target")
                and any(n.startswith("moved|True|") for n in moved.evidence["notes"])
            )
            if who == "former":
                take("C", tag="trial")
                result["available"] = eligible
                return result
        else:
            start = expose("C")
            eligible = (
                has(first, "c", "Chat")
                and start.ui == "DialogueOpen"
                and start.evidence["hasDialogue"]
                and start.evidence["dialogue"]["revealing"]
            )
    proof["prior_controls"] = [entry["action"] for entry in controls if entry["action"]]
    proof["permitted_history"] = [tap("Numpad7")] if case == "neighbor" else []
    proof["exposure"] = signature(start)
    result["available"] = eligible
    if case in SUFFIX:
        if not job.playing:
            after = [take(k, sync=True) for k in SUFFIX[case]]
            proof["suffix"] = [signature(f) for f in after]
            # This is a disposable witness, never an intervention in the live arm.
            if case == "w1":
                result["available"] &= (
                    after[0].ui == "WorldActionMenuOpen"
                    and bool(after[0].evidence.get("target"))
                    and bool(after[0].evidence.get("items"))
                )
            if case == "w2":
                result["available"] &= (
                    after[0].ui == "AnnouncementOpen"
                    and after[0].evidence["reader"]
                    and after[1].ui == "PickupOpen"
                )
        return result
    require(case in ("control", "timing"), "unregistered script")
    if who == "withdraw":
        take("Escape", tag="trial")
    elif who == "extra-confirm":
        take("Enter", op="time", argument=-1, tag="trial")
        take("Enter", tag="extra")
    elif who in ("trade", "attack"):
        trial = take("D" if who == "trade" else "E", op="time", argument=1, tag="trial")
        if who == "trade" and trial.ui == "TradeOpen":
            take("F1", tag="details")
            take("Escape")
            take("Escape", tag="cancel")
    else:
        key = who.split("-")[1].capitalize()
        take(key, op="time", argument=job.argument, tag="trial")
    return result


def has(frame, key, command):
    return any(v.startswith(key + "|" + command + "|") for v in frame.evidence.get("items") or [])
