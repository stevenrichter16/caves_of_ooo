"""One durable allowance, one immutable intent per assigned choice, and no money operations."""

import math
from datetime import datetime

from player_sim import player
from player_sim.storage import (
    atomic,
    digest,
    file_hash,
    read,
    require,
    safe,
)
from sixway.experiment import log

from .. import plan
from ..network import Halt
from .experiment import require_time


def block(draw):
    return "pilot" if draw in plan.PILOTS else ("live-X" if draw.stage == "live" else draw.stage)


def operation(draw):
    return draw.key + "-generate"


def validate_order(attempts, draw, *, amended=False, diagnostic=False, checks=0):
    n = len(attempts)
    order = plan.AMENDED if amended else plan.ALL
    if diagnostic:
        require(amended, "missing parent amendment")
        order = plan.DIAGNOSTIC_ORDER
    if checks:
        require(diagnostic and checks in plan.CHECK_ORDERS, "unassigned check")
        order = plan.CHECK_ORDERS[checks]
    maximum = plan.READER["cumulative_ceiling"] if checks else plan.LIMITS["attempts"]
    require(n < len(order) <= maximum and draw in order, "outside assignment")
    if n < 1 + int(amended) + int(diagnostic) + checks + len(plan.FIXED):
        require(draw == order[n], "wrong fixed slot")
        return
    require(draw.stage == "live", "repeat choice")
    prior = [d for d in attempts if d.stage == "live"]
    if not prior:
        require(draw == plan.LIVES["E"][0], "wrong first life")
    elif prior[-1].arm == draw.arm:
        require(draw.step == prior[-1].step + 1, "nonsequential live request")
    else:
        require(prior[-1].arm == "E" and draw == plan.LIVES["F"][0], "life already consumed")


def validated(result, req):
    if result["fault"]:
        require("action" not in result, "action on failed receipt")
        return None
    require(
        result["completed"] is True
        and result["model"] == plan.MODEL
        and result["events"] > 0
        and result["echo"]["model"] == "match"
        and set(result["echo"].values()) <= {"match", "unknown"}
        and result["text_sha"],
        "missing completion proof",
    )
    return player.validate_reply(req, result["action"])


