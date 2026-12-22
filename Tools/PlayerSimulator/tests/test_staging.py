import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from player_sim import design, origins, replay, staging
from player_sim.storage import Refused, atomic, digest, new_dir


class Staging(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.run = Path(temp.name).resolve()
        self.path = new_dir(new_dir(self.run / "investigator") / "private")
        self.public, _, _ = origins.from_recording(replay.FIXTURES / "r07", 31)
        self.receipt = dict(
            batch=3,
            launch="private",
            status="driver_completed",
            pending=False,
            stable=True,
            sha256=digest(self.public.current),
        )
        atomic(self.path / "3.png", self.public.current)

    def check(self, **change):
        atomic(self.path / "done.3", dict(self.receipt, **change), replace=True)
        return staging.preceding(self.run, "private", 3, self.public.current, [320, 180])

    def test_one_receipt_without_next_batch_or_answers(self):
        self.assertEqual(self.check(), self.receipt)
        run = replay.FIXTURES / "r07"
        other = replay.image(run, replay.playback(run)[0].after)
        with self.assertRaises(Refused):
            staging.preceding(self.run, "private", 3, other, [320, 180])

    def test_private_origin_must_match_the_actual_pre_action_start(self):
        folder = new_dir(new_dir(self.run / "origins") / "g01")
        source = dict(kind="archive", run="synthetic", step=3, start=dict(seed=121))
        origins.seal(folder, "control", self.public, [320, 180], "curious", source)
        with (
            patch.object(design, "STUDY", self.run),
            patch.object(staging, "historical") as historical,
        ):
            historical.return_value = self.public, source
            self.assertEqual(staging.recheck({}, "g01"), {"control": 121})
            historical.return_value = self.public, dict(source, start=dict(seed=123))
            with self.assertRaises(Refused):
                staging.recheck({}, "g01")

    def test_wrong_launch_future_batch_and_uncertain_receipts(self):
        for change in [
            dict(batch=4),
            dict(launch="other"),
            dict(status="sent"),
            dict(pending=True),
            dict(stable=False),
            dict(sha256="fake"),
        ]:
            with self.subTest(change=change), self.assertRaises(Refused):
                self.check(**change)
