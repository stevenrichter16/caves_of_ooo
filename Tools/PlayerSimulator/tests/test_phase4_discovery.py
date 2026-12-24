"""Investigator controls must stay outside both player contracts."""

import unittest
from dataclasses import replace
from unittest.mock import patch

from campaign2.cognition import cases
from phase4 import discovery, rabbit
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
