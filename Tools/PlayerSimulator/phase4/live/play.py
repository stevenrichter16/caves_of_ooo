"""One forward pass for live input and sealed replay, with separate role receipts."""

import time

from campaign2.cognition import memory as m
from campaign2.play import ending
from phase4 import memory, retrieval, review
from phase4 import plan as proposal
from player_sim.storage import append, canonical, digest, require, rows
from subscription.network import Halt

from . import dispatch, pilot, plan
from .actor import Actor


def slots(name):
    return [s for s in plan.SLOTS if s.origin == name]


def restore_update(actor, ticket, value, intent):
    """Reconstruct confirmed delivery from original, sealed OCR receipts, without OCR."""
    actor._check("issued")
    turn = actor.turn
    packet = intent["updates"]
    require(
        turn["ticket"]
        == ticket
        == m.sha([actor.life.head, turn["selector"], actor._request().fingerprint()])
        and packet.get("arranged", False) == (turn["selector"] is None),
        "misbound result",
    )
    if packet["omitted"]:
        require(packet["omitted"]["digest"] == m.sha(value), "changed omission")
    else:
        require(packet["reply"] == value, "changed response")
    token = memory._RESTORING.set(True)
    try:
        actor.life.begin(turn["action"], turn["action"], actor.after, packet)
    finally:
        memory._RESTORING.reset(token)
    actor.turn = actor.after = None


class Events:
    def __init__(self, book, path, runner=None, limit=None):
        self.path, self.runner, self.book, self.limit = path, runner, book, limit
        self.events = rows(path)
        self.index = 0
        require(not runner or not self.events, "live recording exists")

    def emit(self, event, **data):
        if self.runner:
            if event in ("select", "view"):
                self.book.check()
                require(time.monotonic() < self.limit, "life deadline")
                self.runner.connection.account.ready()
            append(self.path, event=event, **data)
        else:
            item = self.events[self.index]
            self.index += 1
            require(
                item["utc"]
                and item["schema"] == 1
                and canonical({k: v for k, v in item.items() if k not in ("utc", "schema")})
                == canonical(dict(event=event, **data)),
                "replay diverged",
            )

    def request(self, slot, actor, frame):
        if self.runner and time.monotonic() + plan.LIMITS["operation_seconds"] + 30 >= self.limit:
            raise Halt("life-deadline")
        self.emit(
            "view",
            slot=slot.id,
            role=slot.role,
            batch=frame.n,
            decision=review.snapshot(actor.life) if slot.role == "action" else None,
            state=actor.life.state.fingerprint(),
            slots=retrieval.positions(actor.life.state),
            turn=actor.turn,
            history=list(actor.life.ready().actions),
        )
        if self.runner:
            try:
                return self.runner.decide(slot, actor.life.ready(), actor=actor)
            except Halt:
                if self.book.fault and slot.id in self.book.receipts:
                    return None
                raise
        return dispatch.replay(self.book, slot, actor.life.ready(), actor=actor)

    def skip(self, slot, reason):
        if self.runner:
            self.book.skip(slot, reason)
        else:
            require(
                self.book.skips.get(slot.id) == reason and slot.id not in self.book.attempts,
                "reused slot",
            )

    def update(self, slot, actor, frame):
        ticket, _ = actor.reserve_update()
        result = self.request(slot, actor, frame)
        if not result:
            self.emit("withheld", slot=slot.id, batch=frame.n)
            return False
        _, reply = result
        if self.runner:
            actor.receive(ticket, reply, native=True)
        else:
            restore_update(actor, ticket, reply, self.events[self.index]["row"])
        self.commit(slot.id, actor)
        return True

    def commit(self, key, actor):
        self.emit("intent", slot=key, row=actor.life.records[-1])
        actor.commit()
        self.emit("commit", slot=key, row=actor.life.records[-1])

    def finish(self):
        require(self.runner or self.index == len(self.events), "unexplained player event")


def arranged(job, trace, setup, io, assigned):
    # Re-present only acknowledged pairs in order. Later frames are never in an
    # earlier request. All ordinary controls count toward the eight-input history.
    start = setup["marks"]["earlier"]
    p = Actor(job.name, trace.frame(start).view)
    learned = set(setup["proof"]["learning"])
    require(len(learned) == 3, "missing arranged opportunities")
    count = 0
    for c in setup["controls"]:
        n = c["batch"]
        if n <= start:
            continue
        frame = trace.frame(n)
        act = c["action"]
        if not act:
            p.life.refresh(frame.view)
            continue
        before = trace.frame(n - 1).view
        require(
            before == p.life.ready().current and frame.receipt["keys"] == act["keys"],
            "unconfirmed arranged key",
        )
        p.observe(
            act, before=before, delivered=act, after=frame.view, settled=True, learning=n in learned
        )
        if n in learned:
            if not io.update(assigned[count], p, frame):
                return p, False
            count += 1
        else:
            io.commit(None, p)
    require(count == 3 and len(p.life.ready().actions) == 8, "incomplete prefix")
    return p, True


