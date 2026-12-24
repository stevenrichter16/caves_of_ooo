"""Original one-shot ledger under the new grant, including its own protected watermark."""

from .inherit import reviewed

_impl = reviewed("budget")
Book, Clock, WATERMARK = _impl.Book, _impl.Clock, _impl.WATERMARK
