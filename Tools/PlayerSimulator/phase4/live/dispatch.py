"""Spend before sending. No inference retries, no action channel for updates."""

import time
from dataclasses import replace

from campaign2 import dispatch as parent
from campaign2.cognition import memory as m
from phase4 import contract
from phase4 import plan as proposal
from player_sim import player
from player_sim.storage import atomic, canonical, digest, read, require, safe
from sixway.space import MIB
from subscription import network
from subscription.network import Halt

from . import plan

# Format constraints of the offline validator. Common to both arms. No examples,
# bindings, named mechanics or direction of play.
SYNTAX = (
    " Use only English letters, digits, spaces and ,.'?!- in text fields. "
    "Use unknown for a missing alternative. Only quote may be empty. "
    "Observation requires after. For learn use conflict none. "
    "Use an existing slot at most once. Omit edits you cannot express in this format."
)


def answer(req, value):
    if type(req) is contract.Update:
        return contract.edits(value, req.references)
    return player.validate_reply(req, value)


def encode(slot, public, *, actor=None, fixed=None):
    require(plan.BY_ID.get(slot.id) == slot, "unassigned role")
    if slot.block == 6:
        require(actor is None and fixed is not None, "invalid fixed choice")
        meta, req = fixed
        require(
            meta["ordinal"] == slot.step - 1
            and meta["request"] == req.fingerprint()
            and meta["history"] == m.sha(public.actions)
            and req.images == (public.previous, public.current),
            "foreign contrast",
        )
        context = {"fixed": meta}
    else:
        require(
            fixed is None and actor is not None and public == actor.life.ready(), "unbound role"
        )
        req = actor.encode(slot)
        context = {"head": actor.life.head, "role": slot.role, "turn": dict(actor.turn)}
        if type(req) is contract.Update:
            require(req.text.startswith(contract.PROMPT + "\n"), "different update format")
            req = replace(req, text=contract.PROMPT + SYNTAX + req.text[len(contract.PROMPT) :])
    require(
        (type(req) is contract.Update) == (slot.role == "update")
        and (slot.origin != proposal.PILOT or len(req.images) == 2),
        "wrong role or pilot",
    )
    packet = {"inputs": parent.trace(slot, public, context), "request": req.record()}
    wire = contract.wire(req)
    require(slot.block != 6 or meta["wire"] == digest(wire), "changed frozen request")
    return req, wire, packet


def verified(req, result):
    if result["fault"]:
        require(not {"action", "update"}.intersection(result), "output on refusal")
        return None
    role = "update" if type(req) is contract.Update else "action"
    require(
        result["completed"] is True
        and result["model"] == plan.PLAN["model"]
        and result["events"] > 0
        and result["echo"]["model"] == "match"
        and set(result["echo"].values()) <= {"match", "unknown"}
        and len(result["text_sha"]) == 64
        and {"action", "update"}.intersection(result) == {role},
        "invalid completion proof",
    )
    return answer(req, result[role])


def replay(book, slot, public, **context):
    req, wire, packet = encode(slot, public, **context)
    intent = book.attempts[slot.id]
    require(
        intent["payload"] == packet
        and intent["body"] == digest(wire)
        and intent["size"] == len(wire)
        and intent["packet"] == digest(canonical(packet))
        and all(book.store.image(digest(v)) == v for v in req.images),
        "changed presentation",
    )
    path = book.store.home / "receipts" / (slot.id + ".json")
    receipt = read(path)
    summary = book.receipts[slot.id]
    result = receipt["result"]
    require(
        digest(canonical(receipt)) == summary["hash"]
        and receipt["packet"] == packet
        and result["fault"] == summary["fault"]
        and receipt["duration"] == summary["duration"]
        and summary["tokens"] == (result.get("usage") or {}).get("total_tokens"),
        "changed receipt",
    )
    choice = verified(req, result)
    if result["fault"] or (
        book.fault in ("usage-monitor", "timeout") and slot.id == next(reversed(book.receipts))
    ):
        return None
    return req, choice


class Runner(parent.Runner):
    def decide(self, slot, public, **context):
        start = time.monotonic()
        book = self.book
        require(slot == book.next, "assignment mismatch")
        book.check(plan.LIMITS["operation_seconds"])
        req, wire, packet = encode(slot, public, **context)
        self.capacity.check("upload", 32 * MIB)
        for image in req.images:
            self.store.blob(image)
        path = self.store.home / "receipts" / (slot.id + ".json")
        require(not safe(path).exists(), "existing receipt")
        self.ready()
        book.reserve(slot, wire, packet)
        before = time.monotonic()
        try:
            self.ready(pending=True)
            result = self.connection.generate(
                req, wire, plan.LIMITS["operation_seconds"], provider_cache=True, validator=answer
            )
            if type(req) is contract.Update and "action" in result:
                result["update"] = result.pop("action")
            verified(req, result)
        except Halt as err:
            result = err.error
        except Exception as err:  # noqa: BLE001 - record a sanitized, spent failure under every transport error
            result = {"fault": "controller", "reason": network.error_type(err)}
        end = time.monotonic()
        receipt = {
            "result": result,
            "packet": packet,
            "duration": end - before,
            "decision_seconds": end - start,
            "started": start,
            "dispatched_check": before,
            "completed": end,
        }
        atomic(path, receipt)
        book.settle(slot, receipt)
        if book.fault == "auth-unavailable" and not (
            slot.block == 4 and slot.origin in proposal.FREE
        ):
            raise Halt("nonrecoverable-interruption")
        book.check()
        self.capacity.check("download", 32 * MIB)
        self.connection.account.ready()
        return req, verified(req, result)
