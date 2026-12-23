import contextlib
import copy
import io
import json
import os
import subprocess
import sys
import tempfile
import time
import unittest
import uuid
from pathlib import Path
from unittest.mock import patch

from campaign2 import account, locks, plan
from player_sim.storage import BASE, Refused, atomic, canonical, digest, read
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

    def test_valid_and_near_expiry_distinct_studies_fresh_processes(self):
        for expires, concurrent in ((False, False), (True, False), (True, True)):
            with (
                self.subTest(expires=expires, concurrent=concurrent),
                tempfile.TemporaryDirectory() as temp,
            ):
                root = Path(temp).resolve()
                with locks.private(root / "shared", create=True):
                    with self.assertRaises(Refused), locks.private(root / "shared"):
                        pass
                if expires:
                    self.v.item["expires"] = time.time()
                atomic(root / "vault", self.v.items)
                closed = canonical(self.v.items["closed-counter"])
                script = BASE / "tests/campaign2_return_fixture.py"

                def launch(study):
                    return subprocess.Popen(
                        [sys.executable, "-I", "-B", script, root, study],
                        stdout=subprocess.PIPE,
                        stderr=subprocess.PIPE,
                        text=True,
                    )

                def finish(child):
                    out, err = child.communicate(timeout=20)
                    self.assertEqual((child.returncode, err), (0, ""))
                    self.assertNotIn("EXAMPLE-", out)
                    result = json.loads(out)
                    self.assertTrue(result["ok"])
                    self.assertEqual(result["result"]["inference"], 0)
                    self.assertEqual(result["result"]["browser_launches"], 0)
                    return result

                if concurrent:
                    procs = [launch(study) for study in ("A", "B")]
                    results = list(map(finish, procs))
                else:
                    results = [finish(launch(s)) for s in ("A", "B")]
                calls = sum((r["calls"] for r in results), [])
                self.assertEqual(calls.count("exchange"), int(expires))
                self.assertEqual(calls.count("models"), 2)
                data = read(root / "vault")
                self.assertEqual(canonical(data["closed-counter"]), closed)
                self.assertEqual(
                    data["account-1"]["access"],
                    "EXAMPLE-REPLACEMENT" if expires else "EXAMPLE-ACCESS",
                )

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

    def test_default_is_dry(self):
        env = dict(os.environ, OPENAI_API_KEY="EXAMPLE-KEY", HTTPS_PROXY="invalid")
        command = [sys.executable, "-I", "-B", BASE / "run_campaign2.py"]
        first = subprocess.check_output(command, env=env, text=True)
        self.assertEqual(
            first,
            subprocess.check_output(
                [*command, "plan", "--study", "starter-a", "--dry-run"], env=env, text=True
            ),
        )
        self.assertNotIn("EXAMPLE-", first)
        self.assertFalse(json.loads(first)["live"])
