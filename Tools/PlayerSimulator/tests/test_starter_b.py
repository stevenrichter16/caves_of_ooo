"""Prospective scheduling, evidence isolation and treatment invariants."""

import copy
import unittest
from collections import Counter
from unittest.mock import patch

from campaign2 import budget as old_budget
from campaign2 import locks as old_locks
from campaign2 import operations as old_ops
from campaign2 import plan as original
from campaign2 import registration as old_registration
from player_sim.storage import Refused
from starter_b import (
    budget,
    cli,
    contract,
    engine,
    evaluation,
    fixtures,
    locks,
    operations,
    owner,
    panel,
    plan,
    play,
    registration,
    synthetic,
    usage,
)


class Scheduling(unittest.TestCase):
    def test_permutation_only(self):
        self.assertNotEqual(plan.check(), original.check())
        self.assertEqual(plan.BY_ID, original.BY_ID)
        self.assertEqual(plan.LIMITS, original.LIMITS)
        self.assertEqual(
            [s.block for s in plan.SLOTS], [0] + [4] * 400 + [1] * 32 + [2] * 30 + [3] * 36
        )
        for n in range(5):
            self.assertEqual(
                [s.id for s in plan.SLOTS if s.block == n],
                [s.id for s in original.SLOTS if s.block == n],
            )
        self.assertEqual(
            [s.origin for s in plan.SLOTS[1:401:100]],
            ["w1-full", "w1-limited", "w2-limited", "w2-full"],
        )
        self.assertEqual(Counter(s.role for s in plan.SLOTS), Counter(original.PLAN["roles"]))

    def test_all_exports_and_only_world_checks_before_play(self):
        previous = old_ops.freeze()
        now = operations.freeze()
        self.assertEqual(
            {k: v for k, v in previous.items() if k not in ("units", "order")},
            {k: v for k, v in now.items() if k not in ("units", "order")},
        )

        def by_name(exports):
            return {job["name"]: job for row in exports["units"].values() for job in row}

        self.assertEqual(len(by_name(now)), 59)
        self.assertEqual(by_name(now), by_name(previous))
        self.assertEqual(
            operations.order("test-a"), ["test-a-w1", "test-a-w2", "test-b-w1", "test-b-w2"]
        )
        self.assertEqual(operations.count("test-b"), 6)
        self.assertEqual(
            operations.signature(),
            "64209f2115f69d18c5514755c415e4fb610d20ba4ea47e92d09154c5884d4633",
        )
        self.assertEqual([u for u in registration.ORDER if u in operations.UNITS], now["order"])

    def test_no_command_crosses_a_gate(self):
        st = fixtures.Memory()
        produced = []
        for cmd in (
            "preflight",
            "preflight",
            "pilot",
            "isolate",
            "setup",
            "play",
            "setup",
            "register-images",
            "fixed",
            "play",
        ):
            stages = owner.phases(cmd, registration.next_stage(st))
            if cmd == "play":
                self.assertEqual(
                    stages, operations.LIVES if "life-w1" not in produced else operations.HABITS
                )
            if cmd == "setup" and "parents" not in produced:
                self.assertEqual(stages, ("parents", "test-a"))
            for stage in stages:
                produced.append(stage)
                for kind in ("begin", "done"):
                    st.journal("events").write(kind, stage=stage)
        self.assertEqual(tuple(produced), registration.ORDER)
        with self.assertRaises(Refused):
            registration.next_stage(st)
        with self.assertRaises(Refused):
            owner.phases("setup", "life-w1")
        with self.assertRaises(Refused):
            owner.phases("play", "life-w1", "life-w2")
        self.assertEqual(owner.phases("play", "life-w1", "life-w1"), ("life-w1",))

    def test_boundaries(self):
        st = fixtures.Memory()
        for stage in ("before-pilot", "between-pairs", "after-fixed", "after-final"):
            usage.reading(st, stage)
        with self.assertRaises(Refused):
            usage.reading(st, "after-final")
        self.assertTrue(
            all(r["data"]["source"] == "unavailable" for r in st.journal("readings").items)
        )

    def test_new_grant_old_study_unchanged(self):
        self.assertEqual(plan.STUDY, "starter-b")
        self.assertNotEqual(budget.WATERMARK, old_budget.WATERMARK)
        self.assertEqual(locks.ACCOUNT, old_locks.ACCOUNT)
        for key in ("HOME", "GRANT", "ASSIGNMENT"):
            self.assertNotEqual(getattr(locks, key), getattr(old_locks, key))
        self.assertEqual(engine.launcher.HOME, locks.HOME)
        self.assertEqual(engine.mac.ROOT, locks.HOME)
        self.assertEqual(engine.build.ROOT, locks.HOME)
        self.assertNotEqual(old_registration.ORDER, registration.ORDER)
        self.assertEqual(original.STUDY, "starter-a")
        self.assertNotIn("disconnect", cli.OWNER)
        self.assertIn("run_starter_b.py stop --study starter-b", panel.STOP)
        self.assertEqual(plan.LIMITS["api_usd"], 0)
        self.assertEqual(plan.LIMITS["retries"], 0)
        self.assertFalse(plan.LIMITS["credits"])

    def test_ineligible_slots_never_replace_later_work(self):
        b, _ = fixtures.base()
        fixtures.commit(b)
        self.assertEqual(b.next.origin, "w1-full")
        for _ in range(100):
            b.skip(b.next, "unmatched")
        self.assertEqual(b.next.origin, "w1-limited")
        with self.assertRaises(Refused):
            b.reserve(plan.SLOTS[1], b"lost", {})
        self.assertEqual(b.summary()["remaining"], 398)
        self.assertEqual(b.summary()["spent"], 1)


