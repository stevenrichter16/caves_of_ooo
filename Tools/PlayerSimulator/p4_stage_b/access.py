"""Only the selected returning connection. No retry of discovery or generation."""

from subscription.network import Connection

from . import account, dispatch, store


def connect(book):
    session = account.Returning(book.vault, book.store.selected)
    session.ready()
    space = store.Capacity(book.store)

    def guard():
        book.check()
        book.reconcile()
        session.ready()

    space.guard, space.book = guard, book
    return dispatch.Runner(book, space, Connection(session))


def preflight(book):
    book.check(25)
    book.reconcile()
    _, result = account.preflight(account.Returning(book.vault, book.store.selected))
    return result
