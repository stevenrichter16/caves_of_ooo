"""Only temporary fixture stores, synthetic receipts, images, model and clocks."""

import unittest
from pathlib import Path
from unittest.mock import patch

from finish_b.runtime.engine import build

from campaign2.cognition import memory
from finish_b import (
    access,
    budget,
    plan,
    publication,
    recount,
    registration,
    rehearsal,
    synthetic,
    viewer,
)
from player_sim.storage import Refused, canonical, digest, read, rows, tree_hash
from Review import life, recovery
from Review.recovery_example import FIRST, PROOF, SECOND, example
from subscription import network


class Planning(unittest.TestCase):
    def test_levels_and_scope(self):
        dry = plan.summary()
        work = {
            "a": {
                "mode": "controlled",
                "arm": "left",
                "match": ["same state"],
                "exact": True,
                "bounded_503": True,
            },
            "b": {"mode": "autonomous", "arm": "solo", "bounded_503": True},
        }
        with (
            patch.object(registration, "enroll") as enrollment,
            patch.object(registration, "release") as history,
            patch.object(rehearsal, "full") as full,
            patch.object(build, "export") as export,
            patch.object(access.account.Returning, "begin") as signin,
        ):
            for changes, level, reason in (
                ({"outage"}, "Quick", "outage"),
                ({"phase", "outage"}, "Quick", "outage"),
                ({"routine", "outage"}, "Standard", "Routine"),
                ({"routine", "saves"}, "Comprehensive", "saves"),
            ):
                proposal = recovery.prepare(dry, work, changes, PROOF)
                rec = proposal["verification"]["a"]
                self.assertEqual(rec["level"], level)
                self.assertIn(reason, rec["reason"])
                if level == "Comprehensive":
                    self.assertIn("outstanding", rec["blocker"])
                self.assertIn("exact pixels", rec["required"])
                self.assertNotIn("exact pixels", proposal["verification"]["b"]["required"])
                self.assertNotIn("verification", dry)
            for operation in (enrollment, history, full, export, signin):
                operation.assert_not_called()

        for problem, missing, blocked in (
            (("a", "consequence"), None, {"a"}),  # e.g. broken barrel survived
            (("b", "consequence"), None, {"b"}),
            (("a", "cosmetic"), None, {"a"}),
            (("b", "cosmetic"), None, set()),
            (("a", "consequence"), "spend", {"a", "b"}),
            (("other", "cosmetic"), None, {"a", "b"}),
            (None, "permission", {"a", "b"}),
            (None, "time", {"a", "b"}),
            (None, "release", {"a", "b"}),
            (None, "isolation", {"a", "b"}),
        ):
            with self.subTest(problem=problem, missing=missing):
                proof = {k: v for k, v in PROOF.items() if k != missing}
                for name in work:
                    rec = recovery.verification(work, name, {"outage"}, proof, difference=problem)
                    self.assertEqual(bool(rec["blocker"]), name in blocked)
                    self.assertEqual(set(rec["affected"]), blocked)
        for item, changes in (({"mode": "other"}, {"outage"}), (work["a"], {"unknown"})):
            self.assertIn(
                "Clarify", recovery.verification({"a": item}, "a", changes, PROOF)["blocker"]
            )
        self.assertNotEqual(recovery.verification(work, "b", {"outage"}, {})["level"], "Quick")


