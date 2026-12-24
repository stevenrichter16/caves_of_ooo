"""The same evidence reducer and journal, with private versioned role tickets."""

from campaign2.cognition import memory as m
from p4_stage_b.actor import Actor as Previous
from p4_stage_b.actor import micros
from phase4.contract import decision
from player_sim.storage import digest, require

from . import plan, private

__all__ = ["Acquisition", "Actor", "micros"]
Acquisition = private("player").Actor


def origin(name, first):
    require(name in (plan.LIFE, plan.PILOT), "unassigned player")
    return m.Origin(
        m.sha([plan.STUDY, name, "A"]), digest(first), m.sha([plan.GRANT, plan.PIN])
    )


class Actor(Acquisition):
    restore_reply = Previous.restore_reply

    def __init__(self, name, first, at):
        self.name = name
        super().__init__(origin(name, first), first, "A", at=at)

    def encode(self, slot):
        require(
            plan.BY_ID.get(slot.id) == slot
            and slot.origin == self.name
            and slot.step == self.life.step + int(self.name == plan.LIFE)
            and self.life.origin.life == m.sha([plan.STUDY, self.name, "A"]),
            "foreign role, life or step",
        )
        if slot.role == "action":
            self._check("action")
            return decision(self.life)
        ticket, req = self._update("issued")
        require(
            slot.role == "update" and ticket == self.turn["ticket"], "foreign update"
        )
        return req
