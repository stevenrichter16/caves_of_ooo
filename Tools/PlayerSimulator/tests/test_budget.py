import tempfile
import unittest
from pathlib import Path

from player_sim.controls import tap
from player_sim.local import settings
from player_sim.mac import new_run
from player_sim.player import Reply
from player_sim.session import Budget, decide
from player_sim.storage import Refused, config, read, rows


class TestBudget(unittest.TestCase):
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
