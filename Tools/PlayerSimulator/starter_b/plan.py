"""Same 499 identities, no discretionary reserve. Both autonomous pairs precede fixed questions."""

from collections import Counter
from dataclasses import asdict

from campaign2 import plan as original
from campaign2.plan import CASES as CASES
from campaign2.plan import CONTEXTS as CONTEXTS
from campaign2.plan import HABITS as HABITS
from campaign2.plan import SEED as SEED
from campaign2.plan import VIEWS as VIEWS
from campaign2.plan import WORLDS as WORLDS
from campaign2.plan import Slot as Slot
from player_sim.storage import BASE, canonical, digest, file_hash, read, require

PATH = BASE / "starter_b/phase3.json"
PIN = "445c5d3719e6959d118d231a6e5b31f5bbbe9d57d1621785553305128e890bfc"
PLAN = read(PATH)
STUDY, GRANT, LIMITS = PLAN["study"], PLAN["grant"], PLAN["limits"]
SLOTS = tuple(s for n in PLAN["blocks"] for s in original.SLOTS if s.block == n)
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = "40599641f0bd1b1a9d42b8d7b83fd129b8e395014e9a816ebe7694eb5088af97"


def check():
    original.check()
    require(
        file_hash(PATH) == PIN
        and PLAN == read(PATH)
        and STUDY == "starter-b"
        and GRANT == "coo-campaign2-b-20261223"
        and PLAN["blocks"] == [0, 4, 1, 2, 3]
        and all(
            PLAN[k] == v
            for k, v in original.PLAN.items()
            if k not in ("study", "grant", "activation", "boundaries", "preconditions")
        )
        and BY_ID == original.BY_ID
        and len(SLOTS) == len(BY_ID) == 499
        and [s.origin for s in SLOTS[1:401:100]] == list(WORLDS)
        and digest(canonical([asdict(s) for s in SLOTS])) == SLOT_HASH,
        "changed assignments or experimental settings",
    )
    return SLOT_HASH


def summary():
    from . import operations, registration

    return dict(
        study=STUDY,
        grant=GRANT,
        game=PLAN["game"],
        roster=check(),
        original=original.SLOT_HASH,
        registration=operations.signature(),
        operations=operations.freeze()["budgets"],
        stages=list(registration.ORDER),
        worlds=WORLDS,
        order=PLAN["blocks"],
        roles=PLAN["roles"],
        blocks=dict(Counter(s.block for s in SLOTS)),
        limits=LIMITS,
        preconditions=PLAN["preconditions"],
        stops=PLAN["stops"],
        outputs=PLAN["outputs"],
        transport=PLAN["transport"],
        model=PLAN["model"],
        account="same simulator only, single owner",
        live=False,
    )
