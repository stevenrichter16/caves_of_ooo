"""Run only pre-registered rows and seal all silent opportunities before any questions."""

from contextlib import nullcontext

from player_sim.storage import canonical, digest, file_hash, require, safe, read
from . import experiment as xp
from . import sources, service
from .design import PLAN, static_order
from .provider import Runner, replay_operation
from .space import MIB


def select(stage, plan, a, extra):
    require(stage in ("silent", "question"), "unknown block")
    for d in static_order():
        p = d.provider
        if stage != d.stage or d.case not in plan["sources"]:
            continue
        if p == "Q":
            yield d
            continue
        if p not in a["limits"] or not a["reps"]:
            continue
        if stage == "silent":
            if d.rep > a["reps"]:
                continue
        elif not a["probes"] and not extra:
            continue
        if d.case in PLAN["controlled"] and not a["contrast"]:
            continue
        yield d


def surplus(store, book, a):
    if not xp.log(store, "question-funding"):
        require(xp.sealed(store, "silent"), "silent block still open")
        groups = {
            f"probe-{p}": u * (7 if a["contrast"] else 4)
            for p, u in a["probe"].items()
            if p not in xp.deficit(store, book.account)
        }
        if (
            a["probes"]
            or not a["reps"]
            or sum(groups.values()) > book.account.summary()["remaining"]
        ):
            groups = {}
        store.journal("assignments").write("question-funding", groups=groups)
    (record,) = xp.log(store, "question-funding")
    for name, n in record["groups"].items():
        if name not in book.account.blocks and name not in book.account.closed:
            book.fund(name, n)
    return bool(record["groups"])


def operation(runner, public, profile, d, op, block, limit, *, timeout=90):
    """Skip verified receipts, never redeliver an intent or rely on payload equality."""
    key = d.key + "-" + op
    account = runner.ledger.account
    if key in account.final:
        return replay_operation(runner.home, account, public, profile, d, op)
    require(key not in account.inflight, "uncertain prior dispatch")
    xp.require_time(runner.ledger.store, timeout + 30)
    return runner.dispatch(public, profile, d, op, block, limit, timeout=timeout)


def decide(runner, public, profile, d, block, a, *, timeout=90):
    p = d.provider
    n = 0
    if p != "Q":
        limit = a["limits"][p] + (xp.PROBE_ALLOWANCE if d.stage == "question" else 0)
        counted = operation(runner, public, profile, d, "count", block, limit, timeout=timeout)
        if counted["error"]:
            return counted
        n = counted["raw"]["input_tokens"]
        require(n <= limit, "outside calibrated range")
    return operation(runner, public, profile, d, "generate", block, n, timeout=timeout)


def check_row(store, account, public, profile, d):
    """Return only verified operation references. Never replay a recorded command."""
    out = {}
    for op in ["generate"] if d.provider == "Q" else ["count", "generate"]:
        key = d.key + "-" + op
        if key not in account.final and key not in account.inflight:
            continue
        path = safe(store.home / "requests" / (key + ".json"))
        if not path.exists():
            require(key in account.inflight, "missing receipt")
            out[op] = "uncertain"
            continue
        row = replay_operation(store.home, account, public, profile, d, op)
        if row["paid"] is None:
            require(
                dict(op=key, sha=file_hash(path)) in xp.log(store, "uncertain"),
                "uncertain reply changed",
            )
        if op == "generate" and d.provider != "Q":
            require(
                "count" in out
                and d.key + "-count" in account.final
                and row["limit"]
                == read(store.home / "requests" / (d.key + "-count.json"))["raw"]["input_tokens"],
                "count mismatch",
            )
        out[op] = file_hash(path)
    return out


def stage_results(store, book, stage, plan, a, extra):
    intended = {d.key for d in select(stage, plan, a, extra)}
    calibration = {d.key for p in xp.CLOUD for d in xp.calibration(p)}
    blocked = xp.deficit(store, book.account)
    data = {}
    for sample, d in zip(plan["draws"], static_order(), strict=True):
        if stage != d.stage:
            continue
        ops = {}
        if sample["available"]:
            public, profile = sources.read_case(store.home, d.case)
            ops = check_row(store, book.account, public, profile, d)
            for op in ops:
                key = d.key + "-" + op
                entry = book.account.final.get(key) or book.account.inflight[key]
                require(entry["wire"] == sample["operations"][op], "unregistered input")
        if d.key in intended:
            require("generate" in ops or d.provider in blocked, "missing eligible choice")
        elif ops:
            require(d.key in calibration and set(ops) == {"count"}, "excluded generation")
        data[d.key] = dict(assigned=d.key in intended, receipts=ops)
    return dict(
        count=sum("generate" in x["receipts"] for x in data.values()),
        assigned=len(intended),
        sha=digest(canonical(data)),
        surplus=extra,
    )


def audit(store, book, stage, plan, a):
    if xp.log(store, "funding-restored"):
        from . import resumed

        return resumed.audit(store, book, stage, plan, a)
    if stage == "silent" and xp.log(store, "independent"):
        from .unstarted import verify

        return verify(store, book, plan, a)
    (seal,) = xp.log(store, stage + "-sealed")
    expected = stage_results(store, book, stage, plan, a, seal["surplus"])
    require(seal == expected, "changed static block")
    return expected


def run(store, space, book, stage, cloud, allow_local):
    require(not xp.sealed(store, stage), "closed block")
    xp.fund_blocks(store, book)
    plan = xp.frozen(store, full=True)
    a = xp.allocation(store)
    extra = False
    if stage == "question":
        audit(store, book, "silent", plan, a)
        extra = surplus(store, book, a)
    order = list(select(stage, plan, a, extra))
    space.phase(stage, builds=0, evidence=128 * MIB)
    blocked = xp.deficit(store, book.account)
    require(allow_local, "missing local opt-in")
    needed = {d.provider for d in order if d.provider != "Q"} - blocked
    require(not needed or cloud is not None, "missing cloud opt-in")
    xp.announce(book, stage, planned=len(order), cloud=sorted(needed), blocked=sorted(blocked))
    prefix = "silent-" if stage == "silent" else "probe-"
    pending = any(
        d.provider == "Q" and d.key + "-generate" not in book.account.final for d in order
    )
    ctx = service.server(store, space) if pending and "Q" not in blocked else nullcontext(None)
    with ctx as send:
        runner = Runner(book, space, cloud=cloud, local_send=send)
        for i, d in enumerate(order, 1):
            if d.provider in blocked:
                continue
            public, profile = sources.read_case(store.home, d.case)
            result = decide(runner, public, profile, d, prefix + d.provider, a)
            if result["error"]:
                print(
                    "rejected",
                    i,
                    d.provider,
                    result["error"],
                    result["raw"].get("status"),
                    flush=True,
                )
                blocked = xp.deficit(store, book.account)
            if i % 12 == 0:
                xp.announce(book, stage, index=i)
    seal = stage_results(store, book, stage, plan, a, extra)
    for name in sorted(book.account.blocks):
        if name.startswith(prefix):
            book.close(name)
    store.journal("assignments").write(stage + "-sealed", **seal)
    space.boundary(stage + "-closed")
    xp.announce(book, stage + "-sealed", **seal)
