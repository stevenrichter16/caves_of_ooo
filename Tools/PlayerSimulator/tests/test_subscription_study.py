import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from player_sim.storage import Refused, _exclusive
from sixway.experiment import log
from subscription import cli, network, panel, session, study
from subscription.network import Halt
from subscription.runtime.budget import Ledger


class Study(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.home = Path(temp.name).resolve() / "sim"
        lock = _exclusive(self.home)
        self.held = lock.__enter__()
        self.addCleanup(lock.__exit__, None, None, None)
        self.store = study.Store(self.home, [self.held], enrollment={"synthetic": True})

    def test_protected_store(self):
        with self.assertRaises(Refused):
            study.Store(self.home, [self.held], enrollment={})
        with self.assertRaises(Refused), _exclusive(self.home):
            pass
        self.store.journal("usage").write("attempt", index=1)
        self.assertEqual(len(study.Store(self.home, [self.held]).journal("usage").items), 1)
        (self.home / "usage.jsonl").write_bytes(b"")
        with self.assertRaises(Refused):
            study.Store(self.home, [self.held])

    def test_permanent_stop_does_not_take_worker_lock(self):
        control = panel.Panel(self.store, stage="synthetic")
        self.assertIn(b"Stop experiment", control.homepage())
        self.assertIn(b"https://chatgpt.com/settings/usage", control.homepage())
        self.assertIn(b'rel="noreferrer">Manage usage', control.homepage())
        control.submit(control.root + "/stop", {}, 7000)
        self.assertEqual(control.outcome, "user-stop")
        study.stop(self.home)
        with self.assertRaisesRegex(Halt, "user-stop"):
            study.Store(self.home, [self.held]).running()

    def test_closed_pair_rejects_stage_access_before_keychain(self):
        self.assertFalse(Ledger(self.store).summary()["collection_closed"])
        self.store.journal("assignments").write("pair_closed", index=2)
        self.assertTrue(Ledger(self.store).summary()["collection_closed"])
        with self.assertRaisesRegex(Refused, "collection closed"):
            cli.authorized(self.store)

    def test_controls_require_both_and_account(self):
        account = Mock(enabled=True, label="account-1", binding="test")
        p = panel.Panel(self.store, Mock())
        p.account = account
        p.ready = True
        path = p.root + "/controls"
        for params in ({}, {"limit": "10"}, {"limit": "100", "credits": "off"}):
            with self.assertRaises(Refused):
                p.submit(path, params, 1234)
        with self.assertRaises(Halt):
            self.store.authorized(account)
        p.submit(path, {"limit": "10", "credits": "off"}, 1234)
        self.store.authorized(account)
        self.assertFalse(log(self.store, "controls")[0]["credits"])
        account.binding = "switched"
        with self.assertRaises(Halt):
            self.store.authorized(account)
        with self.assertRaises(Refused):
            self.store.bind(account, "10")

    def test_local_form_and_callback(self):
        class Dummy:
            def get(self, key):
                return self.record.get(key)

            def put(self, key, data, **kw):
                self.record[key] = data

        v = Dummy()
        v.record = {}
        p = panel.Panel(self.store, v)
        self.assertIn(b"Continue with ChatGPT", p.homepage())
        self.assertIn(b"/start?account=account-1", p.homepage())
        self.assertNotIn(b'/start"', p.homepage())
        with patch.object(session, "metadata"):
            redirect = p.submit(p.root + "/start", {"account": "account-1"}, 5555)
        self.assertTrue(redirect.startswith(session.AUTHORIZE + "?"))
        with (
            patch.object(
                network,
                "request",
                return_value={
                    "token_type": "Bearer",
                    "expires_in": 3600,
                    "scope": session.SCOPE,
                    "refresh_token": "dummy-refresh",
                    "access_token": "dummy-access",
                    "id_token": "dummy-id",
                },
            ),
            patch.object(session, "identity", return_value="dummy-user"),
        ):
            callback = f"/auth/callback?state={p.attempt.state}&code=x&client_id=oaiapp_test"
            self.assertEqual(p.callback(callback), p.root)
            with self.assertRaises(Refused):
                p.callback(callback)
        self.assertNotIn(b"dummy-", p.homepage())
        self.assertIn(b"10%", p.homepage())
        self.assertEqual(log(self.store, "controls"), [])

    def test_changed_assignment_and_stop_guards(self):
        (self.home / "reference.json").write_text("{}")
        with self.assertRaises(Refused):
            study.Store(self.home, [self.held])
        study.stop(self.home)
        with self.assertRaises(Halt):
            study.Capacity(self.store, volumes=[self.home]).check("input")
