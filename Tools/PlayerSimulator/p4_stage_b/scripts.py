"""Only the verified Classic parent and uninformed opening are assigned."""

from player_sim.storage import require

from . import operations, plan, private

_core = private("scripts")
_core.proposal = plan
Frame, command, registration = _core.Frame, _core.command, _core.registration


def script(job, invoke):
    require(job in operations.UNITS["life-free"], "unregistered product")
    return _core.script(job, invoke)
