"""Private bridge namespace. All relative bridge imports resolve under this package."""

from player_sim.storage import BASE

from ...study import HOME

__path__ = [str(BASE / "player_sim")]
from . import storage  # noqa: E402

storage.ROOT = HOME
