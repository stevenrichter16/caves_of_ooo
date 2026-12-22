"""Exercise the Mac launch and shutdown checks without a process or real library."""

import os
import plistlib
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from player_sim import build, mac
from player_sim.storage import Refused, atomic, config, file_hash, new_dir, read, tree_hash


class Launch(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        home = Path(tmp.name).resolve()
        self.enterContext(patch.object(Path, "home", return_value=home))
        library = new_dir(home / "Library")
        new_dir(library / "Application Support")
        new_dir(library / "Preferences")
        self.root = new_dir(home / "owned")
        self.enterContext(patch.object(mac, "ROOT", self.root))
        self.run = mac.new_run(self.root, "trial")
        self.active = self.root / "active.json"
        self.cfg = config()
        d = new_dir(self.root / "build-fake")
        token = "s" + "0" * 32
        bundle = build.PREFIX + token
        product = "PlayerSim" + token
        self.save, self.prefs = build.domain_paths(bundle)
        app = new_dir(new_dir(d / token) / (product + ".app"))
        contents = new_dir(app / "Contents")
        self.exe = new_dir(contents / "MacOS") / "sample"
        atomic(self.exe, b"fixture")
        self.exe.chmod(0o700)
        atomic(
            contents / "Info.plist",
            plistlib.dumps(
                dict(
                    CFBundleIdentifier=bundle,
                    CFBundleName=product,
                    CFBundleExecutable="sample",
                    LSBackgroundOnly=True,
                )
            ),
        )
        for lib in ("background.dylib", "hid.dylib"):
            atomic(d / lib, lib.encode())
        self.desc = dict(
            bundle=bundle,
            product=product,
            app=str(app),
            game=self.cfg["game"],
            launcher=build.fingerprint(self.cfg),
            sha256=tree_hash(app),
            hid=file_hash(d / "hid.dylib"),
            background=file_hash(d / "background.dylib"),
        )
        atomic(app.parent / "build.json", self.desc)
        self.child = Mock(pid=101, returncode=0)
        self.child.poll.return_value = None
        self.child.wait.return_value = 0
        self.child.terminate.side_effect = self.exit
        self.popen = self.enterContext(
            patch.object(mac.subprocess, "Popen", side_effect=self.start)
        )
        self.executable = self.enterContext(patch.object(mac, "executable", return_value=self.exe))
        self.channel = self.enterContext(patch.object(mac, "Channel"))
        self.channel.return_value.pending = False
        self.channel.return_value.send.side_effect = self.send
        self.variant = "ok"

    def exit(self):
        self.child.poll.return_value = 0

    def start(self, command, *, env, cwd, **kwargs):
        self.assertEqual(command[0], self.exe)
        self.assertEqual(env["COO_KEY_DRIVER"], env["COO_KEYS"])
        self.assertEqual(cwd, self.run / "investigator" / env["SIM_LAUNCH"])
        self.assertEqual(env["COO_KEYS"], str(cwd))
        self.assertEqual(env["SIM_ROOT"], str(self.save))
        self.assertNotIn("HIDDEN_KEY", env)
        self.assertTrue(kwargs["start_new_session"])
        info = read(self.active)["info"]
        atomic(cwd / "ready", dict(info, pid=102 if self.variant == "stale" else 101))
        if self.variant != "no-background":
            atomic(cwd / "background", f"101 {info['launch']}".encode())
        return self.child

    def send(self, *, quit_game=False):
        if quit_game:
            self.exit()
        return b"fixture view"

    def game(self):
        return mac.game(self.cfg, self.desc, self.run, (1280, 800))

    def test_modified_binary_refused_before_a_domain_is_created(self):
        self.exe.write_bytes(b"changed")
        with self.assertRaisesRegex(Refused, "changed build"), self.game():
            self.fail("launched")
        self.popen.assert_not_called()
        self.assertFalse(self.save.exists())
        self.assertFalse(self.prefs.exists())

    def test_resume_requires_ownership_preference_and_snapshot(self):
        mac.preflight(self.cfg, self.desc)
        archive = new_dir(self.root / "snapshot")
        game_id = "a" * 32
        record = dict(state={"game": game_id}, sha256=tree_hash(archive), path=str(archive))
        with self.assertRaisesRegex(Refused, "foreign resume"):
            mac.preflight(self.cfg, self.desc, record)
        atomic(self.prefs, plistlib.dumps({"CavesOfOoo.LastGameID": "wrong"}))
        with self.assertRaisesRegex(Refused, "wrong persisted"):
            mac.preflight(self.cfg, self.desc, record)
        atomic(self.prefs, plistlib.dumps({"CavesOfOoo.LastGameID": game_id}), replace=True)
        self.assertEqual(mac.preflight(self.cfg, self.desc, record)[-1], self.save)
        atomic(archive / "different", b"changed")
        with self.assertRaisesRegex(Refused, "changed resume"):
            mac.preflight(self.cfg, self.desc, record)
        atomic(self.save / ".sim-owner", b"foreign", replace=True)
        with self.assertRaisesRegex(Refused, "foreign resume"):
            mac.preflight(self.cfg, self.desc, record)
        self.popen.assert_not_called()

    def test_environment_and_shutdown_use_only_the_private_child(self):
        with (
            patch.dict(os.environ, {"HIDDEN_KEY": "canary", "COO_KEYS": "shared"}),
            self.game() as (_, view),
        ):
            self.assertEqual(view, b"fixture view")
            self.assertEqual(read(self.active)["pid"], 101)
        self.child.terminate.assert_not_called()
        self.channel.return_value.send.assert_called_with(quit_game=True)
        self.assertFalse(self.active.exists())
        with self.assertRaises(Refused), self.game():
            self.fail("reused domain")
        self.popen.assert_called_once()

    def test_wrong_executable_prevents_even_termination(self):
        self.executable.return_value = self.root / "different"
        with self.assertRaisesRegex(Refused, "lost ownership"), self.game():
            self.fail("gave input access")
        self.channel.assert_not_called()
        self.child.terminate.assert_not_called()
        self.assertTrue(self.active.is_file())

    def test_lost_lease_leaves_an_ambiguous_child_untouched(self):
        with self.assertRaisesRegex(Refused, "lost ownership"), self.game() as (channel, _):
            channel.pending = True
            atomic(self.active, {"pid": 100}, replace=True)
            raise RuntimeError("broken transport")
        self.child.terminate.assert_not_called()
        self.assertEqual(read(self.active), {"pid": 100})
        self.channel.return_value.send.assert_called_once_with()

    def test_wrong_ready_pid_blocks_input(self):
        self.variant = "stale"
        with self.assertRaisesRegex(Refused, "PID"), self.game():
            self.fail("gave input access")
        self.channel.assert_not_called()
        self.child.terminate.assert_called_once()

    def test_missing_native_background_attestation_blocks_input(self):
        self.variant = "no-background"
        with self.assertRaises(FileNotFoundError), self.game():
            self.fail("gave input access")
        self.channel.assert_not_called()
        self.child.terminate.assert_called_once()
