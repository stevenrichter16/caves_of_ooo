"""Offline cross-checks independent of the dispatcher. No delivery or uploads."""

from collections import Counter, defaultdict
from statistics import median
from player_sim.storage import file_hash, read, require, safe
from .budget import LIMIT, OUTPUT, COUNT_SOURCE
from .design import PLAN, RATES, life_draw, static_order
from . import experiment as xp


def draws():
    rows = static_order() + [life_draw(i, n) for i in range(8) for n in range(1, 81)]
    return {d.key: d for d in rows}


def expected_maximum(draw, block, op, plan, row):
    p = draw.provider
    require(
        op in ("count", "generate") and (op == "generate" or p in xp.CLOUD), "unknown operation"
    )
    if block.startswith("cal-"):
        require(
            op == "count"
            and draw in xp.calibration(p)
            and block == f"cal-{p}-{xp.calibration(p).index(draw)}",
            "invalid calibration",
        )
        if row:
            require(row["limit"] == RATES[p]["max_input"], "wrong calibration ceiling")
        return RATES[p]["max_input"] * RATES[p]["long_write"]
    prefix = {"silent": "silent-", "question": "probe-", "live": "live-"}[draw.stage]
    expect = prefix + p + (str(draw.rep) if draw.stage == "live" and p == "Q" else "")
    continuation = (
        draw.stage == "silent" and p in xp.CLOUD and block in ("unstarted-" + p, "restored-" + p)
    )
    require((block == expect or continuation) and plan, "unregistered block")
    if p == "Q":
        return 0
    bound = plan["limits"][p] + (xp.PROBE_ALLOWANCE if draw.stage == "question" else 0)
    if op == "count":
        if row:
            require(row["limit"] == bound, "count bound changed")
        return bound * RATES[p]["write"]
    if not row:
        return None
    require(0 < row["limit"] <= bound, "unfunded input")
    return row["limit"] * RATES[p]["input"] + OUTPUT * RATES[p]["output"]


def liabilities(store, book):
    """Rebuild every transfer, including any total held when no output is available."""
    schedule = draws()
    account = book.account
    plan = xp.allocation(store) if xp.log(store, "allocated") else None
    flights = account.final | account.inflight
    path = safe(store.home / "requests")
    require(
        {p.name for p in path.iterdir()} <= {op + ".json" for op in flights},
        "unmatched request file",
    )
    counts = Counter()
    per = defaultdict(Counter)
    timing = defaultdict(list)
    for oid, entry in flights.items():
        drawkey, op = oid.rsplit("-", 1)
        require(drawkey in schedule, "unregistered draw")
        d = schedule[drawkey]
        p = d.provider
        if entry["block"].startswith("unstarted-"):
            (job,) = xp.log(store, "independent")
            require(drawkey in job["order"] and oid != job["fault"], "wrong continuation ID")
        if entry["block"].startswith("restored-"):
            (job,) = xp.log(store, "funding-restored")
            require(
                drawkey in job["order"] and oid not in job["prior"].values(),
                "invalid additional operation",
            )
        f = safe(path / (oid + ".json"))
        row = read(f) if f.exists() else None
        maximum = expected_maximum(d, entry["block"], op, plan, row)
        if row:
            require(
                row["wire"] == entry["wire"]
                and row["provider"] == p
                and row["draw"] == d.key
                and row["operation"] == op,
                "wrong operation receipt",
            )
        if op == "generate" and p in xp.CLOUD:
            cnt = account.final[d.key + "-count"]
            tokens = read(path / (d.key + "-count.json"))["raw"]["input_tokens"]
            maximum = tokens * RATES[p]["input"] + OUTPUT * RATES[p]["output"]
            require(
                cnt["hold"] == tokens * RATES[p]["write"] and (not row or row["limit"] == tokens),
                "changed generation funding",
            )
        require(maximum == entry["maximum"], "wrong intent maximum")
        counts[op] += 1
        bucket = per[p + "-" + d.stage]
        bucket[op] += 1
        if oid in account.inflight:
            bucket["unresolved"] += maximum
            if row:
                require(
                    dict(op=oid, sha=file_hash(f)) in xp.log(store, "uncertain"),
                    "uncertain receipt changed",
                )
            continue
        require(
            row
            and entry["result"] == file_hash(f)
            and row["paid"] == entry["paid"]
            and row["hold"] == entry["hold"],
            "receipt altered",
        )
        bucket["confirmed"] += entry["paid"]
        bucket["unused_count_reserve" if oid in account.free_counts else "held"] += entry["hold"]
        timing[p + "-" + d.stage + "-" + op].append(row["elapsed"])
        if op == "generate":
            bucket["invalid" if row["error"] else "valid"] += 1
            if p in xp.CLOUD:
                u = row["raw"]["usage"]
                require(
                    entry["paid"]
                    == RATES[p]["input"] * u["input_tokens"]
                    + RATES[p]["output"] * u["output_tokens"],
                    "rate mismatch",
                )
                bucket["input"] += u["input_tokens"]
                bucket["output"] += u["output_tokens"]
                bucket["reasoning"] += u.get("output_tokens_details", {}).get("reasoning_tokens", 0)
            elif not row["error"]:
                bucket["input"] += row["raw"]["prompt_eval_count"]
                bucket["output"] += row["raw"]["eval_count"]
        elif p in xp.CLOUD:
            require(
                entry["paid"] == 0
                and entry["hold"] == row["raw"]["input_tokens"] * RATES[p]["write"],
                "count liability changed",
            )
    account_summary = account.summary()
    require(
        counts["count"] <= PLAN["limits"]["counts"]
        and counts["generate"] <= PLAN["limits"]["calls"]
        and account.peak <= LIMIT,
        "operations above limits",
    )
    for name, tag in (("confirmed", "confirmed"), ("held", "held"), ("uncertain", "unresolved")):
        require(account_summary[name] == sum(v[tag] for v in per.values()), "cross-foot mismatch")
    return dict(
        counts=dict(counts),
        budget=account_summary,
        by_block=dict(per),
        latency_seconds={k: distribution(v) for k, v in timing.items()},
    )


