"""Plan-only adapter for the unchanged v4 play loop. No paid count or local operation."""

import time

from player_sim.storage import require
from sixway.space import MIB

from .. import network, plan, study
from .budget import block, operation

WATERMARK = "astra-plan-v1-attempts"


class Runner:
    def __init__(self, ledger, capacity, *, cloud, local_send=None):
        require(local_send is None and isinstance(cloud, network.Connection), "plan route required")
        self.ledger = ledger
        self.space = capacity
        self.connection = cloud
        self.account = cloud.account

    def reserve(self, draw, req, wire):
        """A local journal and a separate Keychain watermark must both advance before sending."""
        book = self.ledger
        book.store.authorized(self.account)
        owner = book.store.owner
        seen = self.account.vault.get(WATERMARK)
        n = len(book.attempts)
        require(
            (seen is None and n == 0) or seen == {"owner": owner, "attempts": n},
            "attempt watermark mismatch",
        )
        book.admit(draw, req, wire)
        self.account.vault.put(WATERMARK, {"owner": owner, "attempts": n + 1}, create=seen is None)

    def decide(self, public, profile, draw):
        book = self.ledger
        book.ready()
        book.store.authorized(self.account)
        req, wire = plan.checked(public, profile, draw)
        self.space.check("upload", 32 * MIB)
        self.connection.prepare()
        self.reserve(draw, req, wire)
        start = time.monotonic()
        try:
            book.store.running()
            result = self.connection.generate(
                req,
                book.payload(draw, wire),
                plan.LIMITS["operation_seconds"],
                provider_cache=book.amended,
            )
        except network.Halt as e:
            result = e.error
        except Exception as exc:
            result = {
                "fault": "transport",
                "phase": "controller",
                "reason": network.error_type(exc),
            }
        elapsed = time.monotonic() - start
        if study.stopped(book.store.home) or elapsed > plan.LIMITS["operation_seconds"]:
            result = {
                "fault": "user-stop" if study.stopped(book.store.home) else "timeout",
                "usage": result.get("usage"),
            }
        return book.receipt(draw, req, result, elapsed)


def decide(runner, public, profile, d, group, _):
    require(group == block(d) and d.stage == "live", "wrong live block")
    return runner.decide(public, profile, d)


def check_row(store, account, public, profile, d):
    require(account.store is store, "unrelated receipt")
    account.replay(d, *plan.checked(public, profile, d))
    return {"generate": account.final[operation(d)]["sha"]}
