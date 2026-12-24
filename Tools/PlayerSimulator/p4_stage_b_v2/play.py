"""Keep delivery, refresh and interrupted-commit reconstruction on the same v4 actor."""

from . import private
from .actor import Acquisition

_core = private("life")
_core.Acquisition = Acquisition
live, audit, recover_intent = _core.live, _core.audit, _core.recover_intent
