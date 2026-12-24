"""One compatibility pair with two artificial observations. Never seed a gameplay life."""

import json
from base64 import b64encode

from campaign2.cognition import memory as m
from phase4 import contract as base
from player_sim.controls import tap
from player_sim.storage import atomic, digest, file_hash, read, require, safe

from . import contract, dispatch, plan
from .actor import Acquisition, Actor


def _observation(text):
    return {
        "op": "learn",
        "slot": 0,
        "new": {
            "basis": "observation",
            "scope": "this place",
            "source": "after",
            "confidence": "low",
            "competing": "unknown",
            "conflict": "none",
            "quote": "",
            "proposition": text,
        },
    }


def check(book, runner=None):
    path = safe(book.store.home / "records" / "compatibility.json")
    require((runner is None) == path.exists(), "missing or repeated pilot")
    if runner:
        require(
            runner.book is book and book.next == plan.SLOTS[0], "wrong pilot position"
        )
    first = m.render("Workroom", "An empty shelf")
    middle = m.render("Workroom", "A folded card", "A brass lamp")
    last = m.render("Workroom", "An open card", "A dark lamp")
    p = Actor(plan.PILOT, first, 0)
    # A local fixture transition solely for the pilot. It is not another model
    # response, a physical action, an acquisition observation or a game hint.
    intro, _ = p.reserve()
    key = p.choose(intro, tap("RightArrow"))
    p.confirm(intro, before=first, delivered=key, after=middle, at=1, settled=True)
    p.receive(
        p.reserve_update()[0],
        {
            "edits": [
                _observation("I saw a folded card."),
                _observation("There was a brass lamp."),
            ]
        },
    )
    p.commit()
    shown = base.recall(p.life.state)["recollections"]
    require(len(shown) == 2 and not p.life.pending, "missing pilot recollections")

    def ask(slot, pair):
        public = p.life.ready()
        req, wire, _ = dispatch.encode(slot, public, actor=p)
        images = [
            {
                "type": "input_image",
                "detail": "original",
                "image_url": "data:image/png;base64,"
                + b64encode(image).decode("ascii"),
            }
            for image in pair
        ]
        content = [{"type": "input_text", "text": req.text}, *images]
        data = json.loads(req.text.splitlines()[-1])
        require(
            req.images == pair
            and json.loads(wire)["input"] == [{"role": "user", "content": content}]
            and data["recollections"] == shown
            and p.turn["choice"]["slots"] == [[2, 1], [1, 1]]
            and (
                slot.role == "action"
                or (
                    type(req) is contract.Update
                    and req.references == 2
                    and data["input"] == p.turn["action"]
                )
            ),
            "different pilot exposure",
        )
        result = (
            runner.decide(slot, public, actor=p)
            if runner
            else dispatch.replay(book, slot, public, actor=p)
        )
        require(
            result is not None
            and result[0] == req
            and book.attempts[slot.id]["body"] == digest(wire),
            "failed pilot role",
        )
        return result[1]

    s, t = plan.SLOTS[:2]
    ticket, _ = p.reserve()
    choice = p.choose(ticket, ask(s, (first, middle)))
    require(choice["kind"] != "stop", "pilot stopped")
    p.confirm(ticket, before=middle, delivered=choice, after=last, at=2, settled=True)
    ticket, _ = p.reserve_update()
    raw = ask(t, (middle, last))
    if runner:
        p.receive(ticket, raw)
    else:
        p.restore_reply(ticket, raw, read(path)["intent"])
    intent = p.life.records[-1]
    checkpoint = p.checkpoint()
    p.commit()
    require(
        Acquisition.recover(p.life.origin, *checkpoint).life.head == p.life.head,
        "pilot recovery",
    )
    record = {
        "contract": contract.VERSION,
        "fixture": p.life.records[:2],
        "intent": intent,
        "commit": p.life.records[-1],
        "receipts": [book.receipts[x.id]["hash"] for x in (s, t)],
    }
    if runner:
        atomic(path, record)
    require(read(path) == record, "different pilot")
    return {
        "roles": ["action", "update"],
        "pairs": 2,
        "inputs": 0,
        "shown": len(shown),
        "applied": sum(r["id"] is not None for r in intent["updates"]["results"]),
        "head": p.life.head,
        "seal": file_hash(path),
    }
