"""Keep the five qualified starts and both closed grants under their original locks."""

from contextlib import contextmanager

from p4_restart import budget as old_budget
from player_sim.storage import require
from Review import p4_restart_report as restart
from starter_b import domain, shutdown

from . import engine, private

_base = private("carry")


def previous(prior):
    book = old_budget.Book(prior)
    require(
        restart.anchor(prior) == restart.HEADS
        and prior.enrollment["revision"] == restart.RELEASE
        and book.closure
        and not book.pending
        and book.summary()["remaining"] == 0,
        "unverified restart closure",
    )
    _base.host(prior.prior)
    saved, trials = shutdown.recover(prior.journal("stability"))
    require(len(saved) == len(trials) == 9, "missing protected restart products")
    domain.protect(saved)
    return saved


def verify(st):
    previous(st.restart)
    return _base.verified(st, archive=True)[0]


@contextmanager
def for_products(st):
    saved = previous(st.restart)
    core = engine._core
    with _base.for_products(st):
        run = core.run_one

        def protected(runner, unit, folder, apps, job, app):
            require(unit == "life-free", "unregistered export")
            domain.protect(saved)
            domain.unique([*(s["app"] for s in saved.values()), *apps])
            result = run(runner, unit, folder, apps, job, app)
            domain.protect(saved)
            return result

        core.run_one = protected
        try:
            yield
        finally:
            core.run_one = run


def confirmed(st):
    _base.confirmed(st)
    previous(st.restart)
