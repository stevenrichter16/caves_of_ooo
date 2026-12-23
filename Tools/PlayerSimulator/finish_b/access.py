"""Renew only the saved simulator session. Backoff is confined to GET /models."""

import time

from subscription import network
from subscription.network import Halt

from . import account, budget, dispatch, store

TEMPORARY = budget.TEMPORARY


class Discovery(network.Connection):
    def __init__(self, session, book):
        super().__init__(session)
        self.book = book

    def discover(self):
        # Never repeat a token exchange or a generation. Check the grant and
        # account again after a short interruption. Back off at most twice.
        for delay in (0, 4, 10):
            if delay:
                self.book.catalog_check(delay + 25)
                self.book.store.journal("assignments").write(
                    "catalog-wait", code=TEMPORARY, seconds=delay, inference=0
                )
                time.sleep(delay)
            self.book.catalog_check(25)
            self.book.reconcile()
            self.account.ready()
            # Finish any serialized rotation outside the recovery block.
            token = self.account.access()
            try:
                catalog = network.request("models", token=token)
            except Halt as error:
                if (
                    delay == 10
                    or error.category != "auth-unavailable"
                    or error.error.get("status") != 503
                    or error.error.get("code") != TEMPORARY
                ):
                    raise
                self.account.ready()
                continue
            models = catalog.get("models")
            if type(models) is not list or not any(
                type(item) is dict
                and item.get("slug") == network.MODEL
                and item.get("visibility") == "list"
                for item in models
            ):
                raise Halt("astra-unavailable")
            self._visible_until = min(self.account.expiry - 120, time.time() + 900)
            self._visible_generation = self.account.generation
            return network.MODEL
        raise Halt("catalog-unavailable")


class Runner(dispatch.Runner):
    def decide(self, slot, public, **context):
        try:
            return super().decide(slot, public, **context)
        except Halt as error:
            if error.category != "auth-unavailable" or not self.book.isolated(slot.id):
                raise
        # The response already consumed the position. Only a separate model
        # listing is allowed while stopped, and never another POST for this slot.
        book = self.book
        book.catalog_check(budget.COOLDOWN + 90)
        book.reconcile()
        print("Temporary 503, no action. Checking subscription after cooldown.", flush=True)
        time.sleep(budget.COOLDOWN)
        model = self.connection.discover()
        self.connection.account.ready()
        book.write("catalog-recovered", slot=slot.id, model=model, inference=0)
        book.check()
        self.capacity.check("withheld", 32 * 1024**2)
        return None


def connect(book):
    session = account.Returning(book.vault, book.store.selected)
    session.ready()
    capacity = store.Capacity(book.store)

    def guard():
        book.check()
        book.reconcile()
        session.ready()

    capacity.guard = guard
    capacity.book = book
    return Runner(book, capacity, Discovery(session, book))


def preflight(book):
    runner = connect(book)
    connection = runner.connection
    session = connection.account
    before = session.generation
    slug = connection.discover()
    session.ready()
    return dict(
        session="renewed" if session.generation > before else "reused",
        model=slug,
        browser_launches=0,
        inference=0,
        owner_action=None,
    )
