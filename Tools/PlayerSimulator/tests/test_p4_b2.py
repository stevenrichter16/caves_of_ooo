"""Exercise the new registration, CLI, v4 dispatcher and exit checks on isolated fixtures."""

import time
import unittest
from contextlib import ExitStack, contextmanager, nullcontext
from pathlib import Path
from types import SimpleNamespace as NS
from unittest.mock import patch

import test_p4_v4_closeout as sim
from test_p4_v4 import IDEA, LEARN, STOP, Connection, batch, cells, use

from campaign2 import fixtures as f
from p4_b2 import (
    access,
    budget,
    capture,
    carry,
    cli,
    closeout,
    contract,
    dispatch,
    engine,
    locks,
    operations,
    panel,
    pilot,
    plan,
    play,
    registration,
    reports,
    scripts,
    shutdown,
    store,
)
from p4_stage_b import budget as previous_budget
from p4_stage_b import locks as previous_locks
from p4_stage_b import plan as previous_plan
from p4_stage_b_v2 import plan as fixture_plan
from phase4 import fixtures
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, read, rows, tree_hash
from subscription import network


def call(stage):
    return cli.run(
        [stage, "--study", plan.STUDY]
        + (["--owner-confirmed"] if stage == "enroll" else [])
    )


def fake_capacity(st):
    return NS(
        store=st,
        check=lambda *a, **kw: None,
        phase=lambda *a, **kw: None,
        sample=lambda: ({"fixture": 1}, {}),
        peak=1,
    )


@contextmanager
def registered(*replies):
    with f.folders() as root, f.study(root) as previous:
        previous.prior = previous.restart = previous
        vault = f.Vault()
        home = root / "b2"
        roots = (root / "new-grant", home, root / "new-lease")
        stages = iter((101, 102))
        sealed = {
            "shutdown_verified": True,
            "ledger_closed": True,
            "completed": False,
            "post_exit": "missing",
            "remaining": 0,
        }
        auth = {
            "model": "gpt-6.3-astra",
            "session": "reused",
            "browser_launches": 0,
            "inference": 0,
        }
        prepared = [tap("Enter"), cells(use(1), use(2)), *replies]
        sent = []
        original = access.connect

        def connect(book):
            http = Connection(book, prepared[len(sent) :])
            http.sent = sent
            with (
                patch.object(access.account, "Returning", return_value=http.account),
                patch.object(access, "Connection", return_value=http),
            ):
                return original(book)

        base = registration._base
        substitutes = (
            patch.multiple(
                locks,
                HOME=home,
                ACCOUNT=previous.roots[0],
                ROOTS=roots,
                GRANT=roots[0],
                ASSIGNMENT=roots[2],
            ),
            patch.object(
                locks.prior,
                "open_study",
                side_effect=lambda *, readonly: nullcontext(
                    (previous, previous, previous)
                ),
            ),
            patch.object(registration.historical, "verify", return_value=sealed),
            patch.object(registration, "AppVault", return_value=vault),
            patch.object(cli, "AppVault", return_value=vault),
            patch.object(base.original, "mac"),
            patch.object(base.original, "current", return_value="fixture"),
            patch.object(
                base,
                "git",
                side_effect=lambda *parts: "fixture" if parts[0] == "rev-parse" else "",
            ),
            patch.object(
                base, "shutil", NS(which=lambda _: str(Path(__file__).resolve()))
            ),
            patch.object(base, "os", NS(path=base.os.path, environ={})),
            patch.object(base.subscription, "preflight"),
            patch.object(store, "admit_initial", return_value={}),
            patch.object(store, "Capacity", side_effect=fake_capacity),
            patch.object(carry, "anchor"),
            patch.object(carry, "previous"),
            patch.object(carry, "verify", return_value={"fixture": True}),
            patch.object(carry, "confirmed"),
            patch.object(panel, "visible", return_value=nullcontext()),
            patch.object(cli._base, "os", NS(getpid=lambda: next(stages))),
            patch.object(access, "preflight", return_value=auth),
            patch.object(access, "connect", side_effect=connect),
            patch.object(network, "request", side_effect=AssertionError),
        )
        with ExitStack() as stack:
            for substitute in substitutes:
                stack.enter_context(substitute)
            enrollment = call("enroll")
            assert enrollment["attempts"] == 0 and enrollment["study"] == plan.STUDY
            yield home, sent, vault


