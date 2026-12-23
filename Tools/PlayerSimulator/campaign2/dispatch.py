"""One registered A1 request, one receipt, no retries and no action on failure."""

import time

from player_sim.storage import atomic, canonical, digest, read, require, safe
from sixway.space import MIB
from subscription import network
from subscription.network import Halt

from . import contract, plan


def verified(req, result):
    if result["fault"]:
        require("action" not in result, "action after refusal")
        return None
    require(
        result["completed"] is True
        and result["model"] == plan.PLAN["model"]
        and result["events"] > 0
        and result["echo"]["model"] == "match"
        and set(result["echo"].values()) <= {"match", "unknown"}
        and len(result["text_sha"]) == 64,
        "invalid completion proof",
    )
    return contract.answer(req, result["action"])


def trace(slot, public, context):
    return dict(
        slot=slot.id,
        history=list(public.actions),
        context=context,
        previous=digest(public.previous) if public.previous else None,
        current=digest(public.current),
    )


def replay(book, slot, public, **context):
    req, wire = contract.encode(slot, public, **context)
    st = book.store
    packet = dict(inputs=trace(slot, public, context), request=req.record())
    intent = book.attempts[slot.id]
    require(
        intent["payload"] == packet
        and intent["body"] == digest(wire)
        and intent["size"] == len(wire)
        and intent["packet"] == digest(canonical(packet))
        and all(st.image(digest(v)) == v for v in req.images),
        "request or presented view changed",
    )
    path = st.home / "receipts" / (slot.id + ".json")
    if book.pending == slot.id:
        require(not safe(path).exists(), "unreconciled receipt")
        return None
    receipt = read(path)
    summary = book.receipts[slot.id]
    result = receipt["result"]
    require(
        digest(canonical(receipt)) == summary["hash"]
        and receipt["packet"] == packet
        and summary["fault"] == result["fault"]
        and receipt["duration"] == summary["duration"]
        and summary["tokens"] == (result.get("usage") or {}).get("total_tokens"),
        "changed receipt",
    )
    verified(req, result)
    return receipt


class Runner:
    def __init__(self, book, capacity, connection):
        self.book, self.capacity, self.connection = book, capacity, connection
        self.store = book.store
        require(
            self.store is capacity.store
            and isinstance(connection, network.Connection)
            and connection.account.selected == self.store.selected
            and connection.account.vault is book.vault,
            "wrong connection",
        )

    def ready(self, *, pending=False):
        self.book.check(plan.LIMITS["operation_seconds"], pending=pending)
        self.book.reconcile()
        self.connection.account.ready()
        require(self.connection.account.selected == self.store.selected, "account drift")
        if not pending:
            self.connection.prepare()
        self.connection.account.unchanged()

    def decide(self, slot, public, **context):
        start = time.monotonic()
        book = self.book
        require(book.next == slot, "assignment mismatch")
        book.check(plan.LIMITS["operation_seconds"])
        req, wire = contract.encode(slot, public, **context)
        self.capacity.check("upload", 32 * MIB)
        packet = dict(inputs=trace(slot, public, context), request=req.record())
        for v in req.images:
            self.store.blob(v)
        path = self.store.home / "receipts" / (slot.id + ".json")
        require(not safe(path).exists(), "existing receipt")
        self.ready()
        book.reserve(slot, wire, packet)
        before = time.monotonic()
        try:
            self.ready(pending=True)
            result = self.connection.generate(
                req,
                wire,
                plan.LIMITS["operation_seconds"],
                provider_cache=True,
                validator=contract.answer,
            )
            verified(req, result)
        except Halt as err:
            result = err.error
        except Exception as err:
            result = {"fault": "controller", "reason": network.error_type(err)}
        end = time.monotonic()
        receipt = dict(
            result=result,
            packet=packet,
            duration=end - before,
            decision_seconds=end - start,
            started=start,
            dispatched_check=before,
            completed=end,
        )
        atomic(path, receipt)
        book.settle(slot, receipt)
        book.check()
        self.capacity.check("download", 32 * MIB)
        self.connection.account.ready()
        return req, verified(req, result)
