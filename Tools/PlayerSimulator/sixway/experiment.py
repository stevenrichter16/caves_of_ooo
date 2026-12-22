"""Private pre-registration and capacity-based assignment. No access to player replies
when planning beyond counter values, provider eligibility and financial state.
"""

from dataclasses import asdict
from datetime import UTC, datetime

from player_sim import local, player
from player_sim.storage import atomic, file_hash, git, read, require, safe
from . import sources, launcher, build_evidence, service
from .budget import OUTPUT, plan_cloud
from .design import PLAN, RATES, PROVIDERS, static_order, life_draw, pairs, preflight
from .provider import replay_operation, Runner
from .space import MIB

CLOUD = ("T", "X")
HISTORY_ALLOWANCE = 256
PROBE_ALLOWANCE = 1024
LOCAL_BLOCKS = ["silent-Q", "probe-Q", "live-Q1", "live-Q2"]


def log(store, name):
    return [r["data"] for r in store.journal("assignments").items if r["kind"] == name]


def elapsed(store):
    start = datetime.fromisoformat(store.journal("assignments").items[0]["utc"])
    return (datetime.now(UTC) - start).total_seconds()


def require_time(store, margin=0):
    require(0 <= elapsed(store) < PLAN["limits"]["seconds"] - margin, "study time exhausted")


def announce(book, stage, **schedule):
    print(
        stage,
        schedule,
        "budget_nd",
        book.account.summary(),
        "open",
        book.account.blocks,
        flush=True,
    )


def calibration(p):
    # Two observed frame sizes, both wordings, exact first logical draws.
    return [
        d
        for d in static_order()
        if d.provider == p and d.stage == "silent" and d.case in ("s02", "s04") and d.rep == 1
    ]


def freeze(store, space, review):
    require(not store.journal("finance").items and not log(store, "frozen"), "already started")
    space.phase("freeze", builds=0, evidence=32 * MIB)
    approved = False
    if review in ("qualified", "rejected"):
        for k in ("isolation", "diagnostic"):
            require(build_evidence.check(store, k) == "verified before removal", "unretired build")
        diag = read(store.home / "diagnostic/outcome.json")
        approved = review == "qualified"
        require(
            not approved or (not diag["error"] and set(diag["seals"]) == set(PLAN["controlled"])),
            "ineligible contrast",
        )
    else:
        require(review == "unavailable" and not log(store, "closed"), "invalid exclusion")
    controlled = diag["seals"] if approved else {}
    plan = sources.registration(store, controlled, verify_origins=True)
    plan.update(
        schema=4,
        guide=PLAN["guide"],
        revision=git("rev-parse", "HEAD"),
        pinned=PLAN,
        rates=RATES,
        diagnostic_review=review,
        local=dict(
            version=local.VERSION,
            binary=service.BINARY,
            runtime="0.40.25",
            decode=local.settings(PLAN["local_seed"]),
        ),
        launcher=launcher.fingerprint(launcher.CFG),
        specs=dict(
            original=player.PROMPT,
            order=pairs(),
            calibration={p: [d.key for d in calibration(p)] for p in CLOUD},
            limits=[HISTORY_ALLOWANCE, PROBE_ALLOWANCE],
            protection="core, pairs, controlled, questions",
            stops=["cap", "stop", "invalid", "failure", "delivery", "settlement", "resources"],
            lives=[[asdict(life_draw(i, n)) for n in range(1, 81)] for i in range(8)],
        ),
    )
    dest = store.home / "registration.json"
    atomic(dest, plan)
    store.journal("assignments").write("frozen", sha=file_hash(dest))
    print(
        "registered",
        file_hash(dest),
        "cases",
        len(plan["sources"]),
        "static",
        sum(x["available"] for x in plan["draws"]),
    )
    return plan


def frozen(store, full=False):
    (row,) = log(store, "frozen")
    dest = store.home / "registration.json"
    require(row["sha"] == file_hash(dest), "unregistered changes")
    plan = read(dest)
    require(
        plan["protocol"] == preflight()
        and plan["pinned"] == PLAN
        and plan["rates"] == RATES
        and plan["launcher"] == launcher.fingerprint(launcher.CFG)
        and plan["score"] == file_hash(store.home / "scoring.json")
        and plan["specs"]["limits"] == [HISTORY_ALLOWANCE, PROBE_ALLOWANCE],
        "study changed",
    )
    if full:
        approved = plan["diagnostic_review"] == "qualified"
        controlled = read(store.home / "diagnostic/outcome.json")["seals"] if approved else {}
        actual = sources.registration(store, controlled, verify_origins=True)
        require(all(plan[k] == v for k, v in actual.items()), "static input changed")
        require(
            plan["specs"]["lives"]
            == [[asdict(life_draw(i, n)) for n in range(1, 81)] for i in range(8)],
            "assignments changed",
        )
    return plan


