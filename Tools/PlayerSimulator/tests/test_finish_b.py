"""Synthetic controls for the one completion grant. No native account access."""

import unittest
from unittest.mock import patch

from finish_b import (
    access,
    budget,
    capture,
    engine,
    evaluation,
    fixtures,
    locks,
    operations,
    owner,
    plan,
    play,
    recount,
    registration,
    rehearsal,
    restore,
    store,
)
from finish_b import synthetic as sim
from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import Refused, read
from sixway.space import GIB
from starter_b import budget as previous_budget
from starter_b import locks as previous_locks
from starter_b import plan as previous_plan
from subscription import network


def authority():
    book = budget.Book(fixtures.Memory(ceiling=328), vault=fixtures.Vault())
    fixtures.start(book)
    return book


class Scope(unittest.TestCase):
    def test_suffix_includes_neither_pilot_nor_failed_attempt(self):
        plan.check()
        self.assertEqual(previous_plan.SLOTS[:171] + plan.SLOTS, previous_plan.SLOTS)
        self.assertFalse(set(plan.SLOTS).intersection(previous_plan.SLOTS[:171]))
        self.assertEqual(
            [(s.origin, s.step) for s in plan.SLOTS[:30]],
            [("w1-limited", i) for i in range(71, 101)],
        )
        self.assertEqual(plan.LIMITS["attempts"] + 171, 499)
        self.assertEqual(plan.LIMITS["known_tokens"] + 518689, 2500000)
        self.assertEqual(operations.freeze()["budgets"]["launches"], 57)
        self.assertEqual(operations.TAIL.seconds, 3900)
        self.assertEqual(plan.LIMITS["api_usd"], 0)
        self.assertFalse(plan.LIMITS["credits"])
        self.assertEqual(plan.LIMITS["retries"], 0)
        self.assertNotEqual(previous_budget.WATERMARK, budget.WATERMARK)
        self.assertEqual(
            len(
                {
                    p
                    for mod in (previous_locks, locks)
                    for p in (mod.GRANT, mod.HOME, mod.ASSIGNMENT)
                }
            ),
            6,
        )

    def test_failed_assignment_cannot_be_spent(self):
        book = authority()
        with self.assertRaises(Refused):
            book.reserve(previous_plan.SLOTS[170], b"retry", {})
        self.assertEqual(book.next, plan.SLOTS[0])
        self.assertEqual(book.summary()["spent"], 0)

    def test_first_life_can_be_ineligible(self):
        book = authority()
        with self.assertRaises(Refused):
            book.skip(book.next, "voluntary-stop")
        for slot in plan.SLOTS[:30]:
            book.skip(slot, "unavailable")
        reread = budget.Book(book.store, vault=book.vault)
        reread.reconcile()
        self.assertEqual(reread.next.origin, "w2-limited")
        self.assertEqual(reread.summary()["remaining"], 298)
        with self.assertRaises(Refused):
            reread.reserve(plan.SLOTS[0], b"reuse", {})

    def test_no_skip_before_bound_checks(self):
        b = budget.Book(fixtures.Memory(ceiling=328), vault=fixtures.Vault())
        b.start()
        with self.assertRaises(Refused):
            b.skip(b.next, "unmatched")


class Discovery(unittest.TestCase):
    class Session:
        generation = 1
        expiry = 9_999_999_999

        def access(self):
            return "fixture"

        def ready(self):
            pass

    def setUp(self):
        self.book = authority()
        self.connection = access.Discovery(self.Session(), self.book)
        self.error = network.Halt("auth-unavailable", error=dict(status=503, code=access.TEMPORARY))

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_bounded_catalog_only(self, request, sleep):
        request.side_effect = [
            self.error,
            self.error,
            {"models": [{"slug": network.MODEL, "visibility": "list"}]},
        ]
        self.assertEqual(self.connection.discover(), network.MODEL)
        self.assertEqual([v.args[0] for v in request.call_args_list], ["models"] * 3)
        self.assertEqual([v.args[0] for v in sleep.call_args_list], [4, 10])
        self.assertEqual(self.book.summary()["spent"], 0)
        self.assertIs(access.Discovery.generate, network.Connection.generate)

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_persistent_failure_stops(self, request, sleep):
        request.side_effect = self.error
        with self.assertRaises(network.Halt):
            self.connection.discover()
        self.assertEqual(request.call_count, 3)
        self.assertEqual(sleep.call_count, 2)
        self.assertEqual(self.book.summary()["spent"], 0)

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_no_backoff_for_auth_billing_or_rotation(self, request, sleep):
        for fault in ("auth", "usage-unavailable", "quota", "revoked", "auth-unavailable"):
            request.side_effect = network.Halt(fault, error=dict(status=403, code=access.TEMPORARY))
            with self.assertRaises(network.Halt):
                self.connection.discover()
        with patch.object(self.connection.account, "access", side_effect=self.error):
            with self.assertRaises(network.Halt):
                self.connection.discover()
        self.assertEqual(request.call_count, 5)
        sleep.assert_not_called()

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_stop_during_catalog_wait(self, request, sleep):
        request.side_effect = self.error
        sleep.side_effect = lambda _: setattr(self.book.store, "halt", True)
        with self.assertRaises(Refused):
            self.connection.discover()
        request.assert_called_once()


