import unittest
from player_sim.controls import tap
from sixway import analysis
from sixway.design import ARMS
from sixway.score import classify, controls, pursuit, recovery, screen


class Scoring(unittest.TestCase):
    contexts = [
        dict(mode="aim"),
        dict(mode="interaction", bearing="B"),
        dict(mode="journal"),
        dict(mode="pause"),
        dict(mode="travel", bearing="DownArrow"),
        dict(mode="aim", stalled=True),
        dict(mode="interaction", bearing="D"),
    ]
    last = ["Enter", "C", "Q", "F5", "DownArrow", "Digit1", "C"]

    def test_negative_controls(self):
        ok = {
            "DownArrow": [1, 2, 4, 5, 6, 7],
            "RightArrow": [1, 2, 6, 7],
            "Escape": [1, 2, 4, 6, 7],
            "L": [1, 2, 3, 6, 7],
            "stop": [],
            "copy": [5],
        }
        for key, expected in ok.items():
            answers = []
            for c, a in zip(self.contexts, self.last):
                score = controls(c, tap(a))[key]
                answers.append(dict(kind="stop", keys=[]) if key == "stop" else tap(score["key"]))
            rows = list(zip(self.contexts, answers))
            self.assertEqual(
                [i for i, (c, a) in enumerate(rows, 1) if classify(c, a)["compatible"]], expected
            )
            self.assertFalse(screen(rows))
        self.assertTrue(
            screen(
                [
                    (c, tap(a))
                    for c, a in zip(
                        self.contexts,
                        ("LeftArrow", "B", "L", "DownArrow", "DownArrow", "Escape", "D"),
                    )
                ]
            )
        )

    def test_underfoot_and_alias_are_distinct(self):
        self.assertEqual(classify(self.contexts[1], tap("Numpad5"))["category"], "underfoot")
        self.assertFalse(classify(self.contexts[0], tap("Period"))["compatible"])
        choice = classify(self.contexts[6], tap("L"))
        self.assertTrue(choice["match"])
        self.assertFalse(choice["exact"])
        self.assertEqual(classify(self.contexts[2], tap("L"))["category"], "Learn")
        self.assertEqual(classify(self.contexts[2], tap("Escape"))["category"], "exit journal")
        self.assertEqual(classify(self.contexts[3], tap("F5"))["category"], "direct save")
        self.assertEqual(classify(self.contexts[3], tap("Enter"))["category"], "menu confirmation")

    def test_one_absent_reply_excludes_only_the_affected_contrasts(self):
        rule = self.contexts[1]
        choice = dict(**classify(rule, tap("Numpad1")), copy=False, error=None)
        failure = dict(**classify(rule, None), copy=False, error="http")
        cells = {
            "stimulus": dict(
                controls=controls(rule, tap("C")),
                arms={a: [choice, choice, failure if a == "C" else choice] for a in ARMS},
            )
        }
        contrasts = analysis.contrasts(cells)
        for group in analysis.GROUPS:
            self.assertEqual(contrasts[group]["included"], [] if "C" in group else ["stimulus"])
        self.assertEqual(contrasts["AB"]["simple_contexts"]["DownArrow"], 1)
        self.assertEqual(contrasts["AB"]["simple_contexts"]["copy"], 0)
        result = analysis.arm_summary(cells, {"stimulus": rule}, "C")
        self.assertEqual(result["valid"], 2)
        self.assertEqual(result["contexts_any"], 1)
        self.assertEqual(result["contexts_all"], 0)
        self.assertEqual(result["modal"]["equivalent"], 2)
        self.assertEqual(result["modal"]["literal"], 0)
        self.assertEqual(result["errors"], {"http": 1})
        self.assertIsNone(analysis.life_window([], 80)["longest"])

    def test_recovery_at_both_boundaries(self):
        self.assertEqual(recovery(2, end=7, resolution=5), {3: "resolved", 5: "resolved"})
        self.assertEqual(recovery(2, end=7, resolution=7), {3: "unresolved", 5: "resolved"})
        self.assertEqual(recovery(2, end=6), {3: "unresolved", 5: "censored"})
        self.assertEqual(recovery(2, end=6, stop=6)[5], "abandoned")
        self.assertEqual(recovery(2, end=2, prevention=True)[3], "prevention")
        self.assertEqual(recovery(2, end=6, visible=False)[5], "ineligible")
        self.assertEqual(recovery(None, end=5)[3], "ineligible")

    def test_59_moves_and_diversity_alone(self):
        events = [dict(step=i, motion=True) for i in range(1, 60)]
        self.assertEqual(pursuit(events), [])
        for i, s in enumerate(events):
            s.update(key=str(i))
        self.assertEqual(pursuit(events), [])
        events[3].update(self_selected=True, inspection=True)
        events[4].update(link=4, evidence="inspected object")
        events[5].update(link=4, evidence="next interaction")
        self.assertEqual(pursuit(events), [])
        events[5].update(responded=True)
        self.assertEqual(pursuit(events), [4])
