import unittest
from player_sim.controls import tap
from player_sim.storage import Refused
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

    def test_episode_index_counts_entries_and_bounds_follow_up(self):
        normal = "Normal"
        aim = "AwaitingDirection"
        ask = "AwaitingTalkDirection"
        keys = ["Enter", "Enter", "F11", "pause", "Escape", "C", "Period", "Digit1", "L"]
        modes = [normal, aim, aim, aim, aim, normal, ask, normal, aim, normal]
        rows = [
            dict(step=i + 1, key=k, mode=modes[i], after=modes[i + 1]) for i, k in enumerate(keys)
        ]
        prompts = analysis.evidence_windows(rows)["prompts"]
        self.assertEqual([p["step"] for p in prompts], [2, 7, 9])
        self.assertEqual(
            [p["category"] for p in prompts], ["repeat trigger", "underfoot", "direction"]
        )
        self.assertEqual(prompts[0]["follow_up"], keys[2:7])
        self.assertEqual(prompts[0]["exit_step"], 5)
        self.assertEqual(prompts[0]["exit_key"], "Escape")
        self.assertEqual(prompts[-1]["follow_up"], [])
        cut = analysis.evidence_windows(rows[:4])["prompts"][0]
        self.assertEqual(cut["follow_up"], ["F11", "pause"])
        self.assertIsNone(cut["exit_step"])
        self.assertEqual(analysis.evidence_windows(rows[:1])["prompts"], [])
        with self.assertRaises(Refused):
            analysis.evidence_windows(rows[:2] + rows[3:])

    def test_travel_and_dialogue_candidates_are_not_scores(self):
        rows = [
            dict(step=i, key="D", mode="Normal", after="Normal", tick=t, moved=m)
            for i, (t, m) in enumerate([(10, False), (0, False), (10, True), (0, False)], 1)
        ]
        events = analysis.evidence_windows(rows)
        self.assertEqual([e["ticks"] for e in events["stationary"]], [10, 0, 0])
        self.assertEqual([e["next_move"] for e in events["stationary"]], [3, 3, None])
        self.assertIsNone(analysis.evidence_windows(rows[:2])["stationary"][0]["next_move"])
        rows = [
            dict(step=1, key="pause", mode="DialogueOpen", after="DialogueOpen", timing={}),
            dict(
                step=2,
                key="Enter",
                mode="DialogueOpen",
                after="Normal",
                timing=dict(changed=2400, age=2.8),
            ),
        ]
        events = analysis.evidence_windows(rows)
        self.assertEqual([e["changed"] for e in events["dialogue"]], [None, 2400])
        self.assertFalse(events["prompts"])
        self.assertFalse(events["stationary"])

    def test_pooled_latency_without_pause_settlement_or_missing_counts(self):
        def step(inference, **timing):
            return dict(timing=dict(inference=inference, host_queue=0.002, **timing))

        pause = step(3, wait=1)
        self.assertTrue(all(v is None for v in analysis.latency([]).values()))
        self.assertIsNone(analysis.latency([pause])["key_wait_s"])
        self.assertIsNone(analysis.latency([pause])["count_s"])
        samples = [
            step(n, age=n + 1, queue_to_down=0.005, pre_gap=0.04, wait=0.32) for n in (2, 6, 9)
        ]
        measured = analysis.latency(samples + [pause])
        self.assertEqual(measured["inference_s"]["median"], 4.5)
        self.assertEqual(measured["host_queue_ms"]["n"], 4)
        self.assertEqual(measured["host_queue_ms"]["median"], 2)
        self.assertEqual(measured["queue_to_down_ms"]["p90"], 5)
        self.assertEqual(measured["pre_gap_ms"]["median"], 40)
        self.assertEqual(measured["age_s"]["median"], 7)
        self.assertEqual(measured["key_wait_s"]["n"], 3)
        self.assertEqual(measured["key_wait_s"]["maximum"], 0.32)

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