class Ledger:
    def __init__(self, store):
        self.store = store
        self.journal = store.journal("usage")
        self.attempts = []
        self.inflight = {}
        self.final = {}
        self.fault = None
        self.amended = False
        self.diagnostic = False
        self.checks = 0
        self.account = self  # v4 audit reads final/inflight operation identities only
        last = None
        for event in self.journal.items:
            stamp = datetime.fromisoformat(event["utc"])
            require(last is None or last <= stamp, "clock moved backwards")
            last = stamp
            self._apply(event["kind"], event["data"])
        known = set(self.final) | set(self.inflight)
        files = {p.name for p in safe(store.home / "requests").iterdir()}
        require(files <= {op + ".json" for op in known}, "orphan generation")

    def change_record(self):
        require(
            not self.amended
            and self.fault == "request"
            and self.attempts == [plan.PILOT]
            and not self.inflight,
            "amendment ineligible",
        )
        failed = self.replay(plan.PILOT, *plan.checked(plan.pilot(), "curious", plan.PILOT))
        result = failed["result"]
        require(
            result["status"] == 400
            and result["param"] == "prompt_cache_options"
            and not failed["action"],
            "not the registered rejection",
        )
        return dict(pin=plan.CHANGE_PIN, prior=self.final[operation(plan.PILOT)]["sha"])

    def amend(self):
        require_time(self.store, 120)
        require(not log(self.store, "pilot-sealed"), "closed pilot")
        self.write("A1", **self.change_record())

    def payload(self, draw, wire):
        return plan.provider_cache(wire) if self.amended and draw != plan.PILOT else wire

    def diagnostic_record(self):
        require(
            self.amended
            and not self.diagnostic
            and self.fault == "transport"
            and self.attempts == [plan.PILOT, plan.A1]
            and not self.inflight,
            "diagnostic ineligible",
        )
        row = self.replay(plan.A1, *plan.checked(plan.pilot(plan.A1), "curious", plan.A1))
        require(
            row["result"] == {"fault": "transport"} and not row["action"], "unexpected A1 result"
        )
        return dict(pin=plan.D1_PIN, prior=self.final[operation(plan.A1)]["sha"])

    def register_diagnostic(self):
        require_time(self.store, 120)
        require(not log(self.store, "pilot-sealed"), "closed pilot")
        self.write("D1", **self.diagnostic_record())

    @property
    def life_cap(self):
        if self.checks:
            return plan.READER["steps_per_life"]
        return plan.CHANGE["steps_per_life"] if self.amended else plan.LIMITS["steps"]

    def reader_record(self, number):
        require(
            self.diagnostic
            and number in (1, 2)
            and number == self.checks + 1
            and self.attempts == list(plan.PILOTS[: 2 + number])
            and not self.inflight
            and self.fault,
            "reader check ineligible",
        )
        previous = self.attempts[-1]
        row = self.replay(previous, *plan.checked(plan.pilot(previous), "curious", previous))
        result = row["result"]
        require(not row["action"], "completed pilot")
        if number == 1:
            require(
                result
                == dict(
                    fault="transport",
                    phase="event-stream-type",
                    reason="guard",
                    encoding="identity",
                    framing="chunked",
                    mime="other",
                    status=200,
                    body_bytes=13751,
                ),
                "not the D1 response guard",
            )
        else:
            # A second fixture can only diagnose reader failures. Never replay a
            # provider denial, an invalid player decision or a successful result.
            require(
                (
                    result.get("http", {}).get("status") == 200
                    and (
                        self.fault in ("malformed-stream", "unexpected-event")
                        or self.fault == "invalid"
                        and result.get("phase")
                        in ("output", "message-count", "message-part", "text-agreement")
                    )
                )
                or (
                    self.fault == "transport"
                    and result.get("status") == 200
                    and result.get("phase") in ("event-framing", "stream-validation")
                ),
                "not a reader failure",
            )
        return dict(pin=plan.D2_PIN, number=number, prior=self.final[operation(previous)]["sha"])

    def register_reader(self, number):
        require_time(self.store, 120)
        require(not log(self.store, "pilot-sealed"), "closed pilot")
        self.write("reader", **self.reader_record(number))

    def validate(self, draw):
        validate_order(
            self.attempts,
            draw,
            amended=self.amended,
            diagnostic=self.diagnostic,
            checks=self.checks,
        )

    def _apply(self, kind, item):
        if kind == "reader":
            require(item == self.reader_record(item["number"]), "unlinked reader check")
            self.checks += 1
            self.fault = None
            return
        if kind == "D1":
            require(item == self.diagnostic_record(), "unlinked diagnostic")
            self.diagnostic = True
            self.fault = None
            return
        if kind == "A1":
            require(item == self.change_record(), "unlinked amendment")
            self.amended = True
            self.fault = None
            return
        registry = plan.A1_BY_KEY if self.amended else plan.BY_KEY
        if self.diagnostic:
            registry = plan.CHECK_BY_KEY if self.checks else plan.D1_BY_KEY
        draw = registry[item["choice"]]
        op = operation(draw)
        require(item["block"] == block(draw) and not self.fault, "closed study")
        if kind == "attempt":
            self.validate(draw)
            require(
                not self.inflight
                and op not in self.final
                and item["ordinal"] == len(self.attempts) + 1,
                "outstanding attempt",
            )
            self.attempts.append(draw)
            self.inflight[op] = item
        else:
            require(kind == "receipt" and set(self.inflight) == {op}, "unmatched receipt")
            prior = self.inflight.pop(op)
            require(
                {k: item[k] for k in prior} == prior and file_hash(self.path(draw)) == item["sha"],
                "receipt mismatch",
            )
            row = read(self.path(draw))
            require(
                row["error"] == item["error"] == row["result"]["fault"]
                and item["usage"] == row["result"].get("usage"),
                "usage mismatch",
            )
            self.final[op] = item
            if item["error"]:
                self.fault = item["error"]

    def write(self, kind, **item):
        self.journal.write(kind, **item)
        self._apply(kind, item)

    def path(self, draw):
        return safe(self.store.home / "requests" / (operation(draw) + ".json"))

    def ready(self):
        self.store.running()
        if self.fault:
            raise Halt("prior-failure")
        if self.inflight:
            raise Halt("ambiguous-attempt")
        require_time(self.store, 120)

    def admit(self, draw, req, wire):
        self.ready()
        self.validate(draw)
        require(not self.path(draw).exists(), "existing receipt")
        if draw in plan.FIXED:
            require(
                [req.fingerprint(), digest(wire)] == self.store.reference["fixed"][draw.key],
                "unregistered fixed screen",
            )
            require(log(self.store, "pilot-sealed"), "pilot not verified")
            if draw.stage == "question":
                require(log(self.store, "silent-sealed"), "unsealed silent choices")
        if draw.stage == "live":
            require(
                log(self.store, "question-sealed")
                and log(self.store, "graded")
                and log(self.store, "life")[-1]["unit"] == draw.case
                and log(self.store, "opened")[-1]["unit"] == draw.case,
                "unauthorized life",
            )
            closed = [s["unit"] for s in log(self.store, "closed")]
            require(
                closed == (["isolation"] if draw.arm == "E" else ["isolation", "l05"]),
                "invalid predecessor",
            )
        self.write(
            "attempt",
            choice=draw.key,
            ordinal=len(self.attempts) + 1,
            block=block(draw),
            wire=digest(self.payload(draw, wire)),
            fingerprint=req.fingerprint(),
        )

    def receipt(self, draw, req, result, elapsed):
        prior = self.inflight[operation(draw)]
        action = validated(result, req)
        row = dict(
            draw=draw.key,
            operation="generate",
            request=req.record(),
            digest=req.fingerprint(),
            wire=prior["wire"],
            elapsed=elapsed,
            result=result,
            error=result["fault"],
            action=action,
        )
        dest = self.path(draw)
        atomic(dest, row)
        self.write(
            "receipt", **prior, sha=file_hash(dest), error=row["error"], usage=result.get("usage")
        )
        return row

    def replay(self, draw, req, wire):
        entry = self.final[operation(draw)]
        dest = self.path(draw)
        require(file_hash(dest) == entry["sha"], "changed receipt bytes")
        row = read(dest)
        require(
            row["operation"] == "generate"
            and row["draw"] == draw.key
            and row["wire"] == entry["wire"] == digest(self.payload(draw, wire))
            and row["request"] == req.record()
            and row["digest"] == entry["fingerprint"] == req.fingerprint()
            and row["action"] == validated(row["result"], req)
            and math.isfinite(row["elapsed"])
            and row["elapsed"] >= 0,
            "replay diverged",
        )
        return row

    def summary(self):
        all_rows = list(self.final.values())
        known = [v["usage"] for v in all_rows if v["usage"]]
        stats = {}
        for k in (
            "input_tokens",
            "output_tokens",
            "total_tokens",
            "cached_tokens",
            "cache_write_tokens",
            "reasoning_tokens",
        ):
            values = [d[k] for d in known if d[k] is not None]
            stats[k] = {"known_sum": sum(values) if values else None, "measured": len(values)}
        return dict(
            collection_closed=bool(log(self.store, "pair_closed")),
            condition="A1" if self.amended else "original",
            diagnostic=self.diagnostic,
            reader_checks=self.checks,
            life_cap=self.life_cap,
            owner_ceiling=plan.READER["owner_attempt_ceiling"]
            if self.checks
            else plan.LIMITS["attempts"],
            assigned_ceiling=len(plan.CHECK_ORDERS[self.checks])
            if self.checks
            else (len(plan.AMENDED) if self.amended and not self.diagnostic else len(plan.ALL)),
            failed=sum(r["error"] is not None for r in all_rows),
            attempts=len(self.attempts),
            receipts=len(all_rows),
            outstanding=len(self.inflight),
            valid=sum(r["error"] is None for r in all_rows),
            fault=self.fault,
            usage=stats,
            allowance_fraction=None,
            api_usd=0,
        )
