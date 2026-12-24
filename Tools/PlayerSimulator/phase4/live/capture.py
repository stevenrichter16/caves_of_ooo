"""One actual no-key observation between operations. Never refresh a selector in flight."""

from player_sim import settlement
from player_sim.storage import read, require

from . import scripts
from .inherit import reviewed

_core = reviewed("capture")
Playback, evidence, scripted = _core.Playback, _core.evidence, _core.scripted


class Trace(_core.Trace):
    def refresh(self, last):
        require(
            self.frozen and self.index == last.n and self.observations < self.job.observations,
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
            require(action is None, "unexpected input during update")
        info = evidence(self.channel.directory, receipt, None, True)
        settlement.settled(receipt)
        fields = [
            "game",
            "seed",
            "build",
            "character",
            "tick",
            "inventory",
            "zone",
            "x",
            "y",
            "hp",
            "drams",
            "slot",
            "ui",
        ]
        require(
            not receipt["keys"]
            and receipt["clock"] >= last.receipt["clock"]
            and all(receipt[k] == last.receipt[k] for k in fields)
            and all(
                info.get(k) == last.evidence.get(k)
                for k in (
                    "focus",
                    "cursor",
                    "target",
                    "reader",
                    "death",
                    "boot",
                    "items",
                    "modal",
                    "confirming",
                )
            ),
            "no-key discontinuity",
        )
        frame = scripts.Frame(receipt, info, view)
        self.frames[n] = frame
        return frame


_core.Trace = Trace