class Recovery(unittest.TestCase):
    def test_real_journals_checkpoint_memory_and_spent_failure(self):
        with example(length=69, failure=True) as (book, run, clock):
            st = book.store
            dry, _ = life.registration(st, run)
            who = recovery.identity(book, dry["work"][run.name], run.name)
            origin = memory.Origin(digest(canonical(who)), digest(b"initial"), digest(b"funding"))
            journal = rows(run / "player/events.jsonl")
            saved = memory.Life(origin, st.image(journal[0]["attention"]["presented"]))
            prior = {
                "op": "learn",
                "ref": 1,
                "scope": "generally",
                "basis": "genre prior",
                "confidence": "low",
                "proposition": memory.PRIOR[0],
                "competing": "unknown",
                "conflict": "none",
                "evidence": None,
            }
            for item in journal:
                if item["event"] == "select":
                    key = item["action"]
                if item["event"] == "settled":
                    saved.record(
                        key,
                        key,
                        st.image(item["after"]["presented"]),
                        [prior] if saved.step == 61 else [],
                    )
            checkpoint = {
                "verified": True,
                "identity": who,
                "decision": 60,
                "sha256": digest(b"fake save"),
            }
            anchor = book.vault.get(budget.WATERMARK)
            before = tree_hash(st.home)

            def resume(point):
                restored = memory.Life.restore(origin, saved.archive(), saved.views, saved.head)
                reread = budget.Book(st, clock=clock.clock)
                report = recovery.recovery(
                    reread,
                    run,
                    plan.BY_ID,
                    PROOF,
                    changes={"outage"},
                    watermark=anchor,
                    checkpoint=point,
                    memory=restored,
                )
                self.assertEqual(restored.archive(), saved.archive())
                self.assertEqual(len(restored.state.beliefs[1]["revisions"]), 1)
                return report

            a = resume(checkpoint)
            self.assertEqual(a, resume(checkpoint))
            self.assertEqual((a["decision"], a["replay_length"]), (69, 9))
            self.assertEqual([c["decision"] for c in a["replay"]], list(range(61, 70)))
            self.assertEqual(a["replay"][-2]["action"]["kind"], "pause")
            self.assertEqual(a["context"]["history"], list(saved.ready().actions))
            self.assertEqual(a["attention"], journal[-3]["after"])
            self.assertEqual(a["source"]["frame"], a["attention"]["raw"])
            self.assertNotEqual(a["source"]["frame"], a["context"]["current"])
            self.assertEqual(a["memory"]["head"], saved.head)
            self.assertTrue(a["exited"])
            self.assertEqual((a["usage"]["spent"], a["usage"]["unknown"]), (70, 1))
            self.assertEqual(plan.BY_ID[a["last_spent"]].step, 70)
            self.assertEqual(book.next.step, 71)
            self.assertIsNone(a["next_position"])
            self.assertFalse(a["automatic_restore"])
            for point in (None, dict(checkpoint, identity=dict(who, life="other"))):
                self.assertIsNone(resume(point)["replay_length"])
            self.assertEqual(tree_hash(st.home), before)

    def test_active_life_ambiguous_key_and_authority(self):
        def inspect(book, run, event, data):
            if data["slot"] != book_slot or event not in ("select", "settled"):
                return

            def report(anchor, proof=PROOF):
                return recovery.recovery(
                    book, run, plan.BY_ID, proof, changes={"phase"}, watermark=anchor
                )

            current = report(book.vault.get(budget.WATERMARK))
            if event == "select":
                self.assertEqual(current["decision"], 1)
                self.assertIsNone(current["next_position"])
                self.assertIn("continuity", current["withheld"])
            else:
                self.assertEqual(current["decision"], 2)
                self.assertEqual(current["next_position"], book.next.id)
                self.assertIsNone(report(None)["next_position"])
                with patch.object(recovery, "image", side_effect=FileNotFoundError):
                    lost = report(book.vault.get(budget.WATERMARK))
                    self.assertIsNone(lost["next_position"])
                    self.assertIn("continuity", lost["withheld"])
                failed = report(book.vault.get(budget.WATERMARK), dict(PROOF, spend=False))
                self.assertIn("spend", failed["withheld"])
                self.assertIsNone(failed["next_position"])
            seen.append(event)

        seen = []
        book_slot = next(s.id for s in plan.SLOTS if s.origin == FIRST.name and s.step == 2)
        with example(observe=inspect):
            self.assertEqual(seen, ["select", "settled"])

    def test_one_rejection_fresh_no_key_frame_then_only_one_delivery(self):
        original = synthetic.runner
        frame = synthetic.frame
        waits, next_slot = [], []

        def runner(book, space):
            cloud = original(book, space).connection
            send = cloud.generate
            cloud.generate = lambda *a, **kw: (
                budget.REJECTION if len(book.attempts) == 1 else send(*a, **kw)
            )
            cloud.discover = lambda: network.MODEL

            def wait(seconds):
                waits.append(seconds)
                book.clock.wall.__self__.advance(seconds)

            sleep.side_effect = wait
            return access.Runner(book, space, cloud)

        def changed(n, *args, **kwargs):
            f = frame(n, *args, **dict(kwargs, other=n >= 3))
            f.evidence["death"] = n == 4
            return f

        def inspect(book, run, event, data):
            if event == "view" and book.interruptions:
                state = recovery.recovery(
                    book,
                    run,
                    plan.BY_ID,
                    PROOF,
                    changes={"outage"},
                    watermark=book.vault.get(budget.WATERMARK),
                )
                self.assertEqual(state["verification"]["level"], "Quick")
                self.assertEqual(state["next_position"], data["slot"])
                next_slot.append(book.next.step)

        with (
            patch.object(synthetic, "runner", runner),
            patch.object(synthetic, "frame", changed),
            patch("finish_b.access.time.sleep") as sleep,
            example(length=4, observe=inspect) as (book, run, _),
        ):
            self.assertEqual(waits, [budget.COOLDOWN])
            self.assertEqual(next_slot, [2])
            self.assertEqual(book.summary()["spent"], 2)
            self.assertEqual(book.summary()["unknown"], 1)
            report = life.preliminary(book, run, plan.BY_ID)
            self.assertEqual([c["caption"] for c in report["cards"]], ["gap", "B"])
            self.assertTrue(report["incomplete"])


