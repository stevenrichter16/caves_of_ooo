"""No slots, credentials or account path in this plan."""

from campaign2 import plan

STUDY = "shutdown-diagnostics-1"
GRANT = "coo-shutdown-20261223"
PIN = "e61f9f79752c48e628fd118eef6423e2c2286645de0ee739a382c6a5fdee923f"
LIMITS = {**plan.LIMITS, "seconds": 14400, "attempts": 0, "launches": 60}
PLAN = dict(study=STUDY, game=plan.PLAN["game"], limits=LIMITS)
SEED = plan.SEED
