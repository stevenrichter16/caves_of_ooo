import tempfile
import unittest
from pathlib import Path

from player_sim import origins, replay, staging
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
