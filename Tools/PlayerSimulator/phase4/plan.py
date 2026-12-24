"""Prospective only. No account, enrollment, transport, dispatcher, seed grant or approval."""

from collections import Counter
from dataclasses import asdict
from pathlib import Path

from campaign2.cognition import memory as m
from campaign2.plan import Slot
from player_sim.storage import read, require
from Review import recovery
from subscription import plan as provider

from . import comparison, retrieval

STUDY = "c2-p4-first-v1"
GAME = read(Path(__file__).with_name("game-v1.json"))["game"]
FREE = ("p4-roam-01", "p4-roam-02")
PAIR = ("p4-pair-01", "p4-pair-02")
PILOT = "p4-check"
FROZEN = "p4-fixed"
LIMITS = {
    "requests": 300,
    "usd": 0,
    "credits": False,
    "retries": 0,
    "known_tokens": 1_600_000,
    "per_response_tokens": 20000,
    "request_bytes": 9437184,
    "response_bytes": 4194304,
    "seconds": 28800,
    "life_seconds": 4200,
    "build_seconds": 1500,
    "operation_seconds": 90,
    "shutdown_seconds": 120,
    "free_gib": 25,
    "shutdown_gib": 2,
    "peak_gib": 40,
    "target_gib": 6,
}


# Each allocation is independently spent or skipped. Only block 4 belongs on action cards.
def roster():
    yield Slot(0, "action", PILOT, 1)
    yield Slot(5, "update", PILOT, 1)
    for origin in (*FREE, *PAIR):
        offset = 3 if origin in PAIR else 0
        for n in range(1, offset + 1):
            yield Slot(5, "update", origin, n)
        for step in range(1, 9 if offset else 57):
            yield Slot(4, "action", origin, step)
            yield Slot(5, "update", origin, step + offset)
    for step, _ in enumerate(comparison.order(), 1):
        yield Slot(6, "action", FROZEN, step)


def work():
    def item(arm, *, match=(), depends=(), exact=False):
        return {
            "arm": arm,
            "mode": "controlled" if match else "autonomous",
            "match": list(match),
            "depends": list(depends),
            "exact": exact,
            "memory": True,
            "bounded_503": not match,
        }

    matched = ("eligible exposure", "resources", "last eight inputs", "later opportunity")
    return {
        PILOT: item("A", match=("two synthetic roles",), exact=True),
        FREE[0]: item("A", depends=(PILOT,)),
        FREE[1]: item("D", depends=(PILOT,)),
        PAIR[0]: item("A-experience", match=matched, depends=(PILOT,)),
        PAIR[1]: item("A-neutral", match=matched, depends=(PILOT,)),
        FROZEN: item(
            "A-withholding",
            match=(*matched, "unchanged treatment copies"),
            depends=(PAIR[0],),
            exact=True,
        ),
    }


def report():
    slots = list(roster())
    tasks = work()
    ids = [s.id for s in slots]
    counts = Counter(s.role for s in slots)
    receipts = m.sha([asdict(s) for s in slots])
    require(
        len(set(ids)) == len(slots) == LIMITS["requests"]
        and counts == {"action": 165, "update": 135}
        and set(tasks) == {s.origin for s in slots},
        "different proposed roster",
    )
    limits = dict(LIMITS)
    dry = {
        "study": STUDY,
        "grant": None,
        "game": GAME,
        "live": False,
        "requests_sent": 0,
        "roster": receipts,
        "limits": limits,
        "roles": dict(counts),
        "order": list(tasks),
        "design": m.sha(list(comparison.order())),
        "model": provider.MODEL,
        "configurations": {name: asdict(c) for name, c in retrieval.ARMS.items()},
        "usage_estimate": [165 * 3400 + 135 * 3800, 165 * 4200 + 135 * 5200],
        "by_origin": {
            name: dict(Counter(s.role for s in slots if s.origin == name)) for name in tasks
        },
        "gameplay": 128,
        "unarranged": 112,
        "frozen": 36,
        "exports": 3,
        "applications": 11,
        "launches": 14,
        "future_release": recovery.verification(
            tasks, FREE[0], {"authorization", "accounting", "isolation", "delivery"}, {}
        ),
    }
    return recovery.prepare(dry, tasks, {"routine"}, {})


def usage(receipts):
    """Read-only role totals from spent attempts. Preserve unknown costs and latency."""
    order = {s.id: (i, s) for i, s in enumerate(roster())}
    totals = {
        kind: {"spent": 0, "tokens": 0, "unknown": 0, "ms": 0, "untimed": 0, "faults": 0}
        for kind in ("action", "update")
    }
    last = -1
    for key, result, ms in receipts:
        require(key in order and order[key][0] > last, "unregistered, repeated or reversed issue")
        last, slot = order[key]
        r = totals[slot.role]
        r["spent"] += 1
        if ms is None:
            r["untimed"] += 1
        else:
            require(type(ms) is int and ms >= 0, "invalid latency")
            r["ms"] += ms
        if result is None or result.get("fault"):
            r["faults"] += 1
            require(not result or not ({"action", "update"} & result.keys()), "output after fault")
        else:
            require({"action", "update"} & result.keys() == {slot.role}, "foreign reply role")
        tokens = ((result or {}).get("usage") or {}).get("total_tokens")
        if tokens is None:
            r["unknown"] += 1
        else:
            require(type(tokens) is int and tokens >= 0, "invalid token count")
            r["tokens"] += tokens
    return totals
