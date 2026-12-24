"""Bind the v3 actor to a single grant, ordered role and native capture clock."""

import math

from campaign2.cognition import memory as m
from p4_acquisition.player import Actor as Acquisition
from phase4.contract import decision
from player_sim.storage import digest, require

from . import plan


def micros(frame):
    time = frame.receipt["clock"]
    require(
        type(time) in (int, float) and math.isfinite(time) and time >= 0,
        "bad capture clock",
    )
    return round(time * 1_000_000)


def origin(name, first):
    require(name in (plan.LIFE, plan.PILOT), "unassigned player")
    return m.Origin(
        m.sha([plan.STUDY, name, "A"]), digest(first), m.sha([plan.GRANT, plan.PIN])
    )


class Actor(Acquisition):
    def __init__(self, name, first, at):
        self.name = name
        super().__init__(origin(name, first), first, "A", at=at)

    def encode(self, slot):
        # The pilot alone has one labelled synthetic opening transition.
        require(
            slot.origin == self.name
            and slot.step == self.life.step + int(self.name == plan.LIFE)
            and self.life.origin.life == m.sha([plan.STUDY, self.name, "A"]),
            "foreign study, life or step",
        )
        if slot.role == "action":
            self._check("action")
            return decision(self.life)
        ticket, req = self._update("issued")
        require(slot.role == "update" and ticket == self.turn["ticket"], "foreign role")
        return req

    def restore_reply(self, ticket, value, intent):
        require(
            intent["event"] == "intent" and intent["updates"]["raw"] == value,
            "changed raw reply",
        )
        self._receive(ticket, value, intent["updates"]["results"])
        require(self.life.head == m.sha(intent), "changed update intent")
