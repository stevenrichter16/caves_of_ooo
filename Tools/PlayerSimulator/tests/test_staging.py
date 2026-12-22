import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from player_sim import design, local, origins, player, replay, staging
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, config, digest, new_dir, read


class Staging(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.run = Path(temp.name).resolve()
        self.path = new_dir(new_dir(self.run / "investigator") / "private")
        self.public, _, _ = origins.from_recording(replay.FIXTURES / "r07", 31)
        self.pair = origins.Public(self.public.current, self.public.current, (tap("Z"),))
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

    def test_original_turns_history_can_be_reassembled_only_with_matching_layout(self):
        fingerprint = self.pair.present(player.context("turns"), "").fingerprint()
        with (
            patch.object(origins, "from_recording", return_value=(self.pair, "", fingerprint)),
            patch.object(staging, "preceding", return_value=dict.fromkeys(staging.STATE)),
            patch.object(staging, "file_hash", return_value="packet"),
        ):
            args = self.run, 3, [320, 180], "curious", config()
            with self.assertRaises(Refused):
                staging.historical(*args)
            packet, source = staging.historical(*args, layout="turns")
            self.assertEqual(source["original_layout"], "turns")
            self.assertNotEqual(packet.present(player.context(), "").fingerprint(), fingerprint)

    def test_one_screen_synthetic_twins_do_not_disclose_the_explanation(self):
        cfg = config()
        trials = design.assignments(read(design.PLAN), "g05")
        public = origins.Public(None, self.public.current, ())
        wires = []
        for private in ("absent", "blocked", "delivered", "unscheduled"):
            folder = new_dir(self.run / private)
            source = dict(kind="synthetic", start=dict(seed=1, cause="CANARY_" + private))
            origins.seal(folder, "test", public, [320, 180], "curious", source, question="cause")
            pair = {}
            for role in ("choice", "probe"):
                t = next(a for a in trials if a["role"] == role)
                request, _ = origins.prepare(
                    folder, dict(t, origin="test", profile="curious", viewport=[320, 180]), cfg
                )
                self.assertEqual(request.images, (self.public.current,))
                self.assertEqual(player.QUESTIONS["cause"] in request.text, role == "probe")
                pair[role] = local.payload(request, t["options"])
                self.assertNotIn(b"CANARY_", pair[role])
            self.assertNotEqual(pair["choice"], pair["probe"])
            wires.append(pair)
        self.assertTrue(all(w == wires[0] for w in wires))

    def test_cannot_attribute_two_frames_to_a_synthetic_single_frame(self):
        folder = new_dir(new_dir(self.run / "origins") / "g05")
        source = dict(kind="synthetic", run="test", start=dict(seed=1), shown=False)
        origins.seal(folder, "test", self.pair, [320, 180], "curious", source)
        with (
            patch.object(design, "STUDY", self.run),
            patch.object(staging, "wicket", return_value=(self.pair, source)),
            self.assertRaises(Refused),
        ):
            staging.recheck({}, "g05")
