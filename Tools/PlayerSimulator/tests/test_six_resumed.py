"""An operator-reported funding change cannot reset or repeat any previous observation."""

import json
from contextlib import nullcontext
from unittest.mock import patch
from player_sim import local
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, digest, new_dir
from sixway import experiment as xp, unstarted, resumed, static, static_review, reconcile
from sixway.design import PLAN, static_order, request
from sixway.budget import Ledger, LIMIT
from sixway.space import Capacity
from sixway.provider import encode
from test_six_budget import Stores
from test_six_provider import scene, response


class AfterFunding(Stores):
    def test_success(self):
        self.run_fixture(False)

    def test_still_blocked(self):
        self.run_fixture(True)

    def test_checkpoint_then_both_providers(self):
        self.run_fixture(False, deferred=True)

    def run_fixture(self, failed, deferred=False):
        public = scene()
        samples = []
        cases = set()
        for draw in static_order():
            if draw.case in PLAN["controlled"]:
                samples.append(dict(available=False))
                continue
            cases.add(draw.case)
            samples.append(
                dict(
                    available=True,
                    operations={
                        op: digest(encode(request(public, "curious", draw), draw, op))
                        for op in (["generate"] if draw.provider == "Q" else ["generate", "count"])
                    },
                )
            )
        plan = dict(
            sources=sorted(cases),
            diagnostic_review="rejected",
            draws=samples,
            protocol=xp.preflight(),
        )
        sent = set()
        generations = []

        def dispatch(op, body, timeout, pkt, profile, d):
            self.assertNotIn((op, d.key), sent)
            sent.add((op, d.key))
            if op == "count":
                return dict(object="response.input_tokens", input_tokens=3144)
            generations.append(d.provider)
            if len(generations) == 1:
                return dict(fault="http", status=429)
            if len(generations) == 2 or failed:
                return dict(fault="http", status=429, category="quota")
            r = response(d.provider, dict(answer="cannot tell") if d.question else tap("W"))
            r["usage"].update(input_tokens=3144, total_tokens=3224)
            return r

        def send(body, timeout):
            probe = "answer" in json.loads(body)["format"]["properties"]
            return dict(
                done=True,
                done_reason="stop",
                model=local.MODEL,
                message=dict(content=json.dumps(dict(answer="cannot tell") if probe else tap("W"))),
                prompt_eval_count=2600,
                eval_count=15,
            )

        def marks(q):
            return {
                k: dict(
                    note="unknown",
                    **(
                        dict(active="unclear", bearing="unclear", separated="unclear")
                        if v["case"] in ("s02", "s07")
                        else dict(change="unclear")
                    ),
                )
                for k, v in q.items()
                if not v["error"]
            }

        with (
            self.lock(True) as s,
            patch.object(xp, "frozen", return_value=plan),
            patch.object(xp.sources, "read_case", return_value=(public, "curious")),
            patch.object(static.service, "server", side_effect=lambda *_: nullcontext(send)),
            patch("builtins.print"),
        ):
            s.journal("assignments").write("enrolled")
            atomic(s.home / "registration.json", plan)
            new_dir(s.home / "requests")
            c = Capacity(s)
            b = Ledger(s)
            a = xp.allocate(s, c, b, dispatch)
            self.assertFalse(a["probes"])
            static.run(s, c, b, "silent", dispatch, True)
            with patch.object(unstarted, "COOLDOWN", 0):
                unstarted.execute(s, c, b, dispatch, first_only=True)
            static.run(s, c, b, "question", None, True)
            original = static_review.questions(s, plan)
            static_review.grade(s, c, original, marks(original))
            self.assertEqual(len(marks(original)), 4)
            self.assertEqual(generations, ["T", "X"])
            reconcile.verify_free_counts(s, b)
            pending = b.account.summary()["uncertain"]
            retired = b.account.inflight.copy()
            with self.assertRaises(Refused):
                resumed.restore(s, c, b, dispatch, confirmed=True)
            log = s.journal("assignments")
            log.write("pair", index=0, provider="Q", cap=80, block="live-Q1")
            if deferred:
                from sixway import priority

                for i, key in enumerate((priority.FIRST, priority.DEFERRED)):
                    log.write("opened", unit=key, revision="fixture")
                    log.write("life", index=i, unit=key, name=f"test{i}", cap=80)
                    if not i:
                        log.write("closed", unit=key, data=dict(name="test0", count=80))
                with patch.object(
                    priority.build_evidence, "check", return_value="verified before removal"
                ):
                    priority.checkpoint(s, c, b)
            else:
                log.write("pair_closed", index=0)
            with self.assertRaises(Refused):
                resumed.restore(s, c, b, dispatch, confirmed=False)
            resumed.restore(s, c, b, dispatch, confirmed=True)
            with self.assertRaises(Refused):
                resumed.restore(s, c, b, dispatch, confirmed=True)
            self.assertEqual(generations, ["T", "X", "T"] + ([] if failed else ["X"]))
            self.assertEqual(xp.deficit(s, b.account), {"T", "X"} if failed else set())
            resumed.audit(s, b, "silent", plan, a, partial=True)
            resumed.complete(s, c, b, "silent", dispatch)
            resumed.complete(s, c, b, "question", dispatch)
            with self.assertRaises(Refused):
                resumed.complete(s, c, b, "silent", dispatch)
            self.assertTrue(retired.items() <= b.account.inflight.items())
            if failed:
                self.assertGreater(b.account.summary()["uncertain"], pending)
                self.assertEqual(len(generations), 3)
            else:
                self.assertEqual(len(generations), 68)
                self.assertEqual(b.account.summary()["uncertain"], pending)
                new = static_review.results(s, b, c, "answers")
                self.assertEqual(len(new), 8)
                static_review.results(s, b, c, "grade", marks(new))
                self.assertEqual(len(static_review.graded(s, static_review.questions(s, plan))), 12)
                self.assertEqual(
                    reconcile.liabilities(s, b)["counts"], dict(generate=102, count=68)
                )
            self.assertEqual(reconcile.verify_free_counts(s, b)["held"], 0)
            self.assertLessEqual(b.account.peak, LIMIT)
            for stage in ("silent", "question"):
                static.audit(s, Ledger(s), stage, plan, a)
