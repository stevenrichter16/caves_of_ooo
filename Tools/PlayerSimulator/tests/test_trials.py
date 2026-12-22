import io
import json
import tempfile
import unittest
from collections import Counter
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import patch

from player_sim import design, local, origins, pilot, player, replay, resources, trials
from player_sim.__main__ import execute, parser
from player_sim.controls import tap
from player_sim.storage import Refused, config, new_dir, read, rows


class Trials(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.root = Path(d.name).resolve()
        self.folder = new_dir(self.root / "stimuli")
        self.cfg = config()
        self.plan = read(design.PLAN)
        self.public, _, self.sha = origins.from_recording(replay.FIXTURES / "r07", 31)
        self.t = next(a for a in design.assignments(self.plan, "g01") if a["arm"] == "a")
        self.t.update(viewport=[320, 180], profile="curious")
        self.id = self.t["origin"]

    def seal(self, folder, private):
        origins.seal(
            folder,
            self.id,
            self.public,
            [320, 180],
            "curious",
            dict(
                kind="synthetic",
                start={"actor": private, "tick": 1},
                hidden_cause=private,
                receipt=private,
                path=private,
                scorer=private,
            ),
            question="controls",
        )

    def test_full_manifest_caps_cross_and_shuffled_order(self):
        with patch.object(local, "endpoint", side_effect=AssertionError):
            report = design.expand(self.cfg, self.plan)
            self.assertEqual(report, design.expand(self.cfg, self.plan))
        self.assertEqual(
            report["maximum"],
            dict(
                decisions=639,
                builds=6,
                build_mib=92160,
                calls=285,
                seconds=14000,
                disk_mib=6464,
                tokens=2334720,
                usd=0,
            ),
        )
        self.assertEqual(len(report["factors"]["differences"]), 4)
        seq = design.assignments(self.plan, "g01")
        self.assertEqual(len(seq), 72)
        self.assertEqual(len({t["id"] for t in seq}), 72)
        self.assertEqual(set(Counter(t["pair"] for t in seq).values()), {6})
        self.assertNotEqual(seq, design.assignments(dict(self.plan, order_seed=101), "g01"))
        for key in {t["pair"] for t in seq}:
            group = [t for t in seq if t["pair"] == key]
            self.assertEqual(len({t["options"]["seed"] for t in group}), 1)
            self.assertEqual(len({t["origin"] for t in group}), 1)
            self.assertEqual(
                len({(t["context"]["history"], t["context"]["previous"]) for t in group}), 6
            )
        with self.assertRaises(Refused):
            design.expand(self.cfg, dict(self.plan, comparison_model="unknown"))

    def test_hidden_cause_receipt_path_and_score_cannot_reach_provider(self):
        results = []
        for marker in ("CANARY_alice", "CANARY_bob"):
            folder = new_dir(self.root / marker)
            self.seal(folder, marker)
            req, facts = origins.prepare(folder, self.t, self.cfg)
            wire = local.payload(req, self.t["options"])
            self.assertNotIn(b"CANARY", wire)
            self.assertNotIn(self.t["id"].encode(), wire)
            self.assertEqual(req.fingerprint(), self.sha)
            results.append((wire, facts))
        self.assertEqual(results[0][0], results[1][0])
        self.assertNotEqual(results[0][1]["start"], results[1][1]["start"])

    def test_probe_is_disposable_and_grammar_is_separate(self):
        self.seal(self.folder, "private")
        first, _ = origins.prepare(self.folder, self.t, self.cfg)
        probe, _ = origins.prepare(self.folder, dict(self.t, role="probe"), self.cfg)
        self.assertEqual(first.images, probe.images)
        self.assertIn(player.QUESTIONS["controls"], probe.text)
        self.assertNotIn(player.QUESTIONS["controls"], first.text)
        self.assertEqual(origins.prepare(self.folder, self.t, self.cfg)[0], first)
        with self.assertRaises(Refused):
            player.validate_reply(probe, tap("V"))
        with self.assertRaises(Refused):
            player.validate_reply(first, dict(answer="unknown"))
        with self.assertRaises(Refused):
            player.disposable(first, "private instructions")
        self.assertEqual(
            json.loads(local.payload(probe, self.t["options"]))["format"], player.OBSERVATION
        )

    def test_offline_fixture_missing_unmatched_and_duplicate(self):
        with (
            patch("socket.socket", side_effect=AssertionError),
            patch.object(local, "endpoint", side_effect=AssertionError),
        ):
            value = pilot.fixture(self.cfg)
            self.assertEqual(value["unique_packets"], 2)
            self.assertEqual(value["orders"], 2)
            self.assertEqual(value["complete"]["both"], 1)
            self.assertEqual(value["absent"]["missing"], 1)
            self.assertEqual(value["different_start"]["unmatched"], 1)
            self.assertEqual(value["different_start"]["status"], "not evaluable")

    def test_offline_commands_never_opt_in(self):
        for command in (
            "sample --group g01 --offline",
            "sample --group g01",
            "sample --offline --group g01 --live-model",
            "sample --live-model",
            "fixture --live-model",
            "verify --group g02 --live-model",
        ):
            with (
                self.subTest(command=command),
                patch.object(pilot, "sample", side_effect=AssertionError),
                self.assertRaises(Refused),
            ):
                execute(parser().parse_args(("pilot " + command).split()))

    def test_wire_and_failed_reservation_are_reconstructed_offline(self):
        self.seal(self.folder, "private")
        other = dict(self.t, id="other", options=local.settings(1))
        spec = trials.freeze(self.folder, "g01", [self.t, other], self.cfg, "test", "scripted", {})
        dest = new_dir(self.root / "data")
        with (
            resources.allocate(
                self.cfg, "g01", resources.Allocation(2, 2, 0, 10, 32), self.root
            ) as budget,
            redirect_stdout(io.StringIO()),
        ):

            def provider(options, timeout):
                self.assertGreater(timeout, 0)
                return player.Scripted([] if options["seed"] == 1 else [tap("Q")])

            trials.run(dest, self.folder, self.cfg, spec, provider, budget)
        facts = trials.verify(dest, self.folder, self.cfg, spec)
        self.assertEqual(facts["other"]["status"], "failed")
        self.assertEqual(resources.review(self.cfg, rows(budget.log))["calls"], 2)
        (dest / self.t["id"] / "wire.json").write_bytes(b"tampered")
        with self.assertRaisesRegex(Refused, "broken trial"):
            trials.verify(dest, self.folder, self.cfg, spec)

    def test_ineligible_cannot_acquire_a_response(self):
        reg = trials.freeze(
            self.folder, "g01", [self.t], self.cfg, "test", "scripted", {self.id: "unavailable"}
        )
        dest = new_dir(self.root / "data")
        with resources.allocate(
            self.cfg, "g01", resources.Allocation(1, 1, 0, 10, 32), self.root
        ) as budget:
            trials.run(dest, self.folder, self.cfg, reg, None, budget)
        self.assertEqual(
            trials.verify(dest, self.folder, self.cfg, reg)[self.t["id"]]["status"], "excluded"
        )
        self.assertEqual(budget.calls, 0)
