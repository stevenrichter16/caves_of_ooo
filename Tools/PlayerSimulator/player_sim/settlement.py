"""Recompute readiness from Unity monotonic times. Never infer a gameplay result."""

from collections import Counter
from math import isclose, isfinite

from .storage import Refused, require

VERSION = 2
LIMIT = 8.0
BLOCKED = "WaitingForFxResolution"


def valid_time(value):
    return type(value) in (int, float) and isfinite(value) and value >= 0


def reason(save, effect, turn):
    return (
        "+".join(
            name
            for name, waiting in (("save", save), ("effect", effect), ("turn", turn))
            if waiting
        )
        or "none"
    )


def classify(receipt):
    """A missing legacy wait cannot authorize new dispatch. The deadline is exclusive."""
    if not isinstance(receipt, dict) or "wait" not in receipt:
        return "unknown"
    try:
        w = receipt["wait"]
        start, end, at, duration = (w[k] for k in ("start", "deadline", "captured", "elapsed"))
        save, effect, turn = (receipt[k] for k in ("pending", "fx", "turn"))
        observed = [w[k] for k in ("sawSave", "sawEffect", "sawTurn")]
        if "visual" in receipt:
            s = receipt["visual"]
            require(
                s["stable"] is True
                and s["at"] == at
                and s["ui"] == receipt["ui"]
                and s["tick"] == receipt["tick"]
                and s["sha256"] == receipt["sha256"]
                and (not s["saving"] or save)
                and (not s["effect"] or effect)
                and (s["readyTurn"] or not turn),
                "capture mismatch",
            )
        require(
            w["version"] == VERSION
            and all(valid_time(t) for t in (start, end, at, duration, receipt["clock"]))
            and isclose(end, start + LIMIT, rel_tol=0, abs_tol=1e-6)
            and start <= at <= receipt["clock"]
            and isclose(duration, at - start, rel_tol=0, abs_tol=1e-6)
            and all(type(flag) is bool for flag in (save, effect, turn, *observed))
            and type(receipt["ui"]) is str
            and receipt["ui"]
            and (receipt["ui"] != BLOCKED or effect)
            and receipt["stable"] is True
            and w["reason"] == reason(*observed)
            and all(
                not flag or seen
                for flag, seen in zip((save, effect, not turn), observed, strict=True)
            ),
            "inconsistent wait evidence",
        )
        status = (
            "timed_out" if at >= end else ("pending" if save or effect or not turn else "settled")
        )
        require(w["status"] == status, "incorrect settlement status")
        return status
    except (KeyError, TypeError, ValueError, OverflowError, Refused):
        return "unknown"


def settled(receipt):
    status = classify(receipt)
    require(status == "settled", f"observation {status}")


def gate(receipt):
    """Journal a redundant gate so the visible replay need not open the private record."""
    return {k: receipt.get(k) for k in ("clock", "stable", "pending", "fx", "turn", "ui", "wait")}


def counts(events):
    deliveries = Counter()
    ready = Counter()
    completions = set()
    expected = set()
    for e in events:
        n = e.get("batch")
        if e["event"] == "selected":
            expected.add(n)
        if e["event"] == "consumed":
            deliveries["keyboard"] += 1
        if e["event"] == "driver_completed":
            require(n not in completions, "duplicate completion")
            completions.add(n)
            status = classify(e.get("gate", {}))
            require(e.get("readiness", "unknown") == status, "journal wait mismatch")
            ready[status] += 1
    ready["unknown"] += len(expected - completions)
    return dict(
        batches=len(expected),
        keyboard=deliveries["keyboard"],
        completed=len(completions),
        late=sum(e.get("late") is True and e["event"] == "driver_completed" for e in events),
        **{s: ready[s] for s in ("settled", "pending", "timed_out", "unknown")},
    )
