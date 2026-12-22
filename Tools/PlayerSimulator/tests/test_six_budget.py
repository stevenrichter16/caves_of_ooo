import tempfile
import unittest
from pathlib import Path

from player_sim.storage import Refused
from sixway.budget import LIMIT, Ledger, candidate_caps, plan_cloud, price
from sixway.store import locked


class Stores(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        parent = Path(self.temp.name).resolve()
        self.roots = tuple(parent / p for p in ("a", "b", "c"))
        for root in self.roots[:2]:
            root.mkdir(mode=0o700)
            (root / "lock").touch(mode=0o600)

    def lock(self, enroll=False):
        return locked(enroll=enroll, _fixtures=self.roots)


class Accounting(Stores):
    def test_only_verified_unused_count_reserves(self):
        from sixway.budget import COUNT_SOURCE

        with self.lock(True) as s:
            book = Ledger(s)
            book.fund("x", 300)
            for op in ("x-count", "y-count", "z-generate"):
                book.start("x", op, 100, "wire")
            book.receipt("x", "x-count", 0, 65, "receipt")
            book.receipt("x", "z-generate", 70, 20, "receipt")

            def release(op, amount=65):
                book.event(
                    "count_fee_verified",
                    block="x",
                    operations=[op],
                    unused=amount,
                    source=COUNT_SOURCE,
                )

            with self.assertRaises(Refused):
                release("x-count")
            book.close("x")
            for op, n in [("y-count", 65), ("z-generate", 20), ("x-count", 66)]:
                with self.assertRaises(Refused):
                    release(op, n)
            release("x-count")
            with self.assertRaises(Refused):
                release("x-count")
            self.assertEqual(book.account.summary()["uncertain"], 100)
            self.assertEqual(book.account.summary()["held"], 20)

    def test_cap_and_single_ledger(self):
        with self.lock(True) as s:
            b = Ledger(s)
            b.fund("a", LIMIT)
            with self.assertRaises(Refused):
                b.fund("other", 1)
            b.start("a", "same", 100, "hash")
            self.assertEqual(b.account.summary()["remaining"], 0)
            with self.assertRaises(Refused), self.lock():
                pass
            b.close("a")
        with self.lock() as s:
            b = Ledger(s)
            self.assertEqual(b.account.summary()["remaining"], LIMIT - 100)
            self.assertEqual(b.account.summary()["uncertain"], 100)
            b.fund("second", 200)
            with self.assertRaises(Refused):
                b.start("second", "same", 100, "hash")
            with self.assertRaises(Refused):
                b.receipt("a", "same", 101, 0, "wrong")
            b.receipt("a", "same", 31, 9, "receipt")
            self.assertEqual(b.account.summary()["remaining"], LIMIT - 240)
        with self.assertRaises(Refused), self.lock(True):
            pass

    def test_locks_corruption_and_missing(self):
        for root in self.roots[:2]:
            (root / "active.json").touch()
            with self.assertRaises(Refused), self.lock(True):
                pass
            (root / "active.json").unlink()
        with self.lock(True) as s:
            Ledger(s).fund("a", 1)
        journal = self.roots[-1] / "finance.jsonl"
        data = journal.read_bytes()
        journal.write_bytes(data.replace(b'"amount":1', b'"amount":0'))
        with self.assertRaises(Refused), self.lock():
            pass
        journal.unlink()
        with self.assertRaises((Refused, OSError)), self.lock():
            pass

    def test_fixture_math_balanced_horizons(self):
        t = 8192 * 1250 + 1024 * 5000
        x = 8192 * 10000 + 1024 * 40000
        self.assertEqual(36 * (t + x) + 160 * t + 100 * x, 19_722_240_000)
        self.assertEqual(203 * (t + x), 28_062_720_000)
        plan = plan_cloud({"T": t, "X": x}, LIMIT, contrast=True)
        self.assertEqual(plan["lives"], {"T": 80, "X": 50})
        self.assertEqual(sum(plan["blocks"].values()), 19_722_240_000)
        self.assertFalse(plan["probes"])
        self.assertEqual(candidate_caps({"X": 2, "T": 1}, 280), {"T": 80})
        self.assertEqual(candidate_caps({"X": 2}, 240), {"X": 60})
        self.assertEqual(candidate_caps({"X": 2}, 199), {})
        self.assertEqual(candidate_caps({"X": 2, "T": 1}, 360), {"T": 60, "X": 60})
        self.assertEqual(plan_cloud({"T": 10}, 220, contrast=True)["reps"], 2)

    def test_no_reasoning_double_count(self):
        usage = dict(
            input_tokens=35,
            output_tokens=18,
            total_tokens=53,
            input_tokens_details=dict(cached_tokens=0),
            output_tokens_details=dict(reasoning_tokens=11),
        )
        rates = {"input": 1, "output": 10}
        self.assertEqual(price(usage, rates), 215)
        for k in ("cached_tokens", "cache_write_tokens"):
            with self.assertRaises(Refused):
                price(dict(usage, input_tokens_details={"cached_tokens": 0, k: 1}), rates)
