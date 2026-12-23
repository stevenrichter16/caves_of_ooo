"""Offline state and trait tests. No registered model, credentials, game or waiting."""

import unittest
from dataclasses import replace

from campaign2 import contract, fixtures, plan
from campaign2.cognition import memory as m
from campaign2.cognition import priorities as p
from campaign2.cognition import selector as s
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, digest, read

ORIGIN = m.Origin(*(digest(v) for v in (b"life", b"save", b"fixture")))
TEXTS = ("Amber glows", "Violet moves", "Green fades")
START = m.render("Three objects")
AFTER = m.render(*TEXTS)
NEXT = m.render("Quiet")
ACTION = tap("RightArrow")


def learn(i=1, text=TEXTS[0], picture=AFTER, index=0, **kwargs):
    return dict(
        dict(
            op="learn",
            ref=i,
            scope="this place",
            confidence="high",
            basis="statement",
            proposition=text,
            competing="unknown",
            conflict="none",
            evidence=m.quote(picture, text, index),
        ),
        **kwargs,
    )


def option(i=1, index=0):
    return dict(
        op="notice",
        ref=i,
        evidence=m.quote(AFTER, TEXTS[index], index),
        option=TEXTS[index],
        confidence="low",
        effort="medium",
        risk="unknown",
        expectation="unknown",
        need="I want to look",
        related=[],
    )


def record(life, frame=AFTER, edits=None):
    life.record(ACTION, ACTION, frame, edits or [])


class Memory(unittest.TestCase):
    def test_delayed_selector_and_durable_recovery(self):
        life = m.Life(ORIGIN, START)
        life.begin(ACTION, ACTION, AFTER, [learn()])
        with self.assertRaises(Refused):
            s.request(life)
        with fixtures.folders() as root:
            path = root / "private"
            atomic(path, life.archive())
            restored = m.Life.restore(
                ORIGIN, read(path), life.views, life.head, finish_pending=True
            )
        life.commit()
        with self.assertRaises(Refused):
            restored.commit()
        for i in range(12):
            for item in (life, restored):
                record(item, NEXT)
        self.assertEqual(life.archive(), restored.archive())
        self.assertEqual(len(restored.ready().actions), 8)
        self.assertEqual(restored.head, life.head)
        req = s.request(restored, s.Policy(beliefs=True))
        self.assertEqual(req.images, (NEXT, NEXT))
        self.assertNotIn(AFTER, req.images)
        self.assertIn(TEXTS[0], req.text)
        self.assertNotIn("Amber", s.request(restored, s.Policy(beliefs=True), ("belief", 1)).text)
        baseline = contract.request(plan.SLOTS[-1], life.ready())
        self.assertEqual(s.request(restored), baseline)
        self.assertEqual(s.select(req, player.Scripted([tap("A")])), tap("A"))

    def test_sealed_life_and_no_cross_context(self):
        life = m.Life(ORIGIN, START)
        record(life, edits=[learn()])
        for key in ("life", "snapshot", "funding"):
            with self.assertRaises(Refused):
                m.Life.restore(
                    replace(ORIGIN, **{key: digest(b"other")}),
                    life.archive(),
                    life.views,
                    life.head,
                )
        for change in ("previous", "state", "remove", "updates", "action", "frame"):
            data = life.archive()
            frames = dict(life.views)
            if change == "frame":
                frames[digest(AFTER)] = NEXT
            elif change == "remove":
                data["events"].pop()
            elif change == "updates":
                data["events"][0][change][0]["evidence"]["index"] = 1
            elif change == "action":
                data["events"][0][change] = tap("C")
            else:
                data["events"][1][change] = "0" * 64
            with self.assertRaises(Refused):
                m.Life.restore(ORIGIN, data, frames, life.head)
        life.state.beliefs[1]["proposition"] = "repaired by investigator"
        with self.assertRaises(Refused):
            s.request(life, s.Policy(True))

    def test_no_hidden_or_probed_subjects(self):
        life = m.Life(ORIGIN, START)
        for d in (
            learn(probe="secret"),
            learn(proposition="Unknown actor name"),
            learn(basis="inference", proposition="Aster helps", confidence="low"),
            learn(basis="inference", confidence="high"),
            learn(evidence=m.quote(NEXT, "Quiet")),
            learn(evidence=m.quote(AFTER, TEXTS[1], 0)),
            learn(evidence=m.quote(START, "Three objects", source="result")),
            learn(proposition="x" * 100),
            learn(conflict="failed prediction"),
            learn(evidence=None),
            learn(op="hypothetical"),
            learn(i=True),
            dict(op="forget", ref=99),
        ):
            with self.subTest(d=d), self.assertRaises(Refused):
                record(life, edits=[d])
        with self.assertRaises(Refused):
            life.record(ACTION, tap("C"), AFTER, [learn()])
        self.assertEqual(life.step, 0)
        self.assertFalse(life.state.beliefs)
        record(
            life,
            edits=[
                learn(
                    text="Three objects", evidence=m.quote(START, "Three objects", source="before")
                )
            ],
        )

    def test_false_belief_and_revision(self):
        life = m.Life(ORIGIN, START)
        record(
            life,
            edits=[
                learn(basis="genre prior", proposition=m.PRIOR[0], confidence="low", evidence=None)
            ],
        )
        record(
            life,
            edits=[
                learn(
                    op="revise",
                    basis="prediction",
                    proposition="Amber always glows",
                    confidence="low",
                    scope="generally",
                )
            ],
        )
        failed = learn(
            op="revise",
            text="Quiet",
            picture=NEXT,
            conflict="failed prediction",
            confidence="unknown",
            proposition="Amber only glows here",
            basis="inference",
            competing="unknown",
        )
        record(life, NEXT, [failed])
        self.assertEqual(life.state.beliefs[1]["contradiction"], "failed prediction")
        self.assertEqual(life.state.beliefs[1]["confidence"], "unknown")
        self.assertTrue(life.state.beliefs[1]["speculative"])
        self.assertEqual(len(life.state.beliefs[1]["revisions"]), 3)
        record(life, edits=[dict(op="forget", ref=1)])
        self.assertNotIn("Amber", s.request(life, s.Policy(True)).text)
        self.assertEqual(
            m.Life.restore(ORIGIN, life.archive(), life.views, life.head).head, life.head
        )

    def test_eviction_and_no_recall_refill(self):
        life = m.Life(ORIGIN, START)
        for i in range(1, 9):
            text = f"Mark {i}"
            record(life, m.render(text), [learn(i, text, m.render(text))])
        record(life, NEXT, [dict(op="use", ref=1)])
        record(life, edits=[learn(9)])
        self.assertNotIn(2, life.state.beliefs)
        self.assertIn(1, life.state.beliefs)
        self.assertEqual(len(life.state.beliefs), 8)
        self.assertEqual(len(s.project(life.state, s.Policy(True))["recollections"]), 3)
        projected = s.project(life.state, s.Policy(True), ("belief", 9))
        self.assertEqual(len(projected["recollections"]), 2)
        life = m.Life(ORIGIN, START, m.Limits(1, 1))
        record(life, edits=[learn(), learn(2, TEXTS[1], AFTER, 1)])
        self.assertEqual(list(life.state.beliefs), [2])
        for bounds in ((9, 3), (8, 4), (1, 2), (True, 1)):
            with self.assertRaises(Refused):
                m.Limits(*bounds)


