"""Use the reviewed v4 fault and shutdown path on the new registration and role IDs."""

from . import engine, play, private, registration, reports, shutdown

_core = private("closeout")
_core.registration = registration
_core.reports = reports
_core.shutdown = shutdown
engine.play = play


def execute(runner, unit):
    return _core.execute(runner, unit, engine)


def halted(st):
    return _core.halted(st, engine)


def completed(book):
    # The original completion path and the v4 release must agree. A halt never
    # qualifies for completion, even if the products have both exited.
    from player_sim.storage import require
    from sixway.experiment import log

    st = book.store
    run, played, cards = _core.exit_evidence(book, engine)
    require(
        not book.fault
        and not book.pending
        and not book.next
        and played["end"] != "safety-stop"
        and not cards["incomplete"]
        and len(book.attempts) == len(book.receipts)
        and len(book.attempts) + len(book.skips) == len(_core.plan.SLOTS)
        and registration.completed(st) == (list(_core.plan.ORDER), None, None),
        "incomplete life",
    )
    done = st.journal("events").items[-1]
    usage = book.log.items[-1]["previous"] if book.closure else book.log.head
    require(
        done["kind"] == "done"
        and done["data"]["stage"] == _core.UNIT
        and all(
            (usage if k == "usage" else st.journal(k).head) == v
            for k, v in done["data"]["heads"].items()
        )
        and st.journal("assignments").items[-1]["kind"] == "post-exit"
        and log(st, "post-exit") == [_core._release(st, usage, done["previous"])],
        "changed release or stage seal",
    )
    return run, cards
