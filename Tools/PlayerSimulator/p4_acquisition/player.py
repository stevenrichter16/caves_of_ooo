"""Stage A adapter. The caller persists tickets and checkpoints. No send or key path."""

import json
from copy import deepcopy
from dataclasses import asdict

from campaign2.cognition import memory as m
from p4_restart.actor import Stream
from phase4 import contract as base
from phase4 import retrieval
from player_sim.controls import validate
from player_sim.storage import digest, require

from . import contract
from .memory import State, assess


def timestamp(at, lower=0):
    require(type(at) is int and lower <= at, "invalid or reversed capture clock")
    return at


class Life(Stream):
    def __init__(self, origin, first, arm, at):
        require(
            arm in ("A", "D")
            and type(origin) is m.Origin
            and origin.snapshot == digest(first),
            "unbound initial view",
        )
        limits = retrieval.normalize(retrieval.ARMS[arm])
        super().__init__(origin, first, limits)
        self.header.update(schema=contract.VERSION, arm=arm, at=timestamp(at))
        self.state = State(limits)
        self.at = at

    def begin(self, *args, **kw):
        raise RuntimeError("v3 requires a confirmed, ticketed response")

    def refresh(self, image, at):
        require(self.step and self.anchor is None, "unexpected refresh")
        timestamp(at, self.at)
        super().refresh(image)
        self.at = at

    def _stage(self, action, after, packet):
        m.Life.begin(self, action, action, after, packet)
        self.anchor = None
        self._pending_state = self.pending[1].fingerprint()
        self._pending_context = self._context()

    def _context(self):
        return m.sha(
            [
                self.header,
                asdict(self.origin),
                self.step,
                self.at,
                self.current.actions,
                digest(self.current.previous) if self.current.previous else None,
            ]
        )

    def commit(self):
        require(
            self.pending
            and self._context() == self._pending_context
            and self.pending[1].fingerprint() == self._pending_state,
            "changed or missing staged state",
        )
        row = self.records[-1]
        require(
            digest(self.views[row["after"]]) == row["after"]
            and digest(self.current.current) == row["before"],
            "changed delivery",
        )
        super().commit()
        self.at = row["updates"]["settled_at"]


