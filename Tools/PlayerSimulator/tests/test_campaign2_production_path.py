"""Production controller against a synthetic filesystem bridge. No real application."""

import contextlib
import io
import unittest
from unittest.mock import patch

from campaign2 import budget, contract, engine, operations, play, scripts, store
from campaign2 import fixtures as f
from campaign2 import synthetic as sim
from player_sim.checkpoints import identity
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, digest, new_dir, read, tree_hash


class Controller(unittest.TestCase):
    def test_end_to_end_run_seal_and_manifest(self):
        with f.folders() as root, f.study(root) as st, contextlib.redirect_stdout(io.StringIO()):
            b = budget.Book(st, vault=f.Vault())
            f.start(b)
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 << 30)
            runner = sim.runner(b, cap)
            runner.decide(b.next, contract.pilot())
            unit = "life-w1"
            job = operations.UNITS[unit][0]
            first, second, third = play.slots(job)[:3]
            while b.next != first:
                b.skip(b.next, "unavailable")
            runner.connection.account.choices.update(
                {
                    first.id: tap("A"),
                    second.id: dict(kind="pause", keys=[]),
                    third.id: dict(kind="stop", keys=[]),
                }
            )
            folder = new_dir(st.home / "synthetic")
            app = dict(bundle="synthetic")
            saved = dict(state=identity(sim.frame(2).receipt), sha256=digest(b"snapshot"))

            @contextlib.contextmanager
            def game(capacity, descriptor, path, *, until):
                with sim.game(folder, path.name, product=app) as bridge:
                    yield bridge, None

            def qualify(store, job, setup):
                self.assertTrue(setup["available"])
                return scripts.qualify(setup, setup, setup)

            with (
                patch.object(engine, "fork", return_value=contextlib.nullcontext()),
                patch.object(engine.launcher, "game", game),
                patch.object(engine, "parent", return_value=saved),
                patch.object(engine, "compare", qualify),
                patch.object(
                    engine.build,
                    "domain_paths",
                    return_value=(folder / "domain", folder / "preferences"),
                ),
            ):
                seal = engine.run_one(runner, unit, folder, [app], job, app)
                launch = engine.verify_run(st, unit, folder, job, app, seal, b)
                self.assertEqual(launch["build"], app)
                run = folder / job.name
                self.assertEqual(tree_hash(run), seal["run"])
                result = read(run / "record.json")
                self.assertEqual(result["played"]["end"], "voluntary-stop")
                self.assertEqual(read(run / "manifest.json")["calls"], 3)
                for p in (
                    "record.json",
                    "calls.jsonl",
                    "manifest.json",
                    "handoff.json",
                    "player/events.jsonl",
                ):
                    path = run / p
                    original = path.read_bytes()
                    atomic(path, b"changed", replace=True)
                    with self.assertRaises(Refused):
                        engine.verify_run(st, unit, folder, job, app, seal, b)
                    atomic(path, original, replace=True)

    def test_only_one_foreign_free_copy(self):
        with f.folders() as root:
            original = new_dir(root / "original")
            label = "a" * 32
            slot = new_dir(original / label)
            atomic(slot / "Quick.json", {"fixture": True})
            domain = new_dir(root / "domain")
            new_dir(domain / "Saves")
            saved = dict(path=str(original), sha256=tree_hash(original), state=dict(game=label))
            engine.transplant(original, domain, saved)
            self.assertEqual(tree_hash(domain / "Saves"), tree_hash(original))
            with self.assertRaises(Refused):
                engine.transplant(original, domain, saved)
            atomic(domain / "Saves" / label / "fixture", b"new")
            self.assertEqual(tree_hash(original), saved["sha256"])
            self.assertNotEqual(tree_hash(domain / "Saves"), tree_hash(original))

    def test_ineligible_witness_prevents_live_contrast(self):
        for case in ("w1", "w2"):
            a, b = (
                sim.simulate(next(j for j in operations.UNITS["test-" + k] if j.scenario == case))
                for k in "ab"
            )
            actual = sim.simulate(operations.UNITS["life-" + case][0])
            self.assertTrue(scripts.qualify(actual, a, b)["matched"])
            a["available"] = False
            self.assertFalse(scripts.qualify(actual, a, b)["matched"])
