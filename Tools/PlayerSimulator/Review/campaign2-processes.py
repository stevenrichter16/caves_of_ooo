"""Fresh process proofs, separate from the no-child offline test runner."""

# ruff: noqa: E402 -- pin local imports in the isolated interpreter.

import json
import os
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(BASE), str(BASE / "tests")]
from test_campaign2_auth import Fake

from campaign2 import locks
from player_sim.storage import Refused, atomic, canonical, read


class ProcessTests(unittest.TestCase):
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


if __name__ == "__main__":
    unittest.main()
