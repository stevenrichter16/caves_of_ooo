"""Explicit owner controls. No arbitrary prompt, provider, study name, action or path."""

import argparse
import os
from contextlib import suppress

from campaign2.owner import REAUTH, UNLOCK, stop_on_fault
from phase4 import plan as proposal
from player_sim.storage import canonical, digest, read, require
from sixway.space import MIB

from . import (
    access,
    account,
    budget,
    engine,
    locks,
    operations,
    panel,
    pilot,
    plan,
    registration,
    store,
    usage,
)
from .vault import AppVault


def perform(book, stage, *, attested=False):
    st = book.store
    if stage.startswith("preflight"):
        store.Capacity(st).check("account-preflight", 8 * MIB)
        info = access.preflight(book)
        book.checked(str(os.getpid()), info)
        return info
    runner = access.connect(book)
    if stage == "pilot":
        usage.reading(st, "before-pilot")
        first = pilot.check(book, runner)
        require(first == pilot.check(book), "unverified pilot")
        return first
    if stage in operations.UNITS:
        engine.execute(runner, stage)
        if stage == "transfer":
            usage.reading(st, "after-pair")
        return book.summary()
    require(stage == "frozen", "unexpected stage")
    from .transfer import choices

    result = choices(runner, attested=attested)
    usage.reading(st, "after-final")
    runner.capacity.check("final", 128 * MIB)
    require(book.next is None and len(book.attempts) + len(book.skips) == 300, "incomplete roster")
    return result


def collect(book, stage, *, attested=False):
    st = book.store
    registration.allow(st, book, stage)
    journal = st.journal("events")
    with panel.visible(book):
        journal.write("begin", stage=stage, elapsed=book.elapsed())
        try:
            result = perform(book, stage, attested=attested)
            st.validate(idle=True)
            book.reconcile()
            book.check()
            engine.check_seals(st)
            journal.write(
                "done",
                stage=stage,
                elapsed=book.elapsed(),
                result=result,
                heads={
                    name: st.journal(name).head
                    for name in (
                        "assignments",
                        "usage",
                        "cleanup",
                        "readings",
                        "capacity",
                        "stability",
                        "review",
                    )
                },
            )
        except BaseException as error:
            with suppress(Exception):
                stop_on_fault(book, stage, error)
            raise
        if stage == "frozen":
            book.close("complete")
        return {
            "stage": stage,
            "result": result,
            "elapsed": round(book.elapsed(), 1),
            "spending": book.summary(),
        }


def status(st, book):
    done, active, blocked = registration.completed(st)
    summary = book.summary()
    roles = []
    for key in book.attempts:
        item = book.receipts.get(key)
        if item:
            receipt = read(st.home / "receipts" / (key + ".json"))
            require(
                digest(canonical(receipt)) == item["hash"]
                and receipt["packet"] == book.attempts[key]["payload"],
                "invalid receipt",
            )
            roles.append((key, receipt["result"], round(item["duration"] * 1000)))
        else:
            require(book.pending == key, "missing receipt")
            roles.append((key, None, None))
    capacity = store.Capacity(st)
    return {
        "usage": summary,
        "roles": proposal.usage(roles),
        "done": done,
        "active": active,
        "recovery": blocked,
        "peak": capacity.peak,
        "retained": sum(capacity.sample()[0].values()),
        "started": book.started["at"] if book.started else None,
        "closed": book.closure and book.closure["at"],
        "stopped": store.stopped(st.home),
    }


def recover(book):
    done, active, cause = registration.completed(book.store)
    require(
        not book.attempts and len(done) < 2 and not active and cause in REAUTH | UNLOCK,
        "no pending consent",
    )
    book.reconcile()
    book.check()
    session = account.Returning(book.vault, book.store.selected)
    if cause in REAUTH:
        panel.recover(book, session, cause)
    session.ready()
    book.store.journal("events").write("recovered", stage=plan.ORDER[len(done)], category=cause)
    return {"recovered": True, "inference": 0}


def run(args):
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "stage",
        choices=["plan", "status", "preview", "enroll", "stop", "recover", *plan.ORDER],
        nargs="?",
        default="plan",
    )
    parser.add_argument("--study", choices=[plan.STUDY])
    parser.add_argument("--owner-confirmed", action="store_true")
    parser.add_argument("--native-match", action="store_true")
    opt = parser.parse_args(args)
    stage = opt.stage
    if stage == "plan":
        return {"registered": plan.check(), "inference": 0, "order": plan.ORDER}
    require(
        opt.study == plan.STUDY
        and opt.owner_confirmed == (stage == "enroll")
        and (not opt.native_match or stage == "frozen"),
        "explicit command required",
    )
    if stage == "stop":
        store.stop(locks.HOME)
        return {"stopped": True}
    if stage == "enroll":
        return registration.enroll()
    offline = stage in ("status", "preview")
    with store.open_study(readonly=offline) as (st, closed, old):
        if stage == "preview":
            from .transfer import contrasts

            registration.verify(st, closed, old, live=False)
            done, active, blocked = registration.completed(st)
            book = budget.Book(st)
            require(
                done == list(plan.ORDER[:-1])
                and not active
                and not blocked
                and not book.closure
                and book.index == 264,
                "no pending frozen comparison",
            )
            scenes, schedule, reason = contrasts(book)
            return {
                "eligible_for_reading": bool(schedule),
                "reason": reason,
                "requests": 0,
                "views": [schedule[12 * i][0]["views"] for i in range(len(scenes))],
                "notes": [
                    [s.life.state.beliefs[j]["proposition"] for j in (s.target, s.unrelated)]
                    for s in scenes[:1]
                ],
            }
        if offline:
            return status(st, budget.Book(st))
        registration.verify(st, closed, old)
        book = budget.Book(st, vault=AppVault())
        if stage == "recover":
            return recover(book)
        return collect(book, stage, attested=opt.native_match)
