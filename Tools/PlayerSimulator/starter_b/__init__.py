"""Reuse frozen Phase 3 modules under separate globals and owner roots."""

from player_sim.storage import BASE

__path__.append(str(BASE / "campaign2"))
