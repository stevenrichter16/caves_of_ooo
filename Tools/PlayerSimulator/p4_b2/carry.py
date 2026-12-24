"""Validate the closed prefix without granting its missing release or reusing its attempts."""

from contextlib import contextmanager

from p4_stage_b import budget as old_budget
from p4_stage_b import plan as old_plan
from p4_stage_b import store as old_store
from player_sim.storage import canonical, digest, require
from Review import p4_stage_b as historical
from sixway.experiment import log
from starter_b import domain, shutdown

from . import engine, plan, private

_prior = private("predecessors")


def anchor(prev):
    prev.validate(idle=True)
    require(
        prev.binding["study"] == old_plan.STUDY
        and prev.enrollment["revision"] == historical.RELEASE
        and prev.enrollment["code"] == old_store.fingerprint()
        and digest(canonical({k: prev.journal(k).head for k in prev.journals}))
        == historical.HEADS
        and not log(prev, "post-exit"),
        "different historical record",
    )
    book = old_budget.Book(prev)
    require(
        book.closure
        and book.fault == "invalid"
        and not book.pending
        and book.summary()["remaining"] == 0
        and len(book.receipts) == len(book.attempts) == 6,
        "unverified closed grant",
    )


def previous(prev):
    anchor(prev)
    _prior.previous(prev.restart)
    saved, trials = shutdown.recover(prev.journal("stability"))
    require(len(saved) == len(trials) == 2, "incomplete predecessor products")
    domain.protect(saved)
    return saved


def verify(st):
    previous(st.previous)
    return _prior.verify(st)


def confirmed(st):
    previous(st.previous)
    _prior.confirmed(st)


@contextmanager
def for_products(st):
    saved = previous(st.previous)
    core = engine._core
    with _prior.for_products(st):
        original = core.run_one

        def protect(runner, unit, folder, apps, job, app):
            require(
                runner.store is st
                and unit == "life-free"
                and st.binding["study"] == plan.STUDY,
                "unassigned product",
            )
            domain.protect(saved)
            domain.unique([*(s["app"] for s in saved.values()), *apps])
            result = original(runner, unit, folder, apps, job, app)
            domain.protect(saved)
            return result

        core.run_one = protect
        try:
            yield
        finally:
            core.run_one = original
