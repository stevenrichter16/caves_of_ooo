"""One life. A fresh, input-free presentation never fabricates an action or update."""

from copy import copy

from campaign2.cognition import memory as m
from phase4 import plan as proposal
from phase4 import retrieval
from player_sim.origins import Public
from player_sim.storage import digest, require

from . import plan
from .cognition import contract
from .cognition.memory import Experience
from .cognition.play import Player


class Stream(Experience):
    anchor = None

    def mapping(self):
        return {"slots": retrieval.positions(self.state)}

    def refresh(self, image):
        last = self.ready()
        m.rgb(image)
        original = last if self.anchor is None else self.anchor[0]
        self.anchor = (original, self.head, digest(image))
        self.current = Public(last.previous, image, last.actions)
        self.views[digest(image)] = image

    def ready(self):
        if self.anchor is None:
            return super().ready()
        prior, head, expected = self.anchor
        # Validate both the last committed pair and its separately witnessed no-key view.
        old = copy(self)
        old.current, old.anchor = prior, None
        old.ready()
        require(
            head == self.head
            and digest(self.current.current) == expected
            and self.current.previous == prior.previous
            and self.current.actions == prior.actions,
            "unwitnessed refresh",
        )
        return self.current

    def begin(self, *args, **kw):
        super().begin(*args, **kw)
        self.anchor = None


class Actor(Player):
    def __init__(self, name, first):
        require(name in (*proposal.FREE, *proposal.PAIR, proposal.PILOT), "foreign life")
        arm = proposal.work()[name]["arm"].split("-")[0]
        # No investigator annotations, role tickets or enrollment IDs in either prompt.
        origin = m.Origin(
            m.sha([plan.STUDY, name, arm]), digest(first), m.sha([plan.GRANT, plan.PIN])
        )
        self.name = name
        self.life = Stream(origin, first, retrieval.ARMS[arm])
        self.enabled = True
        self.turn = self.after = None

    def encode(self, slot):
        require(slot.origin == self.name and slot.block != 6, "wrong actor")
        if slot.role == "action":
            self._check("reserved")
            req = contract.decision(self.life)
            require(req.fingerprint() == self.turn["selector"], "changed selection")
        else:
            self._check("issued")
            req = self._request()
            require(
                self.turn["ticket"]
                == m.sha([self.life.head, self.turn["selector"], req.fingerprint()]),
                "changed ticket",
            )
        return req
