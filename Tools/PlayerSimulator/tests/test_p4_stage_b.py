"""Only fixtures, local temporary directories and fake subscription streams."""

import json
import time
import unittest
from contextlib import ExitStack, contextmanager
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from test_p4_acquisition import note, title, use
from test_phase4_live import Bridge, Disk, Fake

from campaign2 import fixtures as f
from p4_acquisition import contract, evidence
from p4_acquisition.player import Actor as Acquisition
from p4_restart import locks as closed
from p4_restart import plan as restart
from p4_stage_b import (
    actor,
    budget,
    cli,
    dispatch,
    engine,
    instrument,
    locks,
    operations,
    panel,
    pilot,
    plan,
    play,
    registration,
    store,
    usage,
)
from p4_stage_b.analysis import timeline
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, new_dir, read, rows
from sixway.store import identity
from subscription.network import Halt

EMPTY = {"edits": []}
STOP = {"kind": "stop", "keys": []}
SETUP = {"marks": {"exposure": 3}, "available": True}
MATCH = {"available": True, "matched": True}


class Stream(Fake):
    def generate(self, req, wire, seconds, **kw):
        assert wire == contract.wire(req)
        data = json.loads(wire)
        assert (
            data["reasoning"] == {"effort": "low"}
            and data["model"] == plan.PLAN["model"]
        )
        assert data["store"] is False and data["stream"] is True and "tools" not in data
        assert all(
            part["detail"] == "original" for part in data["input"][0]["content"][1:]
        )
        assert self.book.attempts[self.book.pending]["body"] == digest(wire)
        return super().generate(req, wire, seconds, **kw)


@contextmanager
def fake(replies):
    with f.folders() as root:
        st = Disk(root)
        st.binding.update(study=plan.STUDY, slots=plan.SLOT_HASH)
        st.enrollment["ceiling"] = 66
        new_dir(root / "records")
        book = budget.Book(st, vault=f.Vault())
        f.start(book)
        space = SimpleNamespace(store=st, check=lambda *args: None)
        connection = Stream(
            book, [tap("Enter"), {"edits": [note("The card turned.")]}, *replies]
        )
        runner = dispatch.Runner(book, space, connection)
        proof = pilot.check(book, runner)
        assert proof == pilot.check(book) and proof["applied"] == 1
        yield runner, root


class Trace(Bridge):
    recorded = None

    def __init__(self, *, playback=False):
        super().__init__()
        self.recorded = {} if playback else None

    def take(self, a):
        self.deliveries.append(a)
        return self.frame_made(a["keys"], "Result")


def run_life(r, root, trace):
    return play.live(
        r, root, operations.child, trace, SETUP, MATCH, time.monotonic() + 1000
    )


