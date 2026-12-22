"""Check admission and analysis with no game, user files or provider access."""

import io
import tempfile
import unittest
from contextlib import nullcontext, redirect_stderr
from pathlib import Path
from unittest.mock import patch

from player_sim import autonomous, design, investigator, pilot, player, resources
from player_sim.__main__ import parser
from player_sim.controls import tap
from player_sim.storage import Refused, config, read, rows


class Autonomous(unittest.TestCase):
    def setUp(self):
        self.cfg = config()
        self.spec = design.expand(self.cfg, read(design.PLAN))

    def test_both_starts_keep_the_same_unassigned_contract(self):
        a, b = [autonomous.plan(self.cfg, self.spec, k) for k in autonomous.STARTS]
        self.assertEqual(a["mode"], "silent")
        self.assertEqual(a["viewport"], [1280, 800])
        self.assertEqual(a["config"]["profiles"][a["profile"]], "")
        self.assertEqual(a["context"], player.context())
        self.assertNotIn("requested_seed", a)
        self.assertNotIn("retry_of", a)
        self.assertEqual((a["max_decisions"], a["inference_calls"]), (60, 60))
        self.assertEqual({k for k in a if a[k] != b[k]}, {"sampling_seed", "pilot_assignment"})
        with self.assertRaises(Refused):
            autonomous.plan(self.cfg, self.spec, "r02")

    def test_no_launch_without_both_explicit_flags(self):
        args = ["autonomous", "--assignment", "a01"]
        for extra in (
            [],
            ["--live-model"],
            ["--live-game"],
            ["--live-model", "--live-game", "--retry-of", "a01"],
        ):
            with redirect_stderr(io.StringIO()), self.assertRaises(SystemExit):
                parser().parse_args(args + extra)
        self.assertTrue(parser().parse_args(args + ["--live-game", "--live-model"]).live_model)

    def test_closed_failure_stays_charged_and_cannot_retry(self):
        def play(cfg, proposed, *, window):
            self.assertEqual(window.key, proposed["pilot_assignment"])
            window.reserve("synthetic")
            if window.key == "a01":
                raise Refused("ambiguous delivery")
            return "completed"

        with (
            tempfile.TemporaryDirectory() as d,
            patch.object(autonomous, "ROOT", Path(d).resolve()),
            patch.object(autonomous, "exclusive", nullcontext),
            patch.object(pilot, "approval", return_value=self.spec),
            patch.object(autonomous.session, "play", side_effect=play),
            patch.object(
                resources.shutil, "disk_usage", return_value=type("Disk", (), {"free": 10**11})
            ),
        ):
            with self.assertRaises(Refused):
                autonomous.run(self.cfg, "a02")
            with self.assertRaisesRegex(Refused, "ambiguous delivery"):
                autonomous.run(self.cfg, "a01")
            with self.assertRaisesRegex(Refused, "already started"):
                autonomous.run(self.cfg, "a01")
            self.assertEqual(autonomous.run(self.cfg, "a02"), "completed")
            events = rows(autonomous.ROOT / "pilot-v15-capacity.jsonl")
            self.assertEqual(
                [e["status"] for e in events if e["event"] == "end"], ["failed", "closed"]
            )
            self.assertEqual(resources.review(self.cfg, events)["calls"], 2)

    def test_alternating_review_is_maximal_and_preserves_odd_tail(self):
        entries = [dict(step=n, action=tap(k)) for n, k in enumerate("XXQXQXQCCCDCDCD", 1)]
        found = investigator.alternations(entries)
        self.assertEqual([(r["first"], r["last"]) for r in found], [(2, 7), (10, 15)])
        self.assertEqual(investigator.alternations(entries[:4]), [])
        self.assertEqual(investigator.alternations(entries[7:10] * 2), [])
