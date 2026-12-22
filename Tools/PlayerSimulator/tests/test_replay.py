import io
import shutil
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import patch

from make_fixture import fixture

from export_replay import select_steps
from player_sim import investigator, observer, pixels, replay, reports, viewer
from player_sim.__main__ import execute, main, parser
from player_sim.storage import Refused, atomic, canonical, read, rows


class Replay(unittest.TestCase):
    def test_alternative_in_memory_provider_records_without_provider_envelope(self):
        with (
            tempfile.TemporaryDirectory() as d,
            patch("socket.socket", side_effect=AssertionError),
            patch("player_sim.local.payload", side_effect=AssertionError),
        ):
            root = Path(d).resolve()
            fixture(root)
            run = root / "r07"
            self.assertEqual(replay.playback(run)[0].action["keys"], ["Enter"])
            self.assertEqual(replay.probe(run, 31)["source"], "synthetic")

            def comparable(folder):
                # Replay verifies this run's original hashes, ordered events, exact wire and seal.
                summary, text = reports.generate(folder)
                self.assertIn("payment confirmed, intent unknown", text)
                if folder == self.run:
                    self.assertEqual(summary, read(folder / "metrics.json"))
                for row in summary["timeline"]:
                    for field in ("before", "after"):
                        row[field] = pixels.fingerprint(replay.image(folder, row[field]))
                return summary

            generated = comparable(run)
        # The archived excerpt also has a local provider envelope, rebuilt entirely offline.
        self.assertEqual(generated, comparable(self.run))

    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.run = Path(d.name).resolve() / "r07"
        shutil.copytree(replay.FIXTURES / "r07", self.run)
        self.path = self.run / "investigator/receipts.jsonl"

    def test_probe_branch_and_synthetic(self):
        with patch("socket.socket", side_effect=AssertionError):
            original = reports.generate(self.run)
            self.assertEqual(replay.probe(self.run, 31)["expected"], "The elder finishes speaking")
            self.assertEqual(original, reports.generate(self.run))
            self.assertIn("payment confirmed, intent unknown", original[1])
            self.assertEqual(original[0]["timeline"][0]["intent"], "unknown")
            reports.verify_fixture()

    def test_report_stdout_matches_archived_markdown_exactly(self):
        args = "player_sim report --campaign fixture-demo --offline --check".split()
        output = io.StringIO()
        with patch("sys.argv", args), patch("os.umask"), redirect_stdout(output):
            main()
        self.assertEqual(output.getvalue(), (self.run / "report.md").read_text())

    def test_probe_needs_no_action_or_future_and_checks_the_original_question_context(self):
        pre = self.run / "player/31.json"
        data = read(pre)
        future = rows(self.run / "decisions.jsonl")
        view = next(r["view"] for r in future if r.get("batch") == 2 and "view" in r)
        (self.run / "views" / (view + ".png")).unlink()
        for name in (
            "decisions.jsonl",
            "calls.jsonl",
            "investigator/receipts.jsonl",
            "manifest.json",
        ):
            (self.run / name).unlink()
        with patch("socket.socket", side_effect=AssertionError):
            self.assertEqual(replay.branch(self.run, 31).fingerprint(), data["digest"])
            self.assertEqual(replay.probe(self.run, 31)["source"], "synthetic")
            data["request"]["text"] += "hidden future"
            atomic(pre, data, replace=True)
            with self.assertRaises(Refused):
                replay.probe(self.run, 31)

    def test_missing_fields_and_late_context_are_refused(self):
        pre = self.run / "player/31.json"
        data = read(pre)
        for altered in ({}, dict(data, presented="2099-01-01T00:00:00+00:00")):
            atomic(pre, altered, replace=True)
            with self.assertRaises(Refused):
                replay.playback(self.run)

    def test_an_action_requires_the_presented_view_before_selection(self):
        calls = self.run / "calls.jsonl"
        original = rows(calls)[0]
        pre = self.run / "player/31.json"
        frozen = read(pre)
        early = "2020-01-01T00:00:00+00:00"
        late = "2099-01-01T00:00:00+00:00"
        for start, answer in ((early, original["utc"]), (original["presented"], late)):
            atomic(pre, dict(frozen, presented=start), replace=True)
            atomic(calls, dict(original, presented=start, utc=answer), replace=True)
            with self.assertRaisesRegex(Refused, "before step 31"):
                replay.playback(self.run)

    def test_delivery_evidence_does_not_grant_success(self):
        path = self.run / "decisions.jsonl"
        events = rows(path)
        for event, change in (
            ("queued", dict(utc=events[-1]["utc"])),
            ("consumed", dict(up=-1)),
            ("consumed", dict(level="accepted by game")),
            ("driver_completed", dict(effect="verified")),
        ):
            edited = [dict(r, **change) if r["event"] == event else r for r in events]
            atomic(path, b"".join(canonical(r) + b"\n" for r in edited), replace=True)
            with self.subTest(change=change), self.assertRaises(Refused):
                replay.playback(self.run)

    def test_notes_with_aliased_or_missing_steps_cannot_be_silently_lost(self):
        public = replay.playback(self.run)
        for notes in ({"031": "alias"}, {"32": "missing"}, {"31": []}, None):
            with self.assertRaises(Refused):
                observer.observe(public, notes)

    def test_local_viewer(self):
        summary, _ = reports.generate(self.run)
        row = summary["timeline"][0]
        row["observation"] = "</script><script>throw 1</script>"
        html = viewer.render(summary)
        self.assertNotIn(row["observation"], html)
        self.assertIn(row["before"], html)
        self.assertIn(row["after"], html)
        self.assertNotIn("debt_settled", html)
        public = viewer.blind(replay.playback(self.run))
        for field in ("report.md", "decisions.jsonl", "debt_settled", "purse", "r07", "synthetic"):
            self.assertNotIn(field, public)
        self.assertIn(row["before"], public)
        self.assertIn(row["after"], public)

    def test_movie_excerpt_cannot_skip_an_intervening_input_or_overwrite_the_full_cut(self):
        timeline = [dict(step=i) for i in range(1, 6)]
        path, clip = select_steps(timeline, [2, 4])
        self.assertEqual(path, "replay-2-4.mp4")
        self.assertEqual(clip, timeline[1:4])
        self.assertEqual(select_steps(timeline, None), ("replay.mp4", timeline))
        for bounds in ([0, 1], [3, 2], [4, 6], [1, 100000000]):
            with self.assertRaises(Refused):
                select_steps(timeline, bounds)
        with self.assertRaises(Refused):
            select_steps(timeline[:2] + timeline[3:], [2, 4])

    def test_only_reviewed_file_includes_private_evidence_and_direct_links(self):
        summary, _ = reports.generate(self.run)
        row = summary["timeline"][0]
        row["timing"] = dict(
            launch="private",
            latency=3,
            pre_dispatch={"sha256": "investigator"},
            age_at_down=3.77,
            unity_down=1,
            unity_up=1.02,
            ui_before_queue="Input",
            ui_after="Normal",
        )
        summary["water"] = {
            "samples": [
                {"batch": 1, "vessel": 4, "ground": 0},
                {"batch": 2, "vessel": 3, "ground": 1},
            ]
        }
        reviewed = viewer.render(summary)
        public = viewer.blind(replay.playback(self.run))
        for text in (
            "Measured effects",
            "investigator/private/done.1",
            "investigator/private/done.2",
            "investigator/private/input.2",
            "investigator/private/before.2.png",
            "Observation age at key-down 3.77 s",
            "player/31.json",
            "Water in vessel",
            "20 ms apart",
            "Input mode",
            "3.00 s",
        ):
            self.assertIn(text, reviewed)
            self.assertNotIn(text, public)
        row["timing"] = dict(launch="private")
        row["evidence"] = "unknown"
        row["effects"] = []
        text = viewer.render(summary)
        self.assertIn("Effects are unknown", text)
        self.assertNotIn("player/31.json", text)
        self.assertNotIn("investigator/private/input.2", text)
        row["timing"]["launch"] = "../hidden"
        with self.assertRaises(Refused):
            viewer.render(summary)

    def test_missing_receipt(self):
        self.path.unlink()
        report, text = reports.generate(self.run)
        self.assertEqual(report["unknown"], 1)
        self.assertNotIn("payment confirmed", text)

    def test_duplicate_or_mismatched_receipt(self):
        records = rows(self.path)
        for record in (
            records + [records[0]],
            [{**records[0], "launch": "foreign"}],
            [{**records[1], "key_ids": []}],
        ):
            atomic(self.path, b"".join(canonical(x) + b"\n" for x in record), replace=True)
            with self.assertRaises(Refused):
                reports.generate(self.run)

    def test_multiple_and_delayed_consequences(self):
        before = rows(self.path)[0]["receipt"]
        after = dict(before, hp=3, drams=42, events=[dict(kind="dagger", damage=5)])
        second = dict(after, hp=0, events=[dict(kind="shock", origin_batch=2, damage=3)])
        self.assertEqual(
            [x["kind"] for x in investigator.effects(before, after)], ["drams", "hp", "dagger"]
        )
        events = investigator.effects(after, second)
        self.assertEqual(events[-1]["kind"], "shock")
        self.assertEqual(events[-1]["origin_batch"], 2)
        self.assertNotIn("dagger", str(events))
        self.assertEqual(len(investigator.effects(after, dict(second, events=[]))), 1)

    def test_refuse_unsupported_charge(self):
        data = rows(self.path)
        data[1]["receipt"]["drams"] = 40
        atomic(self.path, b"".join(canonical(x) + b"\n" for x in data), replace=True)
        self.assertNotIn("payment confirmed", reports.generate(self.run)[1])

    def test_settlement_requires_an_observed_debit_and_an_event(self):
        data = rows(self.path)
        before = data[0]["receipt"]["drams"]
        after = data[1]["receipt"]
        for change, event_delta in ((0, 0), (25, 25), (-25, None), (-25, -25.0)):
            with self.subTest(change=change, event=event_delta):
                after["drams"] = before + change
                after["events"] = (
                    []
                    if event_delta is None
                    else [dict(kind="debt_settled", drams_delta=event_delta)]
                )
                atomic(
                    self.path,
                    b"".join(canonical(x) + b"\n" for x in data),
                    replace=True,
                )
                summary, text = reports.generate(self.run)
                self.assertNotIn("payment confirmed", text)
                self.assertEqual(summary["timeline"][0]["intent"], "unknown")

    def test_check_verifies_optional_blind_view_without_rewriting_it(self):
        with patch.object(reports, "ROOT", self.run.parent):
            reports.generate(self.run, write=True)
        public = self.run / "visible.html"
        blind = viewer.blind(replay.playback(self.run))
        with patch.object(reports, "atomic", side_effect=AssertionError):
            reports.generate(self.run, check=True)
            public.write_text(blind)
            reports.generate(self.run, check=True)
            public.write_text((self.run / "replay.html").read_text())
            with self.assertRaisesRegex(Refused, "visible"):
                reports.generate(self.run, check=True)
            self.assertEqual(public.read_text(), (self.run / "replay.html").read_text())

    def test_alter_request_frame_or_seal(self):
        for path in (
            self.run / "player/31.json",
            next((self.run / "frames").glob("*.png")),
            self.run / "observer/sealed.json",
            self.run / "calls.jsonl",
        ):
            data = path.read_bytes()
            path.unlink()
            with self.assertRaises((FileNotFoundError, Refused)):
                reports.generate(self.run)
            atomic(path, data)

    def test_live_flags(self):
        for flags in ("", "--live-model", "--live-game", "--dry-run --live-model"):
            args = parser().parse_args(
                (
                    "run --scenario opening --profile curious --mode silent "
                    "--max-decisions 80 " + flags
                ).split()
            )
            with self.assertRaises(Refused):
                execute(args)

    def test_context_for_review_contains_no_reply_or_future(self):
        command = parser().parse_args("replay --run r07 --before-step 31 --offline".split())
        snapshot = execute(command)
        row = rows(self.run / "calls.jsonl")[0]
        self.assertEqual(snapshot["public_contract"], row["request"]["text"])
        self.assertEqual(snapshot["context_sha256"], row["digest"])
        self.assertEqual(len(snapshot["local_image_references"]), 1)
        self.assertNotIn("action", snapshot)
        for hidden in ("dialogue", "payment", "drams", "debt_settled", "investigator", "probe"):
            self.assertNotIn(hidden, str(snapshot))

    def test_examples_are_offline(self):
        commands = [
            "doctor --config configs/local.json",
            "fixtures verify --suite caves",
            "run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run",
            "replay --run r07 --offline",
            "replay --run r07 --before-step 31 --offline",
            "probe --run r07 --before-step 31 --offline",
            "compare --plan plans/tally.json --dry-run",
            "report --campaign fixture-demo --offline",
            "validate --plan plans/heldout.json --fixtures-only",
        ]
        with (
            patch("socket.socket", side_effect=AssertionError),
            patch("subprocess.Popen", side_effect=AssertionError),
        ):
            for command in commands:
                self.assertTrue(execute(parser().parse_args(command.split())))
