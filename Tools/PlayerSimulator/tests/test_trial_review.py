import unittest

from player_sim import trial_review
from player_sim.controls import tap
from player_sim.storage import Refused


class Ratings(unittest.TestCase):
    def setUp(self):
        self.facts = {}
        self.labels = {}
        for arm in "ab":
            t = dict(
                role="choice",
                group="g02",
                origin="test",
                arm=arm,
                pair="test1",
                viewport=[1280, 800],
                profile="curious",
                options=dict(seed=2),
            )
            self.facts[arm] = dict(
                id=arm,
                status="recorded",
                action=tap("A"),
                wire="one",
                start="x",
                origin_sha="s",
                assignment=t,
            )
            self.labels[arm] = dict(category="candidate", success=True, note="compatible")

    def review(self):
        return trial_review.score(self.facts, "g02", self.labels)["choice"]["all"]

    def test_counts_each_origin_and_excludes_uncertain_member(self):
        self.assertEqual(self.review()["pairs"]["ab"]["both"], 1)
        self.labels["b"]["success"] = None
        r = self.review()
        self.assertEqual((r["successful"], r["observed"], r["ambiguous"]), (1, 2, 1))
        self.assertEqual(r["pairs"]["ab"]["status"], "not evaluable")
        self.assertEqual(r["pairs"]["ab"]["ambiguous"], 1)

    def test_missing_ratings_and_favorable_assignment_to_failure_rejected(self):
        self.facts["b"].update(status="failed", action=None)
        with self.assertRaises(Refused):
            self.review()
        self.labels["b"].update(category="technical", success=None)
        self.assertEqual(self.review()["pairs"]["ab"]["missing"], 1)
        self.labels.pop("a")
        with self.assertRaises(Refused):
            self.review()

    def test_reused_response_must_be_consistent(self):
        self.facts["b"].update(status="duplicate", parent="a")
        self.labels["b"]["success"] = False
        with self.assertRaises(Refused):
            self.review()
