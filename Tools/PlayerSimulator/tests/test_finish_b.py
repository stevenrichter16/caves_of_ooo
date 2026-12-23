"""Synthetic controls for the one completion grant. No native account access."""

import unittest
from unittest.mock import patch

from finish_b import access, budget, fixtures, locks, operations, plan
from player_sim.storage import Refused
from starter_b import budget as previous_budget
from starter_b import locks as previous_locks
from starter_b import plan as previous_plan
from subscription import network


def authority():
    book = budget.Book(fixtures.Memory(ceiling=328), vault=fixtures.Vault())
    fixtures.start(book)
    return book


class Scope(unittest.TestCase):
    def test_suffix_includes_neither_pilot_nor_failed_attempt(self):
        plan.check()
        self.assertEqual(previous_plan.SLOTS[:171] + plan.SLOTS, previous_plan.SLOTS)
        self.assertFalse(set(plan.SLOTS).intersection(previous_plan.SLOTS[:171]))
        self.assertEqual(
            [(s.origin, s.step) for s in plan.SLOTS[:30]],
            [("w1-limited", i) for i in range(71, 101)],
        )
        self.assertEqual(plan.LIMITS["attempts"] + 171, 499)
        self.assertEqual(plan.LIMITS["known_tokens"] + 518689, 2500000)
        self.assertEqual(operations.freeze()["budgets"]["launches"], 57)
        self.assertEqual(operations.TAIL.seconds, 3900)
        self.assertEqual(plan.LIMITS["api_usd"], 0)
        self.assertFalse(plan.LIMITS["credits"])
        self.assertEqual(plan.LIMITS["retries"], 0)
        self.assertNotEqual(previous_budget.WATERMARK, budget.WATERMARK)
        self.assertEqual(
            len(
                {
                    p
                    for mod in (previous_locks, locks)
                    for p in (mod.GRANT, mod.HOME, mod.ASSIGNMENT)
                }
            ),
            6,
        )

    def test_failed_assignment_cannot_be_spent(self):
        book = authority()
        with self.assertRaises(Refused):
            book.reserve(previous_plan.SLOTS[170], b"retry", {})
        self.assertEqual(book.next, plan.SLOTS[0])
        self.assertEqual(book.summary()["spent"], 0)

    def test_first_life_can_be_ineligible(self):
        book = authority()
        with self.assertRaises(Refused):
            book.skip(book.next, "voluntary-stop")
        for slot in plan.SLOTS[:30]:
            book.skip(slot, "unavailable")
        reread = budget.Book(book.store, vault=book.vault)
        reread.reconcile()
        self.assertEqual(reread.next.origin, "w2-limited")
        self.assertEqual(reread.summary()["remaining"], 298)
        with self.assertRaises(Refused):
            reread.reserve(plan.SLOTS[0], b"reuse", {})

    def test_no_skip_before_bound_checks(self):
        b = budget.Book(fixtures.Memory(ceiling=328), vault=fixtures.Vault())
        b.start()
        with self.assertRaises(Refused):
            b.skip(b.next, "unmatched")


class Discovery(unittest.TestCase):
    class Session:
        generation = 1
        expiry = 9_999_999_999

        def access(self):
            return "fixture"

        def ready(self):
            pass

    def setUp(self):
        self.book = authority()
        self.connection = access.Discovery(self.Session(), self.book)
        self.error = network.Halt("auth-unavailable", error=dict(status=503, code=access.TEMPORARY))

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_bounded_catalog_only(self, request, sleep):
        request.side_effect = [
            self.error,
            self.error,
            {"models": [{"slug": network.MODEL, "visibility": "list"}]},
        ]
        self.assertEqual(self.connection.discover(), network.MODEL)
        self.assertEqual([v.args[0] for v in request.call_args_list], ["models"] * 3)
        self.assertEqual([v.args[0] for v in sleep.call_args_list], [4, 10])
        self.assertEqual(self.book.summary()["spent"], 0)
        self.assertIs(access.Discovery.generate, network.Connection.generate)

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_persistent_failure_stops(self, request, sleep):
        request.side_effect = self.error
        with self.assertRaises(network.Halt):
            self.connection.discover()
        self.assertEqual(request.call_count, 3)
        self.assertEqual(sleep.call_count, 2)
        self.assertEqual(self.book.summary()["spent"], 0)

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_no_backoff_for_auth_billing_or_rotation(self, request, sleep):
        for fault in ("auth", "usage-unavailable", "quota", "revoked", "auth-unavailable"):
            request.side_effect = network.Halt(fault, error=dict(status=403, code=access.TEMPORARY))
            with self.assertRaises(network.Halt):
                self.connection.discover()
        with patch.object(self.connection.account, "access", side_effect=self.error):
            with self.assertRaises(network.Halt):
                self.connection.discover()
        self.assertEqual(request.call_count, 5)
        sleep.assert_not_called()

    @patch("finish_b.access.time.sleep")
    @patch("subscription.network.request")
    def test_stop_during_catalog_wait(self, request, sleep):
        request.side_effect = self.error
        sleep.side_effect = lambda _: setattr(self.book.store, "halt", True)
        with self.assertRaises(Refused):
            self.connection.discover()
        request.assert_called_once()
