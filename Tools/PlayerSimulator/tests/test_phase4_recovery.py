"""Phase 3.5 library integration only. A fresh disposable, three-input recording."""

import unittest

from finish_b.runtime.engine import build as _build  # noqa: F401  (legacy import order)

from campaign2.cognition import memory as m
from finish_b import budget, plan
from phase4 import fixtures
from phase4.memory import Experience
from phase4.play import Player
from player_sim.storage import canonical, rows, tree_hash
from Review import life, recovery
from Review.recovery_example import PROOF, example


class Recovery(unittest.TestCase):
    def test_sealed_update_with_spent_failure_and_player_only_release(self):
        with example(failure=True) as (book, run, clock):
            st = book.store
            before = tree_hash(st.home)
            dry, _ = life.registration(st, run)
            who = recovery.identity(book, dry["work"][run.name], run.name)
            origin = m.Origin(m.sha(who), m.sha("synthetic save"), m.sha("offline"))
            events = rows(run / "player/events.jsonl")
            p = Player(Experience(origin, st.image(events[0]["attention"]["presented"])))
            prior = fixtures.note(
                "", basis="genre prior", source="prior", confidence="low", proposition=m.PRIOR[0]
            )
            for event in events:
                if event["event"] == "select":
                    action = event["action"]
                if event["event"] == "settled":
                    fixtures.step(
                        p,
                        action,
                        st.image(event["after"]["presented"]),
                        *([prior] if p.life.step == 0 else []),
                    )
                    if p.life.step == 1:
                        old = p.checkpoint()
            current = p.checkpoint()
            point = {"identity": who, "verified": True, "decision": 1, "sha256": m.sha("fake")}

            def reconstruct(checkpoint):
                return recovery.recovery(
                    budget.Book(st, clock=clock.clock),
                    run,
                    plan.BY_ID,
                    PROOF,
                    changes={"outage"},
                    watermark=book.vault.get(budget.WATERMARK),
                    checkpoint=point,
                    memory=Player.recover(origin, *checkpoint).life,
                )

            first = reconstruct(current)
            self.assertEqual(first, reconstruct(current))
            self.assertEqual(first["memory"]["head"], p.life.head)
            self.assertEqual(first["memory"]["state"], p.life.state.fingerprint())
            self.assertEqual((first["decision"], first["replay_length"]), (3, 2))
            self.assertEqual(first["replay"][0]["action"]["kind"], "pause")
            self.assertEqual((first["usage"]["spent"], first["usage"]["unknown"]), (4, 1))
            self.assertIsNone(first["next_position"])
            self.assertFalse(first["automatic_restore"])
            stale = reconstruct(old)
            self.assertIn("continuity", stale["withheld"])
            self.assertEqual(first["spending_head"], stale["spending_head"])
            self.assertIsNone(stale["next_position"])
            report = life.preliminary(book, run, plan.BY_ID)
            self.assertTrue(report["incomplete"])
            self.assertEqual(
                [c["caption"] for c in report["cards"]],
                ["RightArrow", "pause", "RightArrow", "gap"],
            )
            self.assertNotIn(m.PRIOR[0], canonical(report).decode())
            self.assertNotIn(p.life.head, canonical(report).decode())
            self.assertEqual(before, tree_hash(st.home))
