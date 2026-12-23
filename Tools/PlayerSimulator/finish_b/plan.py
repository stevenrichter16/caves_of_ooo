"""No overlap with a prior attempt, including the failed W1 limited decision."""

from collections import Counter
from dataclasses import asdict

from campaign2.plan import CASES as CASES
from campaign2.plan import CONTEXTS as CONTEXTS
from campaign2.plan import HABITS as HABITS
from campaign2.plan import SEED as SEED
from campaign2.plan import VIEWS as VIEWS
from campaign2.plan import Slot as Slot
from player_sim.storage import BASE, canonical, digest, file_hash, read, require
from starter_b import plan as original

PATH = BASE / "finish_b/phase3.json"
PIN = "be2040f572ffc7a4234803924380d68514b01fd1a60a82442c0bdf7031de44c6"
PLAN = read(PATH)
STUDY, GRANT, LIMITS = PLAN["study"], PLAN["grant"], PLAN["limits"]
WORLDS = original.WORLDS[1:]
SPENT = 171
KNOWN = 518689
SLOTS = original.SLOTS[SPENT:]
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = "575db2b34b504cc453e13114f14b1d39391d754d0822638fe75f7dd6461d8479"


def check():
    original.check()
    require(
        file_hash(PATH) == PIN
        and PLAN == read(PATH)
        and STUDY == "finish-b"
        and GRANT == "coo-campaign2-f-20261223"
        and PLAN["blocks"] == [4, 1, 2, 3]
        and all(
            PLAN[k] == original.PLAN[k]
            for k in (
                "game",
                "model",
                "transport",
                "policy_seed",
                "provider_seed",
                "stops",
                "outputs",
            )
        )
        and LIMITS == dict(original.LIMITS, attempts=499 - SPENT, known_tokens=2500000 - KNOWN)
        and PLAN["roles"] == dict(original.PLAN["roles"], pilot=0, live=230)
        and SLOTS == original.SLOTS[SPENT:]
        and not BY_ID.keys() & {s.id for s in original.SLOTS[:SPENT]}
        and len(SLOTS) == len(BY_ID) == 328
        and Counter(s.role for s in SLOTS) == Counter(PLAN["roles"])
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
