import gzip
import io
import plistlib
import time
import unittest
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image
from fake_clock import press, sample

from player_sim import delivery
from player_sim.checkpoints import checkpoint, verify_resume
from player_sim.controls import tap, validate
from player_sim.storage import (
    Refused,
    atomic,
    digest,
    exclusive,
    new_dir,
    read,
    rows,
    safe,
    separate,
)
from player_sim.transport import Channel, check_ready, reconcile


class Isolation(unittest.TestCase):
    def setUp(self):
        t = TemporaryDirectory()
        self.addCleanup(t.cleanup)
        self.root = Path(t.name).resolve()
        self.store = self.root / "private"
        self.driver = new_dir(self.root / "launch")
        self.run = new_dir(self.root / "run")
        for name in ("frames", "views", "investigator"):
            new_dir(self.run / name)
        self.image = io.BytesIO()
        Image.new("RGB", (16, 10)).save(self.image, "PNG")
        self.png = self.image.getvalue()
        self.sent = []
        self.channel = Channel(self.run, self.driver, "test", (16, 10), self.fake, timeout=0.12)
        self.fault = ""

    def fake(self):
        n = len(self.sent) + 1
        path = self.driver / f"command.{n}"
        if self.fault == "dead":
            raise Refused("wrong PID")
        if not path.exists():
            return
        cmd = read(path)
        self.sent.append(cmd)
        if self.fault == "lost":
            return
        if self.fault == "delay":
            time.sleep(0.02)
        self.reply(cmd)

    def reply(self, cmd):
        n = cmd["batch"]
        data = b"broken" if self.fault == "partial" else self.png
        atomic(self.driver / f"{n}.png", data)
        if cmd["keys"]:
            press(self.driver, cmd, data, self.fault != "held")
        if self.fault == "future":
            atomic(self.driver / f"done.{n + 1}", cmd)
        if self.fault == "wrong":
            cmd = {**cmd, "launch": "old"}
        atomic(
            self.driver / f"done.{n}",
            {
                **cmd,
                **sample(n),
                "status": "driver_completed",
                "stable": True,
                "sha256": digest(data),
            },
        )

    def test_lock_crash_and_foreign_directory(self):
        with exclusive(self.store):
            with self.assertRaises(Refused), exclusive(self.store):
                pass
        atomic(self.store / "active.json", {})
        with self.assertRaises(Refused), exclusive(self.store):
            pass
        with self.assertRaises(Refused), exclusive(self.run):
            pass
        with self.assertRaises(FileExistsError):
            new_dir(self.driver)

    def test_alias_and_overlap(self):
        (self.root / "alias").symlink_to(self.run)
        for p in (self.root / "alias/file", self.root / "../outside"):
            with self.assertRaises(Refused):
                safe(p)
        for a, b in ((self.root, self.run), (self.run, self.root), (self.run, self.run)):
            with self.assertRaises(Refused):
                separate(a, b)

    def test_ready(self):
        proof = dict(pid=42, launch="x")
        atomic(self.driver / "ready", proof)
        check_ready(self.driver, proof)
        for wrong in (dict(pid=41, launch="x"), dict(pid=42, launch="old")):
            with self.assertRaises(Refused):
                check_ready(self.driver, wrong)
        atomic(self.driver / "done.0", {})
        with self.assertRaises(Refused):
            check_ready(self.driver, proof)

    def test_persisted_preference(self):
        from unittest.mock import patch

        from player_sim.mac import verify_preference

        prefs = self.root / "isolated.plist"
        with self.assertRaises(Refused):
            verify_preference(prefs, "selected")
        with patch(
            "player_sim.mac.time.sleep",
            side_effect=lambda _: atomic(
                prefs, plistlib.dumps({"CavesOfOoo.LastGameID": "selected"})
            ),
        ):
            verify_preference(prefs, "selected", timeout=2)
        with self.assertRaises(Refused):
            verify_preference(prefs, "wrong")

    def test_delayed_identical_frames_are_valid(self):
        self.fault = "delay"
        self.assertEqual(self.channel.send(), self.channel.send(tap("Z")))
        self.assertEqual(rows(self.channel.log)[-1]["effect"], "unknown")
        self.assertEqual(len(self.sent), 2)
        with self.assertRaises(FileExistsError):
            atomic(self.driver / "done.2", {})

    def test_before_publication(self):
        self.fault = "dead"
        with self.assertRaises(Refused):
            self.channel.send(tap("Enter"))
        self.assertFalse(list(self.driver.glob("command.*")))
        self.assertEqual(rows(self.channel.log)[-1]["delivery"], "not_sent")
        self.assertEqual(self.recover()["keys"][0]["state"], "not sent")

    def recover(self):
        return delivery.check(rows(self.channel.log), self.driver, "test", (16, 10))

    def test_stale_ack(self):
        atomic(self.driver / "done.1", {})
        with self.assertRaises(Refused):
            self.channel.send(tap("Enter"))
        self.assertEqual(self.sent, [])

    def test_crash_mid_sequence_and_late_answer(self):
        self.channel.send(tap("A"))
        self.fault = "lost"
        with self.assertRaises(Refused):
            self.channel.send(tap("Enter"))
        self.assertEqual(rows(self.channel.log)[-1]["delivery"], "unknown")
        self.assertEqual(self.recover()["status"], "unknown")
        self.reply(self.sent[-1])
        reconcile(self.driver, "test", 2, ["Enter"], (16, 10))
        self.assertEqual(self.recover()["status"], "driver completed")
        self.assertFalse(self.recover()["resend"])
        (self.driver / "done.2").unlink()
        late = self.recover()
        self.assertEqual(late["status"], "keyboard only")
        self.assertEqual(late["gameplay_effect"], "unknown")
        self.assertEqual(len(self.sent), 2)
        with self.assertRaises(Refused):
            self.channel.send(tap("Enter"))
        with self.assertRaises(Refused):
            Channel(self.run, self.driver, "test", (16, 10), self.fake)
        self.assertEqual(len(self.sent), 2)

    def test_incomplete_and_out_of_order(self):
        for fault in ("future", "wrong", "held", "partial"):
            with self.subTest(fault=fault):
                test = Isolation()
                test.setUp()
                try:
                    test.fault = fault
                    with self.assertRaises((Refused, OSError)):
                        test.channel.send(tap("LeftShift", "A"))
                    self.assertEqual(rows(test.channel.log)[-1]["event"], "quarantined")
                finally:
                    test.doCleanups()

    def test_reject_commands(self):
        for keys in ([], ["Enter; quit"], ["../../file"], ["A"] * 3, ["A", "B"], ["rep 50"]):
            with self.assertRaises(Refused):
                tap(*keys)
        with self.assertRaises(Refused):
            validate(dict(kind="tap", keys=["Enter"], command="quit"))

    def test_corrupt_interrupted_and_stale(self):
        from player_sim.checkpoints import FIELDS

        game = "a" * 32
        receipt = dict.fromkeys(FIELDS, 1)
        receipt.update(game=game, lastGame=game, discovered=game, pending=False)
        slot = new_dir(new_dir(self.run / "Saves") / game)
        snap = self.root / "snapshot"
        meta = slot / "Quick.json"
        save = slot / "Quick.sav.gz"
        atomic(meta, {"GameID": game, "Turn": 1, "ActiveZoneID": 1})
        with self.assertRaises(Refused):
            checkpoint(self.run, receipt, snap)
        atomic(save, gzip.compress(b"game")[:-4])
        with self.assertRaises(EOFError):
            checkpoint(self.run, receipt, snap)
        atomic(save, gzip.compress(b"game"), replace=True)
        atomic(slot / "Quick.json.bak", {"GameID": game})
        with self.assertRaisesRegex(Refused, "incomplete"):
            checkpoint(self.run, receipt, snap)
        atomic(slot / "Quick.sav.gz.bak", gzip.compress(b"backup"))
        for change in (dict(lastGame="stale"), dict(pending=True), dict(tick=2)):
            with self.assertRaises(Refused):
                checkpoint(self.run, {**receipt, **change}, snap)
        saved = checkpoint(self.run, receipt, snap)
        verify_resume(self.run, saved)
        meta.unlink()
        with self.assertRaises(Refused):
            verify_resume(self.run, saved)
