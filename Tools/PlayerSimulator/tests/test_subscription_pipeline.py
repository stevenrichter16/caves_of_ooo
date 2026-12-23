"""Complete offline study with synthetic pixels, a simulated driver and no game build."""

import io
import tempfile
import unittest
from contextlib import contextmanager, redirect_stdout
from pathlib import Path
from unittest.mock import Mock, patch

from PIL import Image
from test_six_play import fake_game
from test_subscription_stream import completed

from player_sim.controls import tap
from player_sim.storage import Refused, _exclusive, append, canonical, digest, read
from sixway import review as original
from subscription import (
    analysis,
    fixed_review,
    lives,
    network,
    plan,
    recount,
    stages,
    stream,
    study,
)
from subscription.runtime import budget, launcher, review
from subscription.runtime.engine import transport


class ReviewChecks(unittest.TestCase):
    def test_regions_are_exact_and_ignore_changes_elsewhere(self):
        def png(*points):
            picture = Image.new("RGB", (1280, 800))
            for p in points:
                picture.putpixel(p, (0, 1, 0))
            buf = io.BytesIO()
            picture.save(buf, "PNG")
            return buf.getvalue()

        before = png()
        self.assertEqual(recount.changed_bands(before, png((390, 490), (570, 530))), [])
        self.assertEqual(recount.changed_bands(before, png((370, 500))), ["short"])
        self.assertEqual(recount.changed_bands(before, png((569, 655))), ["tall"])
        self.assertEqual(
            recount.changed_bands(before, png((470, 530), (450, 632))), ["short", "tall"]
        )
        with self.assertRaises(Refused):
            recount.changed_bands(before, b"")

    def test_current_screen_group_is_not_entire_request(self):
        choices = [{"source": frame} for frame in "ABCDEFGHIJABCDEFA"]
        timeline = [{"key": "L"} for _ in choices[:-1]]
        timeline[10]["key"] = "R"
        groups = recount.revisits(choices, timeline)
        self.assertEqual(len(groups), 6)
        self.assertEqual(groups[0]["steps"], [1, 11])
        self.assertEqual(groups[0]["keys"], ["L", "R"])
        self.assertEqual(groups[0]["distinct_prior_frames"], 2)
        self.assertEqual(groups[1]["distinct_prior_frames"], 1)
        self.assertEqual(groups[1]["distinct_histories"], 2)


@contextmanager
def synthetic_game(space, app, run, *, until):
    folder, publish, _ = fake_game(space.store, run)
    channel = transport.Channel(run, folder, "synthetic", launcher.VIEW, lambda: None)
    with patch.object(transport, "atomic", publish):
        yield channel, channel.send()
        channel.send(quit_game=True)
    append(run / "launches.jsonl", event="exit", pid=125, code=0)


