"""Pilot is already spent and verified. The first new position can be unavailable."""

from player_sim.storage import canonical, digest, read, require
from subscription.network import Halt
from subscription.stream import failure

from . import plan
from .inherit import reviewed

_core = reviewed("budget")
Clock = _core.Clock
WATERMARK = _core.WATERMARK


TEMPORARY = "subscription_sharing_user_unavailable"
COOLDOWN = 15
REJECTION = failure(503, {"code": TEMPORARY})


class Book(_core.Book):
    def __init__(self, *args, **kwargs):
        self.interruptions = set()
        super().__init__(*args, **kwargs)

    def isolated(self, slot_id):
        """Require a definitive rejection, no ambiguity about delivery or accounting."""
        if (
            self.closure
            or self.pending
            or self.fault != "auth-unavailable"
            or not self.receipts
            or slot_id != next(reversed(self.receipts))
            or slot_id in self.interruptions
        ):
            return False
        prior = list(self.receipts)[-2:-1]
        if prior and prior[0] in self.interruptions:
            return False
        record = self.receipts[slot_id]
        receipt = read(self.store.home / "receipts" / (slot_id + ".json"))
        return (
            record["fault"] == self.fault
            and record["tokens"] is None
            and record["duration"] <= plan.LIMITS["operation_seconds"]
            and digest(canonical(receipt)) == record["hash"]
            and receipt["packet"] == self.attempts[slot_id]["payload"]
            and receipt["result"] == REJECTION
        )

    def catalog_check(self, margin):
        if not self.fault:
            return self.check(margin)
        self.store.running()
        if not self.receipts or not self.isolated(next(reversed(self.receipts))):
            raise Halt(self.fault)
        if self.elapsed() + margin + plan.LIMITS["shutdown_seconds"] >= plan.LIMITS["seconds"]:
            raise Halt("time-limit")

    def apply(self, kind, d):
        if kind == "catalog-recovered":
            require(
                self.isolated(d["slot"])
                and d["model"] == plan.PLAN["model"]
                and d["inference"] == 0
                and min(d["at"] - self.last, d["ticks"] - self.last_mono) >= COOLDOWN
                and self.elapsed(d["at"], d["ticks"]) < plan.LIMITS["seconds"],
                "unverified catalog recovery",
            )
            # Retain the spent receipt, failed status, unknown usage and original order.
            self.interruptions.add(d["slot"])
            self.last, self.last_mono = d["at"], d["ticks"]
            self.fault = None
            return
        if kind != "skip" or self.index or d["reason"] not in {"unmatched", "unavailable"}:
            return super().apply(kind, d)
        require(
            self.started
            and not self.closure
            and not self.fault
            and not self.pending
            and len(self.preflights) == 2
            and not self.skips
            and not self.attempts
            and d["at"] >= self.last
            and d["ticks"] >= self.last_mono
            and d["slot"] == plan.SLOTS[0].id,
            "unexpected initial exclusion",
        )
        self.skips[d["slot"]] = d["reason"]
        self.index = 1
        self.last, self.last_mono = d["at"], d["ticks"]
