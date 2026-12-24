"""Use the original strict budget. No service-gap waiver or fallback."""

from .inherit import reviewed

_impl = reviewed("budget")
Book, Clock, WATERMARK = _impl.Book, _impl.Clock, _impl.WATERMARK