def conduct(job, trace, setup, match, io, *, freeze=None):
    assigned = slots(job.name)
    paired = job.name in proposal.PAIR
    start = 3 if paired else 0
    require(
        len(assigned) == start + job.calls * 2 and job.name in (*proposal.FREE, *proposal.PAIR),
        "wrong launch assignments",
    )
    used = delivered = taps = pauses = interrupts = 0
    end = None
    cursor = 0
    if not match["matched"]:
        end = "unmatched" if match["available"] else "unavailable"
    else:
        require(trace.frozen and setup["available"], "unsealed handoff")
        frame = trace.frame(setup["marks"]["exposure"])
        if paired:
            p, ok = arranged(job, trace, setup, io, assigned)
            if not ok:
                end = "safety-stop"
            else:
                cursor = start
                # Protect the pre-choice prefix before any new voluntary decision.
                require(p.life.ready().current == frame.view, "wrong transfer handoff")
                if freeze is not None:
                    freeze(p)
                frame = fresh(io, p, trace, frame, assigned[2])
        else:
            p = Actor(job.name, frame.view)
        while cursor < len(assigned) and not end:
            s, t = assigned[cursor : cursor + 2]
            require(
                s.role == "action" and t.role == "update" and s.step == used + 1, "out of order"
            )
            p.reserve()
            result = io.request(s, p, frame)
            cursor += 1
            used += 1
            if result is None:
                io.emit("withheld", slot=s.id, batch=frame.n)
                if s.id not in io.book.interruptions:
                    end = "safety-stop"
                    break
                require(not paired, "controlled gap")
                io.skip(t, "unavailable")
                cursor += 1
                interrupts += 1
                p._check("reserved")
                p.turn = None
                if cursor < len(assigned):
                    frame = fresh(io, p, trace, frame, s)
                continue
            req, choice = result
            action = p.choose(pilot.recorded(req, choice))
            io.emit("decision", slot=s.id, batch=frame.n, action=action)
            if action["kind"] == "stop":
                end = "voluntary-stop"
                break
            io.emit(
                "select", slot=s.id, batch=frame.n + 1, action=action, before=digest(frame.view)
            )
            after = trace.take(action)
            require(
                after.n == frame.n + 1 and after.receipt["keys"] == action["keys"], "uncertain key"
            )
            p.confirm(before=frame.view, delivered=action, after=after.view, settled=True)
            io.emit("settled", slot=s.id, batch=after.n, after=digest(after.view))
            taps += int(action["kind"] == "tap")
            pauses += int(action["kind"] == "pause")
            delivered += 1
            if io.runner and (used == 1 or used % 5 == 0):
                print(
                    job.name,
                    "choice",
                    used,
                    "settled",
                    delivered,
                    "spent",
                    len(io.book.attempts),
                    flush=True,
                )
            if not io.update(t, p, after):
                end = "safety-stop"
                break
            cursor += 1
            end = ending(after)
            if not end and cursor < len(assigned):
                frame = fresh(io, p, trace, after, t)
    end = end or "window-ended"
    if end != "safety-stop":
        for slot in assigned[cursor:]:
            io.skip(slot, end)
    io.finish()
    return {
        "assigned": job.calls,
        "attempted": used,
        "delivered": delivered,
        "physical": taps,
        "pauses": pauses,
        "queued": 0,
        "interruptions": interrupts,
        "end": end,
    }


def fresh(io, p, trace, prior, slot):
    require(p.turn is None and prior.view == p.life.ready().current, "choice in flight")
    frame = trace.refresh(prior)
    p.life.refresh(frame.view)
    io.emit(
        "refresh",
        slot=slot.id,
        batch=frame.n,
        head=p.life.head,
        before=digest(prior.view),
        after=digest(frame.view),
        elapsed=frame.receipt["clock"] - prior.receipt["clock"],
    )
    return frame


def live(runner, run, job, trace, setup, match, limit):
    return conduct(
        job, trace, setup, match, Events(runner.book, run / "player/events.jsonl", runner, limit)
    )


def audit(book, run, job, trace, setup, match, *, freeze=None):
    return conduct(
        job, trace, setup, match, Events(book, run / "player/events.jsonl"), freeze=freeze
    )
