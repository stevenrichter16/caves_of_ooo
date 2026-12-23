"""Private controller globals. Load unchanged B and Phase 3 sources in that order."""

from player_sim.storage import BASE

__path__.extend(str(BASE / folder) for folder in ("starter_b", "campaign2"))
