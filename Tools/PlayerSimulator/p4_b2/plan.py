"""A new, single-use v4 registration, never a continuation of the first Stage B roster."""

from dataclasses import asdict, dataclass
from types import FunctionType

from campaign2.plan import Slot
from p4_stage_b import plan as old
from phase4 import plan as proposal
from phase4 import retrieval
from player_sim.storage import canonical, digest, require
from Review import recovery

from .contract import VERSION

STUDY = "c2-p4-stage-b-v2"
GRANT = "coo-c2-p4-stage-b2-20261224"
SEED, GAME, SCRIPTS = old.SEED, old.GAME, old.SCRIPTS
SETTLING = dict(old.SETTLING)
PILOT, LIFE, ORDER = old.PILOT, old.LIFE, old.ORDER
DECISIONS = 32
LIMITS = dict(old.LIMITS)


@dataclass(frozen=True)
class Position(Slot):
    @property
    def id(self):
        return "b2-" + super().id


SLOTS = tuple(
    Position(block, role, origin, step)
    for origin, count in ((PILOT, 1), (LIFE, DECISIONS))
    for step in range(1, count + 1)
    for block, role in ((0 if origin == PILOT else 4, "action"), (5, "update"))
)
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = digest(canonical([dict(asdict(s), id=s.id) for s in SLOTS]))
PLAN = dict(
    old.PLAN,
    study=STUDY,
    grant=GRANT,
    roster=SLOT_HASH,
    limits=LIMITS,
    contract=VERSION,
    pilot_recollections=2,
    predecessor=old.STUDY,
)
PIN = "91ca4baf7aaad61b962d285cbb6cbca1ccf26c236990251f14403df86d13adb0"


def check():
    old.check()
    require(
        digest(canonical(PLAN)) == PIN
        and VERSION == "p4-acquisition-v4"
        and GAME == proposal.GAME
        and len(BY_ID) == len(SLOTS) == LIMITS["attempts"] == LIMITS["requests"] == 66
        and not BY_ID.keys() & old.BY_ID.keys()
        and all(BY_ID[s.id] == s for s in SLOTS)
        and PLAN["roster"]
        == SLOT_HASH
        == digest(canonical([dict(asdict(s), id=s.id) for s in SLOTS]))
        and LIMITS == old.LIMITS
        and retrieval.ARMS["A"] == retrieval.Config()
        and SETTLING == old.SETTLING,
        "different Stage B v4 plan",
    )
    return SLOT_HASH


work = old.work
usage = FunctionType(
    proposal.usage.__code__, dict(proposal.usage.__globals__, roster=lambda: SLOTS)
)


def report():
    check()
    return recovery.prepare(
        dict(
            PLAN,
            live=False,
            requests_sent=0,
            roles={"action": 33, "update": 33},
            launches=2,
            applications=2,
            exports=1,
            gameplay=DECISIONS,
            frozen=0,
        ),
        work(),
        {"authorization", "accounting"},
        {},
    )
