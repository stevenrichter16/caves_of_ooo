"""Attach only a bounded rejection tuple before hashing the existing role receipt."""

from player_sim import player
from player_sim.storage import Refused, require
from subscription import network

from . import budget, contract, plan, private

_impl = private("dispatch")
_impl.contract = contract
_impl.SYNTAX = ""
_original_check = _impl.verified


def answer(req, raw):
    if type(req) is contract.Update:
        contract.decode(req, raw)
        return raw
    return player.validate_reply(req, raw)


class Validation:
    """A fresh callback per response. The shared stream reader discards exceptions."""

    def __init__(self):
        self.detail = None

    def __call__(self, req, raw):
        try:
            return answer(req, raw)
        except contract.Rejected as exc:
            self.detail = exc.detail
            raise
        except (Refused, TypeError, ValueError, KeyError, AttributeError):
            self.detail = contract.diagnostic(
                "invalid-claim" if type(req) is contract.Update else "action-shape"
            )
            raise


class Checked(network.Connection):
    """Delegate transport and account checks intact. Never reparse a discarded reply."""

    def __init__(self, connection):
        require(isinstance(connection, network.Connection), "unexpected connection")
        super().__init__(connection.account)
        self.inner = connection

    def prepare(self):
        require(self.inner.account is self.account, "changed connection")
        self.inner.prepare()

    def generate(self, req, wire, seconds, *, provider_cache, validator):
        require(
            validator is answer
            and provider_cache
            and self.inner.account is self.account,
            "changed validator or connection",
        )
        validate = Validation()
        result = self.inner.generate(
            req, wire, seconds, provider_cache=True, validator=validate
        )
        if result.get("fault") == "invalid" and result.get("phase") == "player-grammar":
            require(validate.detail is not None, "missing failure code")
            return dict(result, rejection=validate.detail)
        return result


def verified(req, result):
    rejected = result["fault"] == "invalid" and result.get("phase") == "player-grammar"
    require(("rejection" in result) == rejected, "unbound diagnostic")
    if rejected:
        detail = result["rejection"]
        require(
            type(detail) is dict
            and detail.keys() == {"code", "index", "slot"}
            and contract.diagnostic(**detail) == detail
            and (detail["code"] == "action-shape") == (type(req) is player.Request),
            "invalid diagnostic",
        )
    return _original_check(req, result)


_impl.answer = answer
_impl.verified = verified
encode, replay = _impl.encode, _impl.replay


class Runner(_impl.Runner):
    def __init__(self, book, capacity, connection):
        require(
            type(book) is budget.Book
            and book.store.binding["study"] == plan.STUDY
            and book.store.binding["slots"] == plan.PLAN["roster"],
            "foreign assignment ledger",
        )
        super().__init__(book, capacity, Checked(connection))