class Pipeline(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        home = Path(temp.name).resolve() / "study"
        cm = _exclusive(home)
        lock = cm.__enter__()
        self.addCleanup(cm.__exit__, None, None, None)
        packet = plan.pilot()
        self.fixed = {}
        for draw in plan.FIXED:
            req, wire = plan.checked(packet, "curious", draw)
            self.fixed[draw.key] = (packet, "curious", req, wire)
        ref = dict(
            registration="test",
            fixed={k: [r.fingerprint(), digest(w)] for k, (_, _, r, w) in self.fixed.items()},
        )
        self.s = study.Store(home, [lock], enrollment=ref)
        self.space = study.Capacity(self.s, volumes=[home], read_free=lambda _: 120 << 30)
        self.cloud = Mock(spec=network.Connection)
        vault = Mock()
        items = {}
        vault.get.side_effect = items.get
        vault.put.side_effect = lambda n, val, create: items.update({n: val})
        self.cloud.account = Mock(enabled=True, binding="fixture", label="account-1", vault=vault)
        self.s.bind(self.cloud.account, "10")
        self.cloud.generate.side_effect = self.send

    def send(self, req, wire, timeout, *, provider_cache):
        if req.probe:
            answer = {"answer": "cannot tell"}
        elif self.cloud.generate.call_count <= 35:
            answer = tap("Q")
        else:
            answer = [
                tap("W"),
                tap("W"),
                {"kind": "pause", "keys": []},
                {"kind": "stop", "keys": []},
            ][(self.cloud.generate.call_count - 36) % 4]
        details = {}
        if self.cloud.generate.call_count in (1, 36):
            details = dict(usage=dict(input_tokens=42, output_tokens=6, total_tokens=48))
        return stream.parse(req, completed(canonical(answer).decode(), **details))

    def test_fixed_both_prompts_blind_join_and_replay(self):
        self.rehearse(False)

    def test_diagnostic_carries_the_two_failures_through_blind_join(self):
        self.rehearse(True)

    def test_first_reader_seals_all_stages_without_spare(self):
        self.rehearse(True, 1)

    def test_second_reader_seals_after_an_interrupted_first_stream(self):
        self.rehearse(True, 2)

    def rehearse(self, diagnostic, checks=0):
        def snapshot(_, __, d):
            return self.fixed[d.key]

        def opened(store, key):
            store.journal("assignments").write("opened", unit=key)

        def close(store, space, key, summary):
            store.journal("assignments").write("closed", unit=key, data=summary)

        def git(*args):
            return "feature/player-simulator" if args[0] == "branch" else ""

        s, sp, c = self.s, self.space, self.cloud
        with (
            patch.object(stages, "baseline", return_value={}),
            patch.object(stages.archive, "fixed", snapshot),
            patch.object(lives, "git", git),
            patch.object(lives, "retired"),
            patch.object(lives.build_evidence, "open_unit", opened),
            patch.object(lives.build_evidence, "close", close),
            patch.object(launcher, "create", return_value=(None, ["fixture"])),
            patch.object(launcher, "game", synthetic_game),
            redirect_stdout(io.StringIO()),
        ):
            if diagnostic:
                failures = [
                    {"fault": "request", "status": 400, "param": "prompt_cache_options"},
                    {"fault": "transport"},
                    dict(
                        fault="transport",
                        phase="event-stream-type",
                        reason="guard",
                        encoding="identity",
                        framing="chunked",
                        mime="other",
                        status=200,
                        body_bytes=13751,
                    ),
                    dict(
                        fault="malformed-stream", reason="unfinished stream", http={"status": 200}
                    ),
                ]
                for result in failures[: 2 + checks]:
                    c.generate.side_effect = None
                    c.generate.return_value = result
                    with self.assertRaises(network.Halt):
                        stages.run(s, None, sp, c, "pilot")
                    book = budget.Ledger(s)
                    if not book.amended:
                        book.amend()
                    elif not book.diagnostic:
                        book.register_diagnostic()
                    else:
                        book.register_reader(book.checks + 1)
                self.assertEqual(c.generate.call_count, 2 + checks)
                c.generate.reset_mock()
                c.generate.side_effect = self.send
            for name in ("pilot", "silent", "question"):
                stages.run(s, None, sp, c, name)
                if name == "pilot" and checks:
                    with self.assertRaises(Refused):
                        budget.Ledger(s).register_reader(2)
            self.assertEqual(c.generate.call_count, 35)
            with self.assertRaises(Refused):
                lives.run(s, None, sp, c)
            data = fixed_review.masked(s, None)
            self.assertEqual(len(data), 4)
            self.assertTrue(all("provider" not in row for row in data.values()))
            grades = {
                key: dict(
                    note="synthetic",
                    **(
                        dict(active="unclear", bearing="unclear", separated="unclear")
                        if row["case"] in ("s02", "s07")
                        else dict(change="unclear")
                    ),
                )
                for key, row in data.items()
            }
            fixed_review.grade(s, None, sp, grades)
            with self.assertRaises(Refused):
                fixed_review.grade(s, None, sp, grades)
            opened(s, "isolation")
            close(s, sp, "isolation", {})
            lives.run(s, None, sp, c)
            self.assertEqual(c.generate.call_count, 43)
            self.assertEqual(lives.prefix(s), ["isolation", "l05", "l06"])
            self.assertTrue(budget.Ledger(s).summary()["collection_closed"])
            with self.assertRaises(Refused):
                lives.run(s, None, sp, c)
            views = analysis.visible(s)
            self.assertEqual(set(views), {"r01", "r02"})
            self.assertNotEqual(original.roster, review.roster)
            self.assertEqual(views["r01"]["keys"], "1-2 W | 3 pause")
            self.assertNotIn("arm", views["r01"])
            analysis.observe(s, sp, "r01", {"1": "first visible input"})
            with self.assertRaises((ValueError, Refused)):
                analysis.join(s, sp)
            self.assertFalse((s.home / "records/r01.json").exists())
            analysis.observe(s, sp, "r02", {"2": "second visible input"})
            self.assertEqual(analysis.join(s, sp)["joined"], 2)
            measured = analysis.measured(s)
            windows = analysis.window(measured, measured["E"]["cap"])
            check = recount.pair(s, measured, windows)
            self.assertEqual(check["inference_s"]["n"], 6)
            self.assertEqual(check["age_s"]["n"], 4)
            self.assertEqual(check["lives"]["F"]["attempts"], 4)
            self.assertEqual(check["lives"]["F"]["undelivered"], 1)
            self.assertEqual(check["lives"]["F"]["pauses"], 1)
            self.assertEqual(check["lives"]["F"]["repeats"], 1)
            self.assertEqual(check["lives"]["F"]["quiet_steps"], [])
            self.assertEqual(check["lives"]["F"]["same_current_view"], [])
            self.assertEqual(check["lives"]["F"]["dialogue_band_changes"], [])
            if checks == 2:
                windows["latency"]["age_s"]["median"] += 1
                with self.assertRaises(Refused):
                    recount.pair(s, measured, windows)
                windows["latency"]["age_s"]["median"] -= 1
                point = measured["E"]["detail"][0]["timing"]
                point["age"] += 1
                with self.assertRaises(Refused):
                    recount.pair(s, measured, windows)
                point["age"] -= 1
                point = measured["E"]["detail"][1]
                point["repeated_quiet"] = True
                with self.assertRaises(Refused):
                    recount.pair(s, measured, windows)
                point["repeated_quiet"] = False
            for row in measured.values():
                self.assertIsNone(row["times"]["count"])
                self.assertEqual(row["times"]["age"]["n"], 2)
                self.assertEqual(row["times"]["inference"]["n"], 3)
                self.assertEqual(row["stop"], "stop")
            self.assertEqual(budget.Ledger(s).summary()["valid"], 43)
            usage = analysis.usage_by_group(budget.Ledger(s))
            self.assertEqual(usage["pilot"]["receipts"], 3 + checks if diagnostic else 1)
            self.assertEqual(usage["pilot"]["measured"], 1)
            self.assertEqual(usage["live-E"]["receipts"], 4)
            self.assertEqual(usage["live-E"]["measured"], 1)
            self.assertEqual(usage["live-E"]["known_sum"], 48)
            self.assertEqual(usage["live-F"]["receipts"], 4)
            self.assertIsNone(usage["live-F"]["known_sum"])
            self.assertEqual(usage["live-F"]["measured"], 0)
            if checks == 2:
                book = budget.Ledger(s)
                summary = book.summary()
                self.assertEqual(summary["usage"]["total_tokens"]["known_sum"], 96)
                summary["usage"]["total_tokens"]["known_sum"] = 0
                with (
                    patch.object(book, "summary", return_value=summary),
                    self.assertRaises(Refused),
                ):
                    analysis.usage_by_group(book)
            stats = analysis.transport_evidence(budget.Ledger(s))
            self.assertEqual(stats["pilot"]["receipts"], 3 + checks if diagnostic else 1)
            self.assertEqual(stats["silent"]["echo"]["model"], {"match": 30})
            self.assertEqual(stats["live"]["cached_inputs"], dict(unknown=8, zero=0, positive=0))
            self.assertEqual(stats["live"]["generation_s"]["n"], 8)
            self.assertNotIn("cannot tell", str(stats))
            self.assertEqual(budget.Ledger(s).summary()["failed"], 2 + checks if diagnostic else 0)
            self.assertEqual(measured["E"]["cap"], 79 if diagnostic and not checks else 80)
            self.assertNotIn("first visible input", (s.home / "records/visible.html").read_text())
            self.assertIn("first visible input", (s.home / "records/index.html").read_text())
            self.assertEqual(read(s.home / "records/r01.json")["detail"][1]["key"], "W")
            (s.home / "records/index.html").write_text("changed")
            with self.assertRaises(Refused):
                analysis.measured(s)
