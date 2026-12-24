"""Frozen v1 incident, synthetic roles only. No access to the closed study."""

import unittest

from campaign2.cognition import memory as m
from phase4 import contract, fixtures, retrieval
from player_sim.controls import tap
from player_sim.storage import Refused


class FirstPilot(unittest.TestCase):
    def test_missing_slot_blocks_the_whole_update(self):
        for arm in ("A", "D"):
            for count in (0, 1):
                with self.subTest(arm=arm, shown=count):
                    p = fixtures.start("incident", m.render("Day"), limits=retrieval.ARMS[arm])
                    if count:
                        fixtures.step(p, tap("A"), m.render("Dusk"), fixtures.note("Dusk"))
                    self.assertEqual(len(retrieval.positions(p.life.state)), count)
                    before = p.life.head, p.life.state.fingerprint()
                    action = p.choose(fixtures.recorded(p.reserve(), tap("B")))
                    p.confirm(
                        before=p.life.ready().current,
                        delivered=action,
                        after=m.render("Night"),
                        settled=True,
                    )
                    ticket, request = p.reserve_update()
                    # With one recollection the first edit is legal. A later
                    # unbound edit must still prevent any change, even a use count.
                    edits = {"edits": [{"op": "use", "slot": i} for i in (1, 2, 3)]}
                    reply = contract.parse(request, fixtures.completed(edits))["update"]
                    self.assertEqual(reply, edits)
                    with self.assertRaisesRegex(Refused, "unavailable recall slot"):
                        p.receive(ticket, reply)
                    self.assertEqual(before, (p.life.head, p.life.state.fingerprint()))
                    self.assertIsNone(p.life.pending)
                    self.assertEqual(p.turn["status"], "blocked")
                    with self.assertRaises(Refused):
                        p.commit()
                    with self.assertRaises(Refused):
                        p.reserve()

    def test_empty_learn_then_use_an_actual_slot(self):
        p = fixtures.start("control", m.render("Day"))
        fixtures.step(p, tap("A"), m.render("Sun"), stream=True)
        self.assertEqual(retrieval.positions(p.life.state), [])
        fixtures.step(p, tap("B"), m.render("Dusk"), fixtures.note("Dusk"), stream=True)
        (ref,) = retrieval.positions(p.life.state)
        fixtures.step(p, tap("C"), m.render("Night"), {"op": "use", "slot": 1}, stream=True)
        self.assertEqual(p.life.state.beliefs[ref]["uses"], 1)
