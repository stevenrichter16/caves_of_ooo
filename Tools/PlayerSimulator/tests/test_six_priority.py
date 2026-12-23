"""Cloud priority can consume only an assigned, completely unstarted second local member."""

from unittest.mock import patch

from player_sim.storage import Refused, atomic, new_dir
from sixway import priority, experiment as xp, play
from sixway.budget import Ledger
from sixway.space import Capacity
from test_six_budget import Stores


class Priority(Stores):
    def prepare(self, s):
        atomic(s.home / "registration.json", {})
        new_dir(s.home / "requests")
        log = s.journal("assignments")
        log.write("graded")
        log.write("pair", index=0, provider="Q", cap=80, block="live-Q1")
        for i, key in enumerate((priority.FIRST, priority.DEFERRED)):
            log.write("opened", unit=key, revision="first")
            log.write("life", index=i, unit=key, name=f"test{i}", cap=80)
            if not i:
                log.write("closed", unit=key, data=dict(name="test0", count=80))
        book = Ledger(s)
        book.fund("live-Q1", 0)
        return log, book, Capacity(s)

    def test_defer_without_replaying_first_member(self):
        with (
            self.lock(True) as s,
            patch.object(priority.build_evidence, "check", return_value="verified before removal"),
            patch.object(xp, "frozen", return_value=dict(protocol=xp.preflight())),
            patch.object(priority, "git", return_value="second"),
            patch("builtins.print"),
        ):
            log, b, c = self.prepare(s)
            with self.assertRaises(Refused):
                priority.before_pair(s, 1)
            priority.checkpoint(s, c, b)
            with self.assertRaises(Refused):
                priority.checkpoint(s, c, b)
            with self.assertRaises(Refused):
                priority.take(s, b)
            self.assertEqual(priority.plan_order(s), [1, 2, 0, 3])
            for p in (1, 2):
                priority.before_pair(s, p)
                log.write("pair_closed", index=p)
                b.fund(f"extra-{p}", 33)
                b.close(f"extra-{p}")

            def stopped(*unused):
                raise RuntimeError("fixture stops as build begins")

            with patch.object(play.launcher, "create", side_effect=stopped):
                with self.assertRaisesRegex(RuntimeError, "fixture stops"):
                    play.life(s, c, b, dict(cap=80), 1, {}, None)
            self.assertEqual(len(xp.log(s, "life")), 2)
            self.assertEqual(len(xp.log(s, "opened")), 2)
            self.assertEqual(priority.verify(s, Ledger(s))["name"], "test1")
            with self.assertRaises(Refused):
                priority.take(s, b)
            log.write("pair_closed", index=0)
            priority.before_pair(s, 3)
            with self.assertRaises(Refused):
                priority.before_pair(s, 0)

    def test_prior_request_and_started_build_each_prevent_deferral(self):
        with self.lock(True) as s:
            log, b, c = self.prepare(s)
            slot = xp.log(s, "life")[1]
            priority.unopened(s, b, slot)
            b.start("live-Q1", "six-way-v4-live-l02-A-1-1-generate", 0, "body")
            with self.assertRaises(Refused):
                priority.unopened(s, b, slot)
        # No undo. Use unrelated synthetic roots for the remaining failure modes.

    def test_registration_prevents_pause(self):
        with self.lock(True) as s:
            log, b, c = self.prepare(s)
            s.journal("cleanup").write("register", unit=priority.DEFERRED)
            with self.assertRaises(Refused):
                priority.checkpoint(s, c, b)

    def test_existing_world_cannot_be_reused(self):
        with self.lock(True) as s:
            log, b, c = self.prepare(s)
            new_dir(s.home / "test1")
            with self.assertRaises(Refused):
                priority.checkpoint(s, c, b)