class Reporting(unittest.TestCase):
    def test_one_exit_only_and_no_hidden_join(self):
        with example() as (book, run, _):
            before = tree_hash(book.store.home)
            early = life.preliminary(book, run, plan.BY_ID)
            with self.assertRaisesRegex(Refused, "open"):
                life.preliminary(book, run.parent / SECOND.name, plan.BY_ID)
            self.assertFalse(book.closure or book.store.journal("review").items)
            self.assertEqual(before, tree_hash(book.store.home))
            self.assertEqual(
                [r["caption"] for r in early["cards"]],
                ["RightArrow", "pause", "RightArrow", "stop"],
            )
            for row, attempt in zip(early["cards"], book.attempts.values(), strict=True):
                self.assertEqual(
                    [Path(p).stem for _, p in row["images"]], attempt["payload"]["request"]["views"]
                )
            for hidden in (FIRST.name, "synthetic A", "before.", "damage", "utc", "intention"):
                self.assertNotIn(hidden, canonical(early).decode())
        with example(arm="different condition", damage=99) as (book, run, _):
            self.assertEqual(life.preliminary(book, run, plan.BY_ID), early)
        with (
            example(embargo="blind scoring") as (book, run, _),
            self.assertRaisesRegex(Refused, "blind scoring.*join"),
        ):
            life.preliminary(book, run, plan.BY_ID)

    def test_original_survives_formal_correction(self):
        # A separate, shuffled answer fixture is waiting to be graded at the first exit.
        with (
            example() as (book, run, _),
            patch.object(
                viewer, "answer_index", return_value={"R0123": {"answer": "unsure"}}
            ) as answers,
        ):
            life.preliminary(book, run, plan.BY_ID)
            answers.assert_not_called()
            original = "At 1–3 the marker looked stationary. The inputs may have had no effect."
            corrections = [("revised", "1–3", "Hidden damage changed despite the static marker.")]
            stats = {}

            def compare():
                return life.compare(book, stats, publication, original, corrections)

            with self.assertRaisesRegex(Refused, "open"):
                compare()
            book.close("owner-limit")
            usage, receipts = recount.calls(book.store)
            stats.update(usage=usage, runs={run.name: recount.native_run(run, receipts)})
            notes = {
                "access": "informed builder",
                "answers": {},
                "observations": {viewer.alias(run.name): [{"step": 1, "note": "Marker visible."}]},
            }
            with (
                patch.object(viewer, "launch_index", return_value={run.name: run}),
                patch.object(publication, "capacity", return_value=1),
            ):
                publication.publish(book, stats, "publish")
                with self.assertRaisesRegex(Refused, "locked"):
                    compare()
                with self.assertRaisesRegex(Refused, "incomplete answer"):
                    publication.publish(book, stats, "observe", notes)
                notes["answers"]["R0123"] = "uncertain"
                publication.publish(book, stats, "observe", notes)
                with self.assertRaisesRegex(Refused, "locked"):
                    compare()
                publication.publish(book, stats, "join")
                self.assertEqual(read(run / "record.json")["hidden_damage"], 1)
                both = compare()
                self.assertEqual(both["original"], original)
                self.assertEqual(both["corrections"], corrections)
