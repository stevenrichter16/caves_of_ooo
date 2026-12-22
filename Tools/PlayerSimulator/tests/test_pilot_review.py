"""Cross-check the private decision index on small invented records."""

import io
import json
import tempfile
import unittest
from contextlib import redirect_stderr
from pathlib import Path
from unittest.mock import patch

from PIL import Image

from player_sim import design, pilot_review, resources, review_rows, trial_review
from player_sim.__main__ import parser
from player_sim.storage import Refused, atomic, config, new_dir, read, rows


class PilotReview(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.cfg = config()

    def test_ledger_checks_order_reservation_and_rejected_charge(self):
        plan = read(design.PLAN)
        plan["limits"] = {"g05": plan["limits"]["g05"]}
        with resources.allocate(
            self.cfg, "g05", design.allocation(plan, "g05"), self.root
        ) as window:
            window.reserve("valid")
            window.reserve("invalid")
        events = rows(self.root / "pilot-v15-capacity.jsonl")
        entries = [
            dict(group="g05", assignment=k, charged=True, usage=dict(input=42, output=15, usd=0))
            for k in ("valid", "invalid")
        ]

        def check():
            return pilot_review.ledger(self.cfg, plan, events, entries)

        self.assertEqual(check()["measured"]["output"], 30)
        entries.reverse()
        with self.assertRaises(Refused):
            check()
        entries.reverse()
        events[0]["maximum"]["decisions"] += 1
        with self.assertRaises(Refused):
            check()

    def test_cli_requires_an_offline_mode_with_explicit_operation(self):
        for extra in (
            [],
            ["--offline"],
            ["--check"],
            ["--offline", "--live-model", "--check"],
            ["--offline", "--seal-notes", "x", "--check"],
        ):
            with redirect_stderr(io.StringIO()), self.assertRaises(SystemExit):
                parser().parse_args(["audit-pilot", *extra])
        check = parser().parse_args(["audit-pilot", "--offline", "--check"])
        self.assertIsNone(check.seal_notes)

    def test_check_cannot_republish_or_accept_a_modified_index(self):
        data = dict(
            rows=[dict(exposure="missing")],
            resources={},
            used={},
            starts={},
            builds={},
            last_input_agreement={"by_arm": {}},
        )
        folder = self.root / "catalog"
        pilot_review.publish(folder, {}, data)
        with (
            patch.object(design, "STUDY", self.root),
            patch.object(pilot_review, "rebuild", return_value=data),
            patch.object(pilot_review, "publish", side_effect=AssertionError),
            patch.object(pilot_review, "atomic", side_effect=AssertionError),
        ):
            self.assertEqual(pilot_review.audit(self.cfg)["exposures"], {"missing": 1})
            original = read(folder / "index.json")
            atomic(folder / "index.json", dict(original, sha256="0" * 64), replace=True)
            with self.assertRaises(Refused):
                pilot_review.audit(self.cfg)
            atomic(folder / "index.json", original, replace=True)
            atomic(folder / "index.html", b"untrusted", replace=True)
            with self.assertRaises(Refused):
                pilot_review.audit(self.cfg)

    def test_recovery_windows_are_truncated_and_exclude_stale_answers(self):
        entries = [
            dict(
                step=i,
                classification="unrated",
                assignment=f"t-{i}",
                exclusion=None,
                exposure="delivered",
            )
            for i in range(1, 10)
        ]
        opts = dict(first=3, end=8, recovery=7, status="recovered", note="reviewed")
        result = pilot_review.trace(entries, opts)
        self.assertFalse(result["within_three"])
        self.assertTrue(result["within_five"])
        self.assertEqual(result["rows"], [f"t-{i}" for i in range(2, 9)])
        entries[6]["exclusion"] = "stale"
        with self.assertRaises(Refused):
            pilot_review.trace(entries, opts)
        opts.update(recovery=None, status="absent", end=6)
        result = pilot_review.trace(entries, opts)
        self.assertFalse(result["within_three"])
        self.assertIsNone(result["within_five"])
        entries[3]["exclusion"] = "unknown"
        self.assertIsNone(pilot_review.trace(entries, opts)["within_three"])
        self.assertEqual(
            pilot_review.trace([], dict(first=None, end=None, recovery=None, note="none"))[
                "status"
            ],
            "not evaluable",
        )
        with self.assertRaises(Refused):
            pilot_review.trace(entries, dict(opts, end=9))

    def test_actual_treatment_and_missing_exposure(self):
        (self.root / "first.png").write_bytes(b"1")
        (self.root / "second.png").write_bytes(b"2")
        path = self.root / "record.json"
        contract = "Your recent inputs, oldest first: none"
        atomic(path, dict(request=dict(views=["second"], text=contract)))
        row = dict(
            assignment="f",
            parent="o",
            pair="pair-",
            prior_keys=0,
            condition="f",
            kind="choice",
            run="run",
            step=7,
            batch=7,
            launch="test",
            source="test",
            request="unknown",
            payload=str(path),
            result=str(path),
            response_s=1,
            usage=None,
            action={},
            wire="1",
            reused=None,
            status="recorded",
            verification="test",
            observer=dict(success=False),
            exclusion=None,
            limitation="no dispatch",
            views=[str(self.root / "first.png"), str(self.root / "second.png")],
        )
        missing = dict(
            row,
            assignment="absent",
            payload=None,
            result=None,
            wire=None,
            status="excluded",
            views=[],
            observer=dict(success=None),
            exclusion="no change",
        )
        review = new_dir(self.root / "review")
        atomic(review / "g01.json", dict(data=dict(rows=[row, missing])))
        with (
            patch.object(review_rows, "ROOT", self.root),
            patch.object(design, "STUDY", self.root),
            patch.object(trial_review, "check"),
        ):
            a, b = list(review_rows.static_rows(self.cfg, "g01"))
            self.assertEqual(a["views"], ["second.png"])
            self.assertEqual(a["submitted_inputs"], "none")
            self.assertNotIn("submitted_inputs", b)
            self.assertEqual(a["partners"], ["pair-d", "pair-e", "pair-c"])
            self.assertEqual(a["history_limit"], 0)
            self.assertIsNone(a["post"])
            self.assertEqual((b["views"], b["charged"]), ([], False))
            atomic(path, dict(request=dict(views=["first"], text=contract)), replace=True)
            with self.assertRaises(Refused):
                list(review_rows.static_rows(self.cfg, "g01"))

    def test_descriptive_repetition_distinguishes_an_omitted_key_from_no_prior_input(self):
        from player_sim.controls import tap

        actions = [tap("X")]
        facts = {}
        for arm in "ac":
            facts[arm] = dict(
                id=arm,
                status="recorded",
                start="s",
                origin_sha="o",
                action=tap("X"),
                assignment=dict(
                    group="g01",
                    role="choice",
                    arm=arm,
                    origin="o",
                    pair="p",
                    options={},
                    profile="curious",
                    viewport=[1280, 800],
                ),
            )
        with patch("player_sim.origins.load", return_value=({"actions": actions}, "o")):
            summary = pilot_review.prior_agreement(facts)
            self.assertEqual(summary["pairs"]["ac"]["both"], 1)
            self.assertEqual(summary["by_arm"]["c"]["matches"], 1)
            facts["a"]["action"] = tap("Y")
            self.assertEqual(pilot_review.prior_agreement(facts)["pairs"]["ac"]["second"], 1)
            actions.clear()
            summary = pilot_review.prior_agreement(facts)
            self.assertEqual(summary["pairs"]["ac"]["eligible"], 0)
            self.assertEqual(summary["by_arm"]["c"]["observed"], 1)
            self.assertEqual(summary["by_arm"]["c"]["status"], "not evaluable")
            facts["c"].update(status="missing", action=None)
            self.assertEqual(pilot_review.prior_agreement(facts)["pairs"]["ac"]["missing"], 1)

    def test_probe_caption_is_the_submitted_question(self):
        req = dict(text="Your recent inputs, oldest first: pause, X\nWhat changed?")
        shown = review_rows.submitted_context(req, probe=True)
        self.assertEqual(shown, dict(question="What changed?", submitted_inputs="pause, X"))
        self.assertIsNone(review_rows.submitted_context(req)["question"])
        with self.assertRaises(Refused):
            review_rows.submitted_context(dict(req, messages=[]))

    def test_stopped_choice_does_not_inherit_shutdown_effects(self):
        view = new_dir(self.root / "views") / "terminal.png"
        view.write_bytes(b"x")
        atomic(new_dir(self.root / "player") / "4.json", {})
        atomic(self.root / "calls.jsonl", {})
        with patch.object(review_rows, "ROOT", self.root):
            item = review_rows.undelivered(
                self.root,
                dict(
                    request=dict(views=["terminal"], text="Your recent inputs, oldest first: none"),
                    step=4,
                    latency=1,
                ),
                "voluntary_stop",
            )
            self.assertIsNone(item["batch"])
            self.assertTrue(item["charged"])
            self.assertIsNone(item["post"])
            self.assertIsNone(item["down"])

    def test_pre_press_differences_are_rgb_only(self):
        def png(im):
            buf = io.BytesIO()
            im.save(buf, "PNG")
            return buf.getvalue()

        im = Image.new("RGBA", (7, 5), "blue")
        view = png(im.convert("RGB"))
        im.putpixel((1, 2), (0, 0, 255, 0))
        self.assertIsNone(review_rows.change_bounds(view, png(im)))
        im.putpixel((1, 2), (0, 0, 254, 255))
        self.assertEqual(review_rows.change_bounds(view, png(im)), [1, 2, 2, 3])
        with self.assertRaises(Refused):
            review_rows.change_bounds(view, png(im.crop((0, 0, 6, 5))))

    def test_no_external_link_or_markup_interpolation(self):
        hostile = "</script><script>unsafe()</script>"
        page = pilot_review.render(dict(rows=[dict(observer=hostile)])).decode()
        self.assertNotIn(hostile, page)
        raw = page.split('id="evidence">')[1].split("</script>")[0]
        self.assertEqual(json.loads(raw)[0]["observer"], hostile)
        with patch.object(review_rows, "ROOT", self.root), self.assertRaises(Refused):
            review_rows.link(design.PLAN)

    def test_incomplete_index_never_publishes_or_overwrites(self):
        data = dict(rows=[dict(condition="A")])
        folder = self.root / "catalog"

        def fail_on_page(path, record):
            if path.suffix == ".html":
                raise OSError("out of space")
            atomic(path, record)

        with patch.object(pilot_review, "atomic", fail_on_page), self.assertRaises(OSError):
            pilot_review.publish(folder, {}, data)
        self.assertFalse(folder.exists())
        pilot_review.publish(folder, {}, data)
        with self.assertRaises(Refused):
            pilot_review.publish(folder, {}, dict(rows=[]))
        self.assertEqual(read(folder / "index.json")["data"], data)
        self.assertEqual((folder / "index.html").read_bytes(), pilot_review.render(data))
