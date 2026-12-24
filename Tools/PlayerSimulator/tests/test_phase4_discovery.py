"""Investigator controls must stay outside both player contracts."""

import unittest
from dataclasses import replace
from unittest.mock import patch

from campaign2.cognition import cases
from phase4 import discovery, rabbit, transfer, weather
from player_sim.controls import tap
from player_sim.storage import Refused


class Core(unittest.TestCase):
    def test_mixed_standalone_outcomes_are_preserved(self):
        r = discovery.rules()
        self.assertEqual(r["passed"], 69)
        self.assertEqual(len(r["names"]), 11)
        self.assertEqual(
            set(r["failures"]),
            {
                "CuringRestartsAfterLossAndReturnOfABreeder(1729)",
                "CuringWithoutADownstreamMarketHasNoInventedBusiness",
            },
        )
        with patch.object(discovery, "SEAL", "0" * 64), self.assertRaises(Refused):
            discovery.rules()


class Rabbit(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.results = rabbit.report()

    def test_eligibility_and_promise(self):
        given, held, signed, *others = rabbit.branches()
        self.assertTrue(cases.contrast(given, held))
        self.assertTrue(cases.contrast(given, signed))
        self.assertFalse(any(cases.contrast(given, other) for other in others))
        for mismatch in ({"tick": 3}, {"random": 3}, {"origin": "different"}, {"seen": False}):
            self.assertFalse(cases.contrast(given, replace(held, **mismatch)))
        rows = self.results["branches"]
        self.assertEqual(
            (rows["timely"]["count"], rows["held"]["count"], rows["signed"]["count"]), (3, 2, 2)
        )
        self.assertEqual(rows["signed"]["refreshed"]["contradiction"], "failed prediction")
        self.assertEqual(rows["no market"]["status"], "unresolved market")
        self.assertEqual(rows["no demand"]["status"], "no demand")

    def test_held_open_reopening_and_next_opportunity(self):
        d = self.results
        self.assertIsNone(d["actual_focus_refresh"])
        self.assertFalse(d["live_contrast"])
        rows = d["branches"]
        self.assertTrue(rows["held"]["held_changes"])
        self.assertFalse(rows["away"]["held_changes"])
        self.assertNotEqual(rows["away"]["refreshed"]["open"], rows["held"]["refreshed"]["open"])
        self.assertEqual((rows["blocked"]["count"], rows["cleared"]["count"]), (3, 2))
        self.assertIn("might", d["later"]["belief"])

    def test_identical_exposures_both_roles_and_one_clue(self):
        d = self.results
        self.assertEqual(len(d["equal_visible"]), 6)
        rows = d["branches"]
        for name in d["equal_visible"]:
            for kind in ("stale", "refreshed"):
                self.assertEqual(rows["absent"][kind], rows[name][kind])
        self.assertEqual(d["distinct_player_payloads"], 1)
        self.assertNotEqual(d["clue"]["before"], d["clue"]["after"])
        self.assertFalse(d["clue"]["changed_choice"])


class Weather(unittest.TestCase):
    def test_mechanical_controls(self):
        d = weather.mechanics()
        self.assertEqual(
            d["fixture_natural_moisture"],
            {
                "prepared": 10,
                "unprepared plantable grass": 0,
                "roof": 0,
                "crowded": 0,
                "mature": 0,
                "already wetter": 20,
                "empty": 0,
            },
        )
        self.assertEqual(d["replant_after_reload"], [0, 10])
        self.assertEqual(d["cast"]["after_shower"], d["cast"]["after_refresh"])
        self.assertEqual(d["cast"]["forced_indoor_pair"], [40, 0])

    def test_motion_does_not_determine_explanation(self):
        report = weather.report()
        stable, moving, dry, both = report["responses"]
        self.assertEqual(stable["reading"], moving["reading"])
        self.assertEqual(stable["weather"], dry["weather"])
        self.assertEqual(moving["weather"], both["weather"])
        self.assertEqual(stable["belief"]["scope"], "generally")
        self.assertEqual(dry["belief"]["scope"], "similar cases")
        self.assertEqual(dry["belief"]["confidence"], "unknown")
        self.assertIsNone(moving["considered_spell"])
        self.assertIsNone(report["live_understanding"])
        self.assertEqual(moving["selected"], both["selected"])
        self.assertTrue(report["empty_cast"]["speculative"])


class Transfer(unittest.TestCase):
    def test_matched_scenes_and_no_automatic_credit(self):
        d = transfer.report()
        self.assertEqual(d["decisions"], 8)
        self.assertIsNone(d["live_restraint"])
        self.assertIsNone(d["live_transfer"])
        for row in d["origins"].values():
            a, b = row["experience"], row["neutral"]
            for field in ("fork", "history", "views", "supplies"):
                self.assertEqual(a[field], b[field])
            for field in ("lesson", "note", "selector"):
                self.assertNotEqual(a[field], b[field])
            self.assertNotIn("nearby", b["note"])
            self.assertFalse(a["dispatched"])
            self.assertIsNone(a["consequence"])

    def test_changed_origin_or_input_excludes_pair(self):
        a = transfer.prepare("distraction", True)
        b = transfer.prepare("distraction", False)
        different = transfer.prepare("bystander", False)
        with self.assertRaises(Refused):
            transfer.match(a, different)
        with self.assertRaises(Refused):
            transfer.match(a, (b[0], b[1], a[2]))
        with self.assertRaises(Refused):
            transfer.match(a, a)
        b[0].life.current.actions[-1]["keys"] = tap("W")["keys"]
        with self.assertRaises(Refused):
            transfer.match(a, b)

    def test_restraint_requires_visible_opportunity_and_evidence(self):
        candidate = transfer.Outcome(
            verified=True,
            offered=True,
            learned=True,
            unsafe=True,
            threw=False,
            expectation=True,
            noticed=True,
            avoidance_evidence=True,
        )
        for change, expected in (
            ({}, "supported restraint"),
            ({"avoidance_evidence": False}, "non-use unresolved"),
            ({"noticed": None}, "non-use unresolved"),
            ({"noticed": False}, "missed opportunity"),
            ({"verified": False}, "no verified build"),
            ({"offered": False}, "missing opportunity"),
            ({"threw": None}, "consequence unresolved"),
            ({"threw": True}, "possible overgeneralization"),
            ({"threw": True, "unsafe": False, "trial": True}, "experiment"),
            ({"threw": True, "unsafe": False, "learned": False}, "prior knowledge possible"),
            ({"threw": True, "unsafe": False}, "reuse candidate"),
            ({"relevant": False}, "unrelated non-use"),
        ):
            with self.subTest(change=change):
                self.assertEqual(transfer.classify(replace(candidate, **change)), expected)
