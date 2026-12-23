"""Use the reviewed launcher under a private module name and private storage root."""

from player_sim.storage import BASE

__path__.append(str(BASE / "sixway"))
