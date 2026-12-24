"""Preserve the exact wire response as evidence and validate it again on replay."""

from player_sim import player

from . import frozen
from .cognition import contract

_live = frozen("dispatch")
_live.contract = contract
_live.SYNTAX = ""  # The syntax and schema are both already included in the cognitive ticket.
_check = _live.verified


def answer(req, value):
    if type(req) is contract.Update:
        contract.decode(req, value)
        return value
    return player.validate_reply(req, value)


def verified(req, result):
    raw = _check(req, result)
    if raw is not None and type(req) is contract.Update:
        return contract.decode(req, raw)
    return raw


_live.answer, _live.verified = answer, verified
Runner, replay, encode = _live.Runner, _live.replay, _live.encode
