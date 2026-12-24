"""Synthetic analogies. These descriptions make no claims about native game rules."""

from copy import deepcopy
from random import Random

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from player_sim.controls import tap
from player_sim.storage import require

from . import comparison, competition, contract, retrieval
from . import fixtures as f
from .memory import COMMON

EXAMPLES = {
    "electricity": (
        ("A wet target took extra electric damage",),
        "Wet enemies in water",
        "Enemies in a stream",
    ),
    "container": (
        ("The chest cracked after a blow", "Opening the fragile chest caused no damage"),
        "A fragile box",
        "A delicate coffer",
    ),
    "food": (("Meat cooked beside the fire",), "A fire near camp", "A hot stove"),
}


def distractions(p, count=12):
    for text in competition.DISTRACTIONS[:count]:
        f.step(p, tap("DownArrow"), m.render(text), f.note(text))


def compare(name):
    experiences, cue, other = EXAMPLES[name]
    rows = {}
    for arm in ("B", "D"):
        p = f.start(name, m.render("Opening"), limits=retrieval.ARMS[arm])
        for text in experiences:
            f.step(p, tap("Enter"), m.render(text), f.note(text))
        distractions(p)
        for phrase in (cue, other):
            q = competition.opportunity(p, phrase, None)
            req = contract.decision(q.life)
            rows.setdefault(phrase, {})[arm] = {
                "retained": len(experiences) in q.life.state.beliefs,
                "supplied": experiences[-1] in req.text,
                "public": contract.decision(q.life, enabled=False).fingerprint(),
            }
    for pair in rows.values():
        require(pair["B"]["public"] == pair["D"]["public"], "unmatched analogy")
    return rows


def error():
    """Replay an old false prediction then isolate the conflict flag on identical evidence."""
    p = f.start("mistake", m.render("A tile"), limits=retrieval.ARMS["D"])
    guess = f.note(
        "The amber tile opens",
        basis="prediction",
        confidence="low",
        proposition="V always opens the amber tile",
        scope="generally",
    )
    f.step(p, tap("V"), m.render(guess["quote"]), guess)
    distractions(p)
    p = competition.opportunity(p, "Another amber tile", None)
    req = contract.decision(p.life)
    action = selector.select(req, f.recorded(req, comparison.substitute(req, "copy", Random(47))))
    require(
        action not in p.life.ready().actions and 1 in retrieval.positions(p.life.state),
        "not a delayed error",
    )
    slot = retrieval.positions(p.life.state).index(1) + 1
    seen = "The amber tile stays closed"
    rows = {}
    for conflict in ("none", "failed prediction"):
        q = deepcopy(p)
        update = f.note(
            seen,
            op="revise",
            slot=slot,
            confidence="unknown",
            basis="inference",
            proposition="V might open an amber tile",
            conflict=conflict,
        )
        f.step(q, action, m.render(seen), update)
        # Hold the subsequent words and visuals constant. A competing observation
        # and an indirect association sit close to the recall cutoff.
        for phrase, change in [
            ("Amber dye stains cloth", {}),
            (
                "Amber sign at the forge",
                {"basis": "inference", "confidence": "low", "proposition": "A sign at the forge"},
            ),
        ]:
            f.step(q, tap("Enter"), m.render(phrase), f.note(phrase, **change))
        distractions(q, 9)
        q = competition.opportunity(q, "Amber nearby", None)
        state = q.life.state
        ranking = retrieval.rank(state, q.life.step, state.selection.cue, COMMON)
        rank = next(i for i, r in enumerate(ranking, 1) if r["id"] == 1)
        rows[conflict] = {
            "rank": rank,
            "score": ranking[rank - 1]["points"],
            "supplied": 1 in retrieval.positions(state),
            "public": contract.decision(q.life, enabled=False).fingerprint(),
        }
    require(len({r["public"] for r in rows.values()}) == 1, "unmatched contradiction")
    return {
        "mistake": guess["proposition"],
        "copy_substitute": action,
        "arranged_result": seen,
        "revised": update["proposition"],
        "confidence": update["confidence"],
        "later": rows,
    }


def rediscovery():
    p = next(p for _, p in competition.prefixes("D", depths=(36,)))
    require(1 not in p.life.state.beliefs, "still retained")
    again = "Frost tonic"
    f.step(p, tap("Enter"), m.render(again), f.note(again))
    new_id = retrieval.positions(p.life.state)[0]
    seen = "A frost tonic froze two figures nearby"
    f.step(
        p,
        tap("Enter"),
        m.render(seen),
        f.note(
            seen,
            op="revise",
            slot=1,
            basis="inference",
            confidence="low",
            proposition="A frost tonic might reach two figures",
        ),
    )
    belief = p.life.state.beliefs[new_id]
    require(
        belief["origin"]["step"] == p.life.step - 1 and belief["uses"] == 0,
        "resurrected an older memory",
    )
    return {
        "first_id": 1,
        "new_id": new_id,
        "new_origin": belief["origin"],
        "claim": belief["proposition"],
        "previous_uses": belief["uses"],
    }


def report():
    return {
        "synthetic": True,
        "native_results": None,
        "examples": {name: compare(name) for name in EXAMPLES},
        "mistake": error(),
        "rediscovery": rediscovery(),
    }
