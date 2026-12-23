"""Finite, immutable Starter A slots. A skipped opportunity never becomes a new draw."""

from collections import Counter
from dataclasses import asdict, dataclass
from itertools import product
from random import Random

from player_sim.storage import BASE, canonical, digest, file_hash, read, require
from subscription import plan as parent
from subscription import stream

PATH = BASE / "plans/campaign2-starter-a.json"
PIN = "991d6fd2080c11b9e45fb069d1ffb4771c643c15d41ad78fc19525a8f8bd0a61"
PLAN = read(PATH)
LIMITS = PLAN["limits"]
GRANT = PLAN["grant"]
STUDY = PLAN["study"]
SEED = PLAN["policy_seed"]
WORLDS = ("w1-full", "w1-limited", "w2-limited", "w2-full")
HABITS = ("deliberate", "declare", "sequence", "sequence_declare")
CONTEXTS = ("conversation", "neighbor", "list")
CASES = ("direction", "context")
VIEWS = ("native", "focus", "examine")


@dataclass(frozen=True)
class Slot:
    block: int
    role: str
    origin: str
    step: int

    @property
    def id(self):
        return f"{self.block}-{self.origin}-{self.role}-{self.step:03d}"

    @property
    def cell(self):
        return self.origin + "-" + self.role

    @property
    def limit(self):
        return {3: 3, 4: 100}.get(self.block, 1)


def roster():
    yield Slot(0, "pilot", "pair", 1)
    rng = Random(SEED)
    for task in ("notice", "change"):
        cells = [
            Slot(1, task, f"{setting}-{earlier}-{motion}", rep)
            for setting, earlier, motion, rep in product(
                CASES, ("absent", "present"), ("still", "moving"), (1, 2)
            )
        ]
        rng.shuffle(cells)
        yield from cells
    crops = [
        Slot(2, "crop", f"plant{n:02d}-{condition}", 1)
        for n, condition in product(range(1, 11), VIEWS)
    ]
    rng.shuffle(crops)
    yield from crops
    # Three rows of a balanced Latin square. Each context gets all four conditions once.
    for context, order in zip(CONTEXTS, ((0, 1, 3, 2), (1, 2, 0, 3), (2, 3, 1, 0)), strict=True):
        for index in order:
            for step in range(1, 4):
                yield Slot(3, HABITS[index], context, step)
    for name in WORLDS:
        for step in range(1, 101):
            yield Slot(4, "live", name, step)


SLOTS = tuple(roster())
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = digest(canonical([asdict(s) for s in SLOTS]))


def check():
    parent.preflight()
    require(
        file_hash(PATH) == PIN
        and read(PATH) == PLAN
        and STUDY == "starter-a"
        and PLAN["model"] == parent.MODEL
        and PLAN["game"] == parent.PLAN["game"]
        and SLOTS == tuple(roster())
        and len(SLOTS) == len(BY_ID) == LIMITS["attempts"] == 499
        and all(BY_ID[s.id] == s for s in SLOTS)
        and Counter(s.block for s in SLOTS) == {0: 1, 1: 32, 2: 30, 3: 36, 4: 400}
        and Counter(s.role for s in SLOTS) == Counter(PLAN["roles"])
        and LIMITS["api_usd"] == LIMITS["retries"] == 0
        and LIMITS["credits"] is False
        and LIMITS["response_bytes"] == stream.MAX
        and LIMITS["operation_seconds"] == 90
        and LIMITS["steps"] == 100
        and LIMITS["cell_steps"] == 3,
        "assignment drift",
    )
    return SLOT_HASH


def summary():
    from . import operations

    ops = operations.freeze()
    return dict(
        study=STUDY,
        grant=GRANT,
        game=PLAN["game"],
        roster=check(),
        registration=operations.signature(),
        operations=ops["budgets"],
        launches={"isolation": 5, **{k: len(v) for k, v in ops["units"].items() if v}},
        roles=PLAN["roles"],
        blocks=dict(Counter(s.block for s in SLOTS)),
        limits=LIMITS,
        preconditions=PLAN["preconditions"],
        stops=PLAN["stops"],
        outputs=PLAN["outputs"],
        transport=PLAN["transport"],
        model=PLAN["model"],
        account="simulator only, single owner",
        live=False,
    )
