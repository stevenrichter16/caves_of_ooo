import io
import json
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import Mock, patch

from player_sim import instruments, local, mac, origins, replay, well
from player_sim.controls import tap
from player_sim.storage import Refused, append, atomic, config, digest, file_hash, rows
from test_water_v2 import fixture


class Controls(unittest.TestCase):
    def test_declaration_freezes_items_and_coordinate(self):
        r = fixture()
        m = well.declaration(r[1], ["trial", "pour", "Numpad7", "a", "0", "0"])
        self.assertEqual(m["vessels"], dict(a=3, b=4))
        self.assertEqual(m["target"], [7, 5])
        exposures = [
            dict(batch=n, role="operator", declaration=dict(m, commit=n == 6)) for n in range(2, 7)
        ]
        review = well.controls(exposures, r)["trial"]
        self.assertEqual((review["status"], review["occupancy"]), ("passed", "empty-tile only"))
        exposures[2]["declaration"]["source"] = "b"
        with self.assertRaises(Refused):
            well.controls(exposures, r)
        with self.assertRaises(Refused):
            well.declaration(r[1], ["trial", "pour", "RightArrow", "a", "1", "2"])

    def test_no_auto_confirmation_or_mark_after_delivery(self):
        r = fixture()
        m = well.declaration(r[1], ["trial", "pour", "Numpad7", "a", "0", "0"])
        for words, mark in [
            (("P", "Enter"), None),
            (("P", "Enter"), m),
            (("commit", "Enter"), None),
            (("C", "Numpad1"), m),
            (("commit", "P", "Enter"), m),
        ]:
            with self.assertRaises(Refused):
                well.request(list(words), mark)
        self.assertEqual(well.request(["commit", "P"], m), ([tap("P")], True))
        self.assertEqual(well.request(["P"], m), ([tap("P")], False))
        self.assertTrue(well.matched_visits(r, 1, 2, 4))
        r[3]["x"] = 0
        self.assertFalse(well.matched_visits(r, 1, 2, 4))

    def test_scripted_stimulus_uses_only_public_pair_and_delivers_once(self):
        with tempfile.TemporaryDirectory() as name, redirect_stdout(io.StringIO()):
            root = Path(name).resolve()
            run = mac.new_run(root, "sequence")
            cfg = config()
            bridge = Mock(number=5)
            frame = replay.playback(replay.FIXTURES / "r07")[0]
            before = replay.image(replay.FIXTURES / "r07", frame.before)
            after = replay.image(replay.FIXTURES / "r07", frame.after)
            bridge.send.return_value = before
            history = [(before, tap("Period"))]
            public = origins.Public(before, after, (tap("Period"),))
            window = Mock(calls=0)
            window.remaining.return_value = 500
            window.limits.decisions = 180

            def reserve(ref):
                window.calls += 1
                append(
                    root / (cfg["campaign"] + "-capacity.jsonl"), id="r02", event="call", ref=ref
                )

            window.reserve.side_effect = reserve
            rig = instruments.Instruments(cfg, root, None, window)
            exposure = instruments.Exposure(rig, run, bridge, after)
            exposure.history = history
            action = tap("Z")

            def provider(*args):
                self.assertEqual(window.calls, 1)
                wire = json.loads(args[2])
                self.assertNotIn("occupied", wire["messages"][0]["content"])
                self.assertNotIn("operator-staged", wire["messages"][0]["content"])
                return dict(
                    model=local.MODEL,
                    done=True,
                    message=dict(content=json.dumps(action)),
                    prompt_eval_count=12,
                    eval_count=5,
                )

            with (
                patch.object(local, "verify_local", return_value="mock"),
                patch.object(local, "endpoint", side_effect=provider),
            ):
                self.assertEqual(well.free_choice(exposure, 1, "Numpad7"), action)
                with self.assertRaises(Refused):
                    well.free_choice(exposure, 1, "Numpad7")
            bridge.send.assert_called_once_with(action, diagnostic=None)
            for data in (before, after):
                atomic(run / "views" / (digest(data) + ".png"), data)
            paths = [
                "calls.jsonl",
                "investigator/wire.json",
                "investigator/response.json",
                "investigator/opportunity.json",
            ]
            atomic(root / "free.json", {p: file_hash(run / p) for p in paths})
            events = rows(run / "exposures.jsonl")
            with (
                patch.object(well, "ROOT", root),
                patch.object(well.measurements, "exposure", return_value=(public, {})),
            ):
                review = well.verify_choice(run, cfg, events, fixture())
                self.assertEqual(review["status"], "delivered")
                self.assertEqual(review["action"], action)
                events[0]["action"] = tap("F")
                with self.assertRaises(Refused):
                    well.verify_choice(run, cfg, events, fixture())
