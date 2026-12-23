import unittest
from unittest.mock import patch

from campaign2 import fixtures as f
from campaign2 import instrument, locks, plan, store
from campaign2 import operations as ops
from campaign2.runtime import launcher, retire
from player_sim.storage import Refused, canonical, digest
from sixway import space


class Registration(unittest.TestCase):
    def test_slots_link_one_to_one(self):
        table = ops.freeze()
        self.assertEqual(
            ops.signature(), "dc21d166eea40fa6f985f00e607bec5781a77a53278acd3b8540e449d5006d2f"
        )
        self.assertEqual(table["budgets"], plan.summary()["operations"])
        self.assertEqual(sum(plan.summary()["launches"].values()), 64)
        jobs = [j for group in ops.UNITS.values() for j in group if j.playing]
        self.assertEqual(
            [(j.name, j.calls) for j in jobs],
            [
                (key, sum(1 for s in plan.SLOTS if (s.origin if s.block == 4 else s.cell) == key))
                for key in dict.fromkeys(
                    s.origin if s.block == 4 else s.cell for s in plan.SLOTS if s.block >= 3
                )
            ],
        )
        self.assertEqual([j.name for j in jobs[-4:]], list(plan.WORLDS))
        with patch.dict(ops.UNITS, dup=ops.TIMING):
            with self.assertRaises(Refused):
                ops.freeze()

    def test_one_active_export(self):
        with f.folders() as root, f.study(root) as st:
            for key, n in [("unknown", 2), ("parents", 2), ("isolation", 1)]:
                with self.assertRaises(Refused):
                    retire.enroll_build(st, key, n)
            folder, tokens = retire.enroll_build(st, "isolation", 2)
            self.assertEqual(folder.parent, st.home)
            self.assertEqual(len(set(tokens)), 2)
            for key in ("isolation", "parents"):
                with self.assertRaises(Refused):
                    retire.enroll_build(st, key, 2)

    def test_forecast_for_largest_batch(self):
        with f.folders() as root, f.study(root) as st:
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * space.GIB)
            with self.assertRaises(Refused):
                cap.phase("controls", builds=5, evidence=space.MIB)
            cap.phase("controls", builds=6, evidence=space.MIB)
            self.assertGreater(cap.reserved, 30 * space.GIB)
            with self.assertRaises(Refused):
                cap.phase("life-w1", builds=2, evidence=space.MIB)
            cap.read_free = lambda _: 55 * space.GIB
            with self.assertRaises(Refused):
                cap.check("monitor", monitor=True)


class Exports(unittest.TestCase):
    def test_namespace_preservation(self):
        from player_sim import build
        from sixway import launcher as v4
        from subscription.runtime import launcher as old

        self.assertEqual(len({build.ROOT, old.HOME, v4.HOME, launcher.HOME}), 4)
        self.assertEqual(launcher.mac.ROOT, locks.HOME)
        self.assertEqual(launcher.build.HELPERS, locks.HOME / "helpers")
        self.assertEqual(launcher.CFG["game"], plan.PLAN["game"])
        for engine in (v4.build, old.build, build):
            self.assertNotEqual(launcher.build.export, engine.export)
            self.assertEqual(engine.HELPERS, build.HELPERS)

    def test_hook_is_reversible_and_exactly_once(self):
        data = ("prefix" + instrument.HOOK + "suffix").encode()
        patched = instrument.overlay(data)
        self.assertEqual(patched.replace(instrument.OBSERVER.encode(), b""), data)
        self.assertEqual(patched.count(instrument.OBSERVER.encode()), 1)
        for s in (data * 2, b""):
            with self.assertRaises(Refused):
                instrument.overlay(s)
        with f.folders() as root:
            helpers = instrument.install(root, creating=True)
            self.assertEqual(instrument.install(root), helpers)
            tree = root / "Assets/Scripts"
            script = tree / instrument.DIALOGUE
            script.parent.mkdir(parents=True)
            script.write_bytes(patched)
            (tree / "SimulatorDriver.cs").write_bytes(instrument.source())
            sha = digest(canonical({instrument.DIALOGUE: digest(data)}))
            with patch.dict(instrument.SCRIPTS, {plan.PLAN["game"]: sha}):
                self.assertEqual(instrument.restored_scripts(root, helpers), (1, sha))
                script.write_bytes(patched + b"\n")
                with self.assertRaises(Refused):
                    instrument.restored_scripts(root, helpers)
            (helpers / "SimulatorDriver.cs").write_bytes(b"")
            with self.assertRaises(Refused):
                instrument.install(root)

    def test_observer_never_polls_input(self):
        code = instrument.source().decode()
        observer = code.split("internal static void Handler", 1)[1].split("Dialogue Panel", 1)[0]
        for forbidden in (
            "GetKey",
            "InputSystem",
            "input.",
            "Time.deltaTime",
            "Render(",
            "File.",
            "Random.",
        ):
            self.assertNotIn(forbidden, observer)
        self.assertIn('if (frozen || c.kind == "quit")', code)
        self.assertLess(
            code.index("ArmStudy(n);"), code.index("InputSystem.QueueStateEvent(keyboard")
        )
        self.assertEqual(code.count("new KeyboardState(keys)"), 1)
