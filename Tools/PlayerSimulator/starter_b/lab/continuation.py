"""One prospective extension of the diagnostic matrix. Same owner, clock and aggregate ceiling."""

from campaign2 import registration
from player_sim.storage import atomic, read, require, safe
from sixway.store import Journal, Store

from .. import domain
from . import incident, operations, plan, store

OBSERVATION = dict(minimum=32, quiet=10, timeout=60, step=0.2, max_gap=1.5)
REQUIRED = list(operations.UNITS)[:-1]
FILENAME = "continuation.json"


def matrix():
    order = {u: operations.order(u) for u in REQUIRED}
    total = 3 + sum(map(len, order.values()))
    require(total == 56 <= plan.LIMITS["launches"], "diagnostic maximum")
    return dict(
        version=2,
        prior=incident.EVIDENCE,
        inherited_starts=3,
        ceiling=total,
        excluded=["render-check"],
        series=order,
        policy=OBSERVATION,
        original=operations.signature(),
        scope="diagnostic analysis and validation only",
        requests=0,
    )


class Evidence(Store):
    observation = OBSERVATION
    prior_attempts = 3

    def __init__(self, original, *, begin=False):
        self.historical = original
        self.home, self.locks, self.owner = original.home, original.locks, original.owner
        self.binding, self.roots = original.binding, original.roots
        self.first = original.first
        self.prior_peak = max(r["data"]["used"] for r in original.journal("capacity").items)
        path = self.home / FILENAME
        # The initial failed leg stays immutable. Every use must still reproduce
        # exactly its *negative* result and the original clock.
        result = incident.retired(original)
        require(
            result == read(self.home / "records/incident.json")
            and result["evidence"] == incident.EVIDENCE
            and result["accepted"] is False,
            "prior incident drift",
        )
        receipts = Journal(self.home, "removal", self.owner)
        require(len(receipts.items) >= 5, "missing retirement capacity checks")
        common = dict(
            matrix=matrix(),
            started=self.first,
            prior=registration.heads(original),
            retirement=receipts.head,
            owner=self.owner,
            root=original.binding["root"],
        )
        if begin:
            require(
                not safe(path).exists() and not safe(self.home / "STOP").exists(),
                "duplicate or stopped extension",
            )
            store.validate_time(self.first)
            atomic(path, dict(**common, revision=registration.current()))
        self.enrollment = read(path)
        require(
            self.enrollment == dict(**common, revision=self.enrollment["revision"]),
            "changed matrix",
        )
        seed = domain.hashed(self.enrollment)
        self.journals = {
            n: Journal(self.home, "continued-" + n, seed, create=begin) for n in store.NAMES
        }
        if begin:
            self.journal("assignments").write("extended", digest=seed, prior=self.prior_attempts)
        require(
            self.journal("assignments").items[0]["data"]
            == dict(digest=seed, prior=self.prior_attempts),
            "unbound extension",
        )
        self.validate(idle=True)

    def running(self):
        self.validate()
        require(
            not safe(self.home / "STOP").exists()
            and not any(r["kind"] in ("halt", "closed") for r in self.journal("events").items),
            "closed or stopped diagnostics",
        )
        store.validate_time(self.first)

    def start(self):
        self.running()
        return self.first

    def admit_launch(self, unit, names, delay, prior):
        self.running()
        require(
            unit in REQUIRED
            and self.journal("events").items[-1]["kind"] == "begin"
            and self.journal("events").items[-1]["data"]["unit"] == unit
            and self.prior_attempts + len(prior) + len(names)
            <= self.enrollment["matrix"]["ceiling"],
            "not assigned or beyond cumulative limit",
        )
        require(unit in ("cycles", "witness"), "superseded diagnostics")
        spec = read(self.home / "validation.json")
        require(
            unit in ("cycles", "witness")
            and spec["series"][unit] == operations.revised(unit)
            and self.prior_attempts + len(prior) + len(names)
            <= spec["requirements"]["cumulative"]
            == 32,
            "outside revised release checks",
        )
        store.check_roster(unit, names, delay, prior, amended=True)
        store.validate_time(self.first, 120 * len(names))

    def inactive_domains(self):
        items = self.historical.journal("stability").items
        return [path for i in (0, 3) for path in domain.owner(items[i]["data"]["trials"][0]["app"])]
