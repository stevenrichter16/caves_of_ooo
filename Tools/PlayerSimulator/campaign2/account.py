"""Reuse the simulator's one verified registration. No profile enumeration or OAuth on return."""

import re
import uuid
from dataclasses import asdict, dataclass

from player_sim.storage import canonical, digest
from sixway.experiment import log
from subscription import network, session
from subscription.network import Halt

SELECTION = "simulator-selection-v1"


@dataclass(frozen=True)
class Selected:
    label: str
    binding: str

    def __post_init__(self):
        if not (
            type(self.label) is str
            and re.fullmatch(r"account-[1-9][0-9]?", self.label)
            and type(self.binding) is str
            and re.fullmatch("[a-f0-9]{64}", self.binding)
        ):
            raise Halt("selection-missing")

    @classmethod
    def historical(cls, closed):
        controls = log(closed, "controls")
        choices = {cls(e["label"], e["binding"]) for e in controls}
        if len(choices) != 1:
            raise Halt("choose-profile")
        return choices.pop()


class Returning(session.Session):
    """Never create a host, register a new client or infer identity from an email.

    Caller owns the historical and shared account locks until dispatch returns.
    """

    def __init__(self, vault, expected):
        saved = vault.get(SELECTION)
        if saved is not None and saved != asdict(expected):
            raise Halt("choose-profile")
        host = vault.get("host")
        if not host:
            raise Halt("host-missing")
        try:
            self.host = host["id"]
            if uuid.UUID(self.host).urn != self.host:
                raise ValueError
        except (TypeError, ValueError, KeyError, AttributeError):
            raise Halt("host-invalid") from None
        self.vault, self.label = vault, expected.label
        self.selected = expected
        self._data = vault.get(self.label)
        self.generation = 0
        if not self._data:
            raise Halt("registration-missing")
        self.matches(self._data)
        if saved is None:
            vault.put(SELECTION, asdict(expected), create=True)
        self.unchanged()

    def matches(self, item):
        client = item.get("client")
        sub = item.get("sub")
        if (
            item.get("host") != self.host
            or not session.issued(client)
            or type(sub) is not str
            or not sub
            or digest(canonical([self.host, sub, client])) != self.selected.binding
        ):
            raise Halt("account-changed")

    def unchanged(self):
        if (
            self.vault.get("host") != {"id": self.host}
            or self.vault.get(SELECTION) != asdict(self.selected)
            or self.vault.get(self.label) != self._data
        ):
            raise Halt("account-changed")
        self.matches(self._data)

    def _save(self, item):
        self.matches(item)
        self.unchanged()
        super()._save(item)
        self.unchanged()

    def ready(self):
        self.unchanged()
        if self._data.get("rotating"):
            raise Halt("renewal-uncertain")
        if not self.connected:
            raise Halt("disconnected")
        scopes = self._data.get("scopes")
        if type(scopes) is not list or not session.allowed(scopes):
            raise Halt("consent-missing")
        if not self._data.get("refresh"):
            raise Halt("renewal-missing")

    def access(self, *, refresh=True):
        self.ready()
        try:
            token = super().access(refresh=refresh)
        except Halt as error:
            if error.category == "invalid-grant":
                raise Halt("revoked") from None
            if self.connected and not self.enabled:
                raise Halt("consent-missing") from None
            raise
        self.ready()
        return token


def preflight(account):
    """The only automatic start path. Discovery can perform one serialized renewal."""
    account.ready()
    before = account.generation
    connection = network.Connection(account)
    slug = connection.discover()
    account.ready()
    return connection, dict(
        session="renewed" if account.generation > before else "reused",
        model=slug,
        browser_launches=0,
        inference=0,
        owner_action=None,
    )
