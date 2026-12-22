import tempfile
import unittest
from dataclasses import replace
from pathlib import Path
from unittest.mock import patch

from player_sim.resources import ISOLATION, Allocation, allocate, forecast, review
from player_sim.storage import Refused, config, rows


class Limits(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.root = Path(d.name).resolve()
        self.cfg = config()
        self.limits = Allocation(2, 1, 0, 30, 32)
        self.enterContext(
            patch(
                "player_sim.resources.shutil.disk_usage",
                return_value=type("Disk", (), {"free": 10**12}),
            )
        )

    def test_group_failure_keeps_reserved_call_no_repeat(self):
        with (
            self.assertRaisesRegex(Refused, "inference_limit"),
            allocate(self.cfg, "g01", self.limits, self.root) as w,
        ):
            w.reserve("t01")
            w.reserve("t02")
        log = rows(w.log)
        self.assertEqual(log[-1]["status"], "failed")
        self.assertEqual(review(self.cfg, log)["tokens"], 8192)
        with self.assertRaises(Refused), allocate(self.cfg, "g01", self.limits, self.root):
            pass
        with self.assertRaises(Refused):
            review(self.cfg, log[:-1])
        with self.assertRaises(Refused):
            review(self.cfg, [*log, log[-1]])
        with self.assertRaises(Refused):
            w.reserve("t03")

    def test_scripted_costs_and_joint_caps(self):
        self.assertEqual(forecast(self.cfg, [ISOLATION, self.limits])["build_mib"], 30720)
        for key in (
            "campaign_decisions",
            "campaign_calls",
            "campaign_tokens",
            "campaign_seconds",
            "campaign_build_mib",
            "campaign_disk_mib",
        ):
            with self.subTest(key=key), self.assertRaises(Refused):
                forecast(dict(self.cfg, **{key: 1}), [ISOLATION, self.limits, self.limits])
        for field in ("seconds", "calls", "disk_mib", "decisions"):
            with self.assertRaises(Refused):
                forecast(self.cfg, [replace(self.limits, **{field: 99999})])

    def test_overlap_clock_and_storage(self):
        with allocate(self.cfg, "g01", self.limits, self.root) as w:
            with self.assertRaises(Refused), allocate(self.cfg, "g02", self.limits, self.root):
                pass
            with self.assertRaisesRegex(Refused, "disk_limit"):
                w.check(32 * 1024**2, 1)
            with (
                patch("player_sim.resources.time.monotonic", return_value=w.until),
                self.assertRaisesRegex(Refused, "time_limit"),
            ):
                w.reserve("t01")
        self.assertEqual(review(self.cfg, rows(w.log))["calls"], 0)
