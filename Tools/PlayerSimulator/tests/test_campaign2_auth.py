import contextlib
import copy
import io
import time
import unittest
import uuid
from unittest.mock import patch

from campaign2 import account, plan
from player_sim.storage import Refused, canonical, digest
from sixway import design
from subscription import network, session


class Fake:
    def __init__(self):
        host = uuid.uuid4().urn
        self.items = {"host": dict(id=host), "closed-counter": dict(spent=199)}
        for n in (1, 2):
            self.items[f"account-{n}"] = dict(
                host=host,
                client="example_client",
                sub=f"example-{n}",
                email="same@example.invalid",
                expires=time.time() + 3500,
                access="EXAMPLE-ACCESS",
                refresh="EXAMPLE-REFRESH",
                nonce="EXAMPLE-NONCE",
                scopes=session.SCOPE.split(),
            )
        self.item = self.items["account-1"]
        self.selection = account.Selected(
            "account-1", digest(canonical([host, "example-1", "example_client"]))
        )

    def get(self, key):
        return copy.deepcopy(self.items.get(key))

    def put(self, key, item, *, create=False):
        if create != (key not in self.items):
            raise Refused("unexpected create")
        self.items[key] = copy.deepcopy(item)

    def start(self):
        return account.Returning(self, self.selection)


class ReturningTests(unittest.TestCase):
    def setUp(self):
        self.v = Fake()

    def test_missing_conflict_same_email_or_changed_registration(self):
        for key, value in (
            ("host", None),
            ("account-1", None),
            ("account-1", self.v.items["account-2"]),
            (account.SELECTION, dict(label="account-2", binding=self.v.selection.binding)),
        ):
            with (
                patch.dict(self.v.items, {key: value}),
                patch.object(self.v, "put", side_effect=AssertionError),
                self.assertRaises(network.Halt),
            ):
                self.v.start()
        for key in ("client", "host", "sub"):
            with (
                patch.dict(self.v.item, {key: "unknown123"}),
                self.assertRaisesRegex(network.Halt, "account-changed"),
            ):
                self.v.start()

    def test_no_scope_missing_host_or_denial(self):
        with patch.object(network, "request", side_effect=AssertionError):
            for scope in ("resource.invoke", session.DIRECT):
                with (
                    patch.dict(self.v.item, scopes=[scope]),
                    self.assertRaisesRegex(network.Halt, "consent"),
                ):
                    account.preflight(self.v.start())
            with (
                patch.object(self.v, "get", side_effect=network.Halt("keychain-read")),
                self.assertRaisesRegex(network.Halt, "keychain-read"),
            ):
                self.v.start()

    def test_rediscover_terminal_or_outage(self):
        for category in ("revoked", "quota", "transport", "astra-unavailable", "usage-unavailable"):
            v = Fake()
            if category == "revoked":
                v.item["expires"] = 0
            before = v.get("account-1")
            with (
                patch.object(
                    network,
                    "request",
                    side_effect=network.Halt(
                        "invalid-grant" if category == "revoked" else category
                    ),
                ),
                self.assertRaisesRegex(network.Halt, category),
            ):
                account.preflight(v.start())
            if category != "revoked":
                self.assertEqual(before, v.get("account-1"))
            else:
                self.assertFalse(v.start().connected)

    def test_crash_cannot_reuse_rotation(self):
        self.v.item["expires"] = 0
        for error in (KeyboardInterrupt(), network.Halt("transport")):
            self.v = Fake()
            self.v.item["expires"] = 0
            with patch.object(network, "request", side_effect=error) as req:
                with self.assertRaises(type(error)):
                    account.preflight(self.v.start())
                with self.assertRaisesRegex(network.Halt, "renewal-uncertain"):
                    account.preflight(self.v.start())
                req.assert_called_once()

    def test_switch_after_catalog_disconnect_and_redaction(self):
        output = io.StringIO()
        with contextlib.redirect_stdout(output), contextlib.redirect_stderr(output):
            a = self.v.start()
            self.v.items["account-1"]["access"] = "EXAMPLE-DIFFERENT"
            with self.assertRaisesRegex(network.Halt, "account-changed"):
                a.ready()
            a = self.v.start()
            with patch.object(session, "metadata"), patch.object(network, "request") as req:
                self.assertTrue(a.disconnect())
                self.assertEqual(req.call_args.args, ("revoke",))
                with self.assertRaisesRegex(network.Halt, "disconnected"):
                    account.preflight(self.v.start())
        self.assertEqual(output.getvalue(), "")


class PlanTests(unittest.TestCase):
    def test_finite_and_disjoint(self):
        plan.check()
        for n in (80, 81, 100):
            self.assertEqual(sum(s.block == 4 and s.step == n for s in plan.SLOTS), 4)
        self.assertFalse(any(s.step == 101 for s in plan.SLOTS))
        with self.assertRaises(Refused):
            design.life_draw(4, 81)
        with patch.dict(plan.LIMITS, attempts=500), self.assertRaises(Refused):
            plan.check()
