"""Offline audit and private staged publication. No credentials or child processes."""

import sys
from collections import Counter

from player_sim.storage import atomic, canonical, digest, file_hash, read, require, safe
from sixway import space
from sixway.experiment import log
from subscription.stream import decode

from . import (
    budget,
    evaluation,
    operations,
    plan,
    recount,
    registration,
    stimuli,
    store,
    usage,
    viewer,
)

PHASES = ("publish", "observe", "join")
FILES = {
    "publish": ("records/visible.html", "records/answers.html"),
    "observe": ("seals/observations.json",),
    "join": ("records/joined.html", "records/metrics.json", "records/report.md"),
}
CORE = ("assignments", "usage", "cleanup", "readings", "capacity")
MAX_NOTES = 2 * space.MIB


def timeline(st, book):
    done, active, blocked = registration.completed(st)
    require(book.closure and not blocked, "collection not closed")
    if book.closure["reason"] == "complete":
        require(
            tuple(done) == registration.ORDER and not active and not book.fault, "incomplete stages"
        )
    prefix = {}
    for name in CORE:
        journal = st.journal(name)
        prefix[name] = {item["previous"]: i for i, item in enumerate(journal.items)}
        prefix[name][journal.head] = len(journal.items)
    last = Counter()
    elapsed = 0
    events = st.journal("events").items
    require(
        events and all(events[0]["data"][k] == book.started[k] for k in ("at", "ticks")),
        "clock mismatch",
    )
    for row in events:
        d = row["data"]
        if row["kind"] in ("begin", "done"):
            require(elapsed <= d["elapsed"] <= plan.LIMITS["seconds"], "active clock order")
            elapsed = d["elapsed"]
        if row["kind"] != "done":
            continue
        require(set(d["heads"]) == set(CORE), "unreported journal")
        for name, head in d["heads"].items():
            count = prefix[name].get(head, -1)
            require(count >= last[name], "missing or out-of-order sealed head")
            last[name] = count
    require(
        len(book.preflights) == sum(v.startswith("preflight-") for v in done), "preflight count"
    )
    stamps = st.journal("readings").items
    require(
        [r["kind"] for r in stamps] == plan.PLAN["boundaries"][: len(stamps)]
        and (book.fault or len(stamps) == 4),
        "usage milestones",
    )
    return dict(
        stages=done,
        interrupted=active,
        reason=book.closure["reason"],
        lifetime=max(book.closure[k] - book.started[k] for k in ("at", "ticks")),
        checks=[
            {
                k: r["data"][k]
                for k in ("session", "model", "browser_launches", "inference", "owner_action")
            }
            for r in st.journal("usage").items
            if r["kind"] == "check"
        ],
        readings=[dict(stage=r["kind"], utc=r["utc"], **r["data"]) for r in stamps],
        allowance=[usage.delta(a["data"], b["data"]) for a, b in zip(stamps, stamps[1:])],
    )


def storage(st):
    peak = 0
    floor = {}
    samples = st.journal("capacity").items
    require(samples, "missing storage samples")
    for i, row in enumerate(samples):
        d = row["data"]
        free = d["free"]
        for device, n in free.items():
            floor[device] = min(n, floor.get(device, n))
        peak = max(peak, d["used"])
        require(
            d["used"] == sum(d["by_category"].values())
            and d["peak"] == peak
            and d["minimum"] == floor
            and d["margin"] == space.MARGIN,
            "storage disagreement",
        )
        space.admit(free, d["used"], d["additional"], retained=d["persistent"])
    evidence = samples[-1]["data"]
    require(evidence["used"] <= space.TARGET, "retention exceeded")
    cleanup = st.journal("cleanup").items
    removed = [v["data"] for v in cleanup if v["kind"] == "removed"]
    return dict(
        initial=st.enrollment.get("initial"),
        samples=len(samples),
        maximum_sampled=peak,
        minimum_free=floor,
        collection_bytes=evidence["used"],
        last_event=samples[-1]["kind"],
        retired_items=len(removed),
        removed_bytes=sum(v["size"] for v in removed),
    )


