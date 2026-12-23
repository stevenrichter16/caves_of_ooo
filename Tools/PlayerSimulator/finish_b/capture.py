"""Unmodified public handoff except for a finite replay and spent-service gaps."""

from contextvars import ContextVar
from types import SimpleNamespace

from player_sim import settlement
from player_sim.storage import read, require

from . import operations, plan, restore, scripts
from .inherit import reviewed

_core = reviewed("capture")
Playback = _core.Playback
evidence = _core.evidence
_controlled = ContextVar("controlled", default=False)


def command(batch, launch, kind, argument, matched):
    item = scripts.command(batch, launch, kind, argument, matched)
    if matched and _controlled.get():
        item["warmTiles"] = True
    return item


_core.scripts = SimpleNamespace(command=command, Frame=scripts.Frame, script=scripts.script)


class Trace(_core.Trace):
    def take(self, *args, **kwargs):
        setting = _controlled.set(self.job.scenario in plan.CONTEXTS)
        try:
            return super().take(*args, **kwargs)
        finally:
            _controlled.reset(setting)

    def refresh(self, slot_id):
        """A real, input-free observation after a separately accounted service gap."""
        require(
            self.frozen
            and slot_id in self.interruptions
            and self.observations < self.job.observations,
            "unassigned observation",
        )
        self.observations += 1
        n = self.index = self.index + 1
        if self.recorded is None:
            require(self.channel.number + 1 == n, "bridge index")
            self.channel.owner()
            view = self.channel.send()
            receipt = read(self.channel.directory / f"done.{n}")
        else:
            action, receipt, view = self.recorded[n]
            require(action is None, "unrecorded key during outage")
        data = evidence(self.channel.directory, receipt, None, True)
        settlement.settled(receipt)
        frame = scripts.Frame(receipt, data, view)
        self.frames[n] = frame
        return frame


_core.Trace = Trace


class Opening:
    def __init__(self, trace):
        self.trace = trace
        self.frames = trace.frames

    def take(self, action, kind, argument, matched):
        return self.trace.take(action, "observe" if kind == "start" else kind, argument, matched)


def scripted(job, trace, saved=None):
    if job != operations.TAIL or saved is None:
        return _core.scripted(job, trace, saved)
    result = _core.scripted(job, Opening(trace), saved)
    for c in result["controls"]:
        if c["operation"] == "start":
            c["operation"] = "observe"
    if not result["available"]:
        return result
    source, failed = restore.archive()
    return restore.replay(source, failed, trace, result)
