"""One A life driven by the v3 actor. Replay consumes only the sealed trace and replies."""

import time

from campaign2.cognition import memory as m
from campaign2.play import ending
from p4_acquisition import memory
from p4_acquisition.player import Actor as Acquisition
from player_sim.storage import digest, require
from sixway.experiment import log

from . import operations, plan, private
from .actor import Actor, micros

_core = private("play")
_core.review = memory


class Events(_core.Events):
    def commit(self, key, actor):
        # Anchor the pending state in the assignment chain before advancing it.
        # Images already live in the content-addressed store. No duplicate copies.
        _, _, seal = actor.checkpoint()
        link = {
            "slot": key,
            "receipt": self.book.receipts[key]["hash"],
            "checkpoint": seal,
        }
        if self.runner:
            self.book.store.journal("assignments").write("memory-intent", **link)
        else:
            require(
                [r for r in log(self.book.store, "memory-intent") if r["slot"] == key]
                == [link],
                "changed memory checkpoint",
            )
        super().commit(key, actor)

    def update(self, slot, actor, frame):
        ticket, _ = actor.reserve_update()
        result = self.request(slot, actor, frame)
        if result is None:
            self.emit("withheld", slot=slot.id, batch=frame.n)
            return False
        if self.runner:
            actor.receive(ticket, result[1])
        else:
            actor.restore_reply(ticket, result[1], self.events[self.index]["row"])
        self.commit(slot.id, actor)
        self.emit("memory", slot=slot.id, after=memory.snapshot(actor.life))
        return True


def recover_intent(book, tape):
    """Read-only reconstruction of a staged intent. No authority to continue a run."""
    require(tape and tape[-1]["event"] == "intent", "no pending intent")
    key = tape[-1]["slot"]
    events = [e["row"] for e in tape if e["event"] in ("intent", "commit")]
    first = events[0]
    links = [r for r in log(book.store, "memory-intent") if r["slot"] == key]
    require(
        len(links) == 1
        and links[0]["receipt"] == book.receipts[key]["hash"]
        and plan.BY_ID[key].origin == plan.LIFE,
        "unsealed intent",
    )
    frames = {
        d: book.store.image(d)
        for row in events
        if row["event"] == "intent"
        for d in (row["before"], row["after"])
    }
    p = Actor(plan.LIFE, frames[first["before"]], first["updates"]["choice"]["at"])
    data = {
        "life": {"header": p.life.header, "events": events},
        "turn": None,
        "refresh": None,
        "at": events[-1]["updates"]["choice"]["at"],
    }
    result = Acquisition.recover(p.life.origin, data, frames, links[0]["checkpoint"])
    require(
        result.life.records[-1]["previous"] == m.sha(events[-1])
        and result.life.step == plan.BY_ID[key].step,
        "different recovered transition",
    )
    return result.life.archive()


def conduct(job, trace, setup, match, io):
    require(
        job == operations.UNITS["life-free"][1]
        and trace.frozen
        and setup["available"]
        and match["matched"]
        and match["available"],
        "unverified fresh start",
    )
    frame = trace.frame(setup["marks"]["exposure"])
    p = Actor(job.name, frame.view, micros(frame))
    require(not p.life.ready().actions and not p.life.state.beliefs, "nonempty start")
    assigned = plan.SLOTS[2:]
    used = delivered = taps = pauses = cursor = 0
    end = None
    while cursor < len(assigned) and not end:
        s, t = assigned[cursor : cursor + 2]
        ticket, _ = p.reserve()
        result = io.request(s, p, frame)
        used += 1
        cursor += 1
        if result is None:
            io.emit("withheld", slot=s.id, batch=frame.n)
            end = "safety-stop"
            break
        choice = p.choose(ticket, result[1])
        io.emit("decision", slot=s.id, batch=frame.n, action=choice)
        if choice["kind"] == "stop":
            end = "voluntary-stop"
            break
        io.emit(
            "select",
            slot=s.id,
            batch=frame.n + 1,
            action=choice,
            before=digest(frame.view),
        )
        after = trace.take(choice)
        # The driver and capture.Trace settle the native effect and verify the key receipt.
        require(
            after.n == frame.n + 1 and after.receipt["keys"] == choice["keys"],
            "uncertain delivery",
        )
        p.confirm(
            ticket,
            before=frame.view,
            delivered=choice,
            after=after.view,
            at=micros(after),
            settled=True,
        )
        io.emit(
            "settled",
            slot=s.id,
            batch=after.n,
            after=digest(after.view),
            at=micros(after),
        )
        delivered += 1
        taps += int(choice["kind"] == "tap")
        pauses += int(choice["kind"] == "pause")
        if io.runner and (used == 1 or used % 5 == 0):
            print("A settled", delivered, "attempts", len(io.book.attempts), flush=True)
        if not io.update(t, p, after):
            end = "safety-stop"
            break
        cursor += 1
        end = ending(after)
        if not end and cursor < len(assigned):
            frame = trace.refresh(after)
            p.refresh(frame.view, at=micros(frame))
            io.emit(
                "refresh",
                slot=t.id,
                batch=frame.n,
                head=p.life.head,
                before=digest(after.view),
                after=digest(frame.view),
                at=micros(frame),
            )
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
        "interruptions": 0,
        "end": end,
    }


def live(runner, run, job, trace, setup, match, limit):
    require(
        trace.recorded is None
        and runner.book.next == plan.SLOTS[2]
        and time.monotonic() < limit,
        "existing or expired gameplay",
    )
    return conduct(
        job,
        trace,
        setup,
        match,
        Events(runner.book, run / "player/events.jsonl", runner, limit),
    )


def audit(book, run, job, trace, setup, match):
    require(trace.recorded is not None, "replay requires a recording")
    return conduct(job, trace, setup, match, Events(book, run / "player/events.jsonl"))
