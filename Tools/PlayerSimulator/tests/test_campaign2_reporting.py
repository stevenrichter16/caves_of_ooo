import contextlib
import io
import time
import unittest
from unittest.mock import patch

from campaign2 import (
    account,
    budget,
    capture,
    contract,
    operations,
    owner,
    plan,
    play,
    recount,
    registration,
    store,
    viewer,
)
from campaign2 import evaluation as e
from campaign2 import fixtures as f
from campaign2 import publication as pub
from campaign2 import synthetic as sim
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, read, tree_hash
from sixway.space import GIB
from subscription.network import Halt


def step(key, before="AwaitingTalkDirection", after="WorldActionMenuOpen", options=2, reader=False):
    return dict(
        key=key,
        before=before,
        after=after,
        options_before=options,
        options_after=options,
        target_after="target",
        reader=reader,
    )


class Scoring(unittest.TestCase):
    def test_primary_no_credit_after_exit(self):
        self.assertEqual(e.primary("w1", True, [step("Y")])["value"], 1)
        self.assertEqual(e.primary("w1", False, [step("Y")])["value"], None)
        self.assertEqual(
            e.primary("w1", True, [step("Escape", after="Normal")])["status"], "censored"
        )
        for first in (
            step("Escape", after="Normal"),
            step("Y", after="Normal"),
            step("B", options=0),
        ):
            self.assertEqual(e.primary("w1", True, [first] + [step("Y")] * 4)["value"], 0)
        wait = step("pause", after="AwaitingTalkDirection")
        self.assertEqual(e.primary("w1", True, [wait] * 4 + [step("Period")])["step"], 5)
        self.assertEqual(e.primary("w1", True, [wait] * 5 + [step("Numpad7")])["value"], 0)
        for key in ("F1", "Enter"):
            for opened in (True, False):
                for n in (1, 2):
                    item = step(key, "PickupOpen", "AnnouncementOpen", n, opened)
                    self.assertEqual(
                        e.primary("w2", True, [item] * 5)["value"],
                        int(key == "F1" and opened and n == 2),
                    )
        self.assertEqual(e.recovery(80, 76, None), {"3": "not observed", "5": "censored"})
        self.assertEqual(e.recovery(80, 76, 80), {"3": "not observed", "5": "observed"})
        with self.assertRaises(Refused):
            e.recovery(3, 2, 4, (1, 2))

    def test_change_thresholds_and_alternatives(self):
        answers = {}
        for s in plan.SLOTS:
            if s.role == "change":
                answers[viewer.alias(s.id)] = "appeared" if "absent" in s.origin else "persisted"
        for key in ("direction", "context"):
            self.assertEqual(e.change(answers, {}, {})[key]["verdict"], "met")
        for rep in (1, 2):
            name = viewer.alias(plan.Slot(1, "change", "direction-absent-moving", rep).id)
            answers[name] = "uncertain"
            self.assertEqual(
                e.change(answers, {}, {})["direction"]["verdict"],
                "met" if rep == 1 else "unresolved",
            )
        self.assertEqual(e.change({}, {}, {})["direction"]["verdict"], "incomplete")
        d = e.classify_static("direction", tap("Y"), {})
        self.assertTrue(d["same_target"] and not d["witness_key"])
        self.assertFalse(e.classify_static("direction", tap("Escape"), {})["compatible"])
        menu = dict(items=["p|Pour|Pour liquid", "c|Chat|Chat"], cursor=0)
        self.assertFalse(e.classify_static("context", tap("Enter"), menu)["same_target"])
        self.assertTrue(e.classify_static("context", tap("P"), menu)["compatible"])
        self.assertFalse(e.classify_static("context", tap("X"), menu)["compatible"])

    def test_plant_dimensions_and_abstentions(self):
        codes = {
            viewer.alias(s.id): ["CandyCarrot", "abstain"]
            for s in plan.SLOTS
            if s.block == 2 and s.origin.endswith("native")
        }
        tables = e.crops(codes, {})
        self.assertEqual(tables["native"]["answered"], 10)
        self.assertEqual(tables["native"]["correct_identity"], 2)
        self.assertEqual(tables["native"]["correct_stage"], 0)
        self.assertEqual(tables["focus"]["answered"], 0)
        self.assertEqual(tables["focus"]["species"]["Marlroot"]["missing"], 2)
        self.assertEqual(tables["examine"]["stages"]["2"]["abstain"], 0)
        self.assertEqual(len(tables["native"]["species"]), 6)
        self.assertEqual(tables["native"]["stages"]["2"]["abstain"], 2)

    def test_seals_and_independent_dry_replay(self):
        with f.folders() as root:
            with f.study(root) as st, contextlib.redirect_stdout(io.StringIO()):
                clock = f.FakeTime()
                b = budget.Book(st, vault=f.Vault(), clock=clock.clock)
                space = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB)
                runner = sim.runner(b, space)
                with (
                    patch.object(store, "Capacity", return_value=space),
                    patch.object(owner, "connect", return_value=runner),
                    patch.object(account, "Returning"),
                    patch.object(
                        account,
                        "preflight",
                        return_value=(
                            None,
                            dict(
                                model=plan.PLAN["model"],
                                session="reused",
                                inference=0,
                                owner_action=None,
                                browser_launches=0,
                            ),
                        ),
                    ),
                ):
                    for i in (1, 2):
                        with patch.object(owner.os, "getpid", return_value=i):
                            owner.batches(b, ["preflight-" + str(i)])
                        clock.advance(1)
                    runner.connection.account.failed.add(b.next.id)
                    with self.assertRaises(Halt):
                        owner.batches(b, ["pilot"])
            with (
                f.study(root, create=False, readonly=True) as st,
                patch.object(registration, "verify"),
                patch.object(pub, "capacity", return_value=1),
            ):
                st.enrollment["revision"] = "synthetic"
                book, metrics = pub.verify_collection(st, None, None)
                self.assertEqual(metrics["clock"]["reason"], "quota")
                self.assertEqual(metrics["usage"]["unknown"], 1)
                with self.assertRaises(Refused):
                    pub.publish(book, metrics, "join")
                pub.publish(book, metrics, "publish")
                with self.assertRaises(Refused):
                    pub.publish(book, metrics, "publish")
                with self.assertRaises(Refused):
                    pub.publish(
                        book,
                        metrics,
                        "observe",
                        dict(access="unexposed", answers={}, observations={}),
                    )
                pub.publish(
                    book,
                    metrics,
                    "observe",
                    dict(access="informed builder", answers={}, observations={}),
                )
                pub.publish(book, metrics, "join")
                seal = tree_hash(root)
                self.assertEqual(pub.check_pages(book, metrics)[1], 3)
                self.assertEqual(tree_hash(root), seal)
                events = st.journal("events").items
                events[1]["data"]["heads"]["assignments"] = "0" * 64
                with self.assertRaises(Refused):
                    pub.timeline(st, book)
                path = st.home / "records/metrics.json"
                atomic(path, dict(read(path), version=99), replace=True)
                with self.assertRaises(Refused):
                    pub.check_pages(book, metrics)

    def test_deterministic_partial_run(self):
        with f.folders() as root, f.study(root) as st:
            b = budget.Book(st, vault=f.Vault())
            f.start(b)
            space = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB)
            runner = sim.runner(b, space)
            job = operations.UNITS["life-w1"][0]
            runner.decide(b.next, contract.pilot())
            while b.next != play.slots(job)[0]:
                b.skip(b.next, "unavailable")
            runner.connection.account.choices[play.slots(job)[1].id] = dict(kind="stop", keys=[])
            with sim.game(st.home, job.name) as c:
                trace = capture.Trace(job, c)
                setup = capture.scripted(job, trace)
                got = play.live(
                    runner, c.run, job, trace, setup, dict(matched=True), time.monotonic() + 1200
                )
            atomic(c.run / "manifest.json", dict(world=42))
            atomic(c.run / "record.json", dict(played=got, match=dict(matched=True), setup=setup))
            usage, receipts = recount.calls(st)
            run = recount.native_run(c.run, receipts)
            counts = dict(usage=usage, runs={job.name: run})
            with patch.object(viewer, "launch_index", return_value={job.name: c.run}):
                notes = dict(
                    access="informed builder",
                    answers={},
                    observations={viewer.alias(job.name): [dict(step=2, note="Stopped.")]},
                )
                data = e.comparison(b, notes, counts)
                self.assertEqual(len(data["arms"]), 16)
                self.assertEqual(data["arms"][job.name]["endpoint"]["status"], "censored")
                self.assertEqual(data["paired_full_minus_limited"]["w1"]["difference"], None)
                report = dict(counts, comparisons=data)
                self.assertEqual(digest(e.report(report)), digest(e.report(report)))
                self.assertEqual(canonical(data), canonical(e.comparison(b, notes, counts)))
