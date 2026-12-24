"""New limits, two role accounting and irreversible delivery. No real session or Unity."""

import time
import unittest
from types import SimpleNamespace
from unittest.mock import patch

from campaign2 import fixtures as f
from campaign2.cognition import memory as m
from phase4 import fixtures, review
from phase4 import plan as proposal
from phase4.live import access, budget, dispatch, operations, pilot, plan, play, store
from phase4.live.actor import Actor
from phase4.live.scripts import Frame
from player_sim.controls import tap
from player_sim.storage import Refused, new_dir, read, rows
from subscription import network, stream


class Fake(network.Connection):
    def __init__(self, b, replies):
        super().__init__(
            SimpleNamespace(
                selected=b.store.selected, vault=b.vault, ready=lambda: None, unchanged=lambda: None
            )
        )
        self.book = b
        self.replies = iter(replies)

    def prepare(self):
        pass

    def generate(self, req, wire, seconds, *, provider_cache, validator):
        assert self.book.pending and self.book.reconcile()["pending"] == self.book.pending
        assert provider_cache and seconds == 90
        value = next(self.replies)
        if "fault" in value:
            return value
        return stream.parse(
            req,
            fixtures.completed(
                value, usage={"input_tokens": 90, "output_tokens": 10, "total_tokens": 100}
            ),
            validator=validator,
            provider_cache=True,
        )


class Disk(f.Memory):
    blob, image = store.Study.blob, store.Study.image

    def __init__(self, home):
        super().__init__(ceiling=300)
        self.binding.update(study=plan.STUDY, slots=plan.SLOT_HASH)
        self.home = home
        self.selected = "test"
        for name in ("blobs", "receipts", "player"):
            new_dir(home / name)


def fake(root, replies):
    st = Disk(root)
    b = budget.Book(st, vault=f.Vault())
    f.start(b)
    space = SimpleNamespace(store=st, check=lambda *args: None)
    return access.Runner(b, space, Fake(b, replies))


class Bridge:
    def __init__(self):
        self.index = 3
        self.frozen = True
        self.deliveries = []
        self.frames = {3: Frame({"batch": 3, "clock": 0}, {}, m.render("Room"))}

    def take(self, a):
        self.deliveries.append(a)
        return self.frame_made(a["keys"], "Blue paper")

    def frame_made(self, keys, text):
        self.index += 1
        n = self.index
        self.frames[n] = Frame(
            {"batch": n, "keys": keys, "clock": n}, {"boot": False, "death": False}, m.render(text)
        )
        return self.frames[n]

    def frame(self, n):
        return self.frames[n]

    def refresh(self, prior):
        assert self.index == prior.n
        return self.frame_made([], "New view")


