"""Template only. No live grant or roots. Keep the reviewed A roster and controls."""

from p4_stage_b import plan as prior
from player_sim.storage import canonical, digest

from .contract import VERSION

STUDY = "stage-b-v4-fixture"
GRANT = "offline-fixture-only"
SLOTS, BY_ID = prior.SLOTS, prior.BY_ID
LIFE, PILOT = prior.LIFE, prior.PILOT
ORDER, LIMITS, SETTLING = prior.ORDER, prior.LIMITS, prior.SETTLING
SEED = prior.SEED
PLAN = dict(prior.PLAN, study=STUDY, grant=GRANT, contract=VERSION)
PIN = digest(canonical(PLAN))