class Verification(unittest.TestCase):
    def setUp(self):
        self.job = operations.UNITS["life-w1"][0]
        self.pair = [
            synthetic.simulate(j) for j in operations.UNITS["test-a"] if j.scenario == "w1"
        ]
        self.setup = synthetic.simulate(self.job)

    def verdict(self, job=None):
        with patch.object(engine, "witnesses", return_value=self.pair):
            return engine.compare(None, job or self.job, self.setup)

    def test_exact_and_exploratory_never_confused(self):
        self.assertTrue(self.verdict()["matched"])
        self.setup["proof"]["exposure"]["raw"] = "a" * 64
        result = self.verdict()
        self.assertFalse(result["matched"])
        self.assertTrue(result["exploratory"])
        self.assertIsNone(evaluation.primary("w1", result["matched"], [])["value"])
        self.assertFalse(self.verdict(operations.UNITS["fork-list"][0])["exploratory"])
        self.setup["proof"]["aligned"]["target"] = "other"
        self.assertFalse(self.verdict()["exploratory"])

    def test_suffix_and_availability(self):
        self.pair[1]["proof"]["suffix"][1]["view"] = "a" * 64
        self.assertTrue(self.verdict()["exploratory"])
        self.pair[1]["proof"]["suffix"][0]["cursor"] = 777
        self.assertFalse(self.verdict()["exploratory"])
        self.pair[1] = copy.deepcopy(self.pair[0])
        self.pair[1]["available"] = False
        self.assertFalse(self.verdict()["matched"])
        self.assertFalse(self.verdict()["exploratory"])

    def test_uncertain_images_do_not_change_prompt_or_force_play(self):
        trace = synthetic.Sequence()
        public = []

        def decide(slot, visible, context):
            public.append(contract.encode(slot, visible, **context)[1])
            return contract.request(slot, visible, **context), dict(kind="stop", keys=[])

        for verdict in (self.verdict(), dict(matched=False, available=True, exploratory=True)):
            skipped = []
            result = play.conduct(
                self.job,
                trace,
                trace.setup(self.job),
                verdict,
                decide,
                lambda *args, **kw: None,
                lambda s, reason: skipped.append(reason),
            )
            self.assertEqual(result["delivered"], 0)
            self.assertEqual(result["attempted"], 1)
            self.assertEqual(skipped, ["voluntary-stop"] * 99)
        self.assertEqual(public[0], public[1])

    def test_only_disjoint_sources_for_worlds(self):
        with patch.object(engine._core, "parent", return_value={"state": {"seed": 4}}):
            with self.assertRaises(Refused):
                engine.worlds(None)

        def parent(st, w):
            return {"state": {"seed": 4 if w == "w1" else 8}}

        with (
            patch.object(engine._core, "parent", side_effect=parent),
            patch.object(engine, "witnesses", return_value=self.pair),
        ):
            self.assertTrue(all(r["matched"] for r in engine.worlds(None).values()))

    def test_skips_unmatched_or_ineligible(self):
        skips = []
        result = play.conduct(
            self.job,
            None,
            self.setup,
            dict(available=True, matched=False),
            self.fail,
            self.fail,
            lambda s, why: skips.append((s.id, why)),
        )
        self.assertEqual(result["attempted"], 0)
        self.assertEqual([s for s, _ in skips], [s.id for s in plan.SLOTS[1:101]])
        self.assertEqual(set(reason for _, reason in skips), {"unmatched"})

    def test_no_doubled_or_unordered_launch(self):
        engine.admit("isolation", ["1-A"], None, [])
        for names in (["1-A", "2-B"], ["2-B"]):
            with self.assertRaises(Refused):
                engine.admit("isolation", names, None, [])
        with self.assertRaises(Refused):
            engine.admit("life-w1", ["w1-full"], None, [])
        st = fixtures.Memory()
        engine.check_seals(st)
        st.journal("assignments").write("closed", unit="isolation")
        with self.assertRaises(Refused):
            engine.check_seals(st)

    def test_cannot_reopen_an_incomplete_rehearsal(self):
        good = dict(
            assignments=499,
            real_attempts=0,
            replay=registration.rehearsal.PACKETS,
            ordered=registration.rehearsal.ORDERED,
        )
        registration.check_rehearsal(good)
        for change in (
            dict(assignments=498),
            dict(real_attempts=1),
            dict(replay="changed"),
            dict(ordered="changed"),
        ):
            with self.assertRaises(Refused):
                registration.check_rehearsal({**good, **change})
