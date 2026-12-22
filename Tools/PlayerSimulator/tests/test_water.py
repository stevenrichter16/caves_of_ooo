"""Synthetic snapshots exercise the water scorer without a game or provider."""

import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from player_sim import reports, session, water
from player_sim.__main__ import execute, parser
from player_sim.storage import Refused, append, digest, rows


def trace():
    item = "v1|TonicFlask|1|water|4|"
    actions = [
        "",
        "C",
        "LeftArrow",
        "C",
        "Enter",
        "Escape",
        "C",
        "LeftArrow",
        "P",
        "RightArrow",
        "Enter",
    ]
    data = {
        i: dict(
            batch=i,
            launch="one",
            game="g",
            seed=10,
            character="a",
            zone="village",
            x=8,
            y=10,
            inventory=[item],
            pools=[],
            keys=[key] if key else [],
        )
        for i, key in enumerate(actions, 1)
    }
    data[11].update(inventory=["v1|TonicFlask|1|water|3|"], pools=["p|water|1|7|10"])
    return data


class Water(unittest.TestCase):
    def test_same_target_one_measure(self):
        result = water.compare(trace(), 3, 8, 10)
        self.assertEqual(result["target"], [7, 10])
        self.assertEqual(
            result["changes"], [dict(step=10, vessel_delta=-1, ground_delta=1, matched_debit=True)]
        )
        self.assertIn("| 10 | -1 | +1 | yes |", reports.water_report(result))
        self.assertEqual(len(result["samples"]), 11)
        self.assertEqual(
            [i["vessel"] for i in result["intervals"]], [[4, 4], [4, 4], [4, 4], [4, 3]]
        )
        self.assertEqual(result["intervals"][1]["last"], 5)
        self.assertIn(
            "| deliberate | [8–10](replay.html#8) | 4 → 3 | 0 → 1 |", reports.water_report(result)
        )

    def test_undeclared_overlap_and_second_source(self):
        with self.assertRaisesRegex(Refused, "window"):
            water.compare(trace(), 3, 5, 10)
        data = trace()
        data[9]["inventory"] = [*data[9]["inventory"], "v2|TonicFlask|1|water|2|"]
        with self.assertRaisesRegex(Refused, "second water vessel"):
            water.compare(data, 3, 8, 10)

    def test_early_spend_is_distinct_from_deliberate_and_reopening(self):
        data = trace()
        for n in range(5, 9):
            data[n].update(inventory=["v1|TonicFlask|1|water|3|"], pools=["p|water|1|7|10"])
        result = water.compare(data, 3, 8, 10)
        self.assertEqual(
            [(s["first"], s["last"]) for s in result["intervals"]],
            [(1, 2), (3, 5), (6, 7), (8, 10)],
        )
        self.assertEqual(result["intervals"][1]["vessel"], [4, 3])
        self.assertEqual([d["step"] for d in result["changes"]], [4, 8, 10])

    def test_registration_is_guided_only_and_has_no_inference(self):
        command = "run --scenario opening --profile curious --study well --max-decisions 80 --dry-run --mode "
        with (
            patch("socket.socket", side_effect=AssertionError),
            patch("subprocess.Popen", side_effect=AssertionError),
        ):
            with self.assertRaises(Refused):
                execute(parser().parse_args((command + "silent").split()))
            plan = execute(parser().parse_args((command + "guided").split()))
            self.assertEqual(
                plan["study"]["sha256"],
                "8450ef51fe3d3e488fd484fc72d77ab8df2470aafc88abe37c5e9c9fd566a3af",
            )
            self.assertEqual(plan["inference_calls"], 0)

    def test_absent_metadata_and_unchanged_volume_are_distinct(self):
        data = trace()
        data[11].update(inventory=data[1]["inventory"], pools=[])
        self.assertEqual(water.compare(data, 3, 8, 10)["changes"], [])
        data.pop(5)
        with self.assertRaises(Refused):
            water.compare(data, 3, 8, 10)

    def test_other_pool_spending_or_empty_vessel(self):
        data = trace()
        data[11]["pools"] = ["p|water|1|8|11"]
        self.assertFalse(water.compare(data, 3, 8, 10)["changes"][0]["matched_debit"])
        data[11].update(inventory=["v1|TonicFlask|1||0|"], pools=["p|water|4|7|10"])
        self.assertTrue(water.compare(data, 3, 8, 10)["changes"][0]["matched_debit"])
        data[4].update(inventory=["v1|TonicFlask|1|water|2|"])
        self.assertEqual([c["step"] for c in water.compare(data, 3, 8, 10)["changes"]], [3, 4, 10])

    def test_missing_or_mismatched_evidence(self):
        for n, edit in (
            (9, dict(x=9)),
            (6, dict(zone="elsewhere")),
            (3, dict(character="b")),
            (8, dict(keys=["UpArrow"])),
            (4, dict(inventory=["v2|TonicFlask|1|water|4|"])),
            (10, dict(inventory=[])),
            (11, dict(pools=["a|water|1|7|10"] * 2)),
            (7, dict(launch="other")),
            (3, dict(inventory=["v1|TonicFlask|1||0|"])),
        ):
            data = trace()
            data[n].update(edit)
            with self.subTest(edit=edit), self.assertRaises(Refused):
                water.compare(data, 3, 8, 10)

    def test_guided_marks_precede_the_key_and_cannot_send_keys(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            run = session.mac.new_run(root, "run")
            events = run / "decisions.jsonl"
            append(events, batch=1, event="driver_completed", view=digest(b"view"))
            with (
                patch("builtins.print"),
                patch("builtins.input", side_effect=["mark context Test only", "C"]),
            ):
                key = session.manual(1, run, b"view")
            self.assertEqual(key["keys"], ["C"])
            self.assertEqual(len(rows(events)), 1)
            append(events, batch=2, event="selected")
            self.assertEqual(water.declarations(run)["context"]["statement"], "Test only")
            append(
                run / "investigator/operator.jsonl",
                run="run",
                step=1,
                label="late",
                statement="This statement came after the next dispatch.",
                view=digest(b"view"),
            )
            with self.assertRaises(Refused):
                water.declarations(run)
            self.assertEqual(water.evaluate(run, trace(), 10)["status"], "not evaluable")
