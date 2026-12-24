"""Synthetic Stage A controls. No historical data, provider or keyboard."""

import json
import unittest
from copy import deepcopy
from io import BytesIO
from unittest.mock import patch

from PIL import Image, ImageDraw, ImageFont

from campaign2.cognition import memory as m
from p4_acquisition import contract, evidence, memory
from p4_acquisition.player import Actor
from p4_restart.cognition import contract as v2
from phase4 import contract as base
from phase4 import fixtures, retrieval
from player_sim.controls import tap
from player_sim.storage import Refused, canonical, digest

try:
    from jsonschema import Draft202012Validator
except ImportError:
    Draft202012Validator = None

EMPTY = {"edits": []}
FIRST = m.render("A copper bell beside a closed arch")
NEXT = m.render("The arch is open")
OTHER = m.render("A bridge")
CLAIM = "Ringing a bell might open any arch."
OBS = "The arch swung open as I rang the bell."
FIX = "Perhaps the bell works only at the copper arch."


def actor(arm="A", name="one", first=FIRST):
    return Actor(m.Origin(m.sha(name), digest(first), m.sha("test")), first, arm, at=10)


def note(
    text,
    kind="observation",
    *,
    slot=0,
    quote="",
    conflict="none",
    grade="low",
    competing="unknown",
    scope="similar cases",
    source="after",
):
    data = {
        "basis": kind,
        "scope": scope,
        "source": source,
        "confidence": grade,
        "competing": competing,
        "conflict": conflict,
        "quote": text if kind == "statement" else quote,
    }
    if kind != "statement":
        data["proposition"] = text
    field = (
        "new"
        if not slot
        else "failure"
        if conflict == "failed prediction"
        else "counter"
        if conflict != "none" and kind == "statement"
        else "change"
    )
    return {"op": "revise" if slot else "learn", "slot": slot, field: data}


def use(n):
    return {"op": "use", "slot": n}


def ask(p, after=NEXT, key="R"):
    s, req = p.reserve()
    choice = p.choose(s, contract.parse(req, fixtures.completed(tap(key)))["action"])
    p.confirm(
        s,
        before=req.images[-1],
        delivered=choice,
        after=after,
        settled=True,
        at=p.life.at + 5,
    )
    return p.reserve_update()


def step(p, *edits, after=NEXT, key="R"):
    ticket, req = ask(p, after, key)
    value = contract.parse(req, fixtures.completed({"edits": list(edits)}))
    p.receive(ticket, value["update"])
    p.commit()
    return p.life.records[-2]["updates"]


def title(text):
    image = Image.new("RGB", m.VIEW, (0, 13, 13))
    draw = ImageDraw.Draw(image)
    draw.rectangle((18, 210, 21, 271), fill=(247, 196, 85))
    draw.text(
        (41, 226), text, fill=(246, 246, 224), font=ImageFont.load_default(size=25)
    )
    buf = BytesIO()
    image.save(buf, "PNG")
    return buf.getvalue()


def fake_log(*lines):
    # Synthetic gutter + occupied character cells. Recognition is replaced with
    # controlled readings in the layout tests. The real deck uses native OCR.
    image = Image.new("RGB", m.VIEW, (12, 12, 21))
    draw = ImageDraw.Draw(image)
    for n, (marker, text) in enumerate(lines):
        y = 598 + 20 * n
        if marker:
            for x in (963, 973):
                for offset in (8, 14):
                    draw.rectangle((x, y + offset, x + 1, y + offset + 1), fill="white")
        for i, char in enumerate(text):
            if char != " ":
                x = 989 + i * 10
                draw.rectangle((x, y + 5, x + 5, y + 17), fill="white")
    stream = BytesIO()
    image.save(stream, "PNG")
    return stream.getvalue()


