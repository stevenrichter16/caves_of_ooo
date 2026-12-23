import unittest

from campaign2 import history as h
from player_sim.storage import Refused


class Review(unittest.TestCase):
    def test_pinned_shortcuts_reveal_window_and_withdrawal(self):
        rows = h.OPTIONS["opening"]
        self.assertEqual(h.ALPHABET[9], "L")
        for k in ("Enter", "Space", "C"):
            self.assertEqual(h.binding(k, rows, 0, True)[0], "finish")
            self.assertEqual(h.binding(k, rows, 0, False)[0], "select")
        self.assertEqual(h.binding("C", rows, 0, False), ("select", "problem"))
        self.assertEqual(h.binding("J", rows, 0, True), ("highlight", "farewell"))
        self.assertIsNone(h.binding("K", rows, 0, False))
        self.assertIsNone(h.binding("A", rows, 1, False, first=1, visible=2))
        self.assertEqual(h.binding("A", rows, 1, True, first=1, visible=2), ("finish", "well"))
        self.assertIsNone(h.binding("X", rows, 0, True))
        self.assertIsNone(h.binding("Space", rows, 0, False, open_panel=False))
        self.assertEqual(
            h.binding("Escape", rows, 1, False, reviewing=True), ("withdraw", "review")
        )
        self.assertIsNone(h.binding("Escape", rows, 1, False, esc=False))
        self.assertEqual(h.binding("F1", rows, 2, True, offer=True), ("inspect", "problem"))

    def test_classification_missing_and_stale_target(self):
        act = ("select", "chat")
        self.assertEqual(h.classify(act, act), "stable")
        self.assertEqual(h.classify(act, None, sample=False), "uncertain")
        self.assertEqual(h.classify(act, None), "unavailable")
        self.assertEqual(h.classify(act, ("select", "pour")), "changed target")
        self.assertEqual(h.classify(act, ("finish", "chat")), "changed action")
        self.assertEqual(h.classify(act, ("attack", "other")), "both changed")

    def test_sequences(self):
        seq = h.sequences()
        self.assertEqual(len(set(tuple(v[:9]) for v in seq.values())), 1)
        self.assertEqual(len(set(tuple(v[:10]) for v in seq.values())), 3)
        with self.assertRaises(Refused):
            h.expand("1-3 Enter · 3 X")
        self.assertEqual(h.expand("1-2 C · 3 DownArrow"), ["C", "C", "DownArrow"])
