"""Study wall time starts with the pilot intent. Idle sign-in time precedes it."""

from datetime import UTC, datetime

from player_sim.storage import require
from sixway.experiment import log as log

from ..plan import LIMITS


def elapsed(store):
    journal = store.journal("usage").items
    if not journal:
        return 0
    return (datetime.now(UTC) - datetime.fromisoformat(journal[0]["utc"])).total_seconds()


def require_time(store, margin=0):
    store.running()
    require(0 <= elapsed(store) < LIMITS["seconds"] - margin, "study time exhausted")


def announce(book, stage, **stats):
    print(stage, stats, "reserved", len(book.attempts), flush=True)
