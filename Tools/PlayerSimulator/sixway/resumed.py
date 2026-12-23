"""One documented funding change. No billing access, re-enrollment or repeated attempts.

The old seals, uncertain liabilities, local probes and their ratings stay closed.
Only new draws from the original registration are eligible. All states replay offline.
"""

from collections import Counter
from player_sim.storage import read, require, file_hash
from . import experiment as xp, static, unstarted, reconcile, sources
from .design import RATES
from .provider import Runner
from .space import MIB


def record(store):
    (job,) = xp.log(store, "funding-restored")
    return job


def admission(store, book, plan, a):
    require(
        not xp.log(store, "funding-restored")
        and xp.log(store, "graded")
        and xp.log(store, "extension-sealed")
        and xp.sealed(store, "question"),
        "no closed prior evidence or prior funding confirmation",
    )
    from . import priority

    priority.before_pair(store, 1)
    if xp.log(store, "local-checkpoint"):
        priority.verify(store, book)
    require([e["index"] for e in xp.log(store, "pair")] == [0], "wrong position in live schedule")
    require(
        all("live-" + p in book.account.blocks for p in xp.CLOUD), "protected live funds missing"
    )
    static.audit(store, book, "silent", plan, a)
    static.audit(store, book, "question", plan, a)
    require(
        not a["probes"] and not xp.log(store, "question-funding")[0]["groups"],
        "cloud questions already funded",
    )
    account = book.account
    failed = {}
    triggered = False
    for oid in account.inflight:
        row = read(store.home / "requests" / (oid + ".json"))
        require(
            oid.endswith("-generate")
            and row["raw"].get("fault") == "http"
            and row["raw"]["status"] == 429
            and row["provider"] in xp.CLOUD
            and row["provider"] not in failed,
            "unresolved non-quota failure",
        )
        triggered |= row["raw"].get("category") == "quota"
        failed[row["provider"]] = oid
    require(triggered and set(failed) == set(xp.CLOUD), "wrong access history")
    pending = []
    first = {}
    blocks = Counter()
    for d in static.select("silent", plan, a, False):
        p = d.provider
        if p not in xp.CLOUD:
            continue
        oid = d.key + "-generate"
        if oid in account.final or oid in account.inflight:
            continue
        require(d.key + "-count" not in account.inflight, "uncertain count")
        pending.append(d.key)
        first.setdefault(p, d.key)
        credit = a["limits"][p] * RATES[p]["write"] if d.key + "-count" in account.final else 0
        blocks["restored-" + p] += a["unit"][p] - credit
    require(
        set(first) == set(xp.CLOUD) and sum(blocks.values()) <= account.summary()["remaining"],
        "cannot fund both unstarted groups",
    )
    return dict(
        prior=failed,
        cut=len(book.journal.items),
        order=pending,
        blocks=dict(blocks),
        check=first,
        authority="operator confirmed added funds",
    )


def prior_verified(store, book, plan, a):
    job = record(store)
    past = unstarted.snapshot(book, job["cut"])
    old = unstarted.verify(store, past, plan, a)
    (questions,) = xp.log(store, "question-sealed")
    require(
        static.stage_results(store, past, "question", plan, a, False) == questions,
        "prior questions changed",
    )
    require(
        set(past.account.inflight) == set(job["prior"].values())
        and all(book.account.inflight[op] == v for op, v in past.account.inflight.items()),
        "lost original liability",
    )
    return old, questions


def verified_access(store, account, p, job):
    key = job["check"][p] + "-generate"
    result = account.final.get(key)
    if not result:
        return False
    require(
        result["block"] == "restored-" + p
        and result["paid"] > 0
        and result["result"] == file_hash(store.home / "requests" / (key + ".json")),
        "invalid evidence of new access",
    )
    return True


def audit(store, book, stage, plan, a, *, partial=False):
    if stage == "silent":
        prior_verified(store, book, plan, a)
    seals = xp.log(store, "restored-" + stage + "-sealed")
    if not seals:
        require(partial, "finish the additional block first")
        for d in static.select(stage, plan, a, True):
            if d.provider in xp.CLOUD:
                static.check_row(store, book.account, *sources.read_case(store.home, d.case), d)
        return dict(open=True)
    (seal,) = seals
    actual = static.stage_results(store, book, stage, plan, a, seal["surplus"])
    require(actual == seal, "changed additional evidence")
    return actual