class Availability(unittest.TestCase):
    def setUp(self):
        folders = fixtures.folders()
        self.root = folders.__enter__()
        self.addCleanup(folders.__exit__, None, None, None)
        study = fixtures.study(self.root)
        st = study.__enter__()
        self.addCleanup(study.__exit__, None, None, None)
        self.time = fixtures.FakeTime()
        self.book = budget.Book(st, vault=fixtures.Vault(), clock=self.time.clock)
        fixtures.start(self.book)
        self.space = store.Capacity(st, volumes=[self.root], read_free=lambda _: 80 * GIB)
        self.space.book = self.book
        self.space.guard = self.book.check
        self.cloud = sim.runner(self.book, self.space).connection
        self.runner = access.Runner(self.book, self.space, self.cloud)
        self.public = Public(sim.picture(True), sim.picture(False), (tap("B"),) * 8)

    def test_one_rejection_then_real_next_position(self):
        with (
            patch.object(self.cloud, "generate", return_value=budget.REJECTION) as send,
            patch.object(self.cloud, "discover", return_value=network.MODEL) as check,
            patch("finish_b.access.time.sleep", side_effect=self.time.advance),
        ):
            self.assertIsNone(self.runner.decide(self.book.next, self.public))
            send.assert_called_once()
            check.assert_called_once()
        self.assertEqual(self.book.next.step, 72)
        self.assertEqual(self.book.interruptions, {plan.SLOTS[0].id})
        self.assertEqual(self.book.summary()["failures"], 1)
        self.assertEqual(self.book.summary()["unknown"], 1)
        self.assertIsNone(self.book.fault)
        with self.assertRaises(Refused):
            self.runner.decide(plan.SLOTS[0], self.public)
        public = Public(self.public.current, sim.picture(True), self.public.actions)
        self.runner.decide(self.book.next, public)
        reread = budget.Book(self.book.store, vault=self.book.vault, clock=self.time.clock)
        reread.reconcile()
        self.assertEqual(reread.summary()["successes"], 1)
        self.assertEqual(reread.summary()["spent"], 2)
        self.assertEqual(recount.calls(self.book.store)[0]["failures"], 1)

    def test_two_consecutive_rejections_stop(self):
        with (
            patch.object(self.cloud, "generate", return_value=budget.REJECTION) as send,
            patch.object(self.cloud, "discover", return_value=network.MODEL) as check,
            patch("finish_b.access.time.sleep", side_effect=self.time.advance),
        ):
            self.runner.decide(self.book.next, self.public)
            with self.assertRaises(network.Halt):
                self.runner.decide(self.book.next, self.public)
            with self.assertRaises(network.Halt):
                self.runner.decide(self.book.next, self.public)
            self.assertEqual(send.call_count, 2)
            check.assert_called_once()
        self.assertEqual(self.book.summary()["remaining"], 0)
        self.assertEqual(self.book.summary()["failures"], 2)

    def test_unrelated_error_is_terminal_but_exit_watch_runs(self):
        with (
            patch.object(self.cloud, "generate", return_value=dict(budget.REJECTION, status=403)),
            patch.object(self.cloud, "discover") as check,
        ):
            with self.assertRaises(network.Halt):
                self.runner.decide(self.book.next, self.public)
            check.assert_not_called()
        self.space.check("shutdown")
        for label in ("upload", "input", "game", "seal", "before-retirement"):
            with self.assertRaises(network.Halt):
                self.space.check(label)
        self.assertEqual(self.book.summary()["remaining"], 0)
        with self.assertRaises(network.Halt):
            self.book.catalog_check(10)

    def test_failed_renewal_does_not_clear_receipt(self):
        with (
            patch.object(self.cloud, "generate", return_value=budget.REJECTION),
            patch.object(self.cloud, "discover", side_effect=network.Halt("revoked")),
            patch("finish_b.access.time.sleep", side_effect=self.time.advance),
        ):
            with self.assertRaises(network.Halt):
                self.runner.decide(self.book.next, self.public)
        self.assertEqual(self.book.summary()["remaining"], 0)
        self.assertEqual(self.book.summary()["spent"], 1)
        self.assertEqual(self.book.interruptions, set())

    def test_no_key_when_service_frame_was_taken(self):
        job = operations.TAIL
        with sim.game(self.root, "bridge") as channel:
            trace = capture.Trace(job, channel)
            capture.scripted(job, trace)
            trace.interruptions = {plan.SLOTS[0].id}
            frame = trace.refresh(plan.SLOTS[0].id)
            self.assertEqual(frame.receipt["keys"], [])
            with self.assertRaises(Refused):
                trace.refresh(plan.SLOTS[1].id)
        loaded = capture.Playback(channel.run).trace(job)
        capture.scripted(job, loaded)
        loaded.interruptions = trace.interruptions
        self.assertEqual(loaded.refresh(plan.SLOTS[0].id).view, frame.view)
        loaded.finish()


