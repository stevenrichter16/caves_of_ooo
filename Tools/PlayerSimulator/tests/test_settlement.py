import io
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image
from fake_clock import press, sample
from make_fixture import fixture

from player_sim import (
    delivery,
    diagnostic_controls,
    investigator,
    mac,
    replay,
    settlement,
    transport,
)
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, new_dir, rows, shared_lock


class Settlement(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()

    def test_exclusive_deadline_at_capture_even_if_final_sample_is_clear(self):
        for duration, status in [(7.999999, "settled"), (8, "timed_out"), (8.000001, "timed_out")]:
            for reason in ("none", "save", "effect", "turn", "save+effect", "save+effect+turn"):
                with self.subTest(duration=duration, reason=reason):
                    value = dict(
                        stable=True, **sample(seconds=duration, reason=reason, status=status)
                    )
                    self.assertEqual(settlement.classify(value), status)
                    value["wait"]["status"] = "pending"
                    self.assertEqual(settlement.classify(value), "unknown")

    def test_direction_and_animation_do_not_block_unresolved_save_or_fx_do(self):
        prompt = dict(stable=True, **sample(ui="AwaitingTalkDirection"), rain=True)
        self.assertEqual(settlement.classify(prompt), "settled")
        for kwargs in (
            dict(reason="save", pending=True),
            dict(reason="effect", fx=True, ui="WaitingForFxResolution"),
            dict(reason="effect", fx=True),
            dict(reason="turn", turn=False),
            dict(reason="save+effect", pending=True, fx=True),
        ):
            for dur, status in ((0.5, "pending"), (8.02, "timed_out")):
                data = dict(stable=True, **sample(seconds=dur, status=status, **kwargs))
                self.assertEqual(settlement.classify(data), status)
                with self.assertRaises(Refused):
                    settlement.settled(data)

    def test_missing_legacy_or_inconsistent_fields_never_grant_readiness(self):
        r = dict(stable=True, **sample())
        for change in (
            dict(stable=False),
            dict(turn=1),
            dict(pending=True),
            dict(fx=True),
            dict(ui="WaitingForFxResolution"),
            dict(wait=None),
            dict(clock=float("nan")),
        ):
            self.assertEqual(settlement.classify({**r, **change}), "unknown")
        for change in (
            dict(version=1),
            dict(deadline=500),
            dict(elapsed=-1),
            dict(reason="save"),
            dict(status="pending"),
            dict(start=True),
            dict(captured=0),
        ):
            self.assertEqual(
                settlement.classify(dict(r, wait=dict(r["wait"], **change))), "unknown"
            )
        self.assertEqual(
            settlement.classify(dict(stable=True, pending=True, ui="WaitingForFxResolution")),
            "unknown",
        )

    def make_channel(self, change):
        d = new_dir(self.root / "channel")
        self.run = mac.new_run(self.root, "example")
        self.folder = d
        image = io.BytesIO()
        Image.new("RGB", (10, 8)).save(image, "PNG")
        data = image.getvalue()
        self.commands = []

        def publish(path, command):
            atomic(path, command)
            if not path.name.startswith("command."):
                return
            n = command["batch"]
            self.commands.append(command)
            if command["keys"]:
                press(d, command, data)
            atomic(d / f"{n}.png", data)
            done = dict(
                **command,
                **sample(n if n <= 2 else n + 8),
                stable=True,
                status="driver_completed",
                sha256=digest(data),
            )
            if n == 2:
                change(done)
            atomic(d / f"done.{n}", done)

        self.enterContext(patch.object(transport, "atomic", publish))
        channel = transport.Channel(self.run, d, "test", (10, 8), lambda: None)
        channel.send()
        return channel

    def test_expiry_retained_once_observation_never_clears_quarantine(self):
        def change(done):
            done.update(sample(2, seconds=8, status="timed_out", pending=True, reason="save"))

        c = self.make_channel(change)
        with self.assertRaisesRegex(Refused, "timed_out"):
            c.send(tap("A"))
        with self.assertRaisesRegex(Refused, "timed_out"):
            transport.reconcile(self.folder, "test", 2, ["A"], (10, 8))
        events = rows(c.log)
        summary = delivery.check(events, self.folder, "test", (10, 8))
        self.assertEqual(
            (summary["status"], summary["readiness"], summary["gameplay_effect"]),
            ("driver completed", "timed_out", "unknown"),
        )
        self.assertFalse(summary["resend"])
        self.assertEqual(len(rows(self.run / "investigator/receipts.jsonl")), 2)
        self.assertEqual(
            settlement.counts(events),
            dict(
                batches=2,
                keyboard=1,
                completed=2,
                settled=1,
                pending=0,
                timed_out=1,
                unknown=0,
                late=0,
            ),
        )
        with self.assertRaises(Refused):
            c.send(tap("A"))
        c.observe_once()
        with self.assertRaises(Refused):
            c.observe_once()
        with self.assertRaises(Refused):
            c.send(tap("B"))
        c.send(quit_game=True)
        self.assertEqual([v["kind"] for v in self.commands], ["capture", "tap", "observe", "quit"])
        self.assertEqual([v["keys"] for v in self.commands], [[], ["A"], [], []])
        with self.assertRaises(Refused):
            replay.batches(self.run, (10, 8))

    def test_late_host_ack_keeps_proof_of_delivery(self):
        c = self.make_channel(lambda done: None)
        with (
            patch("player_sim.transport.time.monotonic", side_effect=[0.0, 30.0]),
            self.assertRaisesRegex(Refused, "late"),
        ):
            c.send(tap("B"))
        self.assertEqual(settlement.counts(rows(c.log))["late"], 1)
        with self.assertRaises(Refused):
            c.observe_once()
        with self.assertRaises(Refused):
            c.send(tap("B"))
        self.assertEqual(len(self.commands), 2)

    def test_stable_pending_regression_not_sent_to_player(self):
        def change(done):
            done.pop("wait")
            done.update(pending=True, ui="WaitingForFxResolution")

        c = self.make_channel(change)
        with self.assertRaisesRegex(Refused, "unknown"):
            c.send(tap("B"))
        with self.assertRaisesRegex(Refused, "unknown"):
            transport.reconcile(self.folder, "test", 2, ["B"], (10, 8))
        with self.assertRaises(Refused):
            c.observe_once()
        self.assertEqual(settlement.counts(rows(c.log))["unknown"], 1)

    def test_edited_wait_breaks_both_journal_and_source_verification(self):
        fixture(self.root)
        run = self.root / "r07"
        for name in ("decisions.jsonl", "investigator/receipts.jsonl"):
            path = run / name
            data = rows(path)
            old = path.read_bytes()
            next(e.get("gate", e.get("receipt")) for e in data if "gate" in e or "receipt" in e)[
                "fx"
            ] = True
            atomic(path, b"".join(canonical(e) + b"\n" for e in data), replace=True)
            with self.assertRaises(Refused):
                (replay.playback if name == "decisions.jsonl" else investigator.sources)(run)
            atomic(path, old, replace=True)

    def test_common_lock_and_active_lease_are_respected_without_writes(self):
        old = new_dir(self.root / "archive")
        lock = old / "lock"
        with self.assertRaises(Refused), shared_lock(old):
            pass
        atomic(lock, b"original")
        stamp = lock.stat().st_mtime_ns
        with shared_lock(old), self.assertRaises(Refused), shared_lock(old):
            pass
        atomic(old / "active.json", {})
        with self.assertRaises(Refused), shared_lock(old):
            pass
        self.assertEqual((lock.stat().st_mtime_ns, lock.read_bytes()), (stamp, b"original"))

    def test_schedules_are_bounded_and_separate_from_player_actions(self):
        d = dict(age=9, anchor="guide")
        diagnostic_controls.validate_schedule(d, "tap")
        for kind, opts in (
            ("tap", dict(age=99, anchor="mode")),
            ("pause", d),
            ("tap", dict(d, key="F")),
            ("tap", dict(variants=True, target=True, phase=0, fixedAmbient=0)),
        ):
            with self.assertRaises(Refused):
                diagnostic_controls.validate_schedule(opts, kind)