def deficit(store, account):
    """Preserve every outstanding reservation. Block affected requests on provider faults."""
    blocked = set()
    known = {d.key: d.provider for d in static_order()}
    known.update(
        {life_draw(i, n).key: life_draw(i, n).provider for i in range(8) for n in range(1, 81)}
    )
    for name in account.inflight:
        p = known[name.rsplit("-", 1)[0]]
        if log(store, "funding-restored"):
            from . import resumed

            job = resumed.record(store)
            if (
                name == job["prior"].get(p)
                and set(job["prior"].values()) <= account.inflight.keys()
            ):
                if not resumed.verified_access(store, account, p, job):
                    blocked.add(p)
                continue
        if p in CLOUD:
            from .unstarted import released

            if released(store, account, name):
                # Only the access gate changes. Keep the full original liability.
                continue
        blocked.add(p)
        path = store.home / "requests" / (name + ".json")
        if p in CLOUD and safe(path).exists():
            r = read(path)
            if r["error"] == "accounting" or r["raw"].get("status") in (401, 429):
                blocked.update(CLOUD)
    return blocked


def draw_cost(p, bound):
    r = RATES[p]
    require(0 < bound <= 272000, "outside short price range")
    return bound * (r["write"] + r["input"]) + OUTPUT * r["output"]


def choose(counts, available, contrast):
    limits = {p: max(v) + HISTORY_ALLOWANCE for p, v in counts.items()}
    require(all(len(v) == 4 and min(v) > 0 for v in counts.values()), "incomplete calibration")
    unit = {p: draw_cost(p, n) for p, n in limits.items()}
    probe = {p: draw_cost(p, n + PROBE_ALLOWANCE) for p, n in limits.items()}
    credit = {p: len(counts[p]) * n * RATES[p]["write"] for p, n in limits.items()}
    plan = plan_cloud(unit, available, contrast=contrast, precounted=credit, probe_unit=probe)
    plan.update(counts=counts, limits=limits, unit=unit, probe=probe, available=available)
    for k in LOCAL_BLOCKS:
        plan["blocks"][k] = 0
    return plan


def verified_counts(store, book, p):
    values = []
    for d in calibration(p):
        key = d.key + "-count"
        if key not in book.account.final:
            return None
        pkt, profile = sources.read_case(store.home, d.case)
        row = replay_operation(store.home, book.account, pkt, profile, d, "count")
        values.append(row["raw"]["input_tokens"])
    return values


def allocate(store, space, book, cloud):
    plan = frozen(store, full=True)
    require(not log(store, "allocated"), "already assigned")
    if not log(store, "calibrating"):
        require(not book.journal.items, "unaccounted prior charges")
        store.journal("assignments").write("calibrating", cloud=cloud is not None)
    require(log(store, "calibrating") == [dict(cloud=cloud is not None)], "changed admission")
    space.phase("precounts", builds=0, evidence=32 * MIB)
    runner = Runner(book, space, cloud=cloud)
    counts = {}
    for p in CLOUD:
        if cloud is None:
            break
        for number, d in enumerate(calibration(p)):
            require_time(store, 120)
            block = f"cal-{p}-{number}"
            if block in book.account.closed:
                continue
            if p in deficit(store, book.account):
                if block in book.account.blocks:
                    book.close(block)
                break
            n = RATES[p]["max_input"]
            amount = n * RATES[p]["long_write"]
            if block not in book.account.blocks:
                if amount > book.account.summary()["remaining"]:
                    break
                book.fund(block, amount)
            announce(book, "calibration", job=block, count_cap=n, provider=PROVIDERS[p])
            if d.key + "-count" not in book.account.final:
                pkt, profile = sources.read_case(store.home, d.case)
                row = runner.dispatch(pkt, profile, d, "count", block, n, first_count=True)
                print(
                    "count",
                    p,
                    row["raw"].get("input_tokens"),
                    row["error"],
                    row["raw"].get("status"),
                    flush=True,
                )
            book.close(block)
            announce(book, "closed", job=block)
        result = verified_counts(store, book, p)
        if result:
            counts[p] = result
    for p in deficit(store, book.account):
        counts.pop(p, None)
    require(not book.account.blocks, "unresolved blocks before funding")
    allocation = choose(
        counts, book.account.summary()["remaining"], plan["diagnostic_review"] == "qualified"
    )
    store.journal("assignments").write("allocated", **allocation)
    fund_blocks(store, book)
    announce(book, "funded", schedule=allocation)
    space.boundary("funded")
    return allocation


def allocation(store):
    (a,) = log(store, "allocated")
    require(
        a == choose(a["counts"], a["available"], frozen(store)["diagnostic_review"] == "qualified"),
        "funding plan mismatch",
    )
    return a


def fund_blocks(store, book):
    a = allocation(store)
    # Protect both later arms before any new generations.
    funded = {
        r["data"]["block"]: r["data"]["amount"] for r in book.journal.items if r["kind"] == "fund"
    }
    for name, amount in sorted(a["blocks"].items(), key=lambda t: t[0] != "live-X"):
        if name not in funded:
            book.fund(name, amount)
        else:
            require(funded[name] == amount, "altered reserve")


def sealed(store, stage):
    return bool(log(store, stage + "-sealed"))
