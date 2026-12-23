"""Import the pinned v4 driver in an isolated package, without rebinding historical globals.

Only the private root, attempt ledger, decision adapter and clock differ. The inherited
play.drive, launcher, build verification, compiler barrier and retirement code are unchanged.
"""

from player_sim.storage import BASE

__path__.append(str(BASE / "sixway"))
