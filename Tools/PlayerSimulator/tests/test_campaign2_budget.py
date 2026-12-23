import pathlib
import unittest
from unittest.mock import patch

from campaign2 import budget, locks, panel, plan, store, usage
from campaign2 import fixtures as f
from player_sim.storage import Refused, atomic, tree_hash
from sixway import space
from subscription.network import Halt


class LedgerTests(unittest.TestCase):
    def test_entire_ceiling_and_restart(self):
        b, t = f.base()
        for slot in plan.SLOTS:
            self.assertEqual(b.next, slot)
            f.commit(b)
        self.assertEqual(b.summary()["spent"], 499)
        self.assertEqual(b.summary()["known_tokens"], 499 * 3120)
        with self.assertRaises(Refused):
            b.reserve(plan.SLOTS[0], b"x", {})
        b.close("complete")
        other = budget.Book(b.store, vault=b.vault, clock=t.clock)
        other.reconcile()
        self.assertEqual(other.summary(), b.summary())
        with self.assertRaises(Halt):
            other.reserve(plan.SLOTS[0], b"x", {})
        for owner in ("A", "B"):
            with self.assertRaises(Refused):
                budget.Book(f.Memory(owner), vault=b.vault, clock=t.clock).start()

    def test_skip_counter_lower_ceiling_and_duplicate(self):
        b, t = f.base()
        f.commit(b)
        slot = b.next
        b.skip(slot, "unavailable")
        with self.assertRaises(Refused):
            b.reserve(slot, b"x", {})
        self.assertEqual(b.summary()["remaining"], 497)
        b.vault.data.clear()
        with self.assertRaises(Refused):
            f.commit(b)
        c = budget.Book(f.Memory(ceiling=1), vault=f.Vault())
        f.start(c)
        f.commit(c)
        with self.assertRaises(Refused):
            f.commit(c)

    def test_failures_persist_no_unknown_zero(self):
        for fault in ("quota", "invalid", "transport", None):
            b, t = f.base()
            slot = b.next
            b.reserve(slot, b"abc", {})
            b.settle(slot, f.response(fault, None))
            self.assertEqual(b.summary()["unknown"], 1)
            self.assertEqual(b.fault, fault or "usage-monitor")
            with self.assertRaises(Halt):
                f.commit(b)
            b.close("safety-stop")
            self.assertEqual(b.summary()["unfilled"], 498)

    def test_clock_and_last_key(self):
        b, t = f.base()
        t.advance(43200 - 120 - 90)
        with self.assertRaisesRegex(Halt, "time-limit"):
            f.commit(b)
        t.advance(-43201)
        with self.assertRaisesRegex(Refused, "clock rollback"):
            b.check()
        b, t = f.base()
        b.reserve(b.next, b"x", {})
        b.store.halt = True
        with self.assertRaises(Refused):
            b.check(pending=True)
        self.assertEqual(b.summary()["outstanding"], 1)
        b.store.halt = False
        b = budget.Book(b.store, vault=b.vault, clock=t.clock)
        with self.assertRaisesRegex(Halt, "uncertain-attempt"):
            b.check()
        b.close("interrupted")
        self.assertEqual(b.summary()["unknown"], 1)

    def test_torn_watermark_and_changing_identity(self):
        b, t = f.base()
        with patch.object(b.vault, "put", side_effect=OSError), self.assertRaises(OSError):
            f.commit(b)
        other = budget.Book(b.store, vault=b.vault, clock=t.clock)
        self.assertEqual(other.summary()["outstanding"], 1)
        with self.assertRaisesRegex(Refused, "grant"):
            other.reconcile()

    def test_rejected_bad_sizes_and_limits(self):
        b, t = f.base()
        with self.assertRaises(Refused):
            b.reserve(b.next, b"x" * (plan.LIMITS["request_bytes"] + 1), {})
        b.reserve(b.next, b"x", {})
        b.settle(plan.SLOTS[0], f.response(tokens=20001))
        with self.assertRaisesRegex(Halt, "usage-monitor"):
            f.commit(b)


class OwnerTests(unittest.TestCase):
    def test_lock_order_two_studies_no_namespace_rebinding(self):
        from player_sim import mac
        from sixway import launcher as six
        from subscription.runtime import launcher as old

        identities = (old.HOME, six.HOME, mac.ROOT)
        for i in range(2):
            with f.folders() as root:
                with f.study(root) as study:
                    self.assertEqual(len(study.locks), 8)
                    for file in study.locks:
                        with (
                            self.assertRaises(BlockingIOError),
                            locks.private(pathlib.Path(file.name).parent, readonly=True),
                        ):
                            pass
                    with self.assertRaises(Refused), f.study(root):
                        pass
                    b = budget.Book(study, vault=f.Vault())
                    f.start(b)
                    f.commit(b)
                    control = panel.Controller(b)
                    self.assertIn(b"498 remaining", control.homepage())
                    with self.assertRaises(Refused):
                        control.submit(control.root + "/start", {}, 1)
                    control.submit(control.root + "/stop", {}, 1)
                    with self.assertRaisesRegex(Halt, "owner-stop"):
                        b.check()
                before = tree_hash(root)
                with f.study(root, create=False, readonly=True) as check:
                    self.assertEqual(budget.Book(check).summary()["spent"], 1)
                    with self.assertRaises(Refused), locks.private(root / "subscription"):
                        pass
                self.assertEqual(tree_hash(root), before)
                self.assertEqual(identities, (old.HOME, six.HOME, mac.ROOT))

    def test_torn_journal_or_lost_lock(self):
        for name in ("usage.jsonl", "lock"):
            with f.folders() as root:
                with f.study(root) as st:
                    f.start(budget.Book(st, vault=f.Vault()))
                p = st.home / name
                if name == "lock":
                    p.unlink()
                else:
                    with p.open("ab") as out:
                        out.write(b"{")
                with self.assertRaises(Refused), f.study(root, create=False):
                    pass

    def test_replaced_lease_and_blob(self):
        with f.folders() as root, f.study(root) as st:
            key = st.blob(b"testing")
            self.assertEqual(st.blob(b"testing"), key)
            atomic(st.home / "blobs" / (key + ".png"), b"damaged", replace=True)
            with self.assertRaises(Refused):
                st.image(key)
            atomic(root / "lease" / "lock", b"x", replace=True)
            with self.assertRaises(Refused):
                st.running()

    def test_volume_or_retention(self):
        with f.folders() as root, f.study(root) as st:
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 41 * space.GIB)
            with self.assertRaises(Refused):
                cap.phase("build", builds=1, evidence=space.MIB)
            with self.assertRaises(Refused):
                cap.phase("build", builds=0, evidence=6 * space.GIB)

    def test_usage_is_not_an_allowance(self):
        a = dict(
            isolated=True,
            source="owner",
            scale="percent-of-cap",
            cap=10,
            precision=1,
            window="A",
            value=20,
        )
        b = dict(a, value=25)
        self.assertEqual(usage.delta(a, b)["weekly_points"], "0.5")
        for d in (
            dict(value=20),
            dict(window="B"),
            dict(cap=9),
            dict(isolated=False),
            dict(cap=None),
        ):
            self.assertIsNone(usage.delta(a, dict(b, **d)))