class Compatibility(unittest.TestCase):
    @unittest.skipUnless(
        Draft202012Validator, "requires offline jsonschema for wire verification"
    )
    def test_required_text_matches_decoder(self):
        for arm in "AD":
            for n in range(4):
                p = actor(arm)
                if n:
                    step(p, *(note(f"Prediction {i}", "prediction") for i in range(n)))
                _, req = ask(p)
                self.assertEqual(req.references, n)
                rule = json.loads(contract.wire(req))["text"]["format"]["schema"]
                validator = Draft202012Validator(rule)
                # Include an unquoted observation and bounded punctuation around a token.
                edits = [note(OBS), note("‘ 2 ’", "statement", competing="(A)")]
                if n:
                    edits.extend(
                        [
                            note(OBS, slot=1),
                            note(
                                "Stop!",
                                "statement",
                                slot=1,
                                conflict="conflicting statement",
                            ),
                            note(
                                "Maybe not.",
                                "inference",
                                slot=1,
                                conflict="failed prediction",
                                grade="unknown",
                            ),
                        ]
                    )
                for edit in edits:
                    valid = {"edits": [edit]}
                    validator.validate(valid)
                    contract.decode(req, valid)
                    (branch,) = edit.keys() - {"op", "slot"}
                    assertion = (
                        "proposition" if "proposition" in edit[branch] else "quote"
                    )
                    for field in (assertion, "competing"):
                        for value in ("", "   ", "?!", "… — →"):
                            bad = deepcopy(valid)
                            bad["edits"][0][branch][field] = value
                            with self.subTest(
                                arm=arm,
                                slots=n,
                                branch=branch,
                                field=field,
                                value=value,
                            ):
                                self.assertFalse(validator.is_valid(bad))
                                with self.assertRaises(Refused):
                                    contract.decode(req, bad)

    @unittest.skipUnless(
        Draft202012Validator, "requires offline jsonschema for wire verification"
    )
    def test_roles_and_serialized_slots(self):
        old = canonical(v2.Update("", (FIRST, NEXT), probe=True, references=3).schema)
        for arm in "AD":
            for n in range(4):
                p = actor(arm)
                if n:
                    step(p, *(note(word) for word in ("one", "two", "three")[:n]))
                ticket, req = ask(p)
                self.assertEqual(req.references, n)
                sent = json.loads(contract.wire(req))
                rule = sent["text"]["format"]["schema"]
                validator = Draft202012Validator(rule)
                self.assertEqual(rule, req.schema)
                self.assertEqual(
                    len(json.loads(req.text.splitlines()[-1])["recollections"]), n
                )
                self.assertEqual(sent["reasoning"]["effort"], "low")
                for private in (
                    p.life.origin.life,
                    ticket,
                    "investigator",
                    "recognized",
                ):
                    self.assertNotIn(private, req.text)
                self.assertFalse(
                    {"tools", "previous_response_id", "prompt_cache_options"}
                    & sent.keys()
                )
                for row in (
                    EMPTY,
                    {"edits": [note("Blue"), note("Green"), note("Red")]},
                ):
                    validator.validate(row)
                    contract.decode(req, row)
                for slot in range(1, 5):
                    for item in (use(slot), note("different", slot=slot)):
                        reply = {"edits": [item]}
                        self.assertEqual(validator.is_valid(reply), slot <= n)
                        if slot <= n:
                            contract.decode(req, reply)
                        else:
                            with self.assertRaises(Refused):
                                contract.decode(req, reply)
                if not n:
                    self.assertFalse(
                        validator.is_valid({"edits": [use(1), use(2), use(3)]})
                    )
                self.assertTrue(
                    contract.parse(req, fixtures.completed(tap("R")))["fault"]
                )
                self.assertTrue(
                    contract.parse(req, fixtures.completed(EMPTY)[:-5])["fault"]
                )
                p.receive(ticket, EMPTY)
                p.commit()
                self.assertEqual(p.life.records[-2]["updates"]["results"], [])
        self.assertEqual(
            old,
            canonical(v2.Update("", (FIRST, NEXT), probe=True, references=3).schema),
        )

    def test_bounds_all_checked_before_evidence(self):
        for invalid in (
            use(0),
            use(True),
            use(2),
            note("a" * 97),
            note("a\nb"),
            note("  bad"),
            note("fake", "inference", grade="high"),
            note("bad", "observation", source="before"),
            note("", "statement"),
            note("bad", conflict="exception"),
            dict(use(1), label="secret"),
            dict(note("bad"), slot=1),
        ):
            p = actor()
            step(p, note(OBS))
            prior = p.life.head
            ticket, _ = ask(p)
            with (
                patch.object(evidence, "verify", side_effect=AssertionError),
                self.assertRaises(Refused),
            ):
                p.receive(ticket, {"edits": [note("source", "statement"), invalid]})
            self.assertEqual(p.life.head, prior)
            self.assertIsNone(p.life.pending)

    def test_structural_errors_and_tickets(self):
        for mode in (
            "cross",
            "stale",
            "order",
            "image",
            "ticket",
            "delivered",
            "duplicate",
            "many",
        ):
            p = actor("D")
            step(p, note(OBS), note(CLAIM, "inference"))
            t, _ = ask(p)
            prior = p.life.head
            raw = {"edits": [use(1)]}
            if mode == "cross":
                q = actor("D", "different")
                step(q, note(OBS), note(CLAIM, "inference"))
                t, _ = ask(q)
            elif mode == "stale":
                t = p.life.records[-2]["updates"]["ticket"]
            elif mode == "order":
                p.turn["choice"]["slots"].reverse()
            elif mode == "image":
                p.after = OTHER
            elif mode == "ticket":
                p.turn["ticket"] = "0" * 64
            elif mode == "delivered":
                p.turn["action"] = tap("B")
            elif mode == "duplicate":
                raw["edits"].append(note("x", slot=1))
            else:
                raw["edits"] = [note("a")] * 4
            with self.assertRaises(Refused):
                p.receive(t, raw)
            self.assertEqual(p.life.head, prior)
            self.assertEqual(len(p.life.state.beliefs), 2)

    def test_confirmation_and_role_binding(self):
        for mode in (
            "wrong role",
            "foreign",
            "different input",
            "different frame",
            "unsettled",
            "clock",
        ):
            p = actor()
            t, req = p.reserve()
            if mode == "wrong role":
                with self.assertRaises(Refused):
                    p.receive(t, EMPTY)
                continue
            action = p.choose(t, tap("X"))
            with self.assertRaises(Refused):
                p.confirm(
                    actor(name="two").reserve()[0] if mode == "foreign" else t,
                    before=OTHER if mode == "different frame" else req.images[-1],
                    delivered=tap("B") if mode == "different input" else action,
                    after=NEXT,
                    settled=mode != "unsettled",
                    at=9 if mode == "clock" else 11,
                )
            self.assertFalse(p.life.records)
            with self.assertRaises(Refused):
                p.reserve_update()


