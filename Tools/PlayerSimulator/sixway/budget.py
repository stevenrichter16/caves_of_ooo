"""All accounting uses integer nanodollars. No inference or counting on import."""

from copy import deepcopy
from dataclasses import dataclass, field

from player_sim.storage import require

LIMIT = 20_000_000_000
OUTPUT = 1024
HORIZONS = (50, 60, 70, 80)
COUNT_SOURCE = "https://help.openai.com/en/articles/4936856-understanding-and-counting-tokens"


def money(n):
    require(type(n) is int and 0 <= n <= LIMIT, "invalid amount or budget exceeded")
    return n


@dataclass
class Account:
    blocks: dict = field(default_factory=dict)
    inflight: dict = field(default_factory=dict)
    final: dict = field(default_factory=dict)
    closed: set = field(default_factory=set)
    free_counts: set = field(default_factory=set)
    peak: int = 0

    def summary(self):
        confirmed = sum(x["paid"] for x in self.final.values())
        held = sum(x["hold"] for k, x in self.final.items() if k not in self.free_counts)
        pending = sum(x["maximum"] for x in self.inflight.values())
        blocks = sum(self.blocks.values())
        total = money(confirmed + held + pending + blocks)
        return dict(
            confirmed=confirmed,
            held=held,
            uncertain=pending,
            reserved=blocks,
            remaining=LIMIT - total,
            peak=self.peak,
        )

    def apply(self, kind, d):
        key = d["block"]
        if kind == "fund":
            require(key not in self.blocks and key not in self.closed, "duplicate block")
            self.blocks[key] = money(d["amount"])
        elif kind == "increase":
            require(
                key in self.blocks
                and not any(
                    x["block"] == key for x in (*self.final.values(), *self.inflight.values())
                ),
                "cannot extend a started block",
            )
            self.blocks[key] += money(d["amount"])
        elif kind == "intent":
            op = d["op"]
            require(op not in self.inflight and op not in self.final, "possible prior dispatch")
            require(
                key in self.blocks and self.blocks[key] >= money(d["maximum"]),
                "insufficient block reserve",
            )
            self.blocks[key] -= d["maximum"]
            self.inflight[op] = d
        elif kind == "receipt":
            op = d["op"]
            prev = self.inflight.get(op)
            require(prev and prev["block"] == key, "unmatched financial receipt")
            require(
                money(d["paid"]) + money(d["hold"]) <= prev["maximum"], "charge above reservation"
            )
            self.final[op] = {**prev, **d}
            del self.inflight[op]
        elif kind == "close":
            require(key in self.blocks, "unknown or closed block")
            self.closed.add(key)
            del self.blocks[key]  # outstanding requests retain their own exposure
        elif kind == "count_fee_verified":
            require(
                d["source"] == COUNT_SOURCE and key in self.closed and d["operations"],
                "unverified price or open block",
            )
            total = 0
            for op in d["operations"]:
                entry = self.final.get(op)
                require(
                    op.endswith("-count")
                    and op not in self.free_counts
                    and entry
                    and entry["block"] == key
                    and entry["paid"] == 0
                    and entry["hold"] > 0,
                    "only reconciled counts qualify",
                )
                self.free_counts.add(op)
                total += entry["hold"]
            require(total == money(d["unused"]), "incorrect count balance")
        else:
            require(False, "unknown financial event")
        self.peak = max(self.peak, LIMIT - self.summary()["remaining"])


class Ledger:
    def __init__(self, store):
        self.store = store
        self.journal = store.journal("finance")
        self.account = Account()
        for row in self.journal.items:
            self.account.apply(row["kind"], row["data"])
        self.serial = len(self.journal.items)

    def event(self, kind, **fields):
        self.store.validate()
        require(self.serial == len(self.journal.items), "stale ledger")
        candidate = deepcopy(self.account)
        candidate.apply(kind, fields)
        self.journal.write(kind, **fields)
        self.serial += 1
        self.account = candidate

    def fund(self, block, amount):
        self.event("fund", block=block, amount=amount)

    def start(self, block, op, maximum, wire):
        self.event("intent", block=block, op=op, maximum=maximum, wire=wire)

    def receipt(self, block, op, paid, hold, result):
        self.event("receipt", block=block, op=op, paid=paid, hold=hold, result=result)

    def close(self, block):
        self.event("close", block=block)


def candidate_caps(unit, available):
    """Maximize common prefix, then buy extra steps on the lower priced pair."""

    def fits(p, n):
        return p in unit and 2 * n * unit[p] <= available

    if len(unit) == 2:
        combos = [
            (a, b)
            for a in HORIZONS
            for b in HORIZONS
            if 2 * (a * unit["T"] + b * unit["X"]) <= available
        ]
        if combos:
            cheap = 0 if unit["T"] <= unit["X"] else 1
            a, b = max(combos, key=lambda pair: (min(pair), pair[cheap], sum(pair)))
            return {"T": a, "X": b}
    for p in ("T", "X"):
        for n in reversed(HORIZONS):
            if fits(p, n):
                return {p: n}
    return {}


def plan_cloud(unit, available, *, contrast, precounted=None, probe_unit=None):
    """unit includes an input count and a full generation. Exclude already made counts."""
    require(
        set(unit) <= {"T", "X"} and all(money(v) > 0 for v in unit.values()),
        "missing or invalid rates",
    )
    money(available)
    credit = precounted or {}
    require(
        all(k in unit and 0 <= money(v) <= 4 * unit[k] for k, v in credit.items()),
        "invalid count credit",
    )
    available += sum(credit.values())
    total = sum(unit.values())
    reps = next((n for n in (3, 2, 1) if (8 * n + 6) * total <= available), 0)
    if not reps or not unit:
        return dict(reps=0, contrast=False, probes=False, lives={}, blocks={})
    choices = 8 * reps + 6
    left = available - choices * total
    lives = candidate_caps(unit, left)
    left -= sum(2 * n * unit[p] for p, n in lives.items())
    extra = contrast and left >= 6 * total
    if extra:
        left -= 6 * total
        choices += 6
    probes_at = probe_unit or unit
    require(
        set(probes_at) == set(unit) and all(money(v) > 0 for v in probes_at.values()),
        "question rates",
    )
    probes = left >= (7 if extra else 4) * sum(probes_at.values())
    blocks = {"silent-" + p: choices * unit[p] - credit.get(p, 0) for p in unit}
    blocks.update({"live-" + p: 2 * n * unit[p] for p, n in lives.items()})
    if probes:
        blocks.update({"probe-" + p: (7 if extra else 4) * probes_at[p] for p in unit})
    require(sum(blocks.values()) <= available - sum(credit.values()), "plan overflow")
    return dict(reps=reps, contrast=extra, probes=probes, lives=lives, blocks=blocks)


def price(usage, rates):
    """Output includes reasoning. Cache writes and reads are subsets of input."""
    i, o = usage["input_tokens"], usage["output_tokens"]
    details = usage["input_tokens_details"]
    cached = details["cached_tokens"]
    writes = details.get("cache_write_tokens", 0)
    think = usage.get("output_tokens_details", {}).get("reasoning_tokens", 0)
    require(
        all(type(v) is int and v >= 0 for v in (i, o, cached, writes, think, usage["total_tokens"]))
        and 0 < i <= 272000
        and think <= o <= OUTPUT
        and cached + writes <= i
        and usage["total_tokens"] == i + o,
        "invalid billing counters",
    )
    require(not cached and not writes, "unexpected caching with no breakpoints")
    return money(i * rates["input"] + o * rates["output"])
