"""Phase 4A. Pure synthetic streams, durable new temporary checkpoint, no clients."""

import json
import tempfile
import unittest
from dataclasses import replace
from pathlib import Path

from campaign2 import contract as baseline
from campaign2.cognition import memory as m
from campaign2.cognition import selector
from phase4 import contract
from phase4 import fixtures as f
from phase4.memory import Experience, positions
from phase4.play import Player
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, read
from subscription import plan

FIRST = m.render("Three figures")
TEXT = "Blue glows"
AFTER = m.render(TEXT)
KEY = tap("Q")
VALUE = {"edits": [f.note(TEXT)]}


def confirmed(name="study", key=KEY):
    p = f.start(name, FIRST)
    p.reserve()
    p.choose(player.Scripted([key]))
    p.confirm(before=FIRST, delivered=key, after=AFTER, settled=True)
    return p


class Memory(unittest.TestCase):
    def test_prediction_revision_delay_and_replay(self):
        result = f.example()
        self.assertEqual(result["later"]["intervening_taps"], 10)
        (note,) = result["next"]["recollections"]
        self.assertEqual(
            (note["confidence"], note["scope"], note["contradiction"]),
            ("unknown", "this object", "failed prediction"),
        )
        self.assertTrue(note["speculative"])

    def test_origin_support_revision_use_forget_rediscover(self):
        p = f.start("story", FIRST)
        prior = f.note(
            "",
            basis="genre prior",
            source="prior",
            confidence="low",
            proposition="Some actions may have a cost",
        )
        f.step(p, KEY, FIRST, prior)
        f.step(p, KEY, AFTER, f.note(TEXT, op="revise", slot=1))
        f.step(p, KEY, FIRST, {"op": "use", "slot": 1})
        f.step(
            p,
            KEY,
            AFTER,
            f.note(
                TEXT,
                op="revise",
                slot=1,
                basis="observation",
                confidence="low",
                proposition="Blue glows after Q",
            ),
        )
        f.step(
            p,
            KEY,
            FIRST,
            f.note(
                "Three figures",
                op="revise",
                slot=1,
                basis="speculation",
                confidence="low",
                conflict="exception",
                proposition="Blue only glows sometimes",
            ),
        )
        item = p.life.state.beliefs[1]
        self.assertEqual(item["origin"]["basis"], "genre prior")
        self.assertEqual(item["first_support"]["step"], 2)
        self.assertEqual(item["last_support"]["step"], 4)
        self.assertEqual((item["contrary"]["step"], item["used_at"], item["uses"]), (5, 3, 1))
        self.assertEqual([r["step"] for r in item["revisions"]], [1, 2, 4, 5])
        f.step(p, KEY, FIRST, {"op": "forget", "slot": 1})
        self.assertNotIn("Blue", contract.decision(p.life).text)
        f.step(p, KEY, AFTER, f.note(TEXT))
        self.assertEqual(list(p.life.state.beliefs), [2])
        self.assertEqual(p.life.state.beliefs[2]["first"]["step"], 7)
        self.assertEqual(Player.recover(p.life.origin, *p.checkpoint()).life.head, p.life.head)

    def test_slots_bounded_and_frozen_no_refill(self):
        p = f.start("bounded", FIRST)
        for n in range(9):
            text = f"Symbol {n}"
            f.step(p, KEY, m.render(text), f.note(text))
        self.assertEqual(list(p.life.state.beliefs), list(range(2, 10)))
        self.assertEqual(positions(p.life.state), [9, 8, 7])
        self.assertEqual(len(contract.recall(p.life.state, 9)["recollections"]), 2)
        f.step(p, KEY, FIRST, {"op": "forget", "slot": 1}, {"op": "use", "slot": 3})
        self.assertEqual(positions(p.life.state), [7, 8, 6])
        q = f.start("small", FIRST, limits=m.Limits(1, 1))
        f.step(q, KEY, m.render("A", "B"), f.note("A"), f.note("B"))
        self.assertEqual(list(q.life.state.beliefs), [2])

    def test_before_only_and_no_carryover(self):
        p = f.start("hidden-actor-ground-truth-27", FIRST)
        req, update = f.step(p, KEY, AFTER, f.note("Three figures", source="before"))
        self.assertEqual(update.images, (FIRST, AFTER))
        self.assertEqual(req.images, (FIRST,))
        self.assertNotIn("hidden-actor", update.text)
        q = f.start("another life", FIRST)
        f.step(q, KEY, AFTER)
        self.assertEqual(p.life.ready(), q.life.ready())
        self.assertNotEqual(contract.decision(p.life), contract.decision(q.life))
        for key in ("life", "snapshot", "funding"):
            with self.assertRaises(Refused):
                Player.recover(replace(p.life.origin, **{key: m.sha("other")}), *p.checkpoint())

    def test_reject_malformed_or_unpermitted_references(self):
        for row in (
            f.note(TEXT, source="future"),
            f.note(TEXT, extra="notes"),
            f.note(TEXT, slot=True),
            f.note(TEXT, basis="prediction"),
            f.note(TEXT, proposition="Blue glows because"),
            f.note(TEXT, confidence="certain"),
            f.note(TEXT, proposition="A" * 97),
            f.note(TEXT, op="revise", slot=1),
            f.note(TEXT, conflict="failed prediction"),
            f.note(TEXT, basis="observation", source="before", confidence="low"),
            f.note(TEXT, op="learn", slot=1),
            {"op": "use", "slot": 1},
        ):
            p = confirmed()
            ticket, _ = p.reserve_update()
            with self.subTest(row=row), self.assertRaises(Refused):
                p.receive(ticket, {"edits": [row]})
            self.assertFalse(p.life.state.beliefs)
            with self.assertRaises(Refused):
                p.reserve_update()

    def test_bad_quote_or_unseen_identity_retains_only_omission_and_action(self):
        for entry in (
            f.note("UnseenActor"),
            f.note(TEXT, source="before"),
            f.note(TEXT, basis="inference", confidence="low", proposition="UnseenActor glows"),
            f.note(TEXT, competing="UnseenActor was here"),
        ):
            p = confirmed()
            ticket, _ = p.reserve_update()
            p.receive(ticket, {"edits": [entry]})
            p.commit()
            row = p.life.records[0]["updates"]
            self.assertTrue(row["omitted"])
            self.assertFalse(p.life.state.beliefs)
            self.assertNotIn(b"UnseenActor", canonical(p.life.archive()))
            self.assertEqual(p.life.current.actions, (KEY,))

    def test_atomic_failure_and_not_all_conflicts_are_predictions(self):
        life = f.start("wrong", FIRST).life
        life.stage(KEY, KEY, AFTER, VALUE)
        life.commit()
        original = life.head
        for edits in (
            [f.note(TEXT), {"op": "forget", "slot": 2}],
            [{"op": "use", "slot": 1}, {"op": "forget", "slot": 1}],
            [f.note(TEXT, op="revise", slot=1, confidence="unknown", conflict="failed prediction")],
            [f.note(TEXT)] * 4,
        ):
            with self.assertRaises(Refused):
                life.stage(KEY, KEY, AFTER, {"edits": edits})
            self.assertEqual(life.head, original)
            self.assertEqual(life.state.next_belief, 2)

    def test_stale_unknown_repeated_and_stopped(self):
        p = f.start("stop", FIRST)
        p.reserve()
        p.choose(player.Scripted([KEY]))
        for before, delivered, settled in (
            (AFTER, KEY, True),
            (FIRST, tap("D"), True),
            (FIRST, KEY, False),
        ):
            with self.assertRaises(Refused):
                p.confirm(before=before, delivered=delivered, after=AFTER, settled=settled)
            with self.assertRaises(Refused):
                p.confirm(before=FIRST, delivered=KEY, after=AFTER, settled=True)
            p = f.start("stop", FIRST)
            p.reserve()
            p.choose(player.Scripted([KEY]))
        with self.assertRaises(Refused):
            p.reserve()
        q = f.start("quit", FIRST)
        q.reserve()
        stop = {"kind": "stop", "keys": []}
        q.choose(player.Scripted([stop]))
        with self.assertRaises(Refused):
            q.confirm(before=FIRST, delivered=stop, after=AFTER, settled=True)
        self.assertEqual(q.life.step, 0)
        repeat = f.start("repeat", FIRST)
        for _ in range(4):
            f.step(repeat, KEY, FIRST)
        self.assertEqual(len(repeat.life.current.actions), 4)


