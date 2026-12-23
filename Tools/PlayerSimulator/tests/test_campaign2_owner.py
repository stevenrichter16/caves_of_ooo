"""Owner paths on fake clock, fake vault, fake endpoint and disposable roots."""

import contextlib
import io
import unittest
from types import SimpleNamespace
from unittest.mock import patch

import run_campaign2
from campaign2 import account, budget, cli, owner, registration, store
from campaign2 import fixtures as f
from campaign2 import synthetic as sim
from campaign2.vault import AppVault
from player_sim.storage import Refused, canonical
from sixway.space import GIB
from subscription.network import Halt


class OwnerTests(unittest.TestCase):
    def test_control_surfaces(self):
        for cmd in cli.OWNER:
            with (
                self.subTest(cmd=cmd),
                patch.object(owner, "run", side_effect=AssertionError),
                contextlib.redirect_stderr(io.StringIO()),
                self.assertRaises(SystemExit),
            ):
                cli.run([cmd, "--study", "starter-a"])
        for cmd in (
            "preflight --use-pla",
            "play --launch --use-plan",
            "play --dispatch --use-plan",
            "fixed --dispatch --use-plan --proxy",
            "pilot --use-plan --dispatch --model",
            "setup --launch --use-plan --unit life-w1",
            "enroll --authorize-starter-a --owner-credits-off",
        ):
            with (
                self.subTest(cmd=cmd),
                patch.object(owner, "run", side_effect=AssertionError),
                contextlib.redirect_stderr(io.StringIO()),
                self.assertRaises(SystemExit),
            ):
                cli.run([*cmd.split(), "--study", "starter-a"])
        for cmd in (
            "setup --use-plan --launch",
            "play --use-plan --launch --dispatch",
            "pilot --dispatch --use-plan",
            "preflight --use-plan",
            "register-images --use-plan --seal --direction unavailable --context 1,2,3,4",
        ):
            with (
                patch.object(owner, "run", return_value={}) as mocked,
                contextlib.redirect_stdout(io.StringIO()),
            ):
                cli.run([*cmd.split(), "--study", "starter-a"])
                self.assertEqual(mocked.call_args.args[0].cmd, cmd.split()[0])

    def test_offline_policy(self):
        for event in (
            "socket.connect",
            "subprocess.Popen",
            "os.system",
            "os.exec",
            "os.chdir",
            "os.kill",
            "os.putenv",
            "os.spawn",
            "os.posix_spawn",
        ):
            with self.assertRaises(RuntimeError):
                run_campaign2.protect(event, [])
        for module in ("Security", "objc", "keyring.api"):
            with self.assertRaises(RuntimeError):
                run_campaign2.protect("import", [module])
        for name in (
            "os.chmod",
            "os.rename",
            "os.mkdir",
            "shutil.copyfile",
            "os.truncate",
            "os.remove",
            "open",
        ):
            with self.assertRaises(RuntimeError):
                run_campaign2.readonly(name, ["file", "w", 1])
        run_campaign2.readonly("open", ["file", "r", 0])

    def test_vault_errors(self):
        store = object.__new__(AppVault)
        store.k = SimpleNamespace(errSecSuccess=0)
        store.status(0, "err")
        for code, name in (
            (-25308, "locked"),
            (-128, "denied"),
            (-25299, "duplicate-registration"),
            (-1, "err"),
        ):
            with self.assertRaisesRegex(Halt, name):
                store.status(code, "err")

    def test_exact_order(self):
        before, after = registration.SETUP, registration.PLAY
        self.assertEqual(len(before), 9)
        self.assertEqual(len(after), 5)
        self.assertEqual(len(set(registration.ORDER)), len(registration.ORDER))
        self.assertEqual(owner.phases("setup", before[2]), before[2:])
        self.assertEqual(owner.phases("play", after[2], after[2]), (after[2],))
        for args in (
            ("pilot", "preflight-1"),
            ("setup", after[1]),
            ("play", after[0], after[1]),
            ("preflight", "isolation"),
            ("register-images", "notice"),
        ):
            with self.assertRaises(Refused):
                owner.phases(*args)

    @contextlib.contextmanager
    def owner(self):
        with f.folders() as root, f.study(root) as st, contextlib.redirect_stdout(io.StringIO()):
            time = f.FakeTime()
            book = budget.Book(st, vault=f.Vault(), clock=time.clock)
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB)
            runner = sim.runner(book, cap)
            info = dict(
                model="gpt-6.3-astra",
                session="reused",
                browser_launches=0,
                inference=0,
                owner_action=None,
            )
            with (
                patch.object(account, "Returning") as returning,
                patch.object(account, "preflight", return_value=(None, info)) as pre,
                patch.object(owner, "connect", return_value=runner),
                patch.object(store, "Capacity", return_value=cap),
            ):
                yield st, book, runner, time, returning, pre

    def test_pilot_and_reopen(self):
        with self.owner() as (st, book, runner, time, _, pre):
            for i in (1, 2):
                with patch.object(owner.os, "getpid", return_value=i):
                    owner.batches(book, [f"preflight-{i}"])
                time.advance(30)
            self.assertEqual(pre.call_count, 2)
            self.assertEqual(book.elapsed(), 60)
            self.assertEqual(book.attempts, {})
            self.assertFalse(owner.batches(book, ["pilot"])["keyboard"])
            self.assertEqual(len(book.attempts), 1)
            self.assertEqual(registration.next_stage(st), "isolation")
            with self.assertRaises(Refused):
                owner.batches(book, ["pilot"])
            self.assertEqual(budget.Book(st).summary(), book.summary())
            with self.assertRaises(Refused):
                owner.recovery(book, "recover")

    def test_fault_keeps_expiry_and_no_reissue(self):
        with self.owner() as (st, book, runner, time, returning, pre):
            returning.side_effect = Halt("keychain-locked")
            with self.assertRaises(Halt):
                owner.batches(book, ["preflight-1"])
            time.advance(10)
            self.assertEqual(registration.completed(st), ([], None, "keychain-locked"))
            with self.assertRaises(Refused):
                registration.next_stage(st)
            returning.side_effect = None
            owner.recovery(book, "unlocked")
            for i in (1, 2):
                with patch.object(owner.os, "getpid", return_value=i):
                    owner.batches(book, [f"preflight-{i}"])
            self.assertEqual(book.elapsed(), 10)
            runner.connection.account.failed.add(book.next.id)
            with self.assertRaisesRegex(Halt, "quota"):
                owner.batches(book, ["pilot"])
            self.assertEqual((book.closure["reason"], len(book.attempts)), ("quota", 1))
            with self.assertRaises(Refused):
                registration.next_stage(st)
            with self.assertRaises(Refused):
                owner.batches(book, ["pilot"])

    def test_no_reauthorization_on_service_error(self):
        with self.owner() as (st, book, runner, time, returning, pre):
            pre.side_effect = Halt("transport")
            with self.assertRaises(Halt):
                owner.batches(book, ["preflight-1"])
            self.assertEqual(book.closure["reason"], "transport")
            self.assertNotIn("EXAMPLE", str(owner.fault(ValueError("EXAMPLE-SECRET"))))
            self.assertEqual(book.summary()["remaining"], 0)

    def test_specification(self):
        self.assertEqual(canonical(registration.spec()), canonical(registration.spec()))
        self.assertEqual(store.fingerprint(), store.fingerprint())
