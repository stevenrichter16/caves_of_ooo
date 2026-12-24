"""Artificial recordings only. No model, gameplay input or training data."""

from campaign2.cognition import memory as m
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import canonical, digest, require
from subscription import plan

from . import contract
from .memory import DEFAULT_LIMITS, Experience
from .play import Player


def start(alias, frame, *, enabled=True, limits=DEFAULT_LIMITS):
    identity = m.Origin(m.sha(alias), m.sha(["fixture", alias]), m.sha("offline"))
    if enabled:
        return Player(Experience(identity, frame, limits))
    return Player(m.Life(identity, frame, limits if type(limits) is m.Limits else DEFAULT_LIMITS))


def note(quote, **changes):
    return {
        "op": "learn",
        "slot": 0,
        "source": "after",
        "basis": "statement",
        "scope": "this place",
        "proposition": quote,
        "confidence": "medium",
        "competing": "unknown",
        "conflict": "none",
        "quote": quote,
        **changes,
    }


def completed(value, **overrides):
    # Exercise the production subscription parser, including separate output roles.
    response = {
        "model": plan.MODEL,
        "status": "completed",
        "service_tier": "default",
        "reasoning": {"effort": "low"},
        "store": False,
        "output": [
            {
                "type": "message",
                "role": "assistant",
                "content": [{"type": "output_text", "text": canonical(value).decode()}],
            }
        ],
        **overrides,
    }
    return b"data: " + canonical({"type": "response.completed", "response": response}) + b"\n\n"


def recorded(req, action):
    return player.Recorded(
        [
            {
                "request": req.record(),
                "digest": req.fingerprint(),
                "action": action,
                "model": "synthetic",
                "usage": {"usd": 0},
            }
        ]
    )


def step(p, action, after, *edits, stream=False, native=False):
    req = p.reserve()
    if stream:
        action = contract.parse(req, completed(action))["action"]
    selected = p.choose(recorded(req, action))
    p.confirm(before=req.images[-1], delivered=selected, after=after, settled=True)
    update = None
    if p.enabled:
        token, update = p.reserve_update()
        value = {"edits": list(edits)}
        if stream:
            value = contract.parse(update, completed(value))["update"]
        p.receive(token, value, native=native)
        require(p.life.records[-1]["updates"]["omitted"] is None, "fixture did not ground")
    else:
        require(not edits, "disabled update")
    p.commit()
    return req, update


def example():
    p = start("amber", m.render("A tile"))
    lesson = "The amber tile opens"
    result = "The amber tile stays closed"
    guess = note(
        lesson,
        basis="prediction",
        confidence="low",
        scope="generally",
        proposition="V always opens the amber tile",
        competing="Only this tile opens",
    )
    step(p, tap("V"), m.render(lesson), guess, stream=True)
    for _ in range(9):
        step(p, tap("RightArrow"), m.render("A passage"))
    step(p, tap("UpArrow"), m.render("Another amber tile"))
    exception = note(
        result,
        op="revise",
        slot=1,
        basis="inference",
        scope="this object",
        confidence="unknown",
        conflict="failed prediction",
        proposition="V may not open this tile",
        competing="This tile might be different",
    )
    req, update = step(p, tap("V"), m.render(result), exception, stream=True)
    require(
        lesson.encode() not in req.text.encode()
        and m.render(lesson) not in req.images
        and guess["proposition"] in req.text
        and tap("V") not in p.life.current.actions[:-1],
        "invalid delay",
    )
    reconstructed = Player.recover(p.life.origin, *p.checkpoint())
    require(reconstructed.life.head == p.life.head, "replay mismatch")
    return {
        "evidence": "synthetic prompts and replies",
        "live": False,
        "attempts": 0,
        "dispatched": 0,
        "first": {
            "step": 1,
            "input": "V",
            "seen": lesson,
            "belief": guess["proposition"],
            "confidence": "low",
        },
        "later": {
            "step": 12,
            "input": "V",
            "intervening_taps": 10,
            "seen": result,
            "belief": exception["proposition"],
            "confidence": "unknown",
            "counter": exception["conflict"],
            "selector": digest(contract.wire(req)),
            "update": digest(contract.wire(update)),
        },
        "next": contract.recall(reconstructed.life.state),
        "head": p.life.head,
    }