class Boundaries(unittest.TestCase):
    def test_durable_confirmed_issued_and_interrupted_intent(self):
        p = confirmed()
        p = Player.recover(p.life.origin, *p.checkpoint())
        ticket, req = p.reserve_update()
        self.assertEqual(req.images, (FIRST, AFTER))
        p = Player.recover(p.life.origin, *p.checkpoint())
        q = confirmed("sibling")
        foreign, duplicate = q.reserve_update()
        self.assertEqual(duplicate, req)
        self.assertNotEqual(foreign, ticket)
        for call in (p.reserve, p.reserve_update, lambda: p.receive(foreign, VALUE)):
            with self.assertRaises(Refused):
                call()
        p.receive(ticket, VALUE)
        archive, views, seal = p.checkpoint()
        with tempfile.TemporaryDirectory(prefix="phase4-") as folder:
            path = Path(folder).resolve() / "life.json"
            atomic(path, archive)
            for key, view in views.items():
                (path.parent / key).write_bytes(view)
            restored = Player.recover(
                p.life.origin, read(path), {k: (path.parent / k).read_bytes() for k in views}, seal
            )
        p.commit()
        self.assertEqual(p.life.archive(), restored.life.archive())
        self.assertEqual(restored.life.current.actions, (KEY,))
        with self.assertRaises(Refused):
            restored.commit()
        with self.assertRaises(Refused):
            restored.receive(ticket, VALUE)
        archive["life"]["events"][0]["updates"]["reply"]["edits"][0]["confidence"] = "low"
        with self.assertRaises(Refused):
            Player.recover(p.life.origin, archive, views, seal)
        with self.assertRaises(Refused):
            Experience.restore(p.life.origin, archive["life"], views, archive["head"])

    def test_unknown_selector_or_changed_pending_pixels(self):
        p = f.start("reserved", FIRST)
        p.reserve()
        r = Player.recover(p.life.origin, *p.checkpoint())
        with self.assertRaises(Refused):
            r.choose(player.Scripted([KEY]))
        q = confirmed()
        archive, views, seal = q.checkpoint()
        views[digest(AFTER)] = FIRST
        with self.assertRaises(Refused):
            Player.recover(q.life.origin, archive, views, seal)

    def test_a1_wire_and_update_separation(self):
        p = confirmed()
        _, update = p.reserve_update()
        wire = json.loads(contract.wire(update))
        self.assertEqual(
            [part["type"] for part in wire["input"][0]["content"]],
            ["input_text", "input_image", "input_image"],
        )
        self.assertEqual(
            (wire["model"], wire["reasoning"]["effort"], wire["store"]), (plan.MODEL, "low", False)
        )
        self.assertFalse({"tools", "prompt_cache_options", "previous_response_id"} & wire.keys())
        value = contract.parse(update, f.completed(VALUE))
        self.assertEqual(value["update"], VALUE)
        self.assertNotIn("action", value)
        for invalid in (
            f.completed(KEY),
            f.completed(VALUE, model="other"),
            f.completed(VALUE)[:-4],
            f.completed(VALUE) * 2,
        ):
            self.assertTrue(contract.parse(update, invalid)["fault"])
        with self.assertRaises(Refused):
            selector.select(update, player.Scripted([KEY]))
        with self.assertRaises(Refused):
            contract.wire(player.Request("probe", (FIRST,), probe=True))
        self.assertTrue(contract.parse(contract.decision(p.life), f.completed(VALUE))["fault"])

    def test_switch_off_identical_for_empty_and_completed_histories(self):
        p, q = f.start("on", FIRST), f.start("off", FIRST, enabled=False)
        for i in range(11):
            req = contract.decision(p.life, enabled=False)
            self.assertEqual(req, selector.request(q.life))
            self.assertEqual(
                (req, contract.wire(req)), baseline.encode(baseline.plan.SLOTS[-1], q.life.ready())
            )
            frame = AFTER if i == 0 else FIRST
            f.step(p, KEY, frame, *([f.note(TEXT)] if not i else []))
            _, update = f.step(q, KEY, frame)
            self.assertIsNone(update)
            self.assertFalse(q.life.state.beliefs)
        self.assertIn(TEXT, contract.decision(p.life).text)
        self.assertNotIn(TEXT, contract.decision(q.life).text)
        self.assertEqual(contract.decision(p.life, drop=1), contract.decision(q.life))
