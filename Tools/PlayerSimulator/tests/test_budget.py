import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from player_sim.controls import tap
from player_sim.local import settings
from player_sim.mac import new_run
from player_sim.player import Reply
from player_sim.session import Budget, decide, manual, dry_plan
from player_sim.storage import Refused, append, config, read, rows


class TestBudget(unittest.TestCase):
    def test_fixture_campaign_cannot_receive_live_assignments(self):
        with self.assertRaisesRegex(Refused, "fixture campaign"):
            dry_plan(dict(config(), campaign="fixture-demo"), "curious", 5)

    def test_build_and_decision_capacity_before_server_or_game(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            run = new_run(root, "trial")
            append(root / "roster.jsonl", run="prior", max_decisions=80)
            append(root / "roster.jsonl", run=run.name, max_decisions=80)
            with patch(
                "player_sim.session.shutil.disk_usage",
                return_value=type("Disk", (), {"free": 10**11}),
            ):
                for k in ("campaign_decisions", "campaign_build_mib", "campaign_tokens"):
                    with self.assertRaises(Refused):
                        Budget({**config(), k: 100}, run).admit(False)
                b = Budget({**config(), "tokens": 1}, run)
                b.admit(True)
                with patch("select.select", return_value=([], [], [])), patch("builtins.print"):
                    with self.assertRaisesRegex(Refused, "time_limit"):
                        manual(1, run, b"frame", b)
            self.assertFalse((root / "budget.jsonl").exists())
            self.assertEqual(dry_plan(config(), "curious", 180, True)["inference_calls"], 0)

    def test_reserve_before_inference_across_runs(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            run = new_run(root, "a")
            cfg = {**config(), "campaign_calls": 1}
            budget = Budget(cfg, run)
            calls = []

            class Example:
                def decide(self, request):
                    calls.append(request)
                    assert read(run / "player/1.json")["request"] == request.record()
                    assert rows(root / "budget.jsonl")[0]["event"] == "call"
                    return Reply(tap("V"), "fixture", {})

            for r in (run, new_run(root, "b")):
                if r != run:
                    budget.end()
                    budget = Budget(cfg, r)
                    with self.assertRaises(Refused):
                        decide(r, 1, b"frame", [], "", budget, Example(), settings(1))
                else:
                    self.assertEqual(
                        decide(r, 1, b"frame", [], "", budget, Example(), settings(1)), tap("V")
                    )
            self.assertEqual(len(calls), 1)

    def test_token_disk_and_time_limits(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            run = new_run(root, "a")
            for k in (
                "tokens",
                "campaign_tokens",
                "disk_mib",
                "campaign_disk_mib",
                "seconds",
                "campaign_seconds",
            ):
                with self.assertRaises(Refused):
                    Budget({**config(), k: 1}, run).reserve()
            self.assertFalse((root / "budget.jsonl").exists())
