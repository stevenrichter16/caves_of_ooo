"""Keep the registered endpoints. A render-divergent life cannot score a paired result."""

from .inherit import reviewed

_original = reviewed("evaluation")


def __getattr__(name):
    return getattr(_original, name)


def report(stats):
    text = _original.report(stats).decode().replace("# Starter A", "# Starter B", 1)
    return (
        text + "\nExploratory lives with image discrepancies are excluded from paired endpoints.\n"
    ).encode()
