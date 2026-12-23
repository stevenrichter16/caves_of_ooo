"""Monotonic parent watermark, ordered slots, stop and unknown outcomes.

Only intent can spend. An interrupted intent blocks every new dispatch. A dispatched
request is never reconstructed from the network, even after account recovery.
"""

import math
import time
from collections import Counter
from dataclasses import dataclass
from datetime import datetime

from player_sim.storage import canonical, digest, require
from subscription.network import Halt

from . import plan

WATERMARK = "grant-" + plan.GRANT
LIMIT = plan.LIMITS
REASONS = frozenset(
    (
        "unmatched",
        "unavailable",
        "voluntary-stop",
        "death",
        "early-end",
        "sequence-used",
        "window-ended",
        "censored",
        "safety-stop",
        "owner-limit",
    )
)


@dataclass(frozen=True)
class Clock:
    wall: object = time.time
    ticks: object = time.monotonic


class Book:
    def __init__(self, store, *, vault=None, clock=Clock()):
        self.store, self.vault, self.clock = store, vault, clock
        self.ceiling = store.enrollment["ceiling"]
        self.log = store.journal("usage")
        self.started = self.pending = self.fault = self.closure = None
        self.preflights = []
        self.attempts = {}
        self.skips = {}
        self.receipts = {}
        self.known = self.unknown = self.index = 0
        self.last = 0
        self.last_mono = 0
        before = None
        for row in self.log.items:
            stamp = datetime.fromisoformat(row["utc"])
            require(before is None or before <= stamp, "journal clock moved backwards")
            before = stamp
            self.apply(row["kind"], row["data"])

    @property
    def next(self):
        return plan.SLOTS[self.index] if self.index < len(plan.SLOTS) else None

    def summary(self):
        return dict(
            study=plan.STUDY,
            limit=self.ceiling,
            assigned=len(plan.SLOTS),
            started=self.started is not None,
            checks=len(self.preflights),
            spent=len(self.attempts),
            successes=sum(d["fault"] is None for d in self.receipts.values()),
            failures=sum(bool(d["fault"]) for d in self.receipts.values()),
            outstanding=int(self.pending is not None),
            skipped=len(self.skips),
            unfilled=len(plan.SLOTS) - self.index,
            remaining=0
            if self.closure or self.pending or self.fault
            else min(len(plan.SLOTS) - self.index, self.ceiling - len(self.attempts)),
            by_role=dict(Counter(plan.BY_ID[k].role for k in self.attempts)),
            known_tokens=self.known,
            unknown=self.unknown + int(self.pending is not None),
            api_usd=0,
            credits=False,
            closed=self.closure is not None,
            stop=self.fault,
        )

    def apply(self, kind, d):
        require(
            not self.closure and d["at"] >= self.last and d["ticks"] >= self.last_mono,
            "closed or clock rollback",
        )
        if kind == "start":
            require(self.started is None and d["at"] > 0, "duplicate start")
            self.started = d
        else:
            require(self.started, "first operation must start clock")
            if kind in ("check", "intent"):
                require(
                    not self.fault
                    and not self.pending
                    and self.elapsed(d["at"], d["ticks"]) < LIMIT["seconds"],
                    "unsafe operation",
                )
            if kind == "check":
                require(
                    not self.attempts
                    and len(self.preflights) < LIMIT["preflights"]
                    and d["process"] not in self.preflights
                    and d["session"] in ("reused", "renewed")
                    and d["model"] == plan.PLAN["model"]
                    and d["inference"] == d["browser_launches"] == 0,
                    "unexpected preflight",
                )
                self.preflights.append(d["process"])
            elif kind in ("intent", "skip"):
                require(self.next and self.next.id == d["slot"], "assignment mismatch")
                if kind == "intent":
                    require(
                        len(self.preflights) == 2
                        and len(self.attempts) < self.ceiling
                        and self.known + LIMIT["per_response_tokens"] <= LIMIT["known_tokens"]
                        and 0 < d["size"] <= LIMIT["request_bytes"]
                        and len(d["body"]) == len(d["packet"]) == 64
                        and d["packet"] == digest(canonical(d["payload"])),
                        "budget or controls",
                    )
                    self.attempts[d["slot"]] = d
                    self.pending = d["slot"]
                else:
                    require(
                        d["reason"] in REASONS
                        and (not self.pending or d["reason"] == "safety-stop")
                        and (self.index > 0 or d["reason"] in ("safety-stop", "owner-limit")),
                        "invalid skip",
                    )
                    self.skips[d["slot"]] = d["reason"]
                self.index += 1
            elif kind == "receipt":
                require(
                    self.pending is not None
                    and self.pending == d["slot"]
                    and len(d["hash"]) == 64
                    and math.isfinite(d["duration"])
                    and d["duration"] >= 0,
                    "unexpected receipt",
                )
                total = d["tokens"]
                if total is None:
                    self.unknown += 1
                else:
                    require(type(total) is int and total >= 0, "invalid usage")
                    self.known += total
                self.pending = None
                self.receipts[d["slot"]] = d
                if d["fault"]:
                    self.fault = d["fault"]
                elif (
                    total is None
                    or total > LIMIT["per_response_tokens"]
                    or self.known > LIMIT["known_tokens"]
                ):
                    self.fault = "usage-monitor"
                elif d["duration"] > LIMIT["operation_seconds"]:
                    self.fault = "timeout"
            elif kind == "close":
                require(
                    d["reason"] and d["remaining"] == len(plan.SLOTS) - self.index,
                    "invalid closure",
                )
                if d["reason"] == "complete":
                    require(self.next is None and not self.pending and not self.fault, "unfinished")
                else:
                    self.fault = self.fault or d["reason"]
                self.closure = d
            else:
                require(False, "unrecognized accounting event")
        self.last = d["at"]
        self.last_mono = d["ticks"]

    def watermark(self):
        return dict(
            grant=plan.GRANT,
            plan=plan.PIN,
            owner=self.store.owner,
            registration=digest(canonical(self.store.binding)),
            started=self.started,
            head=self.log.head,
            spent=len(self.attempts),
            pending=self.pending,
            children={
                plan.STUDY: dict(
                    assigned=len(plan.SLOTS),
                    spent=len(self.attempts),
                    skipped=len(self.skips),
                    closed=bool(self.closure),
                )
            },
        )

    def reconcile(self):
        require(self.vault is not None, "no live authority")
        before = self.vault.get(WATERMARK)
        require(before == (self.watermark() if self.started else None), "lost or changed grant")
        return before

    def elapsed(self, wall=None, ticks=None):
        if self.started is None:
            return 0
        wall = self.clock.wall() if wall is None else wall
        ticks = self.clock.ticks() if ticks is None else ticks
        require(wall >= self.last and ticks >= self.last_mono, "clock rollback")
        return max(wall - self.started["at"], ticks - self.started["ticks"])

    def check(self, margin=0, *, pending=False):
        self.store.running()
        if self.closure or self.fault:
            raise Halt("closed" if self.closure else self.fault)
        if bool(self.pending) != pending:
            raise Halt("uncertain-attempt")
        require(self.started is not None and margin >= 0, "clock missing")
        if self.elapsed() + margin + LIMIT["shutdown_seconds"] >= LIMIT["seconds"]:
            raise Halt("time-limit")

    def write(self, kind, *, anchor=None, **data):
        self.store.validate()
        at, ticks = self.clock.wall(), self.clock.ticks()
        if anchor is not None:
            require(
                kind == "start" and 0 < anchor["at"] <= at and 0 < anchor["ticks"] <= ticks,
                "invalid clock origin",
            )
            at, ticks = anchor["at"], anchor["ticks"]
        row = dict(at=at, ticks=ticks, **data)
        before = self.reconcile()
        self.apply(kind, row)
        self.log.write(kind, **row)
        # A crash between the two commits permanently fails reconciliation.
        self.vault.put(WATERMARK, self.watermark(), create=before is None)
        self.reconcile()

    def start(self, anchor=None):
        self.store.running()
        self.write("start", anchor=anchor)

    def checked(self, process, result):
        self.check()
        self.write("check", process=process, **result)

    def reserve(self, slot, wire, packet):
        self.check(LIMIT["operation_seconds"])
        require(slot == self.next and slot is not None, "wrong assigned choice")
        self.write(
            "intent",
            slot=slot.id,
            body=digest(wire),
            size=len(wire),
            packet=digest(canonical(packet)),
            payload=packet,
        )

    def settle(self, slot, receipt):
        result = receipt["result"]
        self.write(
            "receipt",
            slot=slot.id,
            hash=digest(canonical(receipt)),
            duration=receipt["duration"],
            fault=result["fault"],
            tokens=(result.get("usage") or {}).get("total_tokens"),
        )

    def skip(self, slot, reason):
        self.check()
        require(slot == self.next, "unexpected skip")
        self.write("skip", slot=slot.id, reason=reason)

    def close(self, reason):
        self.write("close", reason=reason, remaining=len(plan.SLOTS) - self.index)
