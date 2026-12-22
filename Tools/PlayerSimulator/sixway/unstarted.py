"""Independent eligibility after an unclassified, potentially model-specific 429.

A distinct, unused provider's first registered draw may be observed once after a
quiet interval. This is a manually selected operation, never an automatic retry.
The first seal, the failed operation, and its full exposure are permanent.
"""

from datetime import UTC, datetime
from types import SimpleNamespace

from player_sim.storage import require, read
from . import experiment as xp, static, sources, reconcile
from .budget import Account
from .design import RATES
from .provider import Runner
from .space import MIB

COOLDOWN = 600


def snapshot(book, cut):
    account = Account()
    require(0 < cut <= len(book.journal.items), "missing finance cutoff")
    for row in book.journal.items[:cut]:
        account.apply(row["kind"], row["data"])
    return SimpleNamespace(account=account, journal=SimpleNamespace(items=book.journal.items[:cut]))


def proposal(store, book, plan, a):
    require(
        xp.sealed(store, "silent")
        and not xp.log(store, "question-funding")
        and not xp.log(store, "pair")
        and not xp.log(store, "independent"),
        "late or repeated eligibility check",
    )
    require(len(book.account.inflight) == 1, "more than one affected request")
    (lost,) = book.account.inflight
    order = [d for d in static.select("silent", plan, a, False) if d.provider in xp.CLOUD]
    affected = order[0].provider
    require(
        lost == order[0].key + "-generate"
        and not any(
            key.endswith("-generate") and entry["block"] != "silent-Q"
            for key, entry in book.account.final.items()
        ),
        "prior cloud generation or incorrect failure",
    )
    failure = read(store.home / "requests" / (lost + ".json"))
    require(
        failure["raw"] == dict(fault="http", status=429) and failure["paid"] is None,
        "only a single unclassified throttle can affect the other untested provider",
    )
    require(
        all(("live-" + p) in book.account.blocks for p in xp.CLOUD), "protected pairs unavailable"
    )
    (received,) = [
        e
        for e in store.journal("assignments").items
        if e["kind"] == "uncertain" and e["data"]["op"] == lost
    ]
    require(
        (datetime.now(UTC) - datetime.fromisoformat(received["utc"])).total_seconds() >= COOLDOWN,
        "wait for quiet window",
    )
    remaining = order[1:]
    first = next(d for d in remaining if d.provider != affected)
    sequence = [first] + [d for d in remaining if d != first]
    # Use only draws with verified absence of any prior generation intent.
    funds = {}
    for d in sequence:
        require(
            d.key + "-generate" not in book.account.final
            and d.key + "-generate" not in book.account.inflight,
            "previously dispatched generation",
        )
        p = d.provider
        name = "unstarted-" + p
        credit = a["limits"][p] * RATES[p]["write"] if d.key + "-count" in book.account.final else 0
        funds[name] = funds.get(name, 0) + a["unit"][p] - credit
    require(
        sum(funds.values()) <= book.account.summary()["remaining"], "would displace live funding"
    )
    return dict(
        cut=len(book.journal.items),
        fault=lost,
        first=first.key + "-generate",
        order=[d.key for d in sequence],
        funds=funds,
    )


def released(store, account, name):
    checks = xp.log(store, "independent")
    if not checks or name != checks[0]["fault"]:
        return False
    (trial,) = checks
    ok = account.final.get(trial["first"])
    if not ok:
        return False
    require(
        ok["paid"] > 0 and ok["block"].startswith("unstarted-"), "missing paid eligibility evidence"
    )
    row = read(store.home / "requests" / (trial["first"] + ".json"))
    return row["error"] is None


def verify(store, book, plan, a):
    (job,) = xp.log(store, "independent")
    (old,) = xp.log(store, "silent-sealed")
    initial = static.stage_results(store, snapshot(book, job["cut"]), "silent", plan, a, False)
    require(initial == old, "original silent trial changed")
    (seal,) = xp.log(store, "extension-sealed")
    updated = static.stage_results(store, book, "silent", plan, a, False)
    require(seal == updated, "unstarted trial receipts changed")
    return updated


def execute(store, space, book, cloud, *, first_only):
    require(cloud is not None and not xp.log(store, "extension-sealed"), "exposure already closed")
    a = xp.allocation(store)
    plan = xp.frozen(store, full=True)
    space.phase("unstarted", builds=0, evidence=64 * MIB)
    reconcile.liabilities(store, book)
    if not xp.log(store, "independent"):
        require(first_only, "explicit independent provider check first")
        static.audit(store, book, "silent", plan, a)
        job = proposal(store, book, plan, a)
        store.journal("assignments").write("independent", **job)
    (job,) = xp.log(store, "independent")
    require(
        not xp.log(store, "question-funding") and not xp.log(store, "pair"), "not a silent block"
    )
    for block, n in job["funds"].items():
        if block not in book.account.blocks and block not in book.account.closed:
            book.fund(block, n)
    xp.announce(book, "eligible unstarted", candidates=len(job["order"]), only_one=first_only)
    lookup = {d.key: d for d in static.select("silent", plan, a, False)}
    trial = lookup[job["order"][0]]
    runner = Runner(book, space, cloud=cloud)
    if first_only:
        require(
            set(book.account.inflight) == {job["fault"]} and job["first"] not in book.account.final,
            "provider already attempted",
        )
        result = static.decide(
            runner,
            *sources.read_case(store.home, trial.case),
            trial,
            "unstarted-" + trial.provider,
            a,
        )
        print(
            "independent response",
            result["provider"],
            result["error"],
            result["raw"].get("status"),
            result["raw"].get("category"),
            flush=True,
        )
        if released(store, book.account, job["fault"]):
            xp.announce(book, "independent provider verified")
            return
    elif released(store, book.account, job["fault"]):
        for k in job["order"][1:]:
            d = lookup[k]
            if d.provider in xp.deficit(store, book.account):
                continue
            result = static.decide(
                runner, *sources.read_case(store.home, d.case), d, "unstarted-" + d.provider, a
            )
            if result["error"]:
                print(
                    "unstarted error",
                    result["provider"],
                    result["error"],
                    result["raw"].get("status"),
                    result["raw"].get("category"),
                    flush=True,
                )
    else:
        require(
            len(book.account.inflight) > 1 or job["first"] in book.account.final,
            "no independent receipt",
        )
    seal = static.stage_results(store, book, "silent", plan, a, False)
    for block in job["funds"]:
        if block in book.account.blocks:
            book.close(block)
    store.journal("assignments").write("extension-sealed", **seal)
    verify(store, book, plan, a)
    space.boundary("unstarted-closed")
    xp.announce(book, "unstarted-closed", **seal)