class Actor:
    """The action and update use the same numbered, versioned selection.

    Use the ticket returned alongside each request as private transport metadata.
    A response never supplies its own life, frame hashes or slot IDs.
    """

    def __init__(self, origin, first, arm, *, at):
        self.life = Life(origin, first, arm, at)
        self.turn = self.after = None
        self._header = m.sha(self.life.header)

    def _binding(self, role, req):
        life = self.life
        life.ready()
        require(self._header == m.sha(life.header), "changed identity")
        return {
            "role": role,
            "origin": self._header,
            "head": life.head,
            "step": life.step + 1,
            "slots": [
                [i, life.state.beliefs[i]["version"]]
                for i in retrieval.positions(life.state)
            ],
            "request": req.fingerprint(),
            "wire": digest(contract.wire(req)),
            "at": life.at,
        }

    def refresh(self, image, *, at):
        require(self.turn is None, "choice in flight")
        self.life.refresh(image, at)

    def reserve(self):
        require(self.turn is None, "pending choice")
        req = base.decision(self.life)
        self.turn = {"status": "action", "choice": self._binding("action", req)}
        return m.sha(self.turn["choice"]), req

    def _check(self, stage):
        require(self.turn and self.turn["status"] == stage, "wrong role or phase")
        now = self._binding("action", base.decision(self.life))
        require(
            m.sha(now) == m.sha(self.turn["choice"]), "changed choice or slot order"
        )
        return m.sha(now)

    def choose(self, ticket, response):
        require(ticket == self._check("action"), "foreign selection")
        choice = validate(deepcopy(response))
        self.turn.update(
            status="stop" if choice["kind"] == "stop" else "selected",
            action=choice,
            chosen=m.sha([ticket, choice]),
        )
        return deepcopy(choice)

    def confirm(self, ticket, *, before, delivered, after, settled, at):
        require(ticket == self._check("selected"), "foreign delivery")
        self.turn["status"] = "uncertain"
        require(
            settled is True
            and validate(delivered) == self.turn["action"]
            and m.sha([ticket, delivered]) == self.turn["chosen"]
            and before == self.life.ready().current
            and type(after) is bytes,
            "unconfirmed delivery",
        )
        m.rgb(after)
        timestamp(at, self.life.at)
        self.after = after
        self.turn.update(
            status="confirmed",
            after=digest(after),
            settled_at=at,
            delivery=m.sha([ticket, delivered, digest(after), at]),
        )

    def _update(self, stage):
        ticket = self._check(stage)
        t = self.turn
        require(
            digest(self.after) == t["after"]
            and m.sha([ticket, t["action"]]) == t["chosen"]
            and m.sha([ticket, t["action"], t["after"], t["settled_at"]])
            == t["delivery"],
            "changed consequence",
        )
        req = contract.update(
            self.life.state, (self.life.ready().current, self.after), t["action"]
        )
        binding = self._binding("update", req)
        binding.update(delivery=t["delivery"])
        return m.sha(binding), req

    def reserve_update(self):
        ticket, req = self._update("confirmed")
        self.turn.update(status="issued", ticket=ticket)
        return ticket, req

    def receive(self, ticket, raw):
        self._receive(ticket, raw, None)

    def _receive(self, ticket, raw, replay):
        expected, req = self._update("issued")
        t = self.turn
        t["status"] = "blocked"
        require(expected == ticket == t["ticket"], "foreign or stale response")
        edits = contract.decode(req, raw)
        results = assess(self.life.state, edits, req.images, replay)
        packet = {
            "choice": t["choice"],
            "ticket": ticket,
            "request": req.fingerprint(),
            "delivery": t["delivery"],
            "settled_at": t["settled_at"],
            "refreshed": self.life.anchor is not None,
            "raw": deepcopy(raw),
            "edits": edits,
            "results": results,
        }
        self.life._stage(t["action"], self.after, packet)
        self.turn = self.after = None

    def commit(self):
        require(self.turn is None, "unfinished transaction")
        self.life.commit()

    def checkpoint(self):
        """Keep the returned seal outside the archive. Copy no image into the journal."""
        data = {
            "life": self.life.archive(),
            "turn": deepcopy(self.turn),
            "refresh": digest(self.life.current.current) if self.life.anchor else None,
            "at": self.life.at,
        }
        views = dict(self.life.views)
        if self.after is not None:
            views[digest(self.after)] = self.after
        return data, views, m.sha(data)

    @classmethod
    def recover(cls, origin, data, views, seal):
        """Verify from a trusted seal. Finish an intact staged intent exactly once.

        No provider, OCR, input driver or request retry. An outstanding ticket can
        receive an independently sealed result only. It cannot be reserved again.
        """
        require(m.sha(data) == seal, "changed checkpoint")
        required = {data["life"]["header"]["first"]}
        for evt in data["life"]["events"]:
            if evt.get("event") == "intent":
                required.update([evt["before"], evt["after"]])
        for frame in (data["refresh"], (data["turn"] or {}).get("after")):
            if frame:
                required.add(frame)
        require(
            set(views) == required and all(digest(v) == k for k, v in views.items()),
            "changed checkpoint",
        )
        journal = data["life"]
        h = journal["header"]
        p = cls(origin, views[h["first"]], h["arm"], at=h["at"])
        require(m.sha(h) == p._header, "wrong life")
        for event in journal["events"]:
            if event["event"] == "intent":
                row = event["updates"]
                if row["refreshed"]:
                    p.refresh(views[event["before"]], at=row["choice"]["at"])
                key, _ = p.reserve()
                action = p.choose(key, event["action"])
                p.confirm(
                    key,
                    before=views[event["before"]],
                    delivered=action,
                    after=views[event["after"]],
                    settled=True,
                    at=row["settled_at"],
                )
                ticket, _ = p.reserve_update()
                p._receive(ticket, row["raw"], row["results"])
            else:
                p.commit()
            require(p.life.head == m.sha(event), "different replay transition")
        if data["refresh"]:
            p.refresh(views[data["refresh"]], at=data["at"])
        if turn := data["turn"]:
            k, _ = p.reserve()
            if "action" in turn:
                p.choose(k, turn["action"])
            if "after" in turn:
                p.confirm(
                    k,
                    before=p.life.ready().current,
                    delivered=turn["action"],
                    after=views[turn["after"]],
                    settled=True,
                    at=turn["settled_at"],
                )
            if "ticket" in turn:
                p.reserve_update()
        _restored, frames, check = p.checkpoint()
        require(check == seal and frames.keys() == views.keys(), "checkpoint differs")
        if p.life.pending:
            p.commit()
        return p


def diagnostic(name, before, after, action, raw):
    """A new empty one-step life. Input and response come from the same recorded pair."""
    origin = m.Origin(
        m.sha([contract.VERSION, "diagnostic", name]), digest(before), m.sha("offline")
    )
    p = Actor(origin, before, name[0], at=0)
    s, _ = p.reserve()
    key = p.choose(s, action)
    p.confirm(s, before=before, delivered=key, after=after, settled=True, at=1)
    t, _ = p.reserve_update()
    p.receive(t, {"edits": raw})
    restored = Actor.recover(origin, *p.checkpoint())
    p.commit()
    _, choice = p.reserve()
    require(
        restored.life.head == p.life.head and base.decision(restored.life) == choice,
        "pair replay",
    )
    results = p.life.records[-2]["updates"]["results"]
    projected = json.loads(contract.wire(choice))["input"][0]["content"][0]["text"]
    shown = base.recall(p.life.state).get("recollections", [])
    require(
        len(shown) == sum(r["id"] is not None for r in results)
        and (
            not shown
            or json.loads(projected.splitlines()[-1])["recollections"] == shown
        ),
        "unexpected projected subset",
    )
    return results, restored
