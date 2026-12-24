"""One two-role compatibility check. All consequences are artificial. No native input."""

from campaign2.cognition import memory as m
from p4_acquisition.player import Actor as Acquisition
from player_sim.controls import tap
from player_sim.storage import atomic, file_hash, read, require, safe

from . import dispatch, plan
from .actor import Actor


def check(book, runner=None):
    path = safe(book.store.home / "records" / "compatibility.json")
    require((runner is None) == path.exists(), "missing or repeated pilot")
    if runner:
        require(
            runner.book is book and book.next == plan.SLOTS[0],
            "different pilot assignment",
        )
    first = m.render("Workroom", "A shelf")
    middle = m.render("Workroom", "A folded card", "Enter to turn the card")
    last = m.render("Workroom", "The card has turned")
    p = Actor(plan.PILOT, first, 0)
    # A fixture transition for the second selector view, never a provider
    # response, a native delivery, or part of the gameplay player's history.
    intro, _ = p.reserve()
    key = p.choose(intro, tap("RightArrow"))
    p.confirm(intro, before=first, delivered=key, after=middle, at=1, settled=True)
    p.receive(p.reserve_update()[0], {"edits": []})
    p.commit()

    def ask(slot):
        fn = (
            runner.decide
            if runner
            else lambda *args, **kw: dispatch.replay(book, *args, **kw)
        )
        result = fn(slot, p.life.ready(), actor=p)
        require(result is not None, "pilot role failed")
        return result[1]

    s, t = plan.SLOTS[:2]
    ticket, _ = p.reserve()
    chosen = p.choose(ticket, ask(s))
    require(chosen["kind"] != "stop", "pilot stopped")
    p.confirm(ticket, before=middle, delivered=chosen, after=last, at=2, settled=True)
    ticket, _ = p.reserve_update()
    raw = ask(t)
    if runner:
        p.receive(ticket, raw)
    else:
        saved = read(path)
        p.restore_reply(ticket, raw, saved["intent"])
    intent = p.life.records[-1]
    interrupted = p.checkpoint()
    p.commit()
    require(
        Acquisition.recover(p.life.origin, *interrupted).life.head == p.life.head,
        "pilot recovery",
    )
    record = {
        "scripted_opening": True,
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
        "applied": len(p.life.state.beliefs),
        "head": p.life.head,
        "seal": file_hash(path),
    }
