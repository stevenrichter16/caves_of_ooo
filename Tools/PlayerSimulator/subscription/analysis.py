"""Read-only study audit and matched Astra comparisons, with sealed visible observations first."""

from collections import Counter, defaultdict

from player_sim.storage import canonical, checked_id, read, require, safe
from sixway import analysis as original
from sixway import review as previous
from sixway import static_review
from sixway.experiment import log
from sixway.reconcile import distribution, storage

from . import archive, fixed_review, lives, plan, recount, stages, study
from .runtime import exhibit, play, review
from .runtime.budget import Ledger, operation


def roster(store):
    require(
        log(store, "pair_closed") == [{"index": 2}] and len(lives.prefix(store)) == 3,
        "wait for both closures",
    )
    names = sorted(d["name"] for d in log(store, "life"))
    require(len(set(names)) == len(names) == 2, "incomplete roster")
    return {f"r{i:02}": safe(store.home / checked_id(name)) for i, name in enumerate(names, 1)}


# The v4 study has eight lives. Bind the two-life projection only in the private namespace.
require(review is not previous and review.play is play, "review imports escaped")
review.roster = roster


def visible(store):
    return review.public_index(store)


def observe(store, space, code, notes):
    require(code in roster(store), "unknown life")
    return review.observe(store, space, code, notes)


def join(store, space):
    book = Ledger(store)
    review.reviewed(store)
    count = review.join(store, space, book)
    size = exhibit.publish(store, space)
    return dict(joined=count, review_bytes=size)


def measured(store):
    """Reconstruct the join from source receipts. Never use a previously exported table alone."""
    require(review.verify(store) == 2, "missing reviews")
    seals = review.reviewed(store)
    book = Ledger(store)
    data = {}
    for code, run in roster(store).items():
        row = review.measure(store, book, code, run, seals[code])
        require(
            canonical(row) == canonical(read(store.home / "records" / (code + ".json"))),
            "timing or outcome changed",
        )
        data[row["arm"]] = row
    require(set(data) == set(plan.LIVES), "missing measured life")
    exhibit.verify(store)
    return data


def reference_lives(old):
    previous.verify(old)
    historical = {}
    for code in previous.roster(old):
        row = read(old.home / "records" / (code + ".json"))
        if row["arm"] in plan.LIVES:
            require(row["arm"] not in historical, "duplicate reference")
            historical[row["arm"]] = row
    require(set(historical) == set(plan.LIVES), "unmatched reference")
    return historical


def window(data, cap):
    sample = {arm: original.life_window(row["detail"], cap) for arm, row in data.items()}
    pool = [step for row in data.values() for step in row["detail"][:cap]]
    return dict(
        lives=sample,
        latency=original.latency(pool),
        endings={arm: r["stop"] for arm, r in data.items()},
    )


def reference(store, old):
    """Independent, sealed API reference, including the prefix selected before fresh play."""
    frozen = stages.baseline(store, old)
    historical = reference_lives(old)
    cells = static_review.cells(old, frozen)
    rules = read(old.home / "scoring.json")
    cap = Ledger(store).life_cap
    return dict(
        common_cap=cap,
        fixed={a: original.arm_summary(cells, rules, a) for a in plan.LIVES},
        prefix=window(historical, cap),
        full=window(historical, 80),
    )


def compare_lives(store, old):
    current = measured(store)
    historical = reference_lives(old)
    cap = min(record["cap"] for record in (*current.values(), *historical.values()))
    require(set(current) == set(historical), "unmatched reference")
    result = dict(common_cap=cap, api=window(historical, cap), plan=window(current, cap))
    result["recount"] = {
        "api": recount.pair(old, historical, result["api"]),
        "plan": recount.pair(store, current, result["plan"]),
    }
    return result


def resources(store):
    capacity = study.Capacity(store)
    amounts, free = capacity.sample()
    current = sum(amounts.values())
    peak = max(capacity.peak, current)
    minimum = min([*free.values(), *capacity.minimum.values()])
    cleanup = store.journal("cleanup").items
    removed = [r["data"] for r in cleanup if r["kind"] == "removed"]
    accounting = {}
    if capacity.log.items:
        checked = storage(store, capacity)
        require(
            checked["within_peak"]
            and checked["min_headroom"] >= 0
            and checked["used"] == current
            and sum(p["items"] for p in checked["phases"]) == len(removed),
            "capacity or disposal discrepancy",
        )
        accounting = dict(
            samples=checked["capacity_samples"],
            largest_projection=checked["largest_projection"],
            minimum_reserved_headroom=checked["min_headroom"],
            retirement=[
                {
                    k: p.get(k)
                    for k in ("unit", "retired", "items", "logical", "pre", "retained", "measured")
                }
                for p in checked["phases"]
            ],
        )
    return dict(
        **accounting,
        current=current,
        peak_sampled=peak,
        by_category=amounts,
        minimum_free=minimum,
        retired=[r["data"]["unit"] for r in cleanup if r["kind"] == "retired"],
        reclaimed_manifest_bytes=sum(r["size"] for r in removed),
        items=len(removed),
        quarantine=len(list(safe(store.home / "quarantine").iterdir())),
    )