class Acquisition(unittest.TestCase):
    def test_provenance_is_not_truth(self):
        # A provenance check has no way to refute this invented theory.
        # It may persist only as a fallible claim without a literal match.
        p = actor()
        claim = "The bridge is probably guarded by invisible wolves."
        packet = step(p, note(claim, "speculation", grade="unknown"), after=OTHER)
        self.assertEqual(packet["results"][0]["proof"]["method"], "visual")
        entry = base.recall(p.life.state)["recollections"][0]
        self.assertEqual(entry["proposition"], claim)
        self.assertTrue(entry["speculative"])
        self.assertEqual(entry["confidence"], "unknown")

    def test_delayed_and_revised_projection(self):
        for arm in "AD":
            p = actor(arm)
            initial = title("The copper arch opens.")
            raw = [
                note(OBS),
                note(CLAIM, "inference", competing="Maybe just the copper one."),
                note("The copper arch opens.", "statement", grade="high"),
            ]
            packet = step(p, *raw, after=initial)
            self.assertEqual([r["id"] for r in packet["results"]], [1, 2, 3])
            self.assertEqual(packet["raw"], {"edits": raw})
            self.assertEqual(packet["results"][1]["proof"]["method"], "visual")
            self.assertEqual(packet["results"][2]["proof"]["method"], "message")
            for i in range(9):
                step(p, after=m.render(f"A winding path {i}"), key="LeftArrow")
            fresh = m.render("A silver gate with a chime")
            p.refresh(fresh, at=p.life.at + 2)
            snap = memory.snapshot(p.life)
            self.assertNotEqual(snap["choice"], snap["settled"])
            self.assertGreater(snap["choice_at"], snap["settled_at"])
            s, req = p.reserve()
            self.assertEqual(req.images, (m.render("A winding path 7"), fresh))
            self.assertEqual(p.life.current.actions, (tap("LeftArrow"),) * 8)
            self.assertEqual(req.images[-1], fresh)
            self.assertEqual([k for k, v in p.turn["choice"]["slots"]], [3, 2, 1])
            prompt = json.loads(contract.wire(req))["input"][0]["content"][0]["text"]
            self.assertIn(CLAIM, prompt)
            self.assertNotIn(p.life.origin.life, prompt)
            self.assertNotIn("ticket", prompt)
            a = p.choose(s, tap("R"))
            p.confirm(
                s,
                before=fresh,
                delivered=a,
                after=m.render("The silver gate stays shut"),
                settled=True,
                at=p.life.at + 4,
            )
            t, upd = p.reserve_update()
            self.assertEqual(
                json.loads(upd.text.splitlines()[-1])["recollections"][1][
                    "proposition"
                ],
                CLAIM,
            )
            p.receive(
                t,
                {
                    "edits": [
                        note(
                            FIX,
                            "inference",
                            slot=2,
                            conflict="exception",
                            grade="unknown",
                            scope="this place",
                        )
                    ]
                },
            )
            interrupted = p.checkpoint()
            p.commit()
            with patch.object(evidence, "_read", side_effect=AssertionError):
                q = Actor.recover(p.life.origin, *interrupted)
                self.assertEqual(q.life.head, p.life.head)
                with self.assertRaises(Refused):
                    q.commit()
                q = Actor.recover(p.life.origin, *q.checkpoint())
            self.assertEqual(q.life.step, 11)
            b = q.life.state.beliefs[2]
            self.assertEqual(
                (b["version"], b["created"], b["origin"]["step"]), (2, 1, 11)
            )
            self.assertEqual(
                b["contrary"]["image"], digest(m.render("The silver gate stays shut"))
            )
            self.assertEqual(b["contradiction"], "exception")
            self.assertEqual(b["uses"], 0)
            step(q, after=OTHER, key="B")
            later = q.reserve()[1]
            self.assertIn(FIX, later.text)
            self.assertNotIn(CLAIM, later.text)

    def test_mixed_independent_atomic_dependent_and_abstention(self):
        p = actor()
        raw = [note(OBS), note("New words", "statement"), note(CLAIM, "inference")]
        tx = step(p, *raw)
        self.assertEqual([x["id"] for x in tx["results"]], [1, None, 2])
        self.assertEqual(
            [x["reason"] for x in tx["results"]], [None, "unconfirmed message", None]
        )
        self.assertEqual(tx["raw"]["edits"], raw)
        self.assertEqual(len(p.life.records), 2)
        prior = deepcopy(p.life.state.beliefs)
        tx = step(p, use(1), note("Invented", "statement"), note("Try another lever"))
        self.assertEqual([x["id"] for x in tx["results"]], [None] * 3)
        self.assertEqual(tx["results"][0]["reason"], "dependent batch")
        self.assertEqual(p.life.state.beliefs, prior)
        self.assertEqual(step(p)["raw"], EMPTY)
        self.assertEqual(p.life.state.next_belief, 3)

    def test_repeated_use_does_not_survive_replacement(self):
        p = actor("D")
        step(p, note("Any key might work", "prediction"))
        step(p, use(1))
        step(p, use(1))
        self.assertEqual(p.life.state.beliefs[1]["uses"], 2)
        step(
            p,
            note(
                "Amber",
                "statement",
                slot=1,
                grade="unknown",
                conflict="failed prediction",
            ),
            after=title("Amber"),
        )
        current = p.life.state.beliefs[1]
        self.assertEqual(
            (current["version"], current["uses"], current["used_at"]), (2, 0, None)
        )
        self.assertEqual(current["confidence"], "unknown")
        self.assertIsNone(current["first_support"])
        self.assertEqual(memory.snapshot(p.life)["matched_older"], [])
        step(p, note("Amber", "statement"), after=title("Amber"))
        self.assertIn(1, memory.snapshot(p.life)["matched_older"])
        q = actor()
        step(q, note("The gate might close", "prediction", grade="unknown"))
        t, req = ask(q)
        self.assertFalse(req.predictions)
        with self.assertRaises(Refused):
            q.receive(
                t,
                {
                    "edits": [
                        note(
                            "Not always",
                            "inference",
                            slot=1,
                            grade="unknown",
                            conflict="failed prediction",
                        )
                    ]
                },
            )

    def test_context_boundaries_capacity_and_aliases(self):
        for arm in "AD":
            p = actor(arm)
            step(p, note("Amber light might show a passage.", "inference"))
            step(p, note("Blue icon", "observation"))
            self.assertFalse(getattr(p.life.state.selection, "cue", ()))
            for n in range(7):
                step(p, note(f"At station {n}"))
            self.assertEqual(
                len(p.life.state.beliefs), min(9, p.life.state.limits.active)
            )
            step(p, note("Silver", "statement"), after=title("Silver"))
            self.assertEqual(
                memory.snapshot(p.life)["reason"],
                "recency policy" if arm == "A" else "no earlier match",
            )
            step(p, note("Amber", "statement"), after=title("Amber"))
            if arm == "D":
                self.assertIn(1, retrieval.positions(p.life.state))
                self.assertEqual(
                    memory.snapshot(p.life)["reason"], "changed membership"
                )
                self.assertNotIn("Amber", base.decision(p.life, drop=1).text)
                self.assertLessEqual(len(canonical(base.recall(p.life.state))), 4096)
            step(p, note("The passage is dim"))
            self.assertEqual(
                memory.snapshot(p.life)["reason"],
                "recency policy" if arm == "A" else "empty cue",
            )

    def test_checkpoint_tamper_and_replay(self):
        p = actor()
        step(p, note("Amber", "statement"), after=title("Amber"))
        p.refresh(OTHER, at=20)
        t, _req = ask(p)
        snapshot = p.checkpoint()
        with patch.object(evidence, "_read", side_effect=AssertionError):
            q = Actor.recover(p.life.origin, *snapshot)
        self.assertEqual(q.turn["ticket"], t)
        with self.assertRaises(Refused):
            q.reserve_update()
        q.receive(t, EMPTY)
        q.commit()
        self.assertEqual(q.life.step, 2)
        archive, views, seal = snapshot
        with self.assertRaises(Refused):
            Actor.recover(actor(name="wrong").life.origin, *snapshot)
        for field in ("raw", "results", "delivery", "ticket"):
            copy = deepcopy(archive)
            copy["life"]["events"][0]["updates"][field] = None
            with self.assertRaises(Refused):
                Actor.recover(p.life.origin, copy, views, seal)
        for change in ("missing", "raster"):
            copy = deepcopy(archive)
            receipt = copy["life"]["events"][0]["updates"]["results"][0]
            if change == "missing":
                receipt["proof"] = None
            else:
                receipt["proof"]["match"]["raster"] = "0" * 64
            # Even an internally inconsistent archive with a matching outer
            # seal must fail before invoking the recognizer.
            with (
                patch.object(evidence, "_read", side_effect=AssertionError),
                self.assertRaises(Refused),
            ):
                Actor.recover(p.life.origin, copy, views, m.sha(copy))
        frames = dict(views)
        frames[digest(OTHER)] = NEXT
        with self.assertRaises(Refused):
            Actor.recover(p.life.origin, archive, frames, seal)
        p.receive(t, {"edits": [note(OBS)]})
        altered = deepcopy(p)
        altered.life.origin = actor(name="foreign").life.origin
        with self.assertRaises(Refused):
            altered.commit()
        p.life.pending[1].beliefs.clear()
        with self.assertRaises(Refused):
            p.commit()


