import copy
import unittest

from campaign2 import capture, engine, fixtures, operations, scripts, synthetic
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, new_dir, read, rows, tree_hash


class CampaignGame(unittest.TestCase):
    def test_capture_confirmation_replay_and_tamper(self):
        job = operations.UNITS["life-w1"][0]
        with fixtures.folders() as root:
            with synthetic.game(root, job.name) as c:
                t = capture.Trace(job, c)
                setup = capture.scripted(job, t)
                self.assertTrue(setup["available"])
                self.assertTrue(t.frozen)
                with self.assertRaises(Refused):
                    t.take(tap("Enter"), "observe")
                t.take(tap("B"))
                t.take(tap("B"))
                t.take(dict(kind="pause", keys=[]))

            def check():
                play = capture.Playback(c.run)
                trace = play.trace(job)
                self.assertEqual(capture.scripted(job, trace), setup)
                trace.take(tap("B"))
                trace.take(tap("B"))
                trace.take(dict(kind="pause", keys=[]))
                trace.finish()

            check()
            for f, change in (
                ("input.5", dict(pressed=False)),
                ("evidence.5", dict(readOnly=False)),
                ("setup.4", dict(matched=False)),
                ("done.5", dict(keys=["A"])),
                ("input.6", dict(up=1)),
            ):
                p = c.directory / f
                source = read(p)
                atomic(p, dict(source, **change), replace=True)
                with self.assertRaises(Refused):
                    check()
                atomic(p, source, replace=True)
            path = c.run / "decisions.jsonl"
            before = path.read_bytes()
            entries = rows(path)
            entries[1], entries[2] = entries[2], entries[1]
            atomic(path, b"".join(canonical(e) + b"\n" for e in entries), replace=True)
            with self.assertRaises(Refused):
                check()
            atomic(path, before, replace=True)
            for p in (c.directory / "5.png", c.directory / "before.6.png"):
                before = p.read_bytes()
                atomic(p, b"tamper", replace=True)
                with self.assertRaises(Refused):
                    check()
                atomic(p, before, replace=True)
            atomic(c.directory / "setup.6", {})
            with self.assertRaises(Refused):
                check()

    def test_snapshot_no_overwrite_or_alias(self):
        with fixtures.folders() as root:
            source = new_dir(root / "copy")
            slot = new_dir(source / ("a" * 32))
            atomic(slot / "Quick.sav.gz", b"synthetic")
            saved = dict(path=str(source), state=dict(game=slot.name), sha256=tree_hash(source))
            for i in range(2):
                owned = new_dir(root / f"owned{i}")
                new_dir(owned / "Saves")
                engine.transplant(source, owned, saved)
                self.assertEqual(tree_hash(owned / "Saves"), saved["sha256"])
                with self.assertRaises(Refused):
                    engine.transplant(source, owned, saved)
                atomic(owned / "Saves" / slot.name / "Quick.sav.gz", b"changed", replace=True)
                self.assertEqual(tree_hash(source), saved["sha256"])
            (slot / "fake").symlink_to(owned)
            with self.assertRaises(Refused):
                engine.transplant(source, owned, saved)

    def test_all_setup_and_disjoint_siblings(self):
        starts = {j.name: synthetic.simulate(j) for jobs in operations.UNITS.values() for j in jobs}
        self.assertEqual(len(starts), 59)
        for jobs in operations.UNITS.values():
            for job in jobs:
                data = starts[job.name]
                self.assertTrue(data["available"], job.name)
                ops = data["controls"]
                self.assertLessEqual(sum(bool(x["action"]) for x in ops), job.keys)
                self.assertLessEqual(sum(not x["action"] for x in ops), job.observations)
                self.assertEqual(
                    [x["batch"] for x in ops if x["operation"] == "start"],
                    [ops[-1]["batch"]] if job.playing else [],
                )
                if not job.playing:
                    continue
                a, b = [starts["test-" + k + "-" + job.scenario] for k in "ab"]
                self.assertTrue(scripts.qualify(data, a, b)["matched"])
                for attr in (
                    "raw",
                    "view",
                    "map",
                    "rng",
                    "schedule",
                    "nearby",
                    "state",
                    "cursor",
                    "items",
                    "target",
                    "dialogue",
                    "pools",
                ):
                    bad = copy.deepcopy(b)
                    bad["proof"]["exposure"][attr] = "different"
                    self.assertFalse(scripts.qualify(data, a, bad)["matched"])
                    self.assertFalse(scripts.qualify(data, bad, bad)["matched"])
                alt = copy.deepcopy(b)
                alt["proof"]["suffix"][0]["rng"] = "different"
                self.assertFalse(scripts.qualify(data, a, alt)["matched"])
                self.assertFalse(scripts.qualify(dict(data, available=False), a, b)["matched"])

    def test_separate_intent_and_observation(self):
        regs = [scripts.registration(j) for j in operations.TIMING]
        self.assertEqual(len(regs), 9)
        self.assertNotEqual(regs[0]["intent"], regs[2]["intent"])
        self.assertEqual(regs[0]["intent"], regs[1]["intent"])
        live = operations.UNITS["life-w2"][0]
        self.assertIsNone(scripts.registration(live)["intent"])
        f = synthetic.frame(1, ui="DialogueOpen")
        a = scripts.signature(f)
        f.evidence["dialogue"]["at"] += 1
        self.assertEqual(a, scripts.signature(f))
        f.evidence["dialogue"]["revealing"] = False
        self.assertNotEqual(a, scripts.signature(f))
