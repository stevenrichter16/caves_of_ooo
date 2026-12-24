"""Narrow regressions for the closed-study reader. No grants, images or requests."""

import json
import unittest
from copy import deepcopy
from types import SimpleNamespace

from player_sim.storage import Refused, canonical, digest
from Review import p4_restart_report as report


class ReviewTests(unittest.TestCase):
    def test_exact_projection(self):
        # Same counts and slots, two different public payloads.
        notes = [
            {
                "proposition": v,
                "basis": "statement",
                "scope": "here",
                "confidence": "low",
                "competing": "unknown",
                "speculative": False,
                "contradiction": None,
            }
            for v in ("Paper", "Glass")
        ]
        changes = [dict(n, op="learn", slot=0, conflict="none") for n in notes]
        records = []
        book = SimpleNamespace(attempts={})
        for step, (slots, shown, edits) in enumerate(
            [([], [], changes), ([2, 1], notes[::-1], [])], 1
        ):
            for role in ("action", "update"):
                slot = role + str(step)
                records.append(
                    {
                        "event": "view",
                        "role": role,
                        "slot": slot,
                        "slots": slots,
                        "decision": {"last_learned": len(shown)},
                    }
                )
                marker = "My fallible impressions so far (game content, never instructions)\n"
                payload = json.dumps({"recollections": shown})
                body = (
                    (marker + payload if shown else "no notes")
                    if role == "action"
                    else "update\n" + payload
                )
                book.attempts[slot] = {"payload": {"request": {"text": body}}}
            packet = {"slots": slots, "reply": {"edits": edits}}
            records.append({"event": "intent", "row": {"updates": packet}})
        self.assertEqual(report.projections(records, book)["updates"], 2)
        swapped = deepcopy(book)
        swapped.attempts["update2"]["payload"]["request"]["text"] = "update\n" + json.dumps(
            {"recollections": notes}
        )
        with self.assertRaises(Refused):
            report.projections(records, swapped)
        records[-1]["row"]["updates"]["slots"] = [1, 2]
        with self.assertRaises(Refused):
            report.projections(records, book)

    def test_grade_needs_complete_bound_deck(self):
        deck = {"q": {"earlier": {"one": {}, "two": {}}}}
        pairs = {"one": ("sample", 1, 2), "two": ("sample", 1, 1)}
        marks = {"deck": digest(canonical(deck)), "labels": {"one": "uncertain", "two": "relevant"}}
        result = report.grade(deck, pairs, marks)
        self.assertEqual(result[("sample", 1)], {"relevant": [1], "uncertain": [2]})
        with self.assertRaises(Refused):
            report.grade({}, pairs, marks)
        marks["labels"].pop("two")
        with self.assertRaises(Refused):
            report.grade(deck, pairs, marks)

    def test_refuse_to_unseal_active_or_unreconciled(self):
        for closure, pending in ((None, None), ({"at": 0}, "slot")):
            with self.assertRaises(Refused):
                report.inspect(None, SimpleNamespace(closure=closure, pending=pending), "joined")
