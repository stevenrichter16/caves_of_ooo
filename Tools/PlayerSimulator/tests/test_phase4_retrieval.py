"""Fresh artificial receipts only. Detect protocol drift and binding errors."""

import json
import unittest
from dataclasses import replace

from campaign2.cognition import memory as m
from phase4 import contract
from phase4 import fixtures as f
from phase4 import retrieval as r
from phase4.memory import COMMON, Experience, positions
from phase4.play import Player
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import Refused, canonical, digest

KEY = tap("K")
OPENING = m.render("Opening")


def build(arm, length=10, alias="v1-golden"):
    p = f.start(alias, OPENING, limits=r.ARMS[arm])
    for i in range(length):
        phrase = "I saw item " + str(i)
        f.step(p, KEY, m.render(phrase), f.note(phrase))
    return p


class Configured(unittest.TestCase):
    def test_exact_A_and_original_archive(self):
        old = f.start("v1-golden", OPENING)
        new = f.start("v1-golden", OPENING, limits=r.ARMS["A"])
        for i in range(10):
            phrase = "I saw item " + str(i)
            for p in old, new:
                req, update = f.step(p, KEY, m.render(phrase), f.note(phrase))
                if p is old:
                    previous = req, update
                else:
                    self.assertEqual(previous, (req, update))
                    self.assertEqual(old.checkpoint(), new.checkpoint())
        # Captured from 41c8ba16c on the pinned Pillow installation.
        if digest(OPENING) == "8f7f07aa747424516c944e03767365c90a23fd45484851077781ac094ce5c2f8":
            self.assertEqual(
                old.life.head, "26fdba9974a0985919b1cf04fc4802fcc9337b37d84ef135d36ba09571e39d1f"
            )
            self.assertEqual(
                digest(contract.wire(req)),
                "9b24ac496c10e94bec2b6f42d107a5f9101fb2e77ff929f7f9ba4430d4678012",
            )
            self.assertEqual(
                digest(contract.wire(update)),
                "34a38f9ea5ecea23a2fe42fa771d072c387afa056d9f5dca22e1517c4fb98d70",
            )
        self.assertEqual(old.life.header["schema"], "phase4-v1")
        q = f.start("off", OPENING, enabled=False, limits=r.ARMS["E"])
        self.assertEqual(q.reserve(), contract.decision(f.start("off", OPENING).life))

    def test_configurable_limits_and_bounded_projection(self):
        for args in (
            (0, 1),
            (8, 9),
            (2, 3),
            (True, 1),
            (65, 3),
            (32, False),
            (4, 2, "unknown"),
            (4, 2, "context", 1),
        ):
            with self.subTest(args=args), self.assertRaises(Refused):
                r.Config(*args)
        p = f.start("max", OPENING, limits=r.Config(64, 8, "context"))
        for i in range(10):
            quote = str(i) + "x" * 95
            f.step(p, KEY, m.render(quote), f.note(quote, competing=quote))
        state = p.life.state
        self.assertEqual(positions(state), list(range(10, 2, -1)))
        projected = contract.recall(state)
        self.assertLessEqual(len(canonical(projected)), r.MAX_BYTES)
        self.assertNotIn("0xxxx", canonical(projected).decode())
        state.beliefs[10]["proposition"] = "x" * r.MAX_BYTES
        with self.assertRaises(Refused):
            contract.recall(state)
        with self.assertRaises(Refused):
            p.reserve()

    def test_frozen_slot_six_and_interrupted_intent(self):
        p = build("E")
        ids = positions(p.life.state)
        self.assertEqual(ids, [10, 9, 8, 7, 6, 5])
        q = p.reserve()
        self.assertEqual(p.turn["slots"], ids)
        p.choose(player.Scripted([KEY]))
        after = m.render("A light goes out")
        p.confirm(before=q.images[-1], delivered=KEY, after=after, settled=True)
        ticket, update = p.reserve_update()
        self.assertEqual(
            json.loads(q.text.splitlines()[-1])["recollections"],
            json.loads(update.text.splitlines()[-1])["recollections"],
        )
        self.assertEqual(update.references, 6)
        self.assertEqual(update.schema["properties"]["edits"]["maxItems"], 3)
        self.assertEqual(
            [
                v["properties"]["slot"]["maximum"]
                for v in update.schema["properties"]["edits"]["items"]["anyOf"]
            ],
            [6, 6],
        )
        reply = {
            "edits": [
                {"op": "forget", "slot": 1},
                {"op": "use", "slot": 2},
                f.note("A light goes out", op="revise", slot=6),
            ]
        }
        self.assertEqual(contract.parse(update, f.completed(reply))["update"], reply)
        self.assertTrue(contract.parse(replace(update, references=3), f.completed(reply))["fault"])
        recovered = Player.recover(p.life.origin, *p.checkpoint())
        recovered.receive(ticket, reply)
        partial = recovered.checkpoint()
        a, b = [Player.recover(p.life.origin, *partial) for _ in range(2)]
        self.assertEqual(a.life.head, b.life.head)
        self.assertEqual(a.life.records[-2]["updates"]["slots"], ids)
        self.assertEqual(a.life.state.beliefs[5]["proposition"], "A light goes out")
        self.assertEqual(a.life.state.beliefs[9]["uses"], 1)
        self.assertNotIn(10, a.life.state.beliefs)
        self.assertEqual(a.life.step, 11)
        with self.assertRaises(Refused):
            a.receive(ticket, reply)
        p.turn["slots"].reverse()
        with self.assertRaises(Refused):
            p.receive(ticket, reply)

    def test_context_uses_only_a_verified_current_quotation(self):
        p = build("D", 0)
        f.step(p, KEY, m.render("Glass rings"), f.note("Glass rings"))
        for s in ("Coins paid", "Wood cut", "Road closed", "Shops open"):
            f.step(p, KEY, m.render(s), f.note(s))
        self.assertNotIn(1, positions(p.life.state))
        # Neither incoming pixels alone nor a quote about the previous screen is a cue.
        f.step(p, KEY, m.render("Glass nearby"))
        self.assertEqual(p.life.state.selection.cue, ())
        f.step(p, KEY, m.render("Lamp shines"), f.note("Glass nearby", source="before"))
        self.assertNotIn(1, positions(p.life.state))
        f.step(p, KEY, m.render("Glass here", "Private detail"), f.note("Glass here"))
        self.assertEqual(p.life.state.selection.cue, ("glass",))
        self.assertIn(1, positions(p.life.state))
        self.assertNotIn("Private detail", contract.decision(p.life).text)
        f.step(p, KEY, m.render("Glass here"))
        self.assertEqual(p.life.state.selection.cue, ())
        self.assertNotIn(1, positions(p.life.state))

    def test_archive_rejects_wrong_life_version_or_projection(self):
        p = build("D", 4)
        other = build("E", 4, alias="different")
        archive, views, _ = p.checkpoint()
        source = archive["life"]
        for field in ("life", "funding", "snapshot"):
            wrong = replace(p.life.origin, **{field: m.sha(field)})
            with self.assertRaises(Refused):
                Experience.restore(wrong, source, views, p.life.head)
        self.assertEqual(
            contract.decision(p.life, enabled=False), contract.decision(other.life, enabled=False)
        )
        source["header"]["limits"]["policy"] = "recency"
        with self.assertRaises(Refused):
            Experience.restore(p.life.origin, source, views, p.life.head)
        source = p.life.archive()
        source["events"][-2]["updates"]["slots"].reverse()
        with self.assertRaises(Refused):
            Experience.restore(p.life.origin, source, views, p.life.head)
        p.life.state.selection = replace(p.life.state.selection, slots=(1,))
        with self.assertRaises(Refused):
            p.reserve()

    def test_reinforcement_use_and_declining_evidence(self):
        p = build("D", 0)
        first = "Glass rings"
        f.step(p, KEY, m.render(first), f.note(first))
        f.step(p, KEY, m.render(first), f.note(first, op="revise", slot=1))

        def breakdown():
            s = p.life.state
            return r.rank(s, p.life.step, s.selection.cue, COMMON)[0]["points"]

        self.assertEqual(breakdown()["support"], 0)
        f.step(p, KEY, m.render("Here"), {"op": "use", "slot": 1})
        f.step(p, KEY, m.render(first, "Twice"), f.note(first, op="revise", slot=1))
        points = breakdown()
        self.assertEqual((points["support"], points["use"], points["confidence"]), (1, 1, 1))
        f.step(
            p,
            KEY,
            m.render("Glass stays still"),
            f.note(
                "Glass stays still",
                op="revise",
                slot=1,
                basis="observation",
                confidence="unknown",
                conflict="exception",
            ),
        )
        self.assertEqual((breakdown()["conflict"], breakdown()["consequence"]), (-2, 1))
        self.assertEqual(breakdown()["confidence"], -1)
