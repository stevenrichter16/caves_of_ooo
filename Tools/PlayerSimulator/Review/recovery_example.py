"""Small disposable Campaign 2 recording. Uses the fixture bridge, fake provider and clock."""

import sys
from contextlib import contextmanager
from pathlib import Path

if __name__ == "__main__":
    if not sys.flags.isolated or not sys.dont_write_bytecode or sys.argv[1:] != ["--offline"]:
        sys.exit("Use python3 -I -B Review/recovery_example.py --offline")
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import protect

    sys.addaudithook(protect)

from finish_b import budget, capture, fixtures, operations, plan, play, store, synthetic
from player_sim.controls import tap
from player_sim.storage import append, atomic, canonical, file_hash, tree_hash
from Review import life, recovery
from sixway.space import GIB

FIRST, SECOND = operations.UNITS["life-w2"]
PROOF = dict(dict.fromkeys((*recovery.SAFETY, "release", "outage"), True), validated="Standard")


@contextmanager
def example(*, length=3, failure=False, arm="synthetic A", damage=1, embargo=None, observe=None):
    with fixtures.folders() as root, fixtures.study(root) as st:
        clock = fixtures.FakeTime()
        book = budget.Book(st, vault=fixtures.Vault(), clock=clock.clock)
        work = {
            FIRST.name: {
                "arm": arm,
                "mode": "controlled",
                "match": ["same opening"],
                "exact": True,
                "bounded_503": True,
                "memory": failure,
            },
            SECOND.name: {"arm": "synthetic B", "mode": "autonomous", "bounded_503": True},
        }
        dry = recovery.prepare(plan.summary(), work, {"routine"}, PROOF, embargo=embargo)
        journal = st.journal("assignments")
        journal.write("qualified", plan=dry)
        fixtures.start(book)
        while book.next.origin != FIRST.name:
            book.skip(book.next, "unavailable")
        capacity = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB)
        runner = synthetic.runner(book, capacity)
        tape = runner.connection.account
        slots = play.slots(FIRST)
        tape.choices[slots[0].id] = tap("RightArrow")
        tape.choices[slots[length - 2].id] = {"kind": "pause", "keys": []}
        tape.choices[slots[length - 1].id] = tap("RightArrow")
        if failure:
            tape.failed.add(slots[length].id)
        else:
            tape.choices[slots[length].id] = {"kind": "stop", "keys": []}
        journal.write("launch", unit="fixture", run=FIRST.name, until=clock.now() + 4200)
        with synthetic.game(st.home, FIRST.name) as bridge:
            run = bridge.run
            trace = capture.Trace(FIRST, bridge)
            trace.interruptions = book.interruptions
            trace.take(None, "start", 0, True)
            setup = synthetic.Sequence.setup(FIRST)

            def emit(event, **data):
                append(run / "player/events.jsonl", event=event, **data)
                if observe:
                    observe(book, run, event, data)

            def decide(slot, public, context):
                try:
                    return runner.decide(slot, public, **context)
                except budget.Halt:
                    if book.fault and slot.id in book.receipts:
                        return None
                    raise

            played = play.conduct(FIRST, trace, setup, {"matched": True}, decide, emit, book.skip)
        atomic(run / "manifest.json", {"world": 42})
        atomic(
            run / "record.json",
            {
                "played": played,
                "setup": setup,
                "match": {"matched": True},
                "condition": arm,
                "hidden_damage": damage,
            },
        )
        seal = {"record": file_hash(run / "record.json"), "run": tree_hash(run)}
        journal.write("exit", unit="fixture", run=FIRST.name, seal=seal)
        if not failure:
            journal.write("launch", unit="fixture", run=SECOND.name, until=clock.now() + 4200)
        yield book, run, clock


if __name__ == "__main__":
    with example() as (book, run, _):
        print(canonical(life.preliminary(book, run, plan.BY_ID)).decode())