class Reconstruction(unittest.TestCase):
    def test_earlier_fingerprints_and_eligibility_are_separate(self):
        self.assertNotEqual(locks.HOME, previous_locks.HOME)
        self.assertEqual(engine.launcher.HOME, locks.HOME)
        self.assertIs(engine._core.capture, capture)
        self.assertIs(engine._core.parent, engine.parent)
        self.assertEqual(owner.phases("play", "life-w1"), operations.LIVES)
        self.assertEqual(owner.phases("setup", "test-b"), operations.CONTROLS)
        self.assertEqual(owner.phases("play", "fork-conversation"), operations.HABITS)
        self.assertNotIn("pilot", registration.ORDER)
        self.assertEqual(registration.spec()["selection"], plan.SLOT_HASH)

    def test_scripted_lead_in_is_confined_to_controlled_arms(self):
        from finish_b import instrument
        from starter_b import instrument as original

        self.assertNotIn(b"warmTiles", original.source())
        self.assertIn(b"operation.warmTiles ? 12 : 15", instrument.source())
        self.assertIs(instrument.install.__globals__["source"], instrument.source)
        self.assertIs(engine._core.instrument, instrument)
        with fixtures.folders() as root:
            for j in (operations.TAIL, operations.UNITS["fork-conversation"][0]):
                with sim.game(root, j.name) as bridge:
                    trace = capture.Trace(j, bridge)
                    trace.take(tap("C"), "observe", 0, True)
                    trace.take(tap("C"), "start", 0, True)
                    trace.take(tap("C"))
                self.assertEqual(
                    read(bridge.directory / "setup.2").get("warmTiles", False),
                    j.scenario == "conversation",
                )
                self.assertFalse((bridge.directory / "setup.4").exists())
                trace = capture.Playback(bridge.run).trace(j)
                trace.take(tap("C"), "observe", 0, True)
                trace.take(tap("C"), "start", 0, True)
                trace.take(tap("C"))
                trace.finish()

    def test_history_is_only_the_last_eight_own_public_controls(self):
        job = operations.TAIL
        trace, setup = rehearsal.opening(job)
        setup["reconstruction"]["actions"][:61] = [tap("L")] * 61
        state, history, public, meta = play.projection(job, trace, setup)
        self.assertTrue(state.limited)
        self.assertEqual(len(history), 69)
        self.assertEqual(meta["step"], 70)
        self.assertEqual(public.actions, (tap("B"),) * 8)
        self.assertIsNotNone(public.previous)
        self.assertEqual([s.step for s in play.slots(job)], list(range(71, 101)))

    def test_reconstruction_divergence_omits_all_tail_calls(self):
        trace = sim.Sequence()
        setup = dict(available=False)
        match = dict(available=False, matched=False, exploratory=False)
        skipped = []
        result = play.conduct(
            operations.TAIL,
            trace,
            setup,
            match,
            self.fail,
            self.fail,
            lambda s, reason: skipped.append((s.id, reason)),
        )
        self.assertEqual(result["attempted"], 0)
        self.assertEqual(skipped, [(s.id, "unavailable") for s in plan.SLOTS[:30]])

    def test_outcome_identity_excludes_animation_but_keeps_handler_semantics(self):
        f = sim.frame(5, ["C"])
        e = dict(
            f.evidence,
            hasHandler=True,
            handler=dict(at=2, count=12, revealing=True, page=1),
            focus="",
            logs=[],
            modal=False,
            confirming=False,
        )
        a = restore.observed(f.receipt, e)
        self.assertEqual(
            a, restore.observed(f.receipt, dict(e, handler=dict(e["handler"], at=4, count=20)))
        )
        for changed in (
            dict(e, handler=dict(e["handler"], revealing=False)),
            dict(e, logs=["changed"]),
            dict(e, target="different"),
        ):
            self.assertNotEqual(a, restore.observed(f.receipt, changed))
        self.assertNotEqual(a, restore.observed(dict(f.receipt, tick=11), e))

    def test_partial_review_has_no_false_w1_endpoint(self):
        fake = fixtures.Memory(ceiling=328)
        outcomes = evaluation.comparison(budget.Book(fake), dict(answers={}), dict(runs={}))
        self.assertIsNone(outcomes["paired_full_minus_limited"]["w1"]["difference"])
        self.assertIsNone(outcomes["paired_full_minus_limited"]["w2"]["difference"])