def verify_collection(st, closed, previous):
    from . import engine

    registration.verify(st, closed, previous, full=True)
    book = budget.Book(st)
    status = timeline(st, book)
    opened = [r["unit"] for r in log(st, "opened")]
    exports = [r["unit"] for r in log(st, "closed")]
    retired = [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "retired"]
    require(
        opened == exports == retired == list(operations.UNITS)[: len(exports)]
        and (book.fault or len(exports) == len(operations.UNITS))
        and not list(safe(st.home / "quarantine").iterdir()),
        "incomplete retirement",
    )
    for unit in retired:
        require(
            engine.check(st, unit, book) == "verified before removal", "missing export verification"
        )
    fixed = stimuli.audit(book)
    sealed = [r["role"] for r in log(st, "fixed")]
    require(
        sealed == ["notice", "change", "crop"][: len(sealed)] and (book.fault or len(sealed) == 3),
        "fixed role seal",
    )
    counts = recount.accounting(st, book)
    dynamic = [k for run in counts["runs"].values() for k in run.get("calls", [])]
    require(
        set(fixed + dynamic) == set(book.attempts)
        and len(fixed) + len(dynamic) == len(book.attempts),
        "incomplete replay",
    )
    limits = operations.freeze()["budgets"]
    for actual, limit in (
        ("physical", "scripted_and_player_actions"),
        ("products", "applications"),
        ("launches", "launches"),
    ):
        require(counts[actual] <= limits[limit], "operation maximum")
    require(
        counts["launches"]
        == sum(
            (5 if u == "isolation" else len(v["results"]))
            for v, u in zip(log(st, "closed"), exports, strict=True)
        ),
        "launch count",
    )
    require(
        sum(v["delivered"] for v in counts["runs"].values()) <= limits["player_actions"],
        "delivery maximum",
    )
    for n in ("w1", "w2"):
        if "parents" in exports:
            engine.parent(st, n)
    if "parents" in exports:
        require(
            engine.parent(st, "w1")["state"]["seed"] != engine.parent(st, "w2")["state"]["seed"],
            "world identity",
        )
    result = dict(
        version=1,
        revision=st.enrollment["revision"],
        game=plan.PLAN["game"],
        roster=plan.SLOT_HASH,
        clock=status,
        budget=book.summary(),
        unavailable=book.skips,
        capacity=storage(st),
        retired=retired,
        **counts,
    )
    return book, result


def build(book, stats, phase, notes=None):
    if phase == "publish":
        contents = (viewer.display(book), viewer.answers(book))
    elif phase == "observe":
        data = read(book.store.home / FILES[phase][0]) if notes is None else notes
        contents = (canonical(viewer.validate_notes(book, data)),)
    else:
        require(phase == "join", "unknown publication")
        saved = read(book.store.home / FILES["observe"][0])
        verified = viewer.validate_notes(book, saved)
        result = dict(stats, comparisons=evaluation.comparison(book, verified, stats))
        contents = (viewer.display(book, joined=True), canonical(result), evaluation.report(result))
    return dict(zip(FILES[phase], contents, strict=True))


def hashes(data):
    return {k: digest(v) for k, v in data.items()}


def check_pages(book, stats):
    st = book.store
    seals = st.journal("review").items
    require([r["kind"] for r in seals] == list(PHASES[: len(seals)]), "unexpected review order")
    core = {n: st.journal(n).head for n in (*CORE, "events")}
    for row in seals:
        phase = row["kind"]
        actual = build(book, stats, phase)
        require(
            row["data"] == dict(core=core, files=hashes(actual))
            and all(file_hash(st.home / p) == digest(data) for p, data in actual.items()),
            "review changed",
        )
    for phase in PHASES[len(seals) :]:
        require(all(not safe(st.home / p).exists() for p in FILES[phase]), "unsealed file")
    return core, len(seals)


def capacity(st, growth=0):
    by, volumes = store.Capacity(st).sample()
    size = sum(by.values())
    space.admit(volumes, size, growth, retained=size + growth)
    return size


def publish(book, stats, phase, notes=None):
    st = book.store
    core, n = check_pages(book, stats)
    require(
        n < len(PHASES) and phase == PHASES[n] and (phase == "observe") == (notes is not None),
        "not next publication",
    )
    files = build(book, stats, phase, notes)
    capacity(st, sum(len(v) for v in files.values()) + space.MIB)
    for path, data in files.items():
        atomic(st.home / path, data)
        require(file_hash(st.home / path) == digest(data), "publication failed")
    st.journal("review").write(phase, core=core, files=hashes(files))
    require(check_pages(book, stats)[1] == n + 1, "unverified publication")
    return dict(phase=phase, files=hashes(files), retained=capacity(st))


def run(cmd):
    notes = None
    if cmd == "observe":
        data = sys.stdin.buffer.read(MAX_NOTES + 1)
        require(0 < len(data) <= MAX_NOTES, "invalid review size")
        notes = decode(data)
    with store.open_study(readonly=True) as (st, closed, previous):
        book, stats = verify_collection(st, closed, previous)
        if cmd in PHASES:
            return publish(book, stats, cmd, notes)
        _, n = check_pages(book, stats)
        status = dict(
            verified=True,
            stage=PHASES[n - 1] if n else "closed",
            collection=digest(canonical(stats)),
            review=st.journal("review").head,
            usage=stats["usage"],
            budget=stats["budget"],
            physical=stats["physical"],
            launches=stats["launches"],
            retired=stats["retired"],
        )
        if cmd == "report":
            require(n == len(PHASES), "no sealed joined review")
            joined = read(st.home / FILES["join"][1])
            status.update(
                clock=stats["clock"],
                storage=stats["capacity"],
                summary=(st.home / FILES["join"][2]).read_text(),
                comparisons=joined["comparisons"]["paired_full_minus_limited"],
            )
        return status
