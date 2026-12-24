"""Single-step adapter. A returned action, a settled input and a note are distinct."""

from copy import deepcopy

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from player_sim.controls import validate
from player_sim.storage import digest, require

from . import contract
from .memory import Experience, Uncorroborated


class Player:
    """No dispatcher. The owner must seal each reservation before any external operation."""

    def __init__(self, life):
        require(type(life) in (Experience, m.Life), "unknown memory version")
        self.life = life
        self.enabled = type(life) is Experience
        self.turn = None
        self.after = None

    def reserve(self):
        require(self.turn is None, "unsettled selector")
        req = contract.decision(self.life, enabled=self.enabled)
        self.turn = {"status": "reserved", "head": self.life.head, "selector": req.fingerprint()}
        if self.enabled:
            self.turn.update(self.life.mapping())
        return req

    def _check(self, status):
        require(
            self.turn and self.turn["status"] == status and self.turn["head"] == self.life.head,
            "wrong operation or changed life",
        )
        if self.enabled:
            require(
                m.sha(self.turn.get("slots")) == m.sha(self.life.mapping().get("slots")),
                "changed recall order",
            )

    def choose(self, provider):
        self._check("reserved")
        req = contract.decision(self.life, enabled=self.enabled)
        require(self.turn["selector"] == req.fingerprint(), "changed observation")
        self.turn["status"] = "selecting"
        action = selector.select(req, provider)
        self.turn.update(
            status="stop" if action["kind"] == "stop" else "selected", action=deepcopy(action)
        )
        return action

    def confirm(self, *, before, delivered, after, settled):
        self._check("selected")
        self.turn["status"] = "uncertain"
        require(
            settled is True
            and delivered == self.turn["action"]
            and before == self.life.ready().current,
            "unsettled or stale delivery",
        )
        m.rgb(after)
        self.after = after
        self.turn.update(status="confirmed", after=digest(after))
        if not self.enabled:
            self.life.begin(self.turn["action"], delivered, after, [])
            self.turn = self.after = None

    def observe(self, planned, *, before, delivered, after, settled, learning):
        """Consume an arranged transition, never attribute its choice to the player."""
        require(
            self.enabled
            and self.turn is None
            and type(learning) is bool
            and validate(planned)["kind"] != "stop",
            "invalid controlled observation",
        )
        self.turn = dict(
            status="selected",
            head=self.life.head,
            selector=None,
            action=deepcopy(planned),
            **self.life.mapping(),
        )
        self.confirm(before=before, delivered=delivered, after=after, settled=settled)
        if not learning:
            self.life.begin(
                planned,
                delivered,
                after,
                dict(
                    arranged=True,
                    action=delivered,
                    request=None,
                    reply=None,
                    proofs=[],
                    omitted=None,
                    **self.life.mapping(),
                ),
            )
            self.turn = self.after = None

    def reserve_update(self):
        self._check("confirmed")
        require(self.enabled, "no update")
        req = self._request()
        # This private ticket binds a recorded result even for identical images in two lives.
        ticket = m.sha([self.life.head, self.turn["selector"], req.fingerprint()])
        self.turn.update(status="issued", ticket=ticket)
        return ticket, req

    def _request(self):
        require(digest(self.after) == self.turn["after"], "changed result")
        return contract.update(
            self.life.state, (self.life.ready().current, self.after), self.turn["action"]
        )

    def receive(self, ticket, reply, *, native=False):
        self._check("issued")
        require(
            ticket
            == self.turn["ticket"]
            == m.sha([self.life.head, self.turn["selector"], self._request().fingerprint()]),
            "foreign update",
        )
        self.turn["status"] = "blocked"
        action = self.turn["action"]
        arranged = self.turn["selector"] is None
        try:
            self.life.stage(action, action, self.after, reply, native=native, arranged=arranged)
        except Uncorroborated as problem:
            # The action still happened. Record a lost update, never invent a repair.
            self.life.stage(
                action,
                action,
                self.after,
                {"edits": []},
                arranged=arranged,
                omitted={"digest": m.sha(reply), "reason": str(problem)},
            )
        self.turn = self.after = None

    def commit(self):
        require(self.turn is None, "no validated intent")
        self.life.commit()

    def checkpoint(self):
        """Seal the returned fingerprint separately. Frames remain in the existing view store."""
        archive = {
            "enabled": self.enabled,
            "life": self.life.archive(),
            "head": self.life.head,
            "turn": deepcopy(self.turn),
        }
        views = dict(self.life.views)
        if self.after is not None:
            views[digest(self.after)] = self.after
        return archive, views, m.sha(archive)

    @classmethod
    def recover(cls, origin, archive, views, seal):
        require(m.sha(archive) == seal, "unsealed interruption")
        data = archive["life"]
        current = {data["header"]["first"]} | {r["after"] for r in data["events"] if "after" in r}
        turn = archive["turn"]
        pending = (turn or {}).get("after")
        require(set(views) == current | ({pending} if pending else set()), "changed view set")
        kind = Experience if archive["enabled"] else m.Life
        life = kind.restore(origin, data, {k: views[k] for k in current}, archive["head"])
        result = cls(life)
        if turn:
            require(not life.pending and turn["head"] == life.head, "ambiguous delivery")
            result.turn = deepcopy(turn)
            result._check(turn["status"])
            if turn["status"] == "reserved":
                # An older checkpoint cannot prove whether the selector was already sent.
                result.turn["status"] = "uncertain"
            if pending:
                require(digest(views[pending]) == pending, "changed pending pixels")
                result.after = views[pending]
        elif life.pending:
            result.commit()
        return result
