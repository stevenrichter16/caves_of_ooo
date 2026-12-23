"""Whole sealed schedules, calibrated pre-counts and failed access. Network-free."""

import json
from contextlib import nullcontext
from unittest.mock import patch

from player_sim import local
from player_sim.controls import tap
from player_sim.storage import Refused, digest, new_dir, atomic
from sixway import experiment as xp, static
from sixway.budget import LIMIT, Ledger
from sixway.design import PLAN, request, static_order
from sixway.provider import encode
from sixway.space import Capacity
from sixway import reconcile, static_review, unstarted
from test_six_budget import Stores
from test_six_provider import scene, response


class Schedule(Stores):
    def test_allocation(self):
        for available in [0, 1_000_000_000, LIMIT]:
            for n in (2500, 3100, 4096, 5500):
                summary = xp.choose(dict(T=[n] * 4, X=[n] * 4), available, True)
                self.assertLessEqual(sum(summary["blocks"].values()), available)
                self.assertEqual(summary["limits"]["X"], n + xp.HISTORY_ALLOWANCE)
        with self.assertRaises(Refused):
            xp.choose(dict(T=[3200] * 3), LIMIT, True)
        self.assertEqual(len(xp.calibration("T")), 4)
        self.assertEqual(len(xp.calibration("X")), 4)
        self.assertEqual(xp.choose({}, LIMIT, False)["blocks"], dict.fromkeys(xp.LOCAL_BLOCKS, 0))

    def test_all_cells(self):
        self.simulate()

    def test_unknown_429_then_clear_other_model(self):
        self.simulate("success")

    def test_unknown_429_then_quota(self):
        self.simulate("quota")

    def test_known_quota_prevents_further_calls(self):
        self.simulate("known")

    def simulate(self, interruption=None):
        pub = scene()
        schedule = []
        for d in static_order():
            operations = {
                op: digest(encode(request(pub, "curious", d), d, op))
                for op in (["generate"] if d.provider == "Q" else ["count", "generate"])
            }
            schedule.append(dict(available=True, operations=operations))
        plan = dict(
            sources=list(set(d.case for d in static_order())),
            draws=schedule,
            diagnostic_review="qualified",
        )
        sent = []

        def cloud(op, body, timeout, packet, profile, d):
            self.assertNotIn((op, d.key), sent)
            sent.append((op, d.key))
            if op == "count":
                return dict(object="response.input_tokens", input_tokens=2500)
            generated = sum(o == "generate" for o, _ in sent)
            if interruption and generated == 1:
                problem = dict(fault="http", status=429)
                if interruption == "known":
                    problem.update(category="quota")
                return problem
            if interruption == "quota" and generated == 2:
                return dict(fault="http", status=429, category="quota")
            result = response(d.provider, dict(answer="cannot tell") if d.question else tap("W"))
            result["usage"].update(input_tokens=2500, total_tokens=2580)
            return result

        def send(body, timeout):
            is_probe = "answer" in json.loads(body)["format"]["properties"]
            return dict(
                message=dict(
                    content=json.dumps(dict(answer="cannot tell") if is_probe else tap("W"))
                ),
                done_reason="stop",
                done=True,
                model=local.MODEL,
                prompt_eval_count=2600,
                eval_count=12,
            )

        with (
            self.lock(True) as s,
            patch.object(xp, "frozen", return_value=plan),
            patch.object(xp.sources, "read_case", return_value=(pub, "curious")),
            patch.object(static.service, "server", side_effect=lambda *_: nullcontext(send)),
            patch("builtins.print"),
        ):
            new_dir(s.home / "requests")
            s.journal("assignments").write("enrolled", limits=PLAN["limits"])
            c = Capacity(s)
            book = Ledger(s)
            a = xp.allocate(s, c, book, cloud)
            self.assertEqual(len(sent), 8)
            with self.assertRaises((Refused, ValueError)):
                static.run(s, c, book, "question", cloud, True)
            if interruption:
                static.run(s, c, book, "silent", cloud, True)
                original = static.audit(s, book, "silent", plan, a)
                self.assertEqual(original["count"], 37)
                self.assertEqual(xp.deficit(s, book.account), {"T", "X"})
                pending = book.account.summary()["uncertain"]
                with self.assertRaises(Refused):
                    unstarted.execute(s, c, book, cloud, first_only=True)
                with patch.object(unstarted, "COOLDOWN", 0):
                    if interruption == "known":
                        with self.assertRaises(Refused):
                            unstarted.execute(s, c, book, cloud, first_only=True)
                        self.assertEqual(sum(o == "generate" for o, _ in sent), 1)
                        return
                    unstarted.execute(s, c, book, cloud, first_only=True)
                    with self.assertRaises(Refused):
                        unstarted.execute(s, c, book, cloud, first_only=True)
                self.assertEqual(sum(o == "generate" for o, _ in sent), 2)
                if interruption == "success":
                    self.assertFalse(xp.deficit(s, book.account))
                    self.assertEqual(book.account.summary()["uncertain"], pending)
                    with self.assertRaises(ValueError):
                        static.run(s, c, book, "question", cloud, True)
                    unstarted.execute(s, c, book, cloud, first_only=False)
                else:
                    self.assertEqual(xp.deficit(s, book.account), {"T", "X"})
                self.assertEqual(xp.log(s, "silent-sealed"), [original])
                self.assertEqual(
                    static.audit(s, Ledger(s), "silent", plan, a)["count"],
                    108 if interruption == "success" else 38,
                )
                self.assertGreaterEqual(
                    reconcile.liabilities(s, book)["budget"]["uncertain"], pending
                )
                return
            for stage, n in (("silent", 108), ("question", 21)):
                static.run(s, c, book, stage, cloud, True)
                with self.assertRaises(Refused):
                    static.run(s, c, book, stage, cloud, True)
                self.assertEqual(static.audit(s, Ledger(s), stage, plan, a)["count"], n)
            self.assertEqual(len(sent), 172)
            self.assertEqual(len(book.account.final), 215)
            counts = reconcile.liabilities(s, book)
            self.assertEqual(counts["counts"], dict(count=86, generate=129))
            self.assertEqual(sum(v["valid"] for v in counts["by_block"].values()), 129)
            self.assertTrue(reconcile.storage(s, c)["within_peak"])
            before = book.account.summary()
            after = reconcile.verify_free_counts(s, book)
            self.assertEqual(before["confirmed"], after["confirmed"])
            self.assertEqual(before["reserved"], after["reserved"])
            self.assertGreater(before["held"], 0)
            self.assertEqual(after["held"], 0)
            self.assertEqual(reconcile.verify_free_counts(s, Ledger(s)), after)
            self.assertEqual(len(book.account.free_counts), 86)
            self.assertEqual(len(book.account.final), 215)
            atomic(s.home / "registration.json", plan)
            atomic(s.home / "scoring.json", {k: {"mode": "aim"} for k in plan["sources"]})
            samples = static_review.questions(s, plan)
            blinded = static_review.masked(samples)
            self.assertEqual(len(blinded), 21)
            self.assertTrue(all("provider" not in row for row in blinded.values()))
            with self.assertRaises(Refused):
                static_review.grade(s, c, samples, {})
            notes = {
                k: dict(
                    note="uncertain",
                    **(
                        dict(active="unclear", bearing="unclear", separated="unclear")
                        if v["case"] in ("s02", "s07")
                        else dict(change="unclear")
                    ),
                )
                for k, v in blinded.items()
            }
            static_review.grade(s, c, samples, notes)
            with self.assertRaises(Refused):
                static_review.grade(s, c, samples, notes)
            pairs = static_review.compare(static_review.cells(s, plan), "A", "B")
            self.assertEqual(sum(v["paired"] for v in pairs.values()), 18)
            from sixway import analysis

            comparison = analysis.compare(s, book)
            self.assertIsNone(comparison["outcomes"])
            self.assertEqual(len(comparison["complete"]["ABCDEF"]["included"]), 10)
            self.assertEqual(comparison["operations"]["silent-D"]["valid"], 18)
            self.assertEqual(reconcile.distribution([1, 5, 2, 4, 3])["median"], 3)
            self.assertEqual(reconcile.distribution(range(10))["p90"], 8)
            self.assertLessEqual(book.account.peak, LIMIT)
            self.assertEqual(book.account.blocks.keys(), {"live-X", "live-T", "live-Q1", "live-Q2"})

    def test_account_wide_stop(self):
        with (
            self.lock(True) as s,
            patch.object(xp, "frozen", return_value=dict(diagnostic_review="rejected")),
            patch.object(xp.sources, "read_case", return_value=(scene(), "curious")),
            patch("builtins.print"),
        ):
            new_dir(s.home / "requests")
            s.journal("assignments").write("enrolled", limits=PLAN["limits"])
            c = Capacity(s)
            book = Ledger(s)
            a = xp.allocate(s, c, book, lambda *_: dict(fault="http", status=401))
            self.assertEqual(a["blocks"], dict.fromkeys(xp.LOCAL_BLOCKS, 0))
            self.assertEqual(xp.deficit(s, book.account), {"T", "X"})
            self.assertEqual(len(book.account.inflight), 1)
            self.assertEqual(reconcile.liabilities(s, book)["counts"], dict(count=1))
            self.assertEqual(
                book.account.summary()["uncertain"],
                xp.RATES["T"]["max_input"] * xp.RATES["T"]["long_write"],
            )
