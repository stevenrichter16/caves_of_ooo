"""One append-only allocation record shared by scripts, diagnostics and live runs."""

import shutil
import time
from contextlib import contextmanager
from dataclasses import asdict, dataclass

from .local import CONTEXT
from .storage import ROOT, append, checked_id, require, rows, safe

MIB = 1024**2
BUILD_MIB = 15 * 1024
PILOT = "pilot-v15"


@dataclass(frozen=True)
class Allocation:
    decisions: int
    calls: int
    builds: int
    seconds: int
    disk_mib: int

    def validate(self, cfg):
        require(
            all(type(x) is int and x >= 0 for x in asdict(self).values())
            and 0 < self.seconds <= cfg["seconds"]
            and 0 < self.disk_mib <= cfg["disk_mib"]
            and 0 < self.decisions <= cfg["guided_max_decisions"]
            and self.calls <= cfg["calls"]
            and self.calls * CONTEXT <= cfg["tokens"]
            and self.calls <= self.decisions,
            "invalid assignment budget",
        )


ISOLATION = Allocation(25, 0, 2, 1150, 512)


def forecast(cfg, allocations):
    for a in allocations:
        a.validate(cfg)
    total = {key: sum(getattr(a, key) for a in allocations) for key in Allocation.__annotations__}
    total["tokens"] = total["calls"] * CONTEXT
    total["build_mib"] = total["builds"] * BUILD_MIB
    for key, val in total.items():
        if key != "builds":
            require(val <= cfg["campaign_" + key], key + " campaign allocation exceeded")
    require(cfg["max_cost_usd"] == 0, "unapproved spend")
    return dict(**total, usd=0)


def review(cfg, events, *, closed=True):
    reservations = {}
    current = None
    calls = []
    spent = 0
    for event in events:
        key = checked_id(event["id"])
        kind = event["event"]
        require(event["schema"] == 1 and event["usd"] == 0, "invalid cost record")
        if kind == "allocation":
            require(
                current is None and key not in reservations, "duplicate or overlapping allocation"
            )
            current = key
            a = Allocation(**event["maximum"])
            reservations[key] = a
            forecast(cfg, list(reservations.values()))
            local_calls = 0
        elif kind == "call":
            require(current == key and event["tokens"] == CONTEXT, "unassigned call")
            local_calls += 1
            require(
                local_calls <= reservations[key].calls and event["ordinal"] == local_calls,
                "call allocation exhausted",
            )
            calls.append(key)
        else:
            require(
                kind == "end"
                and current == key
                and event["calls"] == local_calls
                and 0 <= event["seconds"]
                and event["status"] in ("closed", "failed"),
                "unmatched closure",
            )
            current = None
            spent += event["seconds"]
    require(not closed or current is None, "unclosed assignment")
    return dict(
        maximum=forecast(cfg, list(reservations.values())),
        attempts=list(reservations),
        calls=len(calls),
        tokens=len(calls) * CONTEXT,
        seconds=spent,
        usd=0,
    )


class Window:
    def __init__(self, log, key, limits):
        self.log = log
        self.key = key
        self.limits = limits
        self.start = time.monotonic()
        self.until = self.start + limits.seconds
        self.calls = 0
        self.closed = False

    def remaining(self):
        return self.until - time.monotonic()

    def check(self, used=0, reserve=0):
        require(not self.closed and self.remaining() > 1, "time_limit")
        require(
            used + reserve <= self.limits.disk_mib * MIB
            and shutil.disk_usage(self.log.parent).free > reserve,
            "disk_limit",
        )

    def reserve(self, ref):
        self.check()
        require(self.calls < self.limits.calls, "inference_limit")
        append(
            self.log,
            event="call",
            id=self.key,
            ref=checked_id(ref),
            ordinal=self.calls + 1,
            tokens=CONTEXT,
            usd=0,
        )
        self.calls += 1


@contextmanager
def allocate(cfg, key, limits, root=ROOT):
    """Use inside exclusive(). A failure consumes the allocation and forbids implicit retry."""
    checked_id(key)
    checked_id(cfg["campaign"])
    log = safe(root / (cfg["campaign"] + "-capacity.jsonl"))
    event = dict(event="allocation", id=key, maximum=asdict(limits), usd=0)
    usage = review(cfg, [*rows(log), dict(schema=1, **event)], closed=False)
    require(usage["seconds"] + limits.seconds <= cfg["campaign_seconds"], "time_limit")
    require(
        shutil.disk_usage(root).free > (limits.disk_mib + limits.builds * BUILD_MIB) * MIB,
        "disk_limit",
    )
    append(log, **event)
    window = Window(log, key, limits)
    status = "failed"
    try:
        yield window
        require(window.remaining() >= 0, "time_limit")
        status = "closed"
    finally:
        window.closed = True
        append(
            log,
            event="end",
            id=key,
            seconds=time.monotonic() - window.start,
            status=status,
            calls=window.calls,
            usd=0,
        )
