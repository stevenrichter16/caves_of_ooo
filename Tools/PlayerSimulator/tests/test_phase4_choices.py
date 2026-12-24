import unittest
from dataclasses import replace
from unittest.mock import patch

from campaign2.cognition import selector
from phase4 import comparison as c
from phase4 import contract, fixtures
from player_sim.controls import tap
from player_sim.storage import Refused


class Choices(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.scenes = tuple(c.examples())
        cls.initial = c.freeze(cls.scenes, unmatched_calibration=True)
        cls.stress = c.freeze(tuple(c.examples(same_input=True)))

    def test_three_origins_blinded_repeats_and_single_edit(self):
        self.assertEqual(len(self.initial), 36)
        self.assertEqual(len({d["history"] for d, _ in self.stress}), 1)
        self.assertEqual(len({d["settings"] for d, _ in self.initial}), 1)
        for i, scene in enumerate(self.scenes):
            rows = [(d, req) for d, req in self.initial if d["origin"] == i]
            self.assertEqual(len({req.images for _, req in rows}), 1)
            self.assertEqual(len({d["wire"] for d, _ in rows}), 3)
            for field in ("baseline", "head", "resources", "history", "policy", "exposure"):
                self.assertEqual(len({d[field] for d, _ in rows}), 1)
            for d, req in rows:
                for key in ("condition", "unrelated", d["resources"], d["head"], d["exposure"]):
                    self.assertNotIn(key, req.text)
                for index, label in ((1, "target"), (2, "unrelated")):
                    self.assertEqual(
                        scene.life.state.beliefs[index]["proposition"] in req.text,
                        d["condition"] != label,
                    )
                self.assertEqual(req.schema, c.player.SCHEMA)
        self.assertEqual(
            len(
                {tuple(d["condition"] for d, _ in self.initial[i : i + 3]) for i in range(0, 36, 3)}
            )
            > 1,
            True,
        )

    def test_actual_action_boundary_no_memory_or_world_claim(self):
        before = [s.life.head for s in self.scenes]
        with patch.object(selector, "select", wraps=selector.select) as call:
            summary, rows = c.evaluate(self.initial, list(c.tape(self.initial, "associate")))
        self.assertEqual(call.call_count, 36)
        self.assertEqual(before, [s.life.head for s in self.scenes])
        self.assertTrue(summary["descriptive_rule"])
        self.assertEqual(summary["single_choice_reversals"], 0)
        self.assertIn("artificial", summary["behavioral_effect"])
        self.assertEqual(len([v for v in rows if v["action"] == tap("L")]), 16)
        self.assertFalse(
            c.evaluate(self.initial, list(c.tape(self.initial, "noise")))[0]["descriptive_rule"]
        )

    def test_false_positive_and_previous_key_stress(self):
        result, _ = c.evaluate(self.initial, list(c.tape(self.initial, "copy")))
        self.assertTrue(result["descriptive_rule"])
        self.assertEqual(result["settings"][2]["reduction"], 3)
        self.assertEqual(result["single_choice_reversals"], 17)
        for mode in ("copy", "associate"):
            result, _ = c.evaluate(self.stress, list(c.tape(self.stress, mode)))
            self.assertFalse(result["descriptive_rule"])
            self.assertEqual([s["reduction"] for s in result["settings"]], [4, 4, 4])

    def test_new_comparisons_require_same_history_category_and_withheld_note(self):
        with self.assertRaisesRegex(Refused, "unmatched recent inputs"):
            c.freeze(self.scenes)
        first, second, third = c.examples(same_input=True)
        for change in ({"key": "R"}, {"resources": "z" * 64}, {"target": 2, "unrelated": 1}):
            with self.subTest(change=change), self.assertRaises(Refused):
                c.freeze((first, second, replace(third, **change)))

    def test_alias_fail_closed_no_edit_substitution(self):
        scene = next(c.examples())
        note = scene.life.state.beliefs[1]["proposition"]
        p = c.Player(scene.life)
        fixtures.step(p, tap("W"), c.m.render(note), fixtures.note(note))
        self.assertNotIn(note, contract.decision(p.life, drop=1).text)
        with self.assertRaises(Refused):
            c.freeze((scene, *self.scenes[1:]))
        with self.assertRaises(Refused):
            c.freeze((replace(scene, unrelated=1), *self.scenes[1:]))
        with self.assertRaises(Refused):
            c.freeze((self.scenes[0],) * 3)

    def test_missing_invalid_and_reassigned_replies(self):
        answers = list(c.tape(self.initial, "noise"))
        for wrong in (
            answers[1:],
            answers[::-1],
            [dict(answers[0], model="other"), *answers[1:]],
            [dict(answers[0], action={"answer": "not an action"}), *answers[1:]],
        ):
            with self.assertRaises(Refused):
                c.evaluate(self.initial, wrong)
        answers[0]["action"] = None
        result, rows = c.evaluate(self.initial, answers)
        self.assertIsNone(result["descriptive_rule"])
        self.assertIsNone(rows[0]["action"])