class Goals(unittest.TestCase):
    def test_one_trait_and_unprofiled(self):
        self.assertEqual(len(p.VALUES), 8)
        self.assertEqual([p.Disposition.profile(k).patience for k in p.PROFILES], [7, 8, 3, 6])
        life = m.Life(ORIGIN, START)
        base = s.request(life)
        self.assertEqual(base, s.request(life, s.Policy(traits=p.Disposition.profile(None))))
        for name in p.PROFILES:
            req = s.request(life, s.Policy(traits=p.Disposition.profile(name)))
            self.assertNotIn(name, req.text)
            self.assertIn("patience", req.text)
            self.assertEqual(req.schema, player.SCHEMA)
            self.assertEqual(req.images, base.images)
        for text in ("Wicket", "press Enter", "collect everything"):
            with self.assertRaises(Refused):
                p.Disposition(experience=text)
        self.assertEqual(p.STATUS["Risk tolerance"], "inactive")

    def test_options_goals_and_dependent_aliases(self):
        life = m.Life(ORIGIN, START)
        record(life, edits=[learn(), learn(2), dict(option(), related=[1])])
        record(life, edits=[option(2, 1), option(3, 2), dict(op="pursue", ref=1)])
        record(life, edits=[dict(op="pursue", ref=2)])
        with self.assertRaises(Refused):
            record(life, edits=[dict(op="pursue", ref=3)])
        record(life, edits=[dict(op="postpone", ref=1, reason="cost"), dict(op="pursue", ref=3)])
        record(life, edits=[dict(op="abandon", ref=3, reason="risk"), dict(op="return", ref=1)])
        policy = s.Policy(True, True)
        masked = s.request(life, policy, ("belief", 1))
        self.assertNotIn("Amber", masked.text)
        self.assertIn("Violet", masked.text)
        self.assertNotIn("Green", masked.text)
        self.assertIn("Amber", s.request(life, policy).text)
        self.assertEqual(len(life.state.goals), 2)
        self.assertEqual(life.state.options[3]["reason"], "risk")
        self.assertEqual(
            m.Life.restore(ORIGIN, life.archive(), life.views, life.head).state, life.state
        )

    def test_option_claims_and_exclusivity(self):
        life = m.Life(ORIGIN, START)
        for d in (
            dict(op="pursue", ref=1),
            dict(option(), related=[9]),
            dict(option(), option="Unseen treasure"),
            dict(option(), reward=1),
        ):
            with self.assertRaises(Refused):
                record(life, edits=[d])
        record(
            life,
            edits=[
                option(),
                dict(op="inspect", ref=1),
                dict(op="reject", ref=1, reason="not interested"),
            ],
        )
        with self.assertRaises(Refused):
            record(life, edits=[dict(op="return", ref=1)])
        self.assertEqual(s.request(life), s.request(life, s.Policy(goals=True)))