@contextmanager
def product(home):
    # Exercise actual child setup, capture, delivery and replay using the same
    # isolated fake game and protected fixture domains as the reviewed tests.
    with patch.multiple(
        sim,
        plan=plan,
        play=play,
        reviewed=engine,
        operations=operations,
        shutdown=shutdown,
        domain=shutdown.domain,
        reports=reports,
        scripts=scripts,
        capture=capture,
    ):
        runtime = sim.Runtime(NS(home=home))
        runtime.play = play
        watch = shutdown.watch
        fast = watch.observe
        with (
            patch.object(closeout, "engine", runtime),
            patch.object(carry, "for_products", side_effect=runtime.for_products),
            patch.object(shutdown.domain, "domain_paths", runtime.paths.__getitem__),
            patch.object(shutdown, "time", runtime),
            patch.object(watch, "time", runtime),
            patch.object(
                watch,
                "observe",
                lambda *a: fast(*a, clock=runtime.monotonic, pause=runtime.pause),
            ),
        ):
            yield runtime


def start():
    for stage in plan.ORDER[:-1]:
        result = call(stage)
        assert result["stage"] == stage
    assert result["result"]["shown"] == 2 and result["result"]["applied"] == 2


class Integration(unittest.TestCase):
    def test_live_bindings_are_disjoint(self):
        self.assertEqual(plan.check(), plan.SLOT_HASH)
        self.assertFalse(set(plan.BY_ID) & set(previous_plan.BY_ID))
        self.assertNotIn(plan.STUDY, (fixture_plan.STUDY, previous_plan.STUDY))
        self.assertNotEqual(budget.WATERMARK, previous_budget.WATERMARK)
        self.assertFalse(set(locks.ROOTS) & set(previous_locks.ROOTS))
        self.assertEqual(engine._core.launcher.HOME, locks.HOME)
        self.assertIs(carry._prior._base.engine, engine)
        self.assertIs(engine.play, play)
        self.assertIs(play._core._core.dispatch, dispatch)
        self.assertIs(dispatch._impl.contract, contract)
        self.assertEqual(contract.VERSION, "p4-acquisition-v4")
        self.assertIs(closeout._core.budget.Book, budget.Book)
        self.assertIs(closeout._core.shutdown, engine._prior.shutdown)
        self.assertIs(closeout._core.registration, registration)
        self.assertIs(closeout._core.reports.plan, plan)
        self.assertIs(cli._base.pilot, pilot)
        self.assertIn(plan.STUDY, panel.STOP)
        self.assertIn("run_p4_b2.py", panel.STOP)
        self.assertEqual(plan.LIMITS["attempts"], 66)
        self.assertEqual(plan.LIMITS["known_tokens"], 400000)
        with self.assertRaises(Refused):
            registration.enroll(owner_confirmed=False)

    def test_reopen_once_stop_and_changed_protocol(self):
        with registered() as (home, sent, vault):
            header = read(home / "enrollment.json")
            self.assertEqual(header["grant"], plan.GRANT)
            self.assertEqual(header["slots"], plan.SLOT_HASH)
            self.assertEqual(vault.get(budget.WATERMARK)["spent"], 0)
            spec = read(home / "protocol.json")
            self.assertEqual(spec, registration.specification())
            self.assertEqual(spec["schema"], 4)
            self.assertEqual(spec["previous"]["post_exit"], "missing")
            with self.assertRaises(Refused):
                call("enroll")
            self.assertTrue(call("stop")["stopped"])
            with self.assertRaises(network.Halt):
                call("preflight-1")
            self.assertEqual(call("status")["usage"]["remaining"], 0)
            self.assertFalse(sent)
            atomic(home / "protocol.json", dict(spec, schema=3), replace=True)
            with self.assertRaises(Refused):
                call("status")

    def test_real_cli_projection_replay_close_and_timeline(self):
        with registered(tap("L"), batch(LEARN, IDEA), tap("R"), sim.VALID, STOP) as (
            home,
            sent,
            vault,
        ):
            start()
            self.assertEqual(sent, list(plan.BY_ID)[:2])
            with product(home):
                self.assertEqual(call("life-free")["stage"], "life-free")
                self.assertFalse(call("preliminary")["incomplete"])
                with self.assertRaises(Refused):
                    call("timeline")
                closed = call("close")
                self.assertEqual((closed["spent"], closed["remaining"]), (7, 0))
                self.assertTrue(
                    vault.get(budget.WATERMARK)["children"][plan.STUDY]["closed"]
                )
                before = tree_hash(home)
                with patch.object(cli, "AppVault", side_effect=AssertionError):
                    audit = call("audit")
                    timeline = call("timeline")
                self.assertEqual(tree_hash(home), before)
                self.assertEqual(audit["roles"]["action"]["spent"], 4)
                self.assertEqual(audit["roles"]["update"]["spent"], 3)
                choices = timeline["choices"]
                self.assertEqual(choices[0]["history"], [])
                self.assertEqual(choices[0]["active"], [])
                self.assertEqual(choices[0]["shown"], [])
                self.assertEqual(choices[1]["shown"], [(2, 1), (1, 1)])
                self.assertEqual(timeline["counts"]["applied use"], 2)
                self.assertEqual(len(timeline["assertions"]), 3)
                self.assertEqual(sent, list(plan.BY_ID)[:7])
                with self.assertRaises(Refused):
                    call("life-free")

    def test_ledger_and_grammar_stops_in_registered_controller(self):
        excess = fixtures.completed(sim.VALID, usage={"total_tokens": 20001})
        for final, seconds, cause, known, unknown in (
            (fixtures.completed(sim.VALID), 1, "usage-monitor", 500, 1),
            (excess, 1, "usage-monitor", 20501, 0),
            (sim.VALID, 91, "timeout", 600, 0),
            (sim.FAULT[-1], 1, "invalid", 600, 0),
        ):
            with (
                self.subTest(cause=cause, unknown=unknown),
                registered(*sim.FAULT[:-1], final) as (home, sent, vault),
            ):
                start()
                with product(home) as runtime:
                    now = int(time.monotonic()) + 1
                    clock = NS(
                        monotonic=lambda seconds=seconds, sent=sent, now=now: (
                            now + (seconds if len(sent) == 6 else 0)
                        )
                    )
                    with (
                        patch.object(dispatch._impl, "time", clock),
                        self.assertRaises(network.Halt) as stopped,
                    ):
                        call("life-free")
                    self.assertEqual(stopped.exception.category, cause)
                    self.assertEqual(call("status")["usage"]["stop"], cause)
                    before = tree_hash(home)
                    with patch.object(cli, "AppVault", side_effect=AssertionError):
                        audit = call("audit")
                    self.assertEqual(tree_hash(home), before)
                    self.assertEqual(
                        (
                            audit["attempts"],
                            audit["commits"],
                            audit["delivered"],
                            audit["remaining"],
                        ),
                        (6, 1, 2, 0),
                    )
                    self.assertEqual(
                        (audit["known_tokens"], audit["unknown_usage"]),
                        (known, unknown),
                    )
                    self.assertTrue(
                        audit["ledger_closed"] and audit["shutdown_verified"]
                    )
                    self.assertFalse(audit["completed"])
                    self.assertEqual(audit["post_exit"], "verified")
                    self.assertTrue(
                        vault.get(budget.WATERMARK)["children"][plan.STUDY]["closed"]
                    )
                    self.assertEqual(sent, list(plan.BY_ID)[:6])
                    final_receipt = read(home / "receipts" / (sent[-1] + ".json"))
                    if cause == "invalid":
                        self.assertEqual(
                            final_receipt["result"]["rejection"],
                            {"code": "duplicate-slot", "index": 2, "slot": 1},
                        )
                    else:
                        self.assertIsNone(final_receipt["result"]["fault"])
                    tape = rows(runtime.root / plan.LIFE / "player/events.jsonl")
                    self.assertEqual(tape[-1]["event"], "withheld")
                    with self.assertRaises(Refused):
                        call("life-free")
                    self.assertEqual(sent, list(plan.BY_ID)[:6])
