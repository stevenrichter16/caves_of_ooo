"""The first free player is also the last. No fabricated consumption readings."""

from types import FunctionType

from campaign2 import usage

from .plan import PLAN

_read = FunctionType(usage.reading.__code__, dict(usage.reading.__globals__, PLAN=PLAN))
_read.__kwdefaults__ = usage.reading.__kwdefaults__


def reading(store, stage):
    _read(store, "after-lives" if stage == "between-lives" else stage)
