"""Cache state, identity, invalid samples and the paired FrameStudy gate."""
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from timings import SECTIONS, read_table, study, verify


class EntryTests(unittest.TestCase):
    a = "twins\t18.2.0\t41\t12\t4310\tR"
    b = "under\t18.2.0\t50\t5\t3010\tD"
    header = "route\tzone\tcache\n"
    first = "twins\tOverworld.18.2.0\tmiss\n"
    later = "under\tOverworld.18.2.0\thit\n"

    def setUp(self):
        temp = TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = root = Path(temp.name)
        self.file = root/"timing.tsv"
        self.file.write_text(self.a+"\n"+self.b+"\n")
        self.table = read_table(self.file)
        self.entries = root/"entries.tsv"
        self.entries.write_text(self.header+self.first+self.later)
        (root/"done").write_text("ok")
        (root/"system.txt").write_text("mode=Flat16x24 compare=False\ncacheTrace=1\nentryClock=isolated\n")
        marks = []
        for route, (address, x, y, tick, key) in self.table.items():
            marks.append(f"{route}\tOverworld.{address}\t{x}\t{y}\t0\t{tick}\tsun\tFalse\t14.3438\t0\t0\t1920x1080\n")
            header = "frameMs,tick,x,y,level,"+",".join(SECTIONS)+"\n"
            tail = ",0"*len(SECTIONS)+"\n"
            row = f"5,{tick},{x},{y},0"+tail
            moved = f"9,{tick+10},{x+(key=='R')},{y+(key=='D')},0"+tail
            for phase, frames in (("entry",row+row), ("idle",row), ("walk",row+moved)):
                (root/f"{route}-{phase}.csv").write_text(header+frames)
        (root/"marks.tsv").write_text("".join(marks))

    def load(self):
        return study(self.root, self.table, False)

    def test_repeated_address_is_never_a_second_cold_entry(self):
        _, frames, moves = self.load()
        self.assertEqual([5], frames["twins","cold"])
        self.assertNotIn(("under","cold"), frames)
        self.assertEqual([5], frames["under","revisit"])
        self.assertEqual([5], frames["under","revisit-next"])
        self.assertEqual([5], frames["twins","cold-next"])
        self.assertEqual(2, len(moves))

    def test_cached_first_visit_and_reloaded_revisit(self):
        base = self.load()[0]
        self.entries.write_text(self.header+self.first.replace("miss","hit")+self.later.replace("hit","miss"))
        identity, frames, _ = self.load()
        self.assertEqual([5], frames["twins","cached"])
        self.assertEqual([5], frames["under","reloaded"])
        self.assertFalse(any(kind=="cold" for _,kind in frames))
        with self.assertRaises(SystemExit):
            verify(self.root, identity, base)

    def test_exports_cannot_be_pooled_with_isolated_entries(self):
        base, data, _ = self.load()
        (self.root/"system.txt").write_text("mode=Flat16x24 compare=False\ncacheTrace=1\n")
        old, frames, _ = self.load()
        self.assertEqual(data["twins","move"], frames["twins","move"])
        self.assertEqual([5], frames["twins","unisolated-cold"])
        self.assertEqual([5], frames["under","unisolated-revisit"])
        self.assertNotIn(("twins","cold"), frames)
        with self.assertRaises(SystemExit):
            verify(self.root, old, base)

    def test_legacy_file_makes_no_cold_claim(self):
        base = self.load()[0]
        self.entries.unlink()
        (self.root/"system.txt").write_text("mode=Flat16x24 compare=False")
        identity, frames, _ = self.load()
        self.assertEqual([5], frames["twins","unverified"])
        self.assertEqual([5], frames["under","unverified-revisit"])
        self.assertFalse(any(kind=="cold" for _,kind in frames))
        with self.assertRaises(SystemExit):
            verify(self.root, identity, base)

    def test_incomplete_reordered_duplicate_invalid_or_wrong_zone(self):
        for contents in ("", self.first+self.later, self.header+self.first, self.header+self.later+self.first,
                         self.header+2*self.first, self.header+self.first+2*self.later,
                         self.header+self.first+self.later.replace("18.2","17.2"),
                         self.header+self.first+self.later.replace("hit","?")):
            with self.subTest(text=contents), self.assertRaises(SystemExit):
                self.entries.write_text(contents)
                self.load()

    def test_wrong_first_or_second_frame(self):
        file = self.root/"under-entry.csv"
        original = file.read_text()
        for i in (1,2):
            rows = original.splitlines()
            rows[i] = rows[i].replace("3010","3011")
            file.write_text("\n".join(rows))
            with self.subTest(i=i), self.assertRaises(SystemExit):
                self.load()

    def test_reject_invalid_times(self):
        file = self.root/"under-walk.csv"
        original = file.read_text()
        for value in ("nan","inf","0","-1"):
            file.write_text(original.replace("9,3020",value+",3020"))
            with self.subTest(value=value), self.assertRaises(SystemExit):
                self.load()

    def test_exclusion_survives_another_name(self):
        (self.root/"EXCLUDED.txt").write_text("concurrent player")
        with self.assertRaisesRegex(SystemExit,"concurrent player"):
            self.load()

    def test_table_matches_csharp_rules(self):
        self.file.write_text("# test\nname\tzone\n\n"+self.a+"\n"+self.b+"\n")
        self.assertEqual(self.table, read_table(self.file))
        self.file.write_text(self.a+"\n"+self.a+"\n")
        with self.assertRaises(SystemExit):
            read_table(self.file)

    def test_required_cache_evidence_cannot_fall_back_to_legacy(self):
        self.entries.unlink()
        (self.root/"system.txt").write_text("mode=Flat16x24 compare=False\ncacheTrace=1\n")
        with self.assertRaisesRegex(SystemExit, "Missing cache trace"):
            self.load()

    def test_withdrawn_fingerprint_and_copied_trial(self):
        from hashlib import sha256
        from unittest.mock import patch
        samples = set()
        study(self.root, self.table, False, samples=samples)
        with self.assertRaisesRegex(SystemExit, "Duplicate trial"):
            study(self.root, self.table, False, samples=samples)
        registry = self.root/"excluded.tsv"
        first = self.root/"twins-entry.csv"
        digest = sha256(first.read_bytes()).hexdigest()
        registry.write_text(f"{digest}\tcontention\n")
        with patch("timings.EXCLUDED", registry), self.assertRaisesRegex(SystemExit, "contention"):
            self.load()

    def test_idle_movement_and_wrong_walk_level(self):
        for phase in ('idle','walk'):
            path = self.root/f"twins-{phase}.csv"
            rows = path.read_text().splitlines()
            original = rows[1]
            rows[1] = rows[1].replace("41,12,0", "41,12,1")
            path.write_text("\n".join(rows))
            with self.subTest(phase=phase), self.assertRaises(SystemExit):
                self.load()
            rows[1] = original
            path.write_text("\n".join(rows))