class TestGrant(unittest.TestCase):
    def test_roster(self):
        self.assertEqual(plan.check(), proposal.report()["roster"])
        self.assertEqual(list(proposal.roster()), list(plan.SLOTS))
        self.assertEqual(len({s.id for s in plan.SLOTS}), 300)
        self.assertEqual(sum(operations.count(k) for k in operations.UNITS), 11)
        self.assertEqual(sum(len(operations.order(k)) for k in operations.UNITS), 14)
        from finish_b import budget as old
        from finish_b import locks

        self.assertNotEqual(old.WATERMARK, budget.WATERMARK)
        self.assertFalse(set(store.locks.ROOTS) & {locks.HOME, locks.GRANT, locks.ASSIGNMENT})

    def test_no_release_after_torn_send(self):
        timebase = f.FakeTime()
        b = budget.Book(f.Memory(ceiling=300), vault=f.Vault(), clock=timebase.clock)
        f.start(b)
        b.reserve(b.next, b"no network", {})
        other = budget.Book(b.store, vault=b.vault, clock=timebase.clock)
        other.reconcile()
        self.assertEqual(other.summary()["spent"], 1)
        with self.assertRaises(network.Halt):
            f.commit(other)
        b.settle(plan.SLOTS[0], f.response(tokens=None))
        self.assertEqual(b.fault, "usage-monitor")
        with self.assertRaises(network.Halt):
            f.commit(b)

    def test_time_and_tokens(self):
        timebase = f.FakeTime()
        b = budget.Book(f.Memory(ceiling=300), vault=f.Vault(), clock=timebase.clock)
        f.start(b)
        for _ in range(80):
            s = b.next
            b.reserve(s, b"test", {})
            b.settle(s, f.response(tokens=20000))
        with self.assertRaises(Refused):
            f.commit(b)
        timebase.advance(28800 - 120 - 90)
        with self.assertRaises(network.Halt):
            b.check(90)

    def test_replay_both_roles(self):
        with f.folders() as root:
            r = fake(root, [tap("Enter"), {"edits": [fixtures.note("A paper bird opens")]}])
            result = pilot.check(r.book, r)
            self.assertEqual(result["applied"], 1)
            self.assertEqual(pilot.check(r.book), result)
            self.assertEqual(r.book.known, 200)
            self.assertEqual(r.book.next, plan.SLOTS[2])
            self.assertEqual(list(r.book.attempts), [s.id for s in plan.SLOTS[:2]])
            self.assertNotIn(
                "action", read(root / "receipts" / (plan.SLOTS[1].id + ".json"))["result"]
            )
            with self.assertRaises(Refused):
                pilot.check(r.book, r)

    def test_context_and_actor_binding(self):
        s, t = plan.SLOTS[114:116]
        image = m.render("A")
        a = Actor(s.origin, image)
        a.reserve()
        base = dispatch.encode(s, a.life.ready(), actor=a)
        with self.assertRaises(Refused):
            dispatch.encode(t, a.life.ready(), actor=a)
        with self.assertRaises(Refused):
            dispatch.encode(plan.SLOTS[2], a.life.ready(), actor=a)
        a.life.refresh(m.render("Another"))
        with self.assertRaises(Refused):
            a.choose(pilot.recorded(base[0], tap("UpArrow")))

    def test_repeated_key_and_stop(self):
        with f.folders() as root:
            note = fixtures.note("", basis="observation", proposition="Blue", confidence="low")
            r = fake(
                root,
                [
                    tap("L"),
                    {"edits": [note]},
                    tap("L"),
                    {"edits": [{"op": "use", "slot": 1}]},
                    {"kind": "stop", "keys": []},
                ],
            )
            b = r.book
            f.commit(b)
            f.commit(b)
            job = operations.UNITS["life-free"][1]
            setup = {"marks": {"exposure": 3}, "available": True}
            match = {"matched": True}
            trace = Bridge()
            played = play.live(r, root, job, trace, setup, match, time.monotonic() + 1000)
            self.assertEqual(trace.deliveries, [tap("L")] * 2)
            self.assertEqual((played["attempted"], played["delivered"]), (3, 2))
            self.assertEqual(len(b.skips), 107)
            self.assertEqual(b.next.origin, proposal.FREE[1])
            tape = rows(root / "player/events.jsonl")
            self.assertEqual(
                [e["slots"] for e in tape if e["event"] == "view"], [[], [], [1], [1], [1]]
            )
            self.assertEqual(len([e for e in tape if e["event"] == "refresh"]), 2)
            with patch("phase4.memory._ocr", side_effect=AssertionError):
                again = budget.Book(b.store, vault=b.vault)
                again.reconcile()
                self.assertEqual(play.audit(again, root, job, Bridge(), setup, match), played)
            self.assertEqual(len(b.attempts), 7)
            self.assertEqual(
                review.snapshot(Actor(b.next.origin, m.render("Room")).life)["active"], []
            )

    def test_failed_update_stops_after_one_delivery(self):
        with f.folders() as root:
            r = fake(root, [tap("Enter"), budget.REJECTION])
            b = r.book
            f.commit(b)
            f.commit(b)
            job = operations.UNITS["life-free"][1]
            setup = {"marks": {"exposure": 3}, "available": True}
            trace = Bridge()
            played = play.live(
                r, root, job, trace, setup, {"matched": True}, time.monotonic() + 1000
            )
            self.assertEqual(trace.deliveries, [tap("Enter")])
            self.assertEqual(played["end"], "safety-stop")
            self.assertFalse(b.interruptions)
            self.assertEqual(b.fault, "auth-unavailable")
            self.assertEqual(play.audit(b, root, job, Bridge(), setup, {"matched": True}), played)