class Integration(unittest.TestCase):
    def test_qualification_seals_the_persisted_v3_protocol(self):
        with f.folders() as root, f.study(root) as prior, ExitStack() as stack:
            base = registration._base
            with (
                patch.object(base.original, "mac"),
                patch.object(base.original, "current", return_value="fixture"),
                patch.object(base, "git", side_effect=["fixture", ""]),
                patch.object(base.subscription, "preflight"),
                patch.object(
                    base.shutil, "which", return_value=str(Path(__file__).resolve())
                ),
                patch.dict(base.os.environ, {}, clear=True),
            ):
                qualified = registration.qualify()
            spec = registration.specification()
            self.assertEqual(spec["schema"], 3)
            self.assertEqual(qualified["specification"], digest(canonical(spec)))
            files = list(prior.locks[:-3])
            for key in ("grant-b", "home-b", "lease-b"):
                files.append(
                    stack.enter_context(locks.private(root / key, create=True))
                )
            controls = dict(
                qualified,
                credits=False,
                cap="at-most-10",
                source="owner",
                ceiling=66,
                settling=plan.SETTLING,
            )
            st = store.Study(
                root / "home-b", files, prior.selected, enrollment=controls
            )
            book = budget.Book(st, vault=f.Vault())
            book.start()
            instrument.install(st.home, creating=True)
            atomic(st.home / "protocol.json", spec)
            st.journal("assignments").write(
                "qualified",
                archives=registration.original.heads(prior, prior),
                plan=plan.report(),
            )
            reopened = store.Study(st.home, files, prior.selected)
            registration.verify(reopened, prior, prior, live=False)
            registration.allow(
                reopened, budget.Book(reopened, vault=book.vault), "preflight-1"
            )
            atomic(st.home / "protocol.json", dict(spec, schema=2), replace=True)
            with self.assertRaises(Refused):
                registration.verify(reopened, prior, prior, live=False)

    def test_closed_competition_and_delayed_supply(self):
        edits = [
            [note("Perhaps it opens.", "inference")],
            *([[]] * 9),
            [note("Only some open.", "inference", slot=1, conflict="exception")],
            [use(1)],
            *[[note(f"Station {n}")] for n in range(9)],
        ]
        replies = [v for batch in edits for v in (tap("B"), {"edits": batch})]
        with fake([*replies, STOP]) as (r, root):
            run_life(r, root, Trace())
            with self.assertRaises(Refused):
                timeline(r.book, root)
            r.book.close("complete")
            result = timeline(r.book, root)
            old, new = result["assertions"][:2]
            self.assertEqual(old["exit"], "superseded")
            self.assertEqual(old["supplied"], list(range(2, 12)))
            self.assertEqual(new["uses"], [12])
            self.assertEqual(new["displaced"], list(range(16, 21)))
            self.assertEqual(new["exit"], "evicted")
            self.assertFalse(result["choices"][9]["delayed_candidates"])
            self.assertEqual(result["choices"][10]["delayed_candidates"][0]["taps"], 9)
            self.assertEqual(result["counts"]["empty"], 9)
            self.assertEqual(result["counts"]["applied learn"], 10)

    def test_complete_roster_and_actual_last_receipt(self):
        with fake([x for _ in range(32) for x in (tap("L"), EMPTY)]) as (r, root):
            played = run_life(r, root, Trace())
            self.assertEqual(played["delivered"], 32)
            self.assertEqual(played["end"], "window-ended")
            self.assertEqual(len(r.book.receipts), 66)
            self.assertIsNone(r.book.next)
            self.assertEqual(
                play.audit(
                    r.book, root, operations.child, Trace(playback=True), SETUP, MATCH
                ),
                played,
            )
            r.book.close("complete")
            self.assertEqual(len(timeline(r.book, root)["choices"]), 32)
            self.assertEqual(r.book.summary()["known_tokens"], 6600)

    def test_limits_and_unique_release(self):
        self.assertEqual(plan.check(), plan.SLOT_HASH)
        self.assertEqual(operations.order("life-free"), ["opening", plan.LIFE])
        self.assertEqual(operations.child.calls, 32)
        self.assertFalse(set(locks.ROOTS) & set(closed.ROOTS))
        self.assertNotEqual(plan.GRANT, restart.GRANT)
        self.assertEqual(engine._core.launcher.HOME, locks.HOME)
        self.assertEqual(registration.allow.__globals__["CUTOFF"], (0, 0, 0, 0, 2))
        self.assertEqual(registration.specification()["products"], operations.freeze())
        self.assertIn("run_p4_stage_b.py", panel.STOP)
        with self.assertRaises(Refused):
            cli.run(["enroll", "--study", plan.STUDY])
        m = f.Memory(ceiling=66)
        usage.reading(m, "before-pilot")
        usage.reading(m, "between-lives")
        self.assertEqual(
            [x["kind"] for x in m.journal("readings").items], plan.PLAN["boundaries"]
        )
        clock = f.FakeTime()
        b = budget.Book(m, vault=f.Vault(), clock=clock.clock)
        f.start(b)
        for _ in range(66):
            f.commit(b)
        self.assertIsNone(b.next)
        with self.assertRaises(Refused):
            b.reserve(plan.SLOTS[0], b"extra", {})
        b.close("complete")
        self.assertEqual(b.summary()["remaining"], 0)
        self.assertEqual(budget.Book(m, vault=b.vault).reconcile(), b.watermark())

    def test_stop_time_tokens_and_interrupted_reservation(self):
        clock = f.FakeTime()
        b = budget.Book(f.Memory(ceiling=66), vault=f.Vault(), clock=clock.clock)
        f.start(b)
        b.reserve(b.next, b"pending", {})
        again = budget.Book(b.store, vault=b.vault, clock=clock.clock)
        again.reconcile()
        with self.assertRaises(Halt):
            f.commit(again)
        b.settle(plan.SLOTS[0], f.response(tokens=20000))
        for _ in range(19):
            s = b.next
            b.reserve(s, b"recorded", {})
            b.settle(s, f.response(tokens=20000))
        with self.assertRaises(Refused):
            f.commit(b)
        clock.advance(5400 - 120 - 90)
        with self.assertRaises(Halt):
            b.check(90)
        with f.folders() as root:
            home = root / "synthetic"
            new_dir(home)
            atomic(
                home / "enrollment.json",
                {"root": identity(home), "study": plan.STUDY, "grant": plan.GRANT},
            )
            with patch.object(locks, "HOME", home):
                cli.run(["stop", "--study", plan.STUDY])
                self.assertTrue(store.stopped(home))
                fake_st = SimpleNamespace(home=home, validate=lambda: None)
                with self.assertRaises(Halt):
                    store.Study.running(fake_st)

    def test_pairs_receipts_and_uninterrupted_replay(self):
        word = "The bridge might turn blue."
        with fake(
            [
                tap("B"),
                {"edits": [note(word, "inference")]},
                tap("L"),
                {"edits": [use(1)]},
                STOP,
            ]
        ) as (r, root):
            b = r.book
            trace = Trace()
            result = run_life(r, root, trace)
            self.assertEqual(trace.deliveries, [tap("B"), tap("L")])
            self.assertEqual(result["end"], "voluntary-stop")
            self.assertEqual((len(b.attempts), len(b.skips), b.known), (7, 59, 700))
            events = rows(root / "player/events.jsonl")
            views = [e for e in events if e["event"] == "view"]
            self.assertEqual([e["slots"] for e in views], [[], [], [1], [1], [1]])
            s, t, s2 = plan.SLOTS[2:5]

            def packet(slot):
                return b.attempts[slot.id]["payload"]["request"]

            self.assertNotIn("recollections", packet(s)["text"])
            self.assertEqual(
                packet(t)["views"], [digest(trace.frame(i).view) for i in (3, 4)]
            )
            self.assertEqual(
                packet(s2)["views"], [digest(trace.frame(i).view) for i in (3, 5)]
            )
            self.assertNotEqual(
                views[2]["decision"]["settled"], views[2]["decision"]["choice"]
            )
            self.assertEqual(views[2]["decision"]["choice_at"], 5000000)
            self.assertEqual(views[2]["decision"]["settled_at"], 4000000)
            self.assertIn(word, packet(s2)["text"])
            self.assertNotIn("assertions", packet(s2)["text"])
            self.assertNotIn(plan.STUDY, packet(t)["text"])
            receipt = read(root / "receipts" / (t.id + ".json"))
            self.assertEqual(
                receipt["result"]["update"], {"edits": [note(word, "inference")]}
            )
            previous = b.watermark()

            def replay():
                return play.audit(
                    b, root, operations.child, Trace(playback=True), SETUP, MATCH
                )

            with (
                patch.object(evidence, "_read", side_effect=AssertionError),
                patch.object(r.connection, "generate", side_effect=AssertionError),
            ):
                self.assertEqual(replay(), result)
                self.assertEqual(previous, b.reconcile())
                with self.assertRaises(Refused):
                    run_life(r, root, trace)
                self.assertEqual(len(trace.deliveries), 2)
                receipt["result"]["update"] = EMPTY
                atomic(root / "receipts" / (t.id + ".json"), receipt, replace=True)
                with self.assertRaises(Refused):
                    replay()

    def test_reconstruct_torn_intent_without_dispatch(self):
        with fake([tap("B"), {"edits": [note("A blue bridge")]}]) as (r, root):
            trace = Trace()
            saved = []
            old = actor.Actor.commit

            def interrupt(p):
                saved.append((p.life.origin, p.checkpoint()))
                raise InterruptedError

            with (
                patch.object(actor.Actor, "commit", interrupt),
                self.assertRaises(InterruptedError),
            ):
                run_life(r, root, trace)
            intent = rows(root / "player/events.jsonl")[-1]
            self.assertEqual(intent["event"], "intent")
            origin, checkpoint = saved[0]
            self.assertEqual(checkpoint[0]["life"]["events"][-1], intent["row"])
            with (
                patch.object(r.connection, "generate", side_effect=AssertionError),
                patch.object(evidence, "_read", side_effect=AssertionError),
            ):
                recovered = play.recover_intent(
                    r.book, rows(root / "player/events.jsonl")
                )
                restored = Acquisition.recover(origin, *checkpoint)
                self.assertEqual(recovered, restored.life.archive())
                self.assertEqual(restored.life.step, 1)
                self.assertEqual(list(restored.life.state.beliefs), [1])
                with self.assertRaises(Refused):
                    old(restored)
                with self.assertRaises(Refused):
                    run_life(r, root, trace)
            self.assertEqual(len(trace.deliveries), 1)
            self.assertEqual(len(r.book.attempts), 4)

    def test_failed_update_never_retries(self):
        with fake([tap("L"), {"fault": "auth-unavailable"}]) as (r, root):
            trace = Trace()
            self.assertEqual(run_life(r, root, trace)["end"], "safety-stop")
            self.assertEqual(len(trace.deliveries), 1)
            with self.assertRaises(Halt):
                r.book.check()
            self.assertEqual(r.book.summary()["remaining"], 0)

    def test_foreign_or_changed_slot(self):
        p = actor.Actor(plan.LIFE, title("Amber"), 0)
        p.reserve()
        req, wire, packet = dispatch.encode(plan.SLOTS[2], p.life.ready(), actor=p)
        self.assertEqual(digest(wire), p.turn["choice"]["wire"])
        self.assertEqual(packet["request"], req.record())
        for s in [plan.SLOTS[i] for i in (0, 3, 4)]:
            with self.assertRaises(Refused):
                dispatch.encode(s, p.life.ready(), actor=p)
        p.turn["choice"]["at"] += 1
        with self.assertRaises(Refused):
            dispatch.encode(plan.SLOTS[2], p.life.ready(), actor=p)
