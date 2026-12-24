"""Verify the product exit independently of whether the study succeeded.

There is no recovery writer. Only the original, in-flight call can record an exit.
A halt never becomes a completed stage or enables a new choice.
"""

from contextlib import suppress
from types import FunctionType, SimpleNamespace

from campaign2.owner import fault
from p4_stage_b import cli as prior_cli
from p4_stage_b import registration, reports
from player_sim.storage import canonical, digest, read, require, rows
from sixway.experiment import log
from starter_b import shutdown
from subscription.network import Halt

from . import budget, dispatch, operations, pilot, plan, play

UNIT = "life-free"


def exit_evidence(book, engine):
    """Require the entire registered export, both ordered releases and the sealed cards."""
    st = book.store
    st.validate(idle=True)
    expected = [(UNIT, n) for n in operations.order(UNIT)]
    require(
        [e["unit"] for e in log(st, "opened")]
        == [e["unit"] for e in log(st, "closed")]
        == [UNIT]
        and [(e["unit"], e["run"]) for e in log(st, "launch")] == expected
        and [(e["unit"], e["run"]) for e in log(st, "exit")] == expected
        and [
            e["data"]["unit"]
            for e in st.journal("cleanup").items
            if e["kind"] == "retired"
        ]
        == [UNIT],
        "incomplete product evidence",
    )
    shutdown.order_check(st.journal("stability"), expected)
    require(
        engine.check(st, UNIT, book) == "verified before removal", "unverified archive"
    )
    run, data = engine.sealed(st, UNIT, plan.LIFE)
    cards = reports.preliminary(book, run)
    (release,) = st.journal("review").items
    require(
        release["kind"] == "early"
        and release["data"]
        == {"session": cards["session"], "seal": digest(canonical(cards))}
        and read(st.home / "records" / (cards["session"] + ".json")) == cards,
        "unverified report",
    )
    return run, data["played"], cards


def _release(st, usage, events):
    return {
        "unit": UNIT,
        "head": st.journal("stability").head,
        "worlds": None,
        "usage": usage,
        "begin": events,
        "retirement": st.journal("cleanup").head,
        "review": st.journal("review").head,
    }


def execute(runner, unit, engine):
    """Run the reviewed unit inside its guard. Let a settled fault exit the guard normally.

    The inner engine checks the faulted book after retirement. Defer only that
    terminal exception until the guard has verified no pending product and the
    archived exit has passed replay. All dispatch gates stay active throughout.
    """
    st, book = runner.store, runner.book
    require(
        unit == UNIT
        and book.store is st
        and type(book) is budget.Book
        and st.binding["study"] == plan.STUDY
        and engine.play is play
        and not log(st, "opened")
        and not log(st, "post-exit")
        and st.journal("events").items[-1]["kind"] == "begin"
        and registration.completed(st) == (list(plan.ORDER[:-1]), unit, None)
        and book.next == plan.SLOTS[2],
        "foreign or interrupted execution",
    )
    book.check()
    engine.check_seals(st)
    st.admit_launch = engine._prior.admit
    guard = shutdown.Guard(
        engine._core, st, runner.capacity, unit, st.enrollment["settling"]
    )
    terminal = None
    with guard.install():
        try:
            engine._core.execute(runner, unit)
        except Halt as error:
            if (
                not book.fault
                or book.fault != error.category
                or book.closure
                or book.pending
            ):
                raise
            terminal = error
    book.reconcile()
    _, played, _ = exit_evidence(book, engine)
    require(
        bool(terminal) == bool(book.fault) == (played["end"] == "safety-stop")
        and not log(st, "post-exit"),
        "unresolved unit",
    )
    st.journal("assignments").write(
        "post-exit", **_release(st, book.log.head, st.journal("events").head)
    )
    engine.check_seals(st)
    if terminal:
        raise terminal
    book.check()


def _bound(fn, **names):
    # Same stage order, head checks, panel, fault recorder and ledger closure as
    # Stage B. Supply the v4 pilot and engine privately, never mutate v1 globals.
    copy = FunctionType(
        fn.__code__,
        dict(fn.__globals__, **names),
        fn.__name__,
        fn.__defaults__,
        fn.__closure__,
    )
    copy.__kwdefaults__ = fn.__kwdefaults__
    return copy


def collect(runner, *, engine, panel):
    """Only the final unit. A caller supplies the isolated runtime, never a path or an account."""

    def perform(book, stage, *, attested):
        require(book is runner.book and not attested, "unexpected runner")
        # This offline runtime supplies fixture domains. The outer product
        # protection boundary remains mandatory even when a response halts.
        with engine.for_products(book.store):
            execute(runner, stage, engine)
        require(
            not book.next
            and not book.pending
            and not book.fault
            and len(book.attempts) + len(book.skips) == len(plan.SLOTS),
            "unfinished unit",
        )
        return book.summary()

    book = runner.book
    require(
        type(runner) is dispatch.Runner
        and type(book) is budget.Book
        and book.store.binding["study"] == plan.STUDY
        and book.store.binding["slots"] == plan.PLAN["roster"],
        "wrong fixture ledger",
    )
    allow = _bound(registration.allow, plan=plan, pilot=pilot)
    invoke = _bound(
        prior_cli._base.collect,
        registration=SimpleNamespace(allow=allow),
        panel=panel,
        engine=engine,
        perform=perform,
    )
    try:
        return invoke(book, UNIT)
    except BaseException as exc:
        # Match the original outer fail-stop if admission or the panel fails
        # before the stage's own fault handler starts.
        if not book.closure:
            with suppress(Exception):
                book.close(fault(exc)["category"])
        raise


