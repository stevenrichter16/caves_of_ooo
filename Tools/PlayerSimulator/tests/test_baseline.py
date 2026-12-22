import json
import os
import tempfile
import unittest
from pathlib import Path

import review_baseline
from player_sim.storage import Refused


class Baseline(unittest.TestCase):
    def test_tree_includes_content_and_link_target_without_following_links(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            data = root / "data"
            data.write_bytes(b"1")
            alias = root / "link"
            alias.symlink_to(root)
            before = review_baseline.inventory(root)
            self.assertEqual((before["entries"], before["files"], before["bytes"]), (2, 1, 1))
            self.assertEqual(review_baseline.inventory(root), before)
            stamp = data.stat().st_mtime_ns
            data.write_bytes(b"2")
            os.utime(data, ns=(stamp, stamp))
            self.assertNotEqual(review_baseline.inventory(root), before)

    def test_missing_or_unassigned_reservation_is_not_silently_dropped(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d).resolve()
            c = root / "functional-v1"
            c.mkdir()
            reservation = json.dumps(dict(run="example", event="call")) + "\n"
            (c / "budget.jsonl").write_text(reservation)
            with self.assertRaisesRegex(Refused, "reservations"):
                review_baseline.audit(root)
            (c / "preflight.jsonl").write_text(reservation)
            self.assertEqual(review_baseline.audit(root)["reservations"], 1)
            (c / "budget.jsonl").write_text("")
            with self.assertRaisesRegex(Refused, "reservations"):
                review_baseline.audit(root)
