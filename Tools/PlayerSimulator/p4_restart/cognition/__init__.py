"""Use the existing reducer and turn journal with this package's supplied-slot contract."""

import sys

from phase4 import memory as first
from phase4 import retrieval
from player_sim.storage import BASE

__path__.append(str(BASE / "phase4"))
# Use identical Config types in the public projector, journal, live viewer and replay.
sys.modules[__name__ + ".retrieval"] = retrieval
from . import memory

# The existing live restore path sets this context only for sealed, recorded quotations.
memory._RESTORING = first._RESTORING