def transport_evidence(book):
    """Compare settings without revealing responses, assignment labels or gameplay."""
    groups = defaultdict(list)
    for draw in book.attempts:
        if operation(draw) in book.final:
            groups["pilot" if draw in plan.PILOTS else draw.stage].append(read(book.path(draw)))
    result = {}
    for block, rows in groups.items():
        valid = [r for r in rows if not r["error"]]
        replies = [r["result"] for r in valid]
        echoes = sorted({field for reply in replies for field in reply["echo"]})
        measured = [(reply.get("usage") or {}).get("cached_tokens") for reply in replies]
        result[block] = dict(
            receipts=len(rows),
            valid=len(valid),
            model=dict(Counter(reply["model"] for reply in replies)),
            echo={
                field: dict(Counter(reply["echo"].get(field, "unknown") for reply in replies))
                for field in echoes
            },
            mime=dict(Counter(reply.get("http", {}).get("mime", "unknown") for reply in replies)),
            cache_mode=dict(Counter(reply.get("cache_mode", "unknown") for reply in replies)),
            cached_inputs=dict(
                unknown=measured.count(None),
                zero=measured.count(0),
                positive=sum(1 for n in measured if n is not None and n > 0),
            ),
            generation_s=distribution([row["elapsed"] for row in valid]),
        )
    return result


def usage_by_group(book):
    """Reconcile raw reported totals to the separate allowance ledger, including missing usage."""
    expected = book.summary()["usage"]["total_tokens"]
    groups = defaultdict(list)
    for draw in book.attempts:
        if operation(draw) not in book.final:
            continue
        block = "pilot" if draw in plan.PILOTS else draw.stage + "-" + draw.arm
        row = read(book.path(draw))
        groups[block].append((row["result"].get("usage") or {}).get("total_tokens"))
    summary = {}
    for name, group in groups.items():
        known = [value for value in group if value is not None]
        summary[name] = dict(
            receipts=len(group), measured=len(known), known_sum=sum(known) if known else None
        )
    n = sum(part["measured"] for part in summary.values())
    total = sum(part["known_sum"] or 0 for part in summary.values()) if n else None
    require(
        n == expected["measured"]
        and total == expected["known_sum"]
        and sum(part["receipts"] for part in summary.values()) == len(book.final),
        "receipt usage does not match journal",
    )
    return summary


def verify(store, old, *, history=True):
    """An unsuccessful pilot is auditable, never a pass at its acceptance gate."""
    plan.preflight()
    frozen = stages.baseline(store, old)
    if history:
        require(archive.historical(old) == store.reference, "reference comparison changed")
    book = Ledger(store)
    controls = log(store, "controls")
    if book.attempts:
        require(
            controls
            and all(
                r["credits"] is False
                and r["limit"] in ("10", "unavailable")
                and r["binding"] == controls[0]["binding"]
                for r in controls
            ),
            "missing operator controls",
        )
    seals = {}
    failures = []
    for name in stages.BLOCKS:
        selected = stages.draws(book, name)
        if name == "pilot":
            selected = tuple(d for d in book.attempts if d in plan.PILOTS)
        for draw in selected:
            if operation(draw) in book.final:
                _, _, request, wire = stages.inputs(old, frozen, draw)
                row = book.replay(draw, request, wire)
                if row["error"]:
                    failures.append(
                        {
                            k: row["result"].get(k)
                            for k in (
                                "fault",
                                "status",
                                "code",
                                "param",
                                "echo",
                                "phase",
                                "reason",
                                "mime",
                                "encoding",
                            )
                        }
                    )
        if log(store, name + "-sealed"):
            seals[name] = stages.audited(book, old, frozen, name)["count"]
    if log(store, "graded"):
        fixed_review.validated(store, old)
    closed = lives.prefix(store)
    if closed:
        fixed_review.validated(store, old)
        for unit in closed:
            lives.retired(store, unit)
    require(
        not any(d.stage == "live" and d.case not in closed for d in book.attempts),
        "unaccounted life",
    )
    if log(store, "joined"):
        measured(store)
    return dict(
        sealed=seals,
        failures=failures,
        ledger=book.summary(),
        total_tokens_by_group=usage_by_group(book),
        transport=transport_evidence(book),
        builds=closed,
        storage=resources(store),
        stopped=study.stopped(store.home),
    )
