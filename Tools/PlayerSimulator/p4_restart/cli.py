"""No isolation launches or pilot retries. Keep the original health and accounting gates."""

from . import carry, frozen, operations

_entry = frozen("cli")
_default = _entry.perform


def perform(book, stage, *, attested=False):
    if stage == "carry":
        book.check()
        return carry.verified(book.store, archive=True)[0]
    if stage in operations.UNITS:
        with carry.for_products(book.store):
            return _default(book, stage, attested=attested)
    if stage in ("pilot", "frozen"):
        carry.confirmed(book.store)
    return _default(book, stage, attested=attested)


_entry.perform = perform
run, status = _entry.run, _entry.status
