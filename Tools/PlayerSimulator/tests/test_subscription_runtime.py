import io
import tempfile
import time
import unittest
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import Mock, patch

from subscription.runtime.engine.storage import Refused as DeliveryRefused

from player_sim.controls import tap
from player_sim.storage import Refused, _exclusive, canonical, digest, rows
from sixway import play as previous
from sixway.space import GIB
from subscription import network, plan, stages, stream, study
from subscription.runtime import budget, play, static
from subscription.runtime.engine import transport


def success(req):
    return stream.parse(
        req,
        b"data: "
        + canonical(
            {
                "type": "response.completed",
                "response": {
                    "status": "completed",
                    "model": plan.MODEL,
                    "output": [
                        {
                            "role": "assistant",
                            "type": "message",
                            "content": [
                                {"type": "output_text", "text": canonical(tap("B")).decode()}
                            ],
                        }
                    ],
                },
            }
        )
        + b"\n\n",
    )


class DryRun(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        home = Path(temp.name).resolve() / "study"
        cm = _exclusive(home)
        lock = cm.__enter__()
        self.addCleanup(cm.__exit__, None, None, None)
        self.req, self.wire = plan.checked(plan.pilot(), "curious", plan.PILOT)
        self.store = study.Store(
            home,
            [lock],
            enrollment={
                "fixed": {d.key: [self.req.fingerprint(), digest(self.wire)] for d in plan.FIXED}
            },
        )
        self.book = budget.Ledger(self.store)
        self.cloud = Mock(spec=network.Connection)
        self.vault = {}
        vault = Mock()
        vault.get.side_effect = self.vault.get
        vault.put.side_effect = lambda name, value, create: self.vault.update({name: value})
        self.cloud.account = Mock(enabled=True, binding="tester", label="account-1", vault=vault)
        self.store.bind(self.cloud.account, "10")
        self.cloud.generate.return_value = success(self.req)
        self.space = Mock()
        self.runner = static.Runner(self.book, self.space, cloud=self.cloud)

    def pilot(self):
        return self.runner.decide(plan.pilot(), "curious", plan.PILOT)

    def test_no_legacy_routes_or_static_key(self):
        self.assertIsNot(play.launcher, previous.launcher)
        self.assertEqual(play.launcher.mac.ROOT, study.HOME)
        self.assertNotEqual(previous.launcher.mac.ROOT, study.HOME)
        self.assertEqual(play.drive.__code__.co_code, previous.drive.__code__.co_code)
        self.assertIs(play.static, static)
        with (
            patch.object(stages, "baseline", return_value={}),
            patch.object(play.launcher, "game") as game,
            patch.object(play.launcher, "create") as build,
            patch.object(previous.static, "decide") as paid,
            redirect_stdout(io.StringIO()),
        ):
            stages.run(self.store, None, self.space, self.cloud, "pilot")
            with self.assertRaises(Refused):
                stages.run(self.store, None, self.space, self.cloud, "pilot")
            game.assert_not_called()
            build.assert_not_called()
            paid.assert_not_called()
        self.cloud.generate.assert_called_once_with(self.req, self.wire, 90, provider_cache=False)
        book = budget.Ledger(self.store)
        self.assertEqual(book.replay(plan.PILOT, self.req, self.wire)["action"], tap("B"))
        self.assertEqual(book.summary()["attempts"], 1)
        self.assertEqual(book.summary()["api_usd"], 0)
        self.assertIsNone(book.summary()["usage"]["input_tokens"]["known_sum"])

    def test_exhausted_limit_and_error_are_permanent(self):
        self.cloud.generate.return_value = {"fault": "quota", "status": 429}
        self.assertIsNone(self.pilot()["action"])
        with self.assertRaises(network.Halt):
            budget.Ledger(self.store).ready()
        with self.assertRaises(network.Halt):
            self.pilot()
        self.cloud.generate.assert_called_once()
        self.assertEqual(self.vault[static.WATERMARK]["attempts"], 1)
        with self.assertRaises(Refused):
            self.book.amend()

    def test_a1_omits_only_cache_after_exact_failure(self):
        import json

        with self.assertRaises(Refused):
            self.book.amend()
        self.cloud.generate.return_value = {
            "fault": "request",
            "status": 400,
            "param": "prompt_cache_options",
            "code": None,
        }
        first = self.pilot()
        self.book.amend()
        with self.assertRaises(Refused):
            self.book.amend()
        self.assertEqual(self.book.replay(plan.PILOT, self.req, self.wire), first)
        self.cloud.generate.return_value = success(self.req)
        with patch.object(stages, "baseline", return_value={}), redirect_stdout(io.StringIO()):
            stages.run(self.store, None, self.space, self.cloud, "pilot")
        self.assertEqual(self.cloud.generate.call_count, 2)
        sent = self.cloud.generate.call_args.args[1]
        parent = json.loads(self.wire)
        self.assertEqual(parent.pop("prompt_cache_options"), {"mode": "explicit"})
        self.assertEqual(canonical(parent), sent)
        restored = budget.Ledger(self.store)
        self.assertEqual(restored.replay(plan.PILOT, self.req, self.wire), first)
        self.assertEqual(restored.replay(plan.A1, self.req, self.wire)["wire"], digest(sent))
        self.assertEqual(restored.summary()["attempts"], 2)
        self.assertEqual(restored.summary()["failed"], 1)
        self.assertEqual(self.vault[static.WATERMARK]["attempts"], 2)
        self.assertEqual(stages.audited(restored, None, {}, "pilot")["count"], 1)

    def test_a1_budget_and_step_caps(self):
        self.assertEqual(len(plan.AMENDED), 194)
        self.assertEqual(plan.AMENDED[:2], (plan.PILOT, plan.A1))
        for n, d in enumerate(plan.AMENDED[1:], 1):
            budget.validate_order(plan.AMENDED[:n], d, amended=True)
        for arm in ("E", "F"):
            with self.assertRaises(Refused):
                budget.validate_order(
                    plan.AMENDED[: plan.AMENDED.index(plan.LIVES[arm][-2]) + 1],
                    plan.LIVES[arm][-1],
                    amended=True,
                )

    def test_diagnostic_preserves_protocol_and_spends_last_slot(self):
        self.assertEqual(len(plan.DIAGNOSTIC_ORDER), 195)
        self.assertEqual(plan.DIAGNOSTIC_ORDER[:3], plan.PILOTS[:3])
        for n, d in enumerate(plan.DIAGNOSTIC_ORDER[2:], 2):
            budget.validate_order(plan.DIAGNOSTIC_ORDER[:n], d, amended=True, diagnostic=True)
        with self.assertRaises(Refused):
            budget.validate_order(plan.DIAGNOSTIC_ORDER, plan.D1, amended=True, diagnostic=True)
        with self.assertRaises(Refused):
            self.book.register_diagnostic()
        d1, wire = plan.checked(plan.pilot(plan.D1), "curious", plan.D1)
        self.assertEqual(d1.text, self.req.text)
        self.assertEqual(d1.schema, self.req.schema)
        self.assertEqual(len(set((*d1.images, *self.req.images))), 4)
        with self.assertRaises(Refused):
            plan.checked(plan.pilot(), "curious", plan.D1)
        self.assertNotIn(b"prompt_cache_options", plan.provider_cache(wire))

    def test_a1_rejects_other_faults(self):
        self.cloud.generate.return_value = {
            "fault": "request",
            "status": 400,
            "param": "service_tier",
        }
        self.pilot()
        with self.assertRaises(Refused):
            self.book.amend()
        with self.assertRaises(network.Halt):
            self.book.ready()

    def test_reader_budget_schedules_only_one_successful_check(self):
        for checks, limit in ((1, 198), (2, 199)):
            order = plan.CHECK_ORDERS[checks]
            self.assertEqual(len(order), limit)
            self.assertEqual(len(set(order)), limit)
            self.assertEqual(order[3 + checks :], plan.ALL[1:])
            for n, d in enumerate(order[3:], 3):
                budget.validate_order(order[:n], d, amended=True, diagnostic=True, checks=checks)
            for d in plan.CHECKS:
                with self.assertRaises(Refused):
                    budget.validate_order(order, d, amended=True, diagnostic=True, checks=checks)
        images = set(self.req.images)
        for draw in (plan.D1, *plan.CHECKS):
            req, wire = plan.checked(plan.pilot(draw), "curious", draw)
            self.assertEqual(req.text, self.req.text)
            self.assertEqual(req.schema, self.req.schema)
            self.assertNotIn(b"prompt_cache_options", plan.provider_cache(wire))
            images.update(req.images)
        self.assertEqual(len(images), 8)
        with self.assertRaises(Refused):
            self.book.register_reader(1)

    def test_reader_cannot_reopen_a_denial_or_valid_action(self):
        for draw, result in zip(
            plan.PILOTS[:3],
            (
                dict(fault="request", status=400, param="prompt_cache_options"),
                dict(fault="transport"),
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
            ),
            strict=True,
        ):
            self.cloud.generate.return_value = result
            self.runner.decide(plan.pilot(draw), "curious", draw)
            if draw == plan.PILOT:
                self.book.amend()
            elif draw == plan.A1:
                self.book.register_diagnostic()
            else:
                self.book.register_reader(1)
        self.cloud.generate.return_value = dict(fault="quota", status=429)
        self.runner.decide(plan.pilot(plan.CHECKS[0]), "curious", plan.CHECKS[0])
        with self.assertRaises(Refused):
            budget.Ledger(self.store).register_reader(2)
        self.assertEqual(self.cloud.generate.call_count, 4)

    def test_crash_before_receipt(self):
        self.runner.reserve(plan.PILOT, self.req, self.wire)
        reloaded = budget.Ledger(self.store)
        self.assertEqual(reloaded.summary()["outstanding"], 1)
        with self.assertRaises(network.Halt):
            reloaded.ready()
        self.cloud.generate.assert_not_called()

    def test_changed_account_watermark_and_disk_guard(self):
        self.vault[static.WATERMARK] = {"owner": "other", "attempts": 1}
        with self.assertRaises(Refused):
            self.pilot()
        self.vault.clear()
        self.runner.space = study.Capacity(
            self.store, volumes=[self.store.home], read_free=lambda p: 26 * GIB
        )
        with self.assertRaises(Refused):
            self.pilot()
        self.cloud.account.binding = "wrong"
        with self.assertRaises(network.Halt):
            self.pilot()
        self.assertEqual(self.book.attempts, [])
        self.cloud.generate.assert_not_called()

    def test_stop_during_inference(self):
        def halt(*args, **kwargs):
            study.stop(self.store.home)
            return success(self.req)

        self.cloud.generate.side_effect = halt
        row = self.pilot()
        self.assertEqual(row["error"], "user-stop")
        self.assertIsNone(row["action"])
        with self.assertRaises(network.Halt):
            budget.Ledger(self.store).ready()

    def test_ledger_reconstructs_all_195_and_denies_any_more(self):
        # Isolate scheduling from the separately tested encoder and HTTP client.
        journal = self.store.journal("assignments")
        result = success(self.req)
        for i, draw in enumerate(plan.ALL):
            if i in (1, 31, 35):
                journal.write({1: "pilot", 31: "silent", 35: "question"}[i] + "-sealed")
            if i == 35:
                journal.write("graded")
                journal.write("closed", unit="isolation")
            if draw.stage == "live" and draw.step == 1:
                if draw.arm == "F":
                    journal.write("closed", unit="l05")
                journal.write("life", unit=draw.case)
                journal.write("opened", unit=draw.case)
            self.runner.reserve(draw, self.req, self.wire)
            self.book.receipt(draw, self.req, result, 0.5)
        book = budget.Ledger(self.store)
        self.assertEqual(book.summary()["valid"], 195)
        self.assertEqual(self.vault[static.WATERMARK]["attempts"], 195)
        with self.assertRaises(Refused):
            book.admit(plan.PILOT, self.req, self.wire)
        self.assertEqual(len(book.journal.items), 390)

    def test_blocks_and_tampering(self):
        with self.assertRaises(Refused):
            self.book.admit(plan.FIXED[0], self.req, self.wire)
        self.pilot()
        with self.assertRaises(Refused):
            self.book.admit(plan.FIXED[0], self.req, self.wire)
        with self.assertRaises(Refused):
            self.book.replay(plan.PILOT, self.req, b"other")
        self.book.path(plan.PILOT).write_text("{}")
        with self.assertRaises(Refused):
            budget.Ledger(self.store)

    def test_clock(self):
        self.pilot()
        with patch.object(play.xp, "elapsed", return_value=43100):
            with self.assertRaises(Refused):
                self.book.ready()


class Delivery(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.folder = Path(temp.name).resolve()
        self.bridge = Mock()
        self.runner = Mock()

    def drive(self):
        return play.drive(
            self.runner,
            self.folder,
            4,
            {"cap": 12, "block": "live-X"},
            {},
            self.bridge,
            b"initial",
            time.monotonic() + 1000,
        )

    def test_ambiguous_delivery_in_actual_bridge(self):
        self.bridge = transport.Channel(
            self.folder, self.folder, "test", (1280, 800), lambda: None, timeout=0
        )
        self.runner.decide.return_value = dict(action=tap("B"), error=None, operation="generate")
        with self.assertRaises(DeliveryRefused):
            self.drive()
        with self.assertRaises(DeliveryRefused):
            self.bridge.send(tap("B"))
        self.assertEqual(self.runner.decide.call_count, 1)
        self.assertEqual(len(rows(self.folder / "choices.jsonl")), 1)
        self.assertEqual(rows(self.folder / "decisions.jsonl")[-1]["delivery"], "unknown")
        self.assertEqual([p.name for p in self.folder.glob("command.*")], ["command.1"])

    def test_only_acknowledged_actions_and_repeats(self):
        repeated = tap("B")
        self.runner.decide.side_effect = [
            dict(action=repeated, error=None, operation="generate")
        ] * 9 + [dict(action={"kind": "stop", "keys": []}, error=None, operation="generate")]
        self.bridge.send.side_effect = [bytes([n]) for n in range(9)]
        self.assertEqual(self.drive(), "stop")
        self.assertEqual(self.bridge.send.call_count, 9)
        self.assertEqual(self.runner.decide.call_args_list[0].args[0].actions, ())
        last = self.runner.decide.call_args.args[0]
        self.assertEqual(last.actions, (repeated,) * 8)
        self.assertEqual((last.previous, last.current), (bytes([7]), bytes([8])))

    def test_invalid_reply_never_reaches_bridge(self):
        self.runner.decide.return_value = dict(action=None, error="invalid", operation="generate")
        self.assertEqual(self.drive(), "invalid")
        self.bridge.send.assert_not_called()