def ensure_funds(book, blocks):
    for k, v in blocks.items():
        if k not in book.account.blocks and k not in book.account.closed:
            book.fund(k, v)
        else:
            matches = [
                e["data"]["amount"]
                for e in book.journal.items
                if e["kind"] == "fund" and e["data"]["block"] == k
            ]
            require(matches == [v], "changed block amount")


def collect(store, runner, a, d, block):
    result = static.decide(runner, *sources.read_case(store.home, d.case), d, block, a)
    print(
        "registered operation",
        d.provider,
        d.stage,
        result["operation"],
        result["error"] or "validated",
        result["raw"].get("status"),
        result["raw"].get("reason_code") or result["raw"].get("category"),
        flush=True,
    )
    return result


def restore(store, space, book, cloud, *, confirmed):
    require(confirmed and cloud is not None, "explicit operator confirmation required")
    store.validate(idle=True)
    a = xp.allocation(store)
    plan = xp.frozen(store, full=True)
    reconcile.liabilities(store, book)
    space.phase("renewed-access", builds=0, evidence=64 * MIB)
    require(not xp.log(store, "access-checked"), "access already tested")
    if not xp.log(store, "funding-restored"):
        ticket = admission(store, book, plan, a)
        store.journal("assignments").write("funding-restored", **ticket)
    job = record(store)
    ensure_funds(book, job["blocks"])
    names = {d.key: d for d in static.select("silent", plan, a, False)}
    xp.announce(
        book, "additional choices", counts=dict(Counter(names[k].provider for k in job["order"]))
    )
    runner = Runner(book, space, cloud=cloud)
    for key in job["order"]:
        d = names[key]
        if key != job["check"][d.provider]:
            continue
        # The first billing discrepancy or shared failure stops this manual check.
        unsettled = set(book.account.inflight) - set(job["prior"].values())
        if unsettled:
            break
        if not verified_access(store, book.account, d.provider, job):
            row = collect(store, runner, a, d, "restored-" + d.provider)
            if row["paid"] is None:
                break
    blocked = xp.deficit(store, book.account)
    store.journal("assignments").write("access-checked", blocked=sorted(blocked))
    xp.announce(book, "access checked", blocked=sorted(blocked))


def complete(store, space, book, stage, cloud):
    require(
        xp.log(store, "access-checked") and not xp.log(store, "restored-" + stage + "-sealed"),
        "missing eligibility or already finished",
    )
    store.validate(idle=True)
    plan = xp.frozen(store, full=True)
    a = xp.allocation(store)
    job = record(store)
    prior_verified(store, book, plan, a)
    reconcile.liabilities(store, book)
    blocked = xp.deficit(store, book.account)
    require(cloud is not None or set(xp.CLOUD) <= blocked, "cloud consent missing")
    space.phase("additional-" + stage, builds=0, evidence=128 * MIB)
    extra = False
    blocks = job["blocks"]
    if stage == "silent":
        names = {d.key: d for d in static.select(stage, plan, a, False)}
        order = [names[k] for k in job["order"]]
    else:
        audit(store, book, "silent", plan, a)
        if not xp.log(store, "additional-probes"):
            costs = {
                "probe-" + p: u * (7 if a["contrast"] else 4)
                for p, u in a["probe"].items()
                if p not in blocked
            }
            if sum(costs.values()) > book.account.summary()["remaining"]:
                costs = {}
            store.journal("assignments").write("additional-probes", funds=costs)
        (entry,) = xp.log(store, "additional-probes")
        blocks = entry["funds"]
        extra = bool(blocks)
        order = [d for d in static.select(stage, plan, a, extra) if d.provider in xp.CLOUD]
    ensure_funds(book, blocks)
    xp.announce(
        book, "additional block", stage_name=stage, planned=len(order), blocked=sorted(blocked)
    )
    runner = Runner(book, space, cloud=cloud)
    for d in order:
        if d.provider in blocked or d.key + "-generate" in book.account.final:
            continue
        name = ("restored-" if stage == "silent" else "probe-") + d.provider
        require(name in blocks and name in book.account.blocks, "unfunded draw")
        result = collect(store, runner, a, d, name)
        if result["error"]:
            blocked = xp.deficit(store, book.account)
    seal = static.stage_results(store, book, stage, plan, a, extra)
    for name in blocks:
        if name in book.account.blocks:
            book.close(name)
    store.journal("assignments").write("restored-" + stage + "-sealed", **seal)
    audit(store, book, stage, plan, a)
    xp.announce(book, "additional block closed", **seal)
    space.boundary("additional-" + stage + "-closed")
