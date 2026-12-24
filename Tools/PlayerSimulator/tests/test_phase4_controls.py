import shutil
import unittest
from unittest.mock import patch

from campaign2.cognition import memory as m
from phase4 import contract
from phase4 import controls as c
from phase4 import fixtures as f
from phase4.memory import Uncorroborated, attest
from phase4.play import Player
from player_sim.controls import tap
from player_sim.storage import Refused, digest


class Controls(unittest.TestCase):
    def test_native_evidence_and_distinct_context(self):
        result = c.report()
        self.assertEqual((result["images"], result["anchors"], len(result["cases"])), (78, 23, 9))
        self.assertEqual(
            result["rgb"], "b0336291c8e46cff5dd435d50460e661f3b2bcb435a3a543f4f453e5b6194884"
        )
        self.assertTrue(all(v["independent"] is None for v in result["cases"].values()))
        self.assertEqual([p["distinct_full_views"] for p in result["panels"]], [3, 3, 2, 2, 2])
        first, second = result["mode_pairs"]
        self.assertEqual(first["action"], second["action"])
        self.assertNotEqual(first["effect"], second["effect"])
        with self.assertRaises(Refused):
            c.frame("../results")

    def test_stored_ocr_receipt_binds_words_and_pixels(self):
        p = c.lesson()
        row = p.life.records[0]["updates"]
        self.assertEqual(row["proofs"][0]["method"], "recorded")
        first = row["reply"]["edits"][0]
        pair = (c.frame("guide-01"), c.frame("guide-02"))
        for screens, edit in [(pair[::-1], first), (pair, {**first, "quote": "Different text"})]:
            with self.assertRaises(Uncorroborated):
                attest(screens, edit, native="recorded")
        req = contract.decision(p.life)
        for private in (
            "chest-C",
            "OpenContainer",
            "controls-v2",
            "64736",
            "lesson",
            row["proofs"][0]["line"],
            p.life.origin.life,
        ):
            self.assertNotIn(private, req.text)
        self.assertEqual(req.images, pair)

    @unittest.skipUnless(shutil.which("tesseract"), "local Tesseract optional")
    def test_local_native_ocr_agrees_with_committed_tape_and_replay_needs_no_engine(self):
        fresh = c.lesson(native=True)
        self.assertEqual(contract.decision(fresh.life), contract.decision(c.lesson().life))
        with patch("phase4.memory._ocr", side_effect=AssertionError("reran OCR")):
            restored = Player.recover(fresh.life.origin, *fresh.checkpoint())
        self.assertEqual(restored.life.archive(), fresh.life.archive())

    def test_delay_counts_taps_and_latest_exposure_both_views(self):
        p, rating = c.delayed()
        self.assertEqual((rating["eligible"], rating["taps"]), (True, 10))
        self.assertNotIn(c.frame("guide-02"), contract.decision(p.life).images)
        self.assertNotIn(tap("L"), p.life.ready().actions)
        current = m.render("Now")
        clue = m.render("A clue")
        q = f.start("repeated", clue)
        review = {digest(clue): "explicit", digest(current): "absent"}
        for _ in range(8):
            f.step(q, tap("K"), current)
        f.step(q, {"kind": "pause", "keys": []}, current)
        self.assertEqual(c.exposure(q.life, review)["reason"], "short delay")
        f.step(q, tap("K"), current)
        self.assertTrue(c.exposure(q.life, review)["eligible"])
        self.assertEqual(
            c.exposure(q.life, review, related=(tap("K"),))["reason"], "recent input cue"
        )
        prompt = m.render("Equivalent help")
        f.step(q, tap("K"), prompt)
        with self.assertRaises(Refused):
            c.exposure(q.life, review)
        review[digest(prompt)] = "unknown"
        self.assertFalse(c.exposure(q.life, review)["eligible"])
        review[digest(prompt)] = "equivalent"
        for i in range(3):
            self.assertEqual(
                c.exposure(q.life, review)["reason"],
                "instruction in current pair" if i < 2 else "short delay",
            )
            f.step(q, tap("K"), current)

    def test_no_credit_for_an_input_or_scripted_outcome(self):
        for name, (_, sequence, _) in c.CASES.items():
            kwargs = {"opportunity": True, "autonomous": False, "delay": {"eligible": True}}
            rows = [{"verified": True, "effect": effect} for effect in sequence]
            self.assertEqual(c.assess(name, rows, **kwargs), "scripted coverage only")
            kwargs["autonomous"] = True
            self.assertEqual(c.assess(name, rows[:-1], **kwargs), "partial or not observed")
            self.assertEqual(c.assess(name, rows, **kwargs), "observed sequence")
            if name in ("mode", "alternative"):
                self.assertEqual(c.assess(name, rows[::-1], **kwargs), "observed sequence")
            rows[-1]["verified"] = False
            self.assertEqual(c.assess(name, rows, **kwargs), "unverified consequence")
            kwargs["opportunity"] = False
            self.assertEqual(c.assess(name, rows, **kwargs), "no verified opportunity")
        self.assertEqual(
            c.assess("delay", [], opportunity=True, autonomous=True), "retention unresolved"
        )
