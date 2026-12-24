"""Use the sealed request/receipt transport with the v3 schema and exact raw edits."""

from p4_acquisition import contract
from player_sim import player

from . import private

_impl = private("dispatch")
_impl.contract = contract
_impl.SYNTAX = ""


def answer(req, value):
    if type(req) is contract.Update:
        contract.decode(req, value)
        return value
    return player.validate_reply(req, value)


_impl.answer = answer
Runner, encode, replay = _impl.Runner, _impl.encode, _impl.replay
