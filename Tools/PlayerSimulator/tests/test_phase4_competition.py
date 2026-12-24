import unittest
from unittest.mock import patch

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from phase4 import competition as c
from phase4 import contract, controls, retrieval
from phase4 import fixtures as f
from player_sim.controls import tap
from player_sim.storage import canonical


class Competition(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with patch.object(selector, "select", wraps=selector.select) as invoked:
            cls.data = c.report()
            cls.invoked = invoked.call_count
        cls.rows = {(r["arm"], r["depth"], r["case"]): r for r in cls.data["rows"]}

    def test_capacity_recency_and_relevance_are_distinct(self):
        self.assertEqual(len(self.rows), 165)
        for arm, config in retrieval.ARMS.items():
            for n in c.DEPTHS:
                row = self.rows[arm, n, "group"]
                self.assertEqual(row["stored"], min(n + 2, config.active))
                self.assertEqual(row["sent"], config.recall)
                self.assertEqual(row["retained"], n + 2 <= config.active)
                self.assertEqual(row["retrieved"], row["retained"] and config.policy == "context")
                self.assertEqual(row["retrieved"], row["in_request"])
                self.assertIsNone(row["consequence"])
                self.assertFalse(self.rows[arm, n, "irrelevant"]["retrieved"])
                for same in ("injured", "bystander", "distraction", "misleading"):
                    self.assertEqual(row["slot"], self.rows[arm, n, same]["slot"])
        self.assertEqual(self.rows["B", 24, "group"]["rank"], 26)
        self.assertEqual(self.rows["D", 24, "group"]["rank"], 2)
        self.assertEqual(self.rows["A", 5, "group"]["public"], self.rows["E", 5, "group"]["public"])

    def test_cost_crowding_and_unreported_or_misleading_cue(self):
        d = self.rows["D", 12, "crowding"]
        e = self.rows["E", 12, "crowding"]
        self.assertEqual((d["rank"], e["rank"], d["slot"], e["slot"]), (4, 4, None, 4))
        self.assertEqual(d["score"]["association"], 4)
        self.assertEqual(d["score"]["overlap"], 0)
        self.assertNotEqual(d["synthetic_choice"], e["synthetic_choice"])
        for key in (
            "action_added_bytes",
            "update_added_bytes",
            "action_wire_delta",
            "update_wire_delta",
        ):
            self.assertGreater(e["size"][key], d["size"][key])
        self.assertTrue(
            all(r["size"]["note_bytes"] <= retrieval.MAX_BYTES for r in self.rows.values())
        )
        for arm in "DE":
            self.assertTrue(self.rows[arm, 12, "misleading"]["retrieved"])
            self.assertFalse(self.rows[arm, 12, "paraphrase"]["retrieved"])
            self.assertFalse(self.rows[arm, 12, "unreported"]["retrieved"])
        self.assertTrue(self.rows["E", 5, "unreported"]["retrieved"])
        self.assertFalse(self.rows["D", 5, "unreported"]["retrieved"])

    def test_controls_and_matched_echo_failures(self):
        data = self.data["controlled"]
        self.assertEqual(len(data), 10)
        self.assertEqual(sum(r["choices"] for r in data), 252)
        self.assertGreaterEqual(self.invoked, 252 + 165)
        skips = {r["arm"]: r["skip"] for r in data if r["skip"]}
        self.assertEqual(skips, {"A": "evicted", "C": "evicted", "B": "not retrieved"})
        for row in data:
            if row["choices"]:
                self.assertEqual(row["choices"], 36)
                self.assertFalse(row["descriptive_rule"])
                self.assertEqual([v["reduction"] for v in row["settings"]], [4, 4, 4])
        self.assertEqual((self.data["requests"], self.data["dispatches"]), (0, 0))
        self.assertIsNone(self.data["human_validity"])

    def test_wrong_guess_unfamiliar_phrasing_and_rediscovery(self):
        data = self.data["extensions"]
        for pairs in data["examples"].values():
            self.assertEqual(sum(row["D"]["supplied"] for row in pairs.values()), 1)
            self.assertFalse(any(row["B"]["supplied"] for row in pairs.values()))
        err = data["mistake"]
        self.assertEqual(err["copy_substitute"], tap("V"))
        self.assertEqual([r["rank"] for r in err["later"].values()], [4, 5])
        self.assertFalse(any(r["supplied"] for r in err["later"].values()))
        again = data["rediscovery"]
        self.assertGreater(again["new_id"], again["first_id"])
        self.assertEqual(again["previous_uses"], 0)

    def test_only_already_verified_native_receipt_reactivates_a_term(self):
        p = f.start("public", m.render("Road"), limits=retrieval.ARMS["D"])
        for phrase in ("Rain in the east", "Coins paid", "A lamp", "An inn"):
            f.step(p, tap("DownArrow"), m.render(phrase), f.note(phrase))
        self.assertNotIn(1, retrieval.positions(p.life.state))
        native = controls.frame("guide-02")
        # An unchanged full native view is insufficient without player-originated evidence.
        f.step(p, tap("RightArrow"), native)
        self.assertNotIn(1, retrieval.positions(p.life.state))
        note = controls.lesson().life.state.beliefs[1]["proposition"]
        with patch("phase4.memory._ocr", side_effect=AssertionError):
            f.step(p, tap("RightArrow"), native, f.note(note), native="recorded")
        self.assertIn(1, retrieval.positions(p.life.state))
        req = contract.decision(p.life)
        self.assertIn("Rain in the east", req.text)
        for private in (
            "slots",
            "active",
            "context",
            "direct",
            "source",
            "policy",
            "score",
            "guide-02",
        ):
            self.assertNotIn(private, canonical(contract.recall(p.life.state)).decode())
