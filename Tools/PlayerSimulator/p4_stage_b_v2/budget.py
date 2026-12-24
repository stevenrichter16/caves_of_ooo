"""Exercise the same one-shot ledger against a separate, fixture-only identity."""

from . import private

_impl = private("budget")
Book, Clock = _impl.Book, _impl.Clock
