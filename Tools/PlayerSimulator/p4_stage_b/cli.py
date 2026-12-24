"""Explicit single-use stages. Never select a different player, model or route."""

import argparse
from contextlib import suppress

from campaign2.owner import fault
from player_sim.storage import canonical, digest, read, require
from sixway import space
from sixway.experiment import log

from . import (
    budget,
    carry,
    engine,
    locks,
    pilot,
    plan,
    private,
    registration,
    reports,
    store,
)
from .vault import AppVault

_base = private("cli")
_perform = _base.perform


def perform(book, stage, *, attested=False):
    if stage == "carry":
        book.check()
        return carry.verify(book.store)
    if stage == "pilot":
        carry.confirmed(book.store)
    if stage == "life-free":
        with carry.for_products(book.store):
            result = _perform(book, stage)
        require(
            book.next is None
            and len(book.attempts) + len(book.skips) == 66
            and not book.pending
            and not book.fault,
            "incomplete life accounting",
        )
        return result
    require(stage in plan.ORDER[:2] + ("pilot",), "unknown task")
    return _perform(book, stage)


_base.perform = perform


def complete(st, book):
    require(
        registration.completed(st) == (list(plan.ORDER), None, None)
        and not book.pending
        and not book.next
        and not book.fault
        and len(book.attempts) + len(book.skips) == 66
        and len(book.attempts) == len(book.receipts),
        "incomplete or interrupted study",
    )
    last = st.journal("events").items[-1]["data"]
    require(
        all(st.journal(k).head == v for k, v in last["heads"].items() if k != "usage"),
        "changed stage seals",
    )
    require(
        (st.journal("usage").items[-1]["previous"] if book.closure else book.log.head)
        == last["heads"]["usage"],
        "changed usage seal",
    )
    run, _ = engine.sealed(st, "life-free", plan.LIFE)
    data = reports.preliminary(book, run)
    (release,) = st.journal("review").items
    require(
        release["kind"] == "early"
        and release["data"]["seal"] == digest(canonical(data))
        and read(st.home / "records" / (data["session"] + ".json")) == data,
        "unverified preliminary report",
    )
    return run, data


def run(args):
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "stage",
        nargs="?",
        default="plan",
        choices=[
            "plan",
            "enroll",
            "stop",
            "status",
            "preliminary",
            "close",
            "audit",
            "timeline",
            *plan.ORDER,
        ],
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
        "explicit operation required",
    )
    if stage == "stop":
        store.stop(locks.HOME)
        return {"stopped": True}
    if stage == "enroll":
        return registration.enroll(owner_confirmed=opt.owner_confirmed)
    offline = stage in ("status", "preliminary", "audit", "timeline")
    with store.open_study(readonly=offline) as (st, closed, old):
        registration.verify(st, closed, old, live=not offline)
        book = budget.Book(st, vault=None if offline else AppVault())
        if stage == "status":
            return _base.status(st, book)
        if stage == "preliminary":
            return complete(st, book)[1]
        if stage in ("audit", "timeline"):
            require(
                book.closure and book.closure["reason"] == "complete",
                "collection still open",
            )
            run, _ = complete(st, book)
            require(
                pilot.check(book)
                == next(
                    r["data"]["result"]
                    for r in st.journal("events").items
                    if r["kind"] == "done" and r["data"]["stage"] == "pilot"
                ),
                "changed compatibility proof",
            )
            require(
                engine.check(st, "life-free", book) == "verified before removal",
                "unverified export",
            )
            if stage == "timeline":
                from .analysis import timeline

                return timeline(book, run)
            return _base.status(st, book)
        book.reconcile()
        require(not book.closure, "grant closed")
        if stage == "close":
            complete(st, book)
            book.check()
            require(
                [e["unit"] for e in log(st, "closed")] == ["life-free"]
                and [
                    r["data"]["unit"]
                    for r in st.journal("cleanup").items
                    if r["kind"] == "retired"
                ]
                == ["life-free"]
                and sum(store.Capacity(st).sample()[0].values()) <= space.TARGET,
                "retirement or storage",
            )
            book.close("complete")
            book.reconcile()
            return book.summary()
        try:
            return _base.collect(book, stage)
        except BaseException as exc:
            # No reauthentication stage and no retry under this grant.
            if not book.closure:
                with suppress(Exception):
                    book.close(fault(exc)["category"])
            raise