def _terminal_cause(book, key):
    """Use the receipt summary verified by exit_evidence against the sealed reply.

    Book.apply counts the final tokens before checking limits. A later close can
    set a reason by itself, so it cannot prove that a healthy reply was withheld.
    Keep the historical reader's strict receipt-fault comparison unchanged.
    """
    final = book.receipts[key]
    if type(book) is not budget.Book or final["fault"] is not None:
        return final["fault"]
    tokens = final["tokens"]
    if (
        tokens is None
        or tokens > plan.LIMITS["per_response_tokens"]
        or book.known > plan.LIMITS["known_tokens"]
    ):
        return "usage-monitor"
    if final["duration"] > plan.LIMITS["operation_seconds"]:
        return "timeout"
    return None


def stopped_prefix(book, engine, proof):
    """Read-only accounting for one failed final response, including the last committed prefix."""
    st = book.store
    last = st.journal("events").items[-1]
    require(
        book.closure
        and not book.pending
        and not book.skips
        and book.closure["reason"] == book.fault == last["data"].get("category")
        and book.fault
        and book.fault != "complete"
        and last["kind"] == "halt"
        and registration.completed(st) == (list(plan.ORDER[:-1]), UNIT, None)
        and book.summary()["remaining"] == 0
        and list(book.attempts) == list(book.receipts)
        and len(book.attempts) >= 3,
        "unreconciled halt",
    )
    pilot_proofs = [
        r["data"]["result"]
        for r in st.journal("events").items
        if r["kind"] == "done" and r["data"]["stage"] == "pilot"
    ]
    require([proof.check(book)] == pilot_proofs, "different compatibility result")
    run, played, cards = exit_evidence(book, engine)
    key = next(reversed(book.receipts))
    tape = rows(run / "player/events.jsonl")
    slot = plan.BY_ID[key]
    committed = [e["slot"] for e in tape if e["event"] == "commit"]
    decisions = [e["slot"] for e in tape if e["event"] == "decision"]
    delivered = [e["slot"] for e in tape if e["event"] == "settled"]
    earlier = plan.SLOTS[2 : len(book.receipts) - 1]
    require(
        played["end"] == "safety-stop"
        and cards["incomplete"]
        and tape[-1]["event"] == "withheld"
        and tape[-1]["slot"] == key
        and slot.origin == plan.LIFE
        and played["attempted"] == slot.step == len(cards["cards"])
        and played["delivered"] == len(delivered)
        and _terminal_cause(book, key) == book.fault
        and committed == [s.id for s in earlier if s.role == "update"]
        and decisions == delivered == [s.id for s in earlier if s.role == "action"]
        and [e["slot"] for e in tape if e["event"] == "intent"] == committed
        and [e["slot"] for e in tape if e["event"] == "memory"] == committed
        and [e["slot"] for e in log(st, "memory-intent")] == committed,
        "incomplete or changed halted prefix",
    )
    return {
        "completed": False,
        "ledger_closed": True,
        "remaining": 0,
        "attempts": len(book.attempts),
        "known_tokens": book.known,
        "unknown_usage": book.unknown,
        "choice_attempts": played["attempted"],
        "decisions": len(decisions),
        "delivered": len(delivered),
        "commits": len(committed),
        "failed_role": slot.role,
        "shutdown_verified": True,
    }


def halted(st, engine):
    """Never infer the v4 release from product evidence alone. Never open a vault."""
    require(st.binding["study"] == plan.STUDY and engine.play is play, "wrong reader")
    st.validate(idle=True)
    # A caller might still hold the writer's in-memory objects. Prove we are
    # reading what was actually persisted, including same-length replacements.
    for name in ("assignments", "events", "usage", "review", "stability", "cleanup"):
        journal = st.journal(name)
        journal._check()
        require(rows(journal.path) == journal.items, "changed journal")
    book = budget.Book(st)
    engine.check_seals(st)
    require(
        book.closure
        and book.log.items[-1]["kind"] == "close"
        and log(st, "post-exit")
        == [
            _release(
                st,
                book.log.items[-1]["previous"],
                st.journal("events").items[-1]["previous"],
            )
        ]
        and st.journal("assignments").items[-1]["kind"] == "post-exit",
        "missing exit seal",
    )
    return dict(stopped_prefix(book, engine, pilot), post_exit="verified")
