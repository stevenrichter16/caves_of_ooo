"""One predeclared pilot and one fresh free life. No retry or override endpoint."""

import argparse
from contextlib import suppress

from campaign2.owner import fault
from player_sim.storage import require
from sixway import space
from sixway.experiment import log

from . import (
    access,
    budget,
    carry,
    closeout,
    locks,
    pilot,
    plan,
    private,
    registration,
    store,
)
from .vault import AppVault

_base = private("cli")
_base.proposal = plan
_early = _base.perform


def perform(book, stage, *, attested=False):
    require(not attested, "unexpected attestation")
    if stage == "carry":
        book.check()
        return carry.verify(book.store)
    if stage == "life-free":
        with carry.for_products(book.store):
            runner = access.connect(book)
            closeout.execute(runner, stage)
        require(
            book.next is None
            and not book.pending
            and not book.fault
            and len(book.attempts) == len(book.receipts)
            and len(book.attempts) + len(book.skips) == len(plan.SLOTS),
            "unfinished life",
        )
        return book.summary()
    require(stage in (*plan.ORDER[:2], "pilot"), "unknown task")
    if stage == "pilot":
        carry.confirmed(book.store)
    return _early(book, stage)


_base.perform = perform


def past(st, book, stage):
    if stage == "status":
        return _base.status(st, book)
    if book.fault:
        require(stage == "audit", "incomplete study")
        return closeout.halted(st)
    if stage == "preliminary":
        return closeout.completed(book)[1]
    require(
        stage in ("audit", "timeline")
        and book.closure
        and book.closure["reason"] == "complete",
        "study still open",
    )
    run, _ = closeout.completed(book)
    require(
        [pilot.check(book)]
        == [
            r["data"]["result"]
            for r in st.journal("events").items
            if r["kind"] == "done" and r["data"]["stage"] == "pilot"
        ],
        "different pilot",
    )
    if stage == "timeline":
        from .analysis import timeline

        return timeline(book, run)
    return _base.status(st, book)


def run(args):
    parser = argparse.ArgumentParser()
    offline = ("status", "preliminary", "audit", "timeline")
    parser.add_argument(
        "stage",
        nargs="?",
        default="plan",
        choices=("plan", "stop", "enroll", "close", *offline, *plan.ORDER),
    )
    parser.add_argument("--study", choices=[plan.STUDY])
    parser.add_argument("--owner-confirmed", action="store_true")
    opt = parser.parse_args(args)
    stage = opt.stage
    if stage == "plan":
        return {
            "registered": plan.check(),
            "order": plan.ORDER,
            "inference": 0,
            "design": plan.report(),
        }
    require(
        opt.study == plan.STUDY and opt.owner_confirmed == (stage == "enroll"),
        "explicit registered operation required",
    )
    if stage == "stop":
        store.stop(locks.HOME)
        return {"stopped": True}
    if stage == "enroll":
        return registration.enroll(owner_confirmed=opt.owner_confirmed)
    readonly = stage in offline
    with store.open_study(readonly=readonly) as (st, closed, old):
        registration.verify(st, closed, old, live=not readonly)
        book = budget.Book(st, vault=None if readonly else AppVault())
        if readonly:
            return past(st, book, stage)
        book.reconcile()
        require(not book.closure, "grant closed")
        try:
            if stage == "close":
                closeout.completed(book)
                book.check()
                require(
                    [e["unit"] for e in log(st, "closed")] == ["life-free"]
                    and sum(store.Capacity(st).sample()[0].values()) <= space.TARGET,
                    "unverified closure or retention",
                )
                book.close("complete")
                book.reconcile()
                return book.summary()
            return _base.collect(book, stage)
        except BaseException as exc:
            if not book.closure:
                with suppress(Exception):
                    book.close(fault(exc)["category"])
            raise
