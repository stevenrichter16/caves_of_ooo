"""Explicit, finite Mac-only controls. No scheduler, registration or retry endpoint."""

import os
from contextlib import suppress
from pathlib import Path

from player_sim.storage import require
from sixway.space import MIB
from subscription import network
from subscription.network import Halt

from . import (
    account,
    budget,
    contract,
    dispatch,
    engine,
    operations,
    panel,
    plan,
    registration,
    stimuli,
    store,
    usage,
)
from .vault import AppVault

REAUTH = {"auth", "revoked", "renewal-missing", "renewal-uncertain", "consent-missing", "expired"}
UNLOCK = {"keychain-locked", "keychain-denied"}


def fault(error):
    if isinstance(error, Halt):
        category = error.category
    elif isinstance(error, KeyboardInterrupt):
        category = "operator-interrupt"
    else:
        category = "infrastructure"
    trace = []
    ptr = error.__traceback__
    while ptr:
        frame = ptr.tb_frame
        path = Path(frame.f_code.co_filename)
        if "PlayerSimulator" in path.parts and path.suffix == ".py":
            trace.append([path.name, frame.f_code.co_name, ptr.tb_lineno])
        ptr = ptr.tb_next
    return dict(category=category, location=trace[-6:], reason=network.error_type(error))


def phases(cmd, next_stage, unit=None):
    available = {
        "pilot": ("pilot",),
        "isolate": ("isolation",),
        "register-images": ("stimuli",),
        "setup": registration.SETUP,
        "fixed": ("notice", "crop"),
        "play": registration.PLAY,
    }
    if cmd == "preflight":
        require(next_stage in registration.ORDER[:2], "preflight not assigned")
        return (next_stage,)
    names = available[cmd]
    require(next_stage in names and (not unit or unit == next_stage), "wrong next operation")
    return (unit,) if unit else names[names.index(next_stage) :]


def stop_on_fault(book, stage, error):
    st = book.store
    info = fault(error)
    preflight = stage in registration.ORDER[:2] and not book.attempts
    if preflight and info["category"] in REAUTH | UNLOCK:
        st.journal("events").write("recovery-needed", stage=stage, **info)
        return
    st.journal("events").write("halt", stage=stage, **info)
    if book.started and not book.closure:
        book.close(info["category"])


def connect(book):
    session = account.Returning(book.vault, book.store.selected)
    session.ready()
    cloud = network.Connection(session)
    space = store.Capacity(book.store)

    def guard():
        book.check()
        book.reconcile()
        session.ready()

    space.guard = guard
    return dispatch.Runner(book, space, cloud)


def perform(book, stage, runner, layout):
    st = book.store
    if stage.startswith("preflight"):
        initial = store.Capacity(st)
        initial.check("account-preflight", 8 * MIB)
        session = account.Returning(book.vault, st.selected)
        _, info = account.preflight(session)
        book.checked(str(os.getpid()), info)
        return info
    if stage == "stimuli":
        space = store.Capacity(st, guard=book.check)
        space.check("stimuli", 256 * MIB)
        return stimuli.freeze(st, layout)
    space = runner.capacity
    runner.ready()
    if stage == "pilot":
        usage.reading(st, "before-pilot")
        first = plan.SLOTS[0]
        req, value = runner.decide(first, contract.pilot())
        require(len(contract.actions(req, value)) == 1, "missing action")
        dispatch.replay(book, first, contract.pilot())
        return dict(valid=True, keyboard=False)
    if stage in operations.UNITS:
        engine.execute(runner, stage)
        if stage == "life-w1":
            usage.reading(st, "between-pairs")
    elif stage in ("notice", "crop"):
        space.check(stage, 96 * MIB)
        stimuli.fixed(runner, 1 if stage == "notice" else 2)
        if stage == "crop":
            usage.reading(st, "after-fixed")
    else:
        raise Halt("unregistered")
    if stage == registration.ORDER[-1]:
        usage.reading(st, "after-final")
        space.check("final", 128 * MIB)
    return book.summary()


def batches(book, selected, layout=None):
    st = book.store
    journal = st.journal("events")
    runner = None
    result = None
    for stage in selected:
        registration.allow(st, book, stage)
        st.running()
        journal.write(
            "begin",
            stage=stage,
            elapsed=book.elapsed(),
            at=book.clock.wall(),
            ticks=book.clock.ticks(),
        )
        try:
            if not book.started:
                require(stage == "preflight-1", "late start")
                book.start(journal.items[0]["data"])
            book.check()
            book.reconcile()
            if stage not in (*registration.ORDER[:2], "stimuli") and runner is None:
                runner = connect(book)
            result = perform(book, stage, runner, layout)
            book.reconcile()
            book.check()
            st.validate(idle=True)
            journal.write(
                "done",
                stage=stage,
                elapsed=book.elapsed(),
                result=result,
                heads={
                    name: st.journal(name).head
                    for name in ("assignments", "usage", "cleanup", "readings", "capacity")
                },
            )
            print(
                "Validated",
                stage,
                "operations",
                len(book.attempts),
                "skipped",
                len(book.skips),
                flush=True,
            )
        except BaseException as error:
            with suppress(Exception):
                stop_on_fault(book, stage, error)
            raise
    if selected[-1] == registration.ORDER[-1]:
        book.close("complete")
        return book.summary()
    return result


def recovery(book, command):
    st = book.store
    done, active, blocked = registration.completed(st)
    require(
        not active and blocked and not book.attempts and not book.closure, "no recovery pending"
    )
    if book.started:
        book.reconcile()
    else:
        require(blocked in UNLOCK and not done, "missing grant clock")
        book.start(st.journal("events").items[0]["data"])
    book.check()
    session = account.Returning(book.vault, st.selected)
    if command == "recover":
        require(blocked in REAUTH, "no consent issue")
        panel.recover(book, session, blocked)
    else:
        require(blocked in UNLOCK, "no access issue")
        session.unchanged()
    st.journal("events").write("recovered", stage=registration.ORDER[len(done)], category=blocked)
    return dict(recovered=True, inference=0)


def run(options):
    if options.cmd == "enroll":
        return registration.enroll()
    registration.mac()
    with store.open_study() as (st, closed, old):
        if options.cmd == "disconnect":
            require(budget.Book(st).closure, "close grant first")
            session = account.Returning(AppVault(), st.selected)
            return dict(disconnected=True, revoke_confirmed=session.disconnect())
        registration.verify(st, closed, old)
        require(st.enrollment["revision"] == registration.current(), "changed runner revision")
        if options.cmd == "settle-stop":
            book = budget.Book(st, vault=AppVault())
            require(book.started and not book.closure and store.stopped(st.home), "no pending stop")
            book.close("owner-stop")
            return book.summary()
        st.running()
        snapshot = budget.Book(st)
        require(not snapshot.closure, "grant closed")
        if options.cmd in ("recover", "unlocked"):
            return recovery(budget.Book(st, vault=AppVault()), options.cmd)
        jobs = phases(options.cmd, registration.next_stage(st), getattr(options, "unit", None))
        registration.allow(st, snapshot, jobs[0])
        book = budget.Book(st, vault=AppVault())
        layout = None
        if options.cmd == "register-images":
            layout = {k: getattr(options, k) for k in plan.CASES}
        with panel.visible(book):
            return batches(book, jobs, layout)