class Literal(unittest.TestCase):
    def test_lost_words_even_when_the_recognizer_drops_them(self):
        image = title("Do not press Enter")
        self.assertIsNotNone(
            evidence.verify(image, "Do not press Enter", interpretation=False)
        )
        with patch.object(evidence, "_read", return_value="press Enter"):
            self.assertIsNone(
                evidence.verify(image, "press Enter", interpretation=False)
            )

    def test_complete_region_only(self):
        for message, fragment in (
            ("Do not press Enter", "press Enter"),
            ("When empty, press Enter", "press Enter"),
            ("Press Enter except at night", "Press Enter"),
            ("Save: Shift+Q / F2 · 25%", "Save: Shift+Q / F2 · 2%"),
            ("Ctrl+F1 to open", "F1 to open"),
            ("Two left, not five", "Two left"),
        ):
            p = actor()
            with patch.object(evidence, "_read", return_value=message):
                packet = step(
                    p,
                    note(message, "statement", grade="high"),
                    note(fragment, "statement", grade="high"),
                    after=title(message),
                )
            self.assertEqual([e["id"] for e in packet["results"]], [1, None])
            with patch.object(evidence, "_read", side_effect=AssertionError):
                self.assertEqual(
                    Actor.recover(p.life.origin, *p.checkpoint()).life.head, p.life.head
                )

    def test_wrap_only_inside_one_message(self):
        msg = "Hold Shift+K near the door if blue."
        whole = fake_log((True, "Hold Shift+K near the door"), (False, "if blue."))
        separate = fake_log((True, "Hold Shift+K near the door"), (True, "if blue."))
        with patch.object(evidence, "_read", return_value=msg):
            entry = evidence.verify(whole, msg, interpretation=False)
            self.assertEqual(len(entry["boxes"]), 2)
            self.assertEqual(entry["normalized"], msg)
            self.assertIsNone(
                evidence.verify(whole, "Hold Shift+K", interpretation=False)
            )
            self.assertIsNone(evidence.verify(separate, msg, interpretation=False))
            self.assertIsNone(
                evidence.verify(
                    whole, "Hold Shift+J near the door if blue.", interpretation=False
                )
            )
        self.assertEqual(
            evidence.normalize("Red   ·  open/close: 2"), "Red · open/close: 2"
        )


if __name__ == "__main__":
    unittest.main()
