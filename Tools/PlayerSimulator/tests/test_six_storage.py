import os
from unittest.mock import patch

from player_sim.storage import Refused, atomic, file_hash
from sixway import retire
from sixway.space import MARGIN, BUILD, FLOOR, GIB, admit, Capacity
from test_six_budget import Stores


class Crash(BaseException):
    pass


def halt(where):
    def simulate(stage):
        if stage == where:
            raise Crash()

    return simulate


class Storage(Stores):
    def setup_unit(self, s, bind=True, key="isolation"):
        n = 2 if key == "isolation" else 1
        root, tokens = retire.enroll_build(s, key, n)
        for rel in retire.allowed(tokens):
            p = root / rel
            if rel == "scratch":
                continue
            if rel.endswith((".tar", ".dylib")):
                p.write_bytes(b"artifact")
            elif rel.endswith("DoNotShip"):
                continue
            else:
                p.mkdir(parents=True)
                if rel == "source":
                    for folder in ("Assets", "Packages", "ProjectSettings"):
                        (p / folder).mkdir()
                elif rel == "clone":
                    (p / "Library").mkdir()
                    (p / "Library/cache").write_bytes(b"temp")
                else:
                    (p / "app").write_bytes(b"binary")
        atomic(root / "result", b"closed")
        self.root = root
        self.apps = [root / p for p in retire.allowed(tokens) if p.endswith(".app")]
        self.receipt = file_hash(root / "result")
        self.launches = 5
        if bind:
            retire.bind(s, key)
        return root

    def verify(self, intact):
        if self.launches != 5 or self.receipt != file_hash(self.root / "result"):
            raise Refused("incomplete verification")
        if intact:
            for p in self.apps:
                self.assertEqual((p / "app").read_bytes(), b"binary")
        return self.receipt

    def test_proof_all_five_and_closed_lease(self):
        with self.lock(True) as s:
            self.setup_unit(s)
            for k in range(5):
                self.launches = k
                with self.assertRaises(Refused):
                    retire.retire(s, "isolation", self.verify)
                self.assertTrue(all(p.is_dir() for p in self.apps))
            self.launches = 5
            for name in ["active.json", "worker.json"]:
                (s.home / name).touch()
                with self.assertRaises(Refused):
                    retire.retire(s, "isolation", self.verify)
                (s.home / name).unlink()
            self.assertEqual(retire.audit(s, "isolation", self.verify), "retained")
            retire.retire(s, "isolation", self.verify)
            self.assertEqual(retire.audit(s, "isolation", self.verify), "verified before removal")
            self.assertTrue((self.root / "result").is_file())
            self.assertFalse(any(p.exists() for p in self.apps))
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)
            self.setup_unit(s, key="second")
            with self.assertRaises(Refused):
                retire.enroll_build(s, "third", 1)
            (self.root / "result").write_bytes(b"tampered")
            with self.assertRaises(Refused):
                retire.retire(s, "second", self.verify)

    def test_restore_unexpected_member(self):
        with self.lock(True) as s:
            root = self.setup_unit(s)
            other = root / "clone/Library/foreign"
            other.write_text("other")
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)
            self.assertEqual(other.read_text(), "other")
            self.assertTrue(all(p.is_dir() for p in self.apps))

    def test_foreign_link_and_unrelated_save_survive(self):
        with self.lock(True) as s:
            root = self.setup_unit(s, False)
            neighbor = self.roots[0] / "keep"
            neighbor.write_bytes(b"saved")
            for create in (lambda p: p.symlink_to(neighbor), lambda p: os.link(neighbor, p)):
                f = root / "clone/Library/untrusted"
                create(f)
                with self.assertRaises(Refused):
                    retire.bind(s, "isolation")
                self.assertEqual(neighbor.read_bytes(), b"saved")
                f.unlink()
            retire.bind(s, "isolation")
            (root / "clone").rename(root / "old")
            (root / "clone").mkdir()
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)
            self.assertTrue((root / "old/Library/cache").exists())

    def test_restore_after_replay_failure(self):
        with self.lock(True) as s:
            self.setup_unit(s)
            with self.assertRaises(Refused):
                retire.retire(
                    s, "isolation", lambda intact: self.verify(intact) if intact else "bad"
                )
            self.assertTrue(all(p.exists() for p in self.apps))
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)

    def _restart(self, at):
        with self.lock(True) as s:
            self.setup_unit(s)
            with self.assertRaises(Crash):
                retire.retire(s, "isolation", self.verify, interrupt=halt(at))
        with self.lock() as s:
            retire.retire(s, "isolation", self.verify)
            self.assertEqual(retire.audit(s, "isolation", self.verify), "verified before removal")
            (self.root / "project.tar").write_bytes(b"new")
        with self.lock() as s:
            with self.assertRaises(Refused):
                retire.audit(s, "isolation", self.verify)
            self.assertEqual((self.root / "project.tar").read_bytes(), b"new")

    def test_resume_before(self):
        self._restart("before")

    def test_resume_after(self):
        self._restart("after")

    def test_conflict_after_move(self):
        with self.lock(True) as s:
            root = self.setup_unit(s)
            with self.assertRaises(Crash):
                retire.retire(s, "isolation", self.verify, interrupt=halt("after"))
            item = retire.manifest(s, "isolation")[1]["items"][0]
            (root / item["path"]).write_text("new file")
        with self.lock() as s:
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)
            self.assertEqual((root / item["path"]).read_text(), "new file")
            self.assertTrue((s.home / "quarantine" / item["item"]).exists())

    def test_parent_or_manifest_changed(self):
        with self.lock(True) as s:
            root = self.setup_unit(s)
            (root / "retire.json").write_text('{"items":[]}')
            with self.assertRaises(Refused):
                retire.retire(s, "isolation", self.verify)
            self.assertTrue(all(p.exists() for p in self.apps))

    def test_no_oversubscription_and_real_free(self):
        from sixway.reconcile import capacity_windows

        admit({"a": 58 * GIB}, 0, 2 * BUILD + GIB)
        for free, current in ((58 * GIB - 1, 0), (60 * GIB, 7 * GIB + 1)):
            with self.assertRaises(Refused):
                admit({"a": free}, current, 2 * BUILD + GIB)
        with self.assertRaises(Refused):
            admit({"a": 100 * GIB, "b": FLOOR + MARGIN}, 0, 1)
        with self.lock(True) as s:
            left = [100 * GIB]
            c = Capacity(s, volumes=self.roots, read_free=lambda p: left[0])
            self.assertEqual(len(c.volumes), 1)
            with patch("builtins.print"):
                c.phase("isolation", builds=2, evidence=GIB)
            left[0] = 56 * GIB
            with self.assertRaises(Refused):
                c.check("monitor", monitor=True)
            left[0] = 65 * GIB
            self.setup_unit(s)
            c.check("before")
            retire.retire(s, "isolation", self.verify)
            c.check("after")
            self.assertEqual(list(c.sample()[1].values()), [65 * GIB])
            self.assertEqual(list(c.minimum.values()), [56 * GIB])
            (window,) = capacity_windows(c.log.items)
            self.assertEqual(list(window["min_free"].values()), [56 * GIB])
            self.assertEqual(list(window["change"].values()), [-35 * GIB])

    def test_separate_capacity_intervals(self):
        from sixway.reconcile import capacity_windows

        def event(name, a, b, used):
            return dict(
                kind=name, data=dict(free=dict(a=a, b=b), used=used, by_category=dict(records=used))
            )

        history = [
            event("start", 100, 480, 1),
            event("build-poll", 47, 490, 92),
            event("after-retirement", 91, 495, 3),
            event("upload", 87, 493, 7),
            event("pair-closed", 89, 497, 6),
        ]
        one, two = capacity_windows(history)
        self.assertEqual((one["first"], one["last"], one["peak"]), (0, 2, 92))
        self.assertEqual(one["min_free"], dict(a=47, b=480))
        self.assertEqual(two["change"], dict(a=-2, b=2))
        self.assertEqual(two["peak"], 7)
        self.assertEqual(two["total"], 6)
        self.assertEqual(capacity_windows([]), [])
        history[-1]["data"]["used"] = 5
        with self.assertRaises(Refused):
            capacity_windows(history)
