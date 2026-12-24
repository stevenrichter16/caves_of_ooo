"""Small, offline release-boundary checks only."""

import unittest

from campaign2 import viewer
from campaign2.cognition import memory as m
from phase4 import comparison, competition, contract, plan, review
from phase4 import fixtures as f
from phase4.play import Player
from player_sim.controls import tap
from player_sim.storage import Refused, canonical


class FirstStudy(unittest.TestCase):
    def test_offline_roster_and_reporting(self):
        dry = plan.report()
        self.assertFalse(dry["live"])
        self.assertIsNone(dry["grant"])
        self.assertEqual(
            dry["roster"], "a5bcf50d6ded1435d2bfb056607f75fb46d6df9a4ac5a139bd173487d6236e2f"
        )
        self.assertEqual(
            dry["design"], "91c1de5a46bb17e317b91ce172e7ca9d9368b3c248ef610a3a2e51483e4da65e"
        )
        self.assertEqual(dry["roles"], {"action": 165, "update": 135})
        self.assertEqual(dry["reports"], {"early": "exit", "formal": "join"})
        self.assertEqual(dry["limits"]["usd"], 0)
        self.assertFalse(dry["limits"]["credits"])
        self.assertEqual(dry["future_release"]["level"], "Comprehensive")
        for item in dry["verification"].values():
            self.assertEqual(item["level"], "Standard")
            self.assertIn("permission", item["blocker"])
        slots = list(plan.roster())
        self.assertEqual(len(slots), 300)
        self.assertEqual(slots[2].origin, plan.FREE[0])
        self.assertEqual(slots[114].origin, plan.FREE[1])
        self.assertEqual(slots[226].origin, plan.PAIR[0])
        self.assertTrue(all(s.origin == plan.FROZEN for s in slots[264:]))
        for name, n in zip((*plan.FREE, *plan.PAIR), (56, 56, 8, 8), strict=True):
            cards = [s for s in slots if viewer.job_id(s) == name]
            self.assertTrue(all(s.role == "action" for s in cards))
            self.assertEqual([s.step for s in cards], list(range(1, n + 1)))

    def test_separate_stream_roles_and_accounting(self):
        a, b, c = list(plan.roster())[:3]
        p = f.start("pilot", m.render("Start"))
        req = p.reserve()
        counts = {
            "input_tokens": 500,
            "output_tokens": 33,
            "total_tokens": 533,
            "output_tokens_details": {"reasoning_tokens": 18},
        }
        response = contract.parse(req, f.completed(tap("N"), usage=counts))
        selection = p.choose(f.recorded(req, response["action"]))
        p.confirm(
            before=req.images[-1], delivered=selection, after=m.render("A lamp"), settled=True
        )
        ticket, note = p.reserve_update()
        update = contract.parse(note, f.completed({"edits": [f.note("A lamp")]}, usage=counts))
        p.receive(ticket, update["update"])
        p.commit()
        records = [(a.id, response, 1723), (b.id, update, 2384), (c.id, None, None)]
        result = plan.usage(records)
        self.assertEqual(
            result["action"],
            {"spent": 2, "tokens": 533, "ms": 1723, "untimed": 1, "unknown": 1, "faults": 1},
        )
        self.assertEqual(result["update"]["ms"], 2384)
        self.assertEqual(result["update"]["tokens"], 533)
        for bad in (
            records + records[:1],
            records[::-1],
            [(b.id, response, 1)],
            [(a.id, update, 2)],
        ):
            with self.assertRaises(Refused):
                plan.usage(bad)

    def test_controlled_key_no_fabricated_update(self):
        p = f.start("recorded", m.render("Start"))
        key = tap("RightArrow")
        for i in range(11):
            p.observe(
                key,
                before=p.life.ready().current,
                delivered=key,
                after=m.render("Glass"),
                settled=True,
                learning=i == 0,
            )
            if not i:
                ticket, req = p.reserve_update()
                self.assertNotIn("recorded", req.text)
                p.receive(ticket, {"edits": [f.note("Glass")]})
            else:
                with self.assertRaises(Refused):
                    p.reserve_update()
            p.commit()
        q = Player.recover(p.life.origin, *p.checkpoint())
        journal = [item["updates"] for item in q.life.records[::2]]
        self.assertTrue(all(item["arranged"] for item in journal))
        self.assertEqual(sum(row["reply"] is None for row in journal), 10)
        self.assertEqual(len(q.life.ready().actions), 8)
        self.assertEqual(q.life.head, p.life.head)
        with self.assertRaises(Refused):
            q.observe(
                key,
                before=q.life.ready().current,
                delivered=tap("G"),
                after=m.render("Glass"),
                settled=True,
                learning=True,
            )

    def test_relevance_is_separate_from_retrieval_and_choice(self):
        p = next(competition.prefixes("D", depths=(12,)))[1]
        same = competition.opportunity(p, *competition.PROMPTS["unreported"], record=False)
        self.assertEqual(review.snapshot(same.life)["reason"], "empty cue")
        q = competition.opportunity(p, *competition.PROMPTS["group"])
        original = q.checkpoint()
        report = review.snapshot(q.life)
        self.assertEqual(report["reason"], "changed membership")
        self.assertIn(1, report["matched_older"])
        private = review.grade(report, relevant={2, 1}, irrelevant={13})
        self.assertEqual(
            private,
            {
                "missed": [2],
                "unavailable": [],
                "supplied_relevant": [1],
                "supplied_irrelevant": [13],
                "supplied_ungraded": [14],
            },
        )
        alternatives = comparison.windows(q.life)
        self.assertEqual(alternatives["D"][1], contract.decision(q.life))
        self.assertEqual(len({meta["wire"] for meta, _ in alternatives.values()}), 3)
        self.assertEqual(len({meta["base"] for meta, _ in alternatives.values()}), 1)
        self.assertEqual(q.checkpoint(), original)
        self.assertNotIn("relevant", canonical(alternatives["D"][1].record()).decode())
        with self.assertRaises(Refused):
            review.grade(report, relevant={1}, irrelevant={1})
        with self.assertRaises(Refused):
            review.grade(report, relevant={report["last_learned"] + 1}, irrelevant=set())
