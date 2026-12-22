import contextlib
import io
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from player_sim import instruments, measurements
from player_sim.__main__ import parser
from player_sim.controls import tap
from player_sim.storage import Refused, read, rows


class InstrumentsTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.window = Mock()
        self.window.remaining.return_value = 300
        self.window.limits.decisions = 6
        self.rig = instruments.Instruments(None, self.root, None, self.window)

    def test_requires_game_and_script_opt_ins(self):
        with contextlib.redirect_stderr(io.StringIO()):
            for args in (
                ["instruments"],
                ["instruments", "--live-game"],
                ["instruments", "--offline"],
                ["audit-instruments", "--live-game"],
            ):
                with self.assertRaises(SystemExit):
                    parser().parse_args(args)
        self.assertTrue(parser().parse_args(["audit-instruments", "--offline"]).offline)

    def test_operator_only_records_before_delivery_and_never_resends_on_failure(self):
        bridge = Mock(number=1)

        def fail(*a, **k):
            self.assertEqual(rows(self.root / "exposures.jsonl")[0]["batch"], 2)
            raise Refused("uncertain")

        bridge.send.side_effect = fail
        with contextlib.redirect_stdout(io.StringIO()):
            display = instruments.Exposure(self.rig, self.root, bridge, b"view")
            with (
                patch.object(instruments, "command", return_value=["G", "F"]),
                patch.object(display, "receipt", return_value={}),
                self.assertRaises(Refused),
            ):
                instruments.collect(display)
        bridge.send.assert_called_once()
        self.assertEqual(self.rig.total, 1)

    def test_paired_burst_targets_first_render_and_counts_both(self):
        bridge = Mock(number=1)

        def respond(*a, **k):
            bridge.number += 1
            return b"changed"

        bridge.send.side_effect = respond
        s = {"variants": [dict(phase=302)] * 4}
        with contextlib.redirect_stdout(io.StringIO()):
            display = instruments.Exposure(self.rig, self.root, bridge, b"view")
            with (
                patch.object(instruments, "command", side_effect=[["pair", "N"], ["finish"]]),
                patch.object(display, "receipt", return_value=s),
            ):
                instruments.collect(display)
        self.assertEqual(self.rig.total, 2)
        bridge.send.assert_called_with(tap("N"), diagnostic=instruments.fixed_phase(302))
        self.assertEqual(display.history, [(b"changed", tap("N"))])
        self.assertEqual(rows(self.root / "exposures.jsonl")[1]["diagnostic"]["target"], True)

    def test_refuses_before_partial_queue_and_includes_shutdown(self):
        for words in (
            ["F", "invalid"],
            ["match", "G"],
            ["pair", "capture"],
            ["pair", "G", "N"],
            ["A"] * 17,
        ):
            with self.assertRaises(Refused):
                instruments.scheduled(words, {})
        self.rig.total = 5
        with self.assertRaises(Refused), self.rig.launch("over"):
            self.fail("exceeded budget")
        self.window.remaining.return_value = 39
        with self.assertRaises(Refused):
            self.rig.check(1, 18)
        self.assertEqual(read(instruments.TIMING)["ages"], [1, 9, 11, 18])

    def test_timing_writes_only_within_clock_durations_and_keeps_missing_onset_unknown(self):
        previous = dict(visual=dict(at=55.3, guideSince=55, guide=True, ui="X", journal=-1))
        event = dict(
            batch=3,
            anchorAt=55,
            queued=66.1,
            down=66.2,
            up=66.3,
            before=dict(at=66, guide=False, ui="X", journal=-1),
        )
        after = dict(visual=dict(at=66.7, journal=0), ui="Y")
        exposure = dict(
            host_presentation=5004, host_reply=5005, diagnostic=dict(anchor="guide", age=11)
        )
        r = measurements.timings(previous, event, after, exposure)
        self.assertAlmostEqual(r["age"]["down"], 11.2)
        self.assertEqual((r["host_response"], r["handler"]), (1, None))
        self.assertEqual(r["guide"], [True, False])
        event.update(anchorAt=-1)
        self.assertIsNone(measurements.timings(previous, event, after, exposure)["age"]["down"])
        with self.assertRaises(Refused):
            measurements.timings(previous, dict(event, up=65), after, exposure)
