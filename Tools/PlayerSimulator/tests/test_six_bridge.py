"""Synthetic full draw -> driver -> result, including a down-without-release crash."""

import subprocess
from unittest.mock import patch, Mock

from fake_clock import press, sample
from player_sim import build as earlier, replay
from player_sim.storage import Refused, atomic, digest, new_dir, rows
from player_sim.origins import Public
from sixway import launcher, provider
from sixway.budget import Ledger
from sixway.design import Draw
from sixway.engine import mac, transport, storage
from sixway.space import Capacity, GIB
from test_six_budget import Stores
from test_six_provider import fake, scene


class Integration(Stores):
    def test_launcher_distinct_and_monitored(self):
        self.assertNotEqual(earlier.ROOT, launcher.build.ROOT)
        self.assertNotEqual(earlier.fingerprint(launcher.CFG), launcher.fingerprint(launcher.CFG))
        with self.lock(True) as store:
            c = Capacity(
                store, read_free=Mock(side_effect=[100 * GIB, 26 * GIB]), volumes=[store.home]
            )
            child = Mock(pid=9160)
            child.poll.return_value = None
            child.wait.side_effect = [subprocess.TimeoutExpired("fixture", 1), 0]
            with (
                patch.object(launcher.subprocess, "Popen", return_value=child),
                patch.object(launcher.os, "getpgid", return_value=9160),
            ):
                with self.assertRaises(Refused):
                    launcher.worker(["fixture"], store=store, space=c, timeout=7)
            child.terminate.assert_called_once()
            self.assertFalse((store.home / "worker.json").exists())

    def exercise(self, drop):
        with self.lock(True) as s:
            new_dir(s.home / "requests")
            run = mac.new_run(s.home, "synthetic")
            directory = new_dir(run / "investigator/stub")
            data = scene()

            def publish(path, value):
                atomic(path, value)
                if not path.name.startswith("command."):
                    return
                n = value["batch"]
                if value["keys"]:
                    press(directory, value, data.previous, released=not drop)
                    if drop:
                        raise KeyboardInterrupt()
                png = data.previous if n == 1 else data.current
                atomic(directory / f"{n}.png", png)
                atomic(
                    directory / f"done.{n}",
                    dict(
                        **value,
                        **sample(n),
                        stable=True,
                        status="driver_completed",
                        sha256=digest(png),
                    ),
                )

            channel = transport.Channel(run, directory, "stub", (1024, 640), lambda: None)
            draw = Draw("silent", "s01", "C", 1, 0, 19412)
            with patch.object(transport, "atomic", publish):
                view = channel.send()
                public = Public(None, view, ())
                b = Ledger(s)
                b.fund("fixture", 30_000_000)
                sender = provider.Runner(b, Capacity(s), cloud=fake)
                sender.dispatch(public, "curious", draw, "count", "fixture", 4096)
                r = sender.dispatch(public, "curious", draw, "generate", "fixture", 3100)
                b.close("fixture")
                if drop:
                    with self.assertRaises(KeyboardInterrupt):
                        channel.send(r["action"])
                    self.assertTrue(channel.pending)
                    with self.assertRaises(storage.Refused):
                        channel.send(r["action"])
                    with self.assertRaises(storage.Refused):
                        transport.Channel(run, directory, "stub", (1024, 640), lambda: None)
                    with self.assertRaises(Refused):
                        replay.batches(run, (1024, 640))
                    self.assertEqual(rows(run / "decisions.jsonl")[-1]["event"], "quarantined")
                    self.assertEqual(b.account.summary()["confirmed"], 3500000)
                else:
                    channel.send(r["action"])
                    channel.send(quit_game=True)
                    batches, terminal = replay.batches(run, (1024, 640))
                    self.assertEqual(len(batches), 3)
                    self.assertIsNone(terminal)
                    for op in ("count", "generate"):
                        recorded = provider.replay_operation(
                            s.home, b.account, public, "curious", draw, op
                        )
                    self.assertEqual(batches[1][0]["keys"], recorded["action"]["keys"])
                    self.assertEqual(batches[1][2], channel_result(data.current))

    def test_complete(self):
        self.exercise(False)

    def test_crash_after_down(self):
        self.exercise(True)


def channel_result(raw):
    from player_sim.pixels import normalize

    return normalize(raw, (1024, 640))
