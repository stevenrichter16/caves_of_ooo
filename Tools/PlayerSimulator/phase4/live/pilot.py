"""Two newly registered artificial pairs. No game, clues or dispatched keys."""

from campaign2.cognition import memory as m
from phase4 import plan as proposal
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import require

from . import dispatch, plan
from .actor import Actor


def recorded(req, choice):
    return player.Recorded(
        [
            {
                "request": req.record(),
                "digest": req.fingerprint(),
                "action": choice,
                "model": plan.PLAN["model"],
                "usage": {},
            }
        ]
    )


def check(book, runner=None):
    s, t = plan.SLOTS[:2]
    first = m.render("Cedar room", "A flat blue stone")
    second = m.render("Cedar room", "A green paper bird", "Enter to unfold")
    last = m.render("Cedar room", "A paper bird opens")
    p = Actor(proposal.PILOT, first)
    p.observe(
        tap("RightArrow"),
        before=first,
        delivered=tap("RightArrow"),
        after=second,
        settled=True,
        learning=False,
    )
    p.commit()

    def ask(slot):
        if runner:
            return runner.decide(slot, p.life.ready(), actor=p)
        return dispatch.replay(book, slot, p.life.ready(), actor=p)

    p.reserve()
    req, decision = ask(s)
    a = p.choose(recorded(req, decision))
    require(a["kind"] != "stop", "pilot stopped")
    # Simulated acknowledgment only. No input channel or world exists for this pilot.
    p.confirm(before=second, delivered=a, after=last, settled=True)
    ticket, _ = p.reserve_update()
    req, edits = ask(t)
    p.receive(ticket, edits)
    p.commit()
    return {
        "pairs": 2,
        "roles": ["action", "update"],
        "inputs": 0,
        "applied": len(p.life.state.beliefs),
        "head": p.life.head,
        "omission": p.life.records[-2]["updates"]["omitted"],
    }
