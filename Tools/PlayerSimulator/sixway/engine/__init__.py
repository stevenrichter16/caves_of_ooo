"""Isolated namespace for the unchanged bridge. Never rebind a legacy module."""

from pathlib import Path

from sixway.store import HOME

__path__ = [str(Path(__file__).resolve().parents[2] / "player_sim")]
from . import storage  # noqa: E402

# Relative imports in the bridge resolve here. Legacy imports still use player_sim.
storage.ROOT = HOME
