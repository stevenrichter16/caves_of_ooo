"""A new grant and roster namespace with the same assignments, arms and limits."""

from phase4 import plan as proposal
from phase4.live import plan as first
from player_sim.storage import canonical, digest, require

STUDY = "c2-p4-first-v2"
GRANT = "coo-campaign2-p4-restart-20261224"
SEED, GAME, SCRIPTS, SETTLING = first.SEED, first.GAME, first.SCRIPTS, first.SETTLING
LIMITS, SLOTS, SLOT_HASH, BY_ID = first.LIMITS, first.SLOTS, first.SLOT_HASH, first.BY_ID
PLAN = dict(
    first.PLAN, study=STUDY, grant=GRANT, contract="supplied-slots-v2", isolation=first.STUDY
)
PIN = "c3b706346402af7d12c677b5d21f2f4863ecb96a69ff95cf8672a2f25ec9831e"
ORDER = (*first.ORDER[:2], "carry", *first.ORDER[3:])


def check():
    require(first.check() == SLOT_HASH and digest(canonical(PLAN)) == PIN, "changed v2 protocol")
    return SLOT_HASH


def report():
    # Keep the original registered task design, with only the current products counted.
    return dict(proposal.report(), study=STUDY, exports=2, applications=9, launches=9)
