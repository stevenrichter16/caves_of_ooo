"""Original worlds and witness proofs are read-only. Fresh products always run here."""

from player_sim.storage import require
from starter_b import engine as prior
from subscription.network import Halt

from . import operations, shutdown
from .inherit import baseline

_b = baseline("engine")
_core = _b._core
_local_witnesses = _b.witnesses
_local_compare = _b.compare
_local_guard = shutdown.Guard


def __getattr__(name):
    return getattr(_b, name)


def parent(st, world):
    return prior.parent(st.baseline, world)


def witnesses(st, scenario):
    if scenario in ("w1", "w2"):
        return prior.witnesses(st.baseline, scenario)
    return _local_witnesses(st, scenario)


def compare(st, job, setup):
    if job != operations.TAIL:
        return _local_compare(st, job, setup)
    # Compare W1's original opening, never score the recovery as an opening.
    eligible = _local_compare(st, prior.operations.UNITS["life-w1"][1], setup)
    ok = eligible["matched"] or eligible["exploratory"]
    restored = setup.get("reconstruction", {})
    return dict(
        eligible,
        matched=False,
        exploratory=bool(ok and restored.get("complete") and restored.get("distinct")),
        reconstructed=True,
    )


class Observer(_local_guard):
    """A terminal provider fault cannot authorize a launch or cancel local observation."""

    def finish(self, exits):
        book = getattr(self.space, "book", None)
        if book and book.fault:
            self.st.validate(idle=True)
            self.recheck()
            self.log.write("observed-stop", unit=self.unit, exits=exits, sealed=False)
            raise Halt(book.fault)
        return super().finish(exits)


_core.parent = parent
_core.compare = compare
_b.witnesses = witnesses
shutdown.Guard = Observer


def execute(runner, unit):
    require(_b.worlds(runner.store) == runner.store.enrollment["worlds"], "changed world release")
    _b.execute(runner, unit)