def verify_free_counts(store, book):
    """Only unneeded count reserves in *closed* blocks. Every call stays in the ledger."""
    liabilities(store, book)
    grouped = defaultdict(list)
    for op, entry in book.account.final.items():
        if (
            op.endswith("-count")
            and op not in book.account.free_counts
            and entry["block"] in book.account.closed
        ):
            grouped[entry["block"]].append(op)
    for name, ops in grouped.items():
        amount = sum(book.account.final[k]["hold"] for k in ops)
        book.event(
            "count_fee_verified", block=name, operations=ops, unused=amount, source=COUNT_SOURCE
        )
    return liabilities(store, book)["budget"]


def distribution(values):
    v = sorted(values)
    if not v:
        return None
    return dict(
        n=len(v),
        minimum=round(v[0], 4),
        median=round(median(v), 4),
        p90=round(v[(9 * len(v) - 1) // 10], 4),
        maximum=round(v[-1], 4),
        total=round(sum(v), 4),
    )


def capacity_windows(records):
    """Summarize the actual samples between boundaries, keeping each volume separate."""
    if not records:
        return []
    start = records[0]["data"]["free"]
    windows = []
    first = 0
    peak = 0
    low = {}
    for index, row in enumerate(records):
        kind, data = row["kind"], row["data"]
        require(
            set(start) == set(data["free"]) and sum(data["by_category"].values()) == data["used"],
            "changed capacity accounting",
        )
        peak = max(peak, data["used"])
        for dev, value in data["free"].items():
            low[dev] = min(low.get(dev, value), value)
        if (
            kind.endswith("-closed")
            or kind in ("after-retirement", "operator-checkpoint", "funded", "review-published")
            or index == len(records) - 1
        ):
            windows.append(
                dict(
                    through=kind,
                    first=first,
                    last=index,
                    peak=peak,
                    min_free=low,
                    free_before=start,
                    free_end=data["free"],
                    change={dev: value - start[dev] for dev, value in data["free"].items()},
                    retained=data["by_category"],
                    total=data["used"],
                )
            )
            start = data["free"]
            first, peak, low = index + 1, 0, {}
    return windows


def storage(store, space):
    """Return logical retirement sizes separately from measured change on a shared disk."""
    phases = []
    records = space.log.items
    rate_limit = PLAN["limits"]
    floor = rate_limit["free_gib"] << 30
    cap = rate_limit["peak_gib"] << 30
    maximum = 0
    minimum = None
    for r in records:
        v = r["data"]
        forecast = v["used"] + v["additional"] + v["margin"]
        headroom = min(v["free"].values()) - v["additional"] - v["margin"] - floor
        maximum = max(forecast, maximum)
        minimum = min(minimum, headroom) if minimum is not None else headroom
    events = store.journal("cleanup").items
    retired = [r["data"]["unit"] for r in events if r["kind"] == "retired"]
    before = [r["data"] for r in records if r["kind"] == "before-retirement"]
    after = [r["data"] for r in records if r["kind"] == "after-retirement"]
    registered = [r["data"] for r in events if r["kind"] == "register"]
    for i, r in enumerate(registered):
        key = r["unit"]
        removed = [e["data"] for e in events if e["kind"] == "removed" and e["data"]["unit"] == key]
        info = dict(
            unit=key,
            retired=key in retired,
            items=len(removed),
            logical=sum(it["size"] for it in removed),
        )
        if key in retired and i < len(after):
            a, b = before[i], after[i]
            info.update(
                pre=a["used"],
                retained=b["used"],
                measured=b["used"] - a["used"],
                by_category=b["by_category"],
                free_delta={d: b["free"][d] - f for d, f in a["free"].items()},
            )
        phases.append(info)
    totals, free = space.sample()
    return dict(
        peak=space.peak,
        minimum=space.minimum,
        capacity_samples=len(records),
        windows=capacity_windows(records),
        largest_projection=maximum,
        within_peak=maximum <= cap,
        min_headroom=minimum,
        phases=phases,
        retained=totals,
        used=sum(totals.values()),
        free=free,
        free_since_start={d: free[d] - v for d, v in records[0]["data"]["free"].items()},
    )
