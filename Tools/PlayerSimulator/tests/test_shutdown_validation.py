import tempfile
import unittest
from pathlib import Path

from player_sim.storage import Refused, atomic
from starter_b import domain, instrument, settling
from starter_b.lab import operations, store, validation


def pref(n, nonce):
    fields = {
        k: domain.hashed(nonce if k in settling.DYNAMIC else "install") for k in domain.SESSION
    }
    fields.update({k: domain.hashed(v) for k, v in domain.SCREEN.items()})
    fields[settling.COUNT] = domain.hashed(str(n))
    return dict(mode=0o100600, fields=fields, decoded=domain.hashed(fields))


class Revised(unittest.TestCase):
    def test_frozen_history_and_remaining_sequence(self):
        self.assertEqual(
            operations.signature(),
            "e61f9f79752c48e628fd118eef6423e2c2286645de0ee739a382c6a5fdee923f",
        )
        self.assertEqual(len(operations.order("cycles")), 20)
        self.assertEqual(
            operations.revised("cycles"), [f"{n}-{x}" for n, x in enumerate("ABABAB", 1)]
        )
        prior = [
            (dict(unit=k), dict(run=n), {}) for k in operations.OBSERVE for n in operations.order(k)
        ]
        self.assertEqual(len(prior), 17)
        for unit in validation.ORDERS:
            for name in operations.revised(unit):
                store.check_roster(unit, [name], None, prior, amended=True)
                prior.append((dict(unit=unit), dict(run=name), {}))
        self.assertEqual(len(prior) + 3, 32)
        with self.assertRaises(Refused):
            store.check_roster("contexts", ["test-a-conversation"], None, prior, amended=True)
        with self.assertRaises(Refused):
            operations.revised("fixtures")

    def test_horizon_from_observation(self):
        observed = dict(count=17, max_any=21.62, max_gap=0.35, max_content=6.54)
        self.assertEqual(validation.select(observed)["minimum"], 26)
        for invalid in (dict(count=16), dict(max_any=42), dict(max_gap=2)):
            with self.assertRaises(Refused):
                validation.select({**observed, **invalid})

    def test_scripted_only(self):
        data = instrument.source()
        self.assertEqual(data.count(b"map.SetAnimationFrame("), 1)
        self.assertIn(b"operation == null || !operation.matched", data)
        self.assertIn(b"saved.map.SetAnimationTime", data)
        self.assertIn(b'if (c.kind != "quit") return;', data)
        self.assertNotIn(b"PlayerPrefs.Set", data)

    def test_cold_resume_accepts_one_published_session(self):
        first = pref(1, "previous")
        before = dict(state=dict(pref=first))

        def check():
            return settling.Expected(dict(settings={}, restored="verified", last=""), before)

        expected = check()
        expected(first, "")
        expected(pref(2, "current"), "", final=True)
        with self.assertRaises(Refused):
            expected(pref(2, "unknown"), "", final=True)
        for invalid in (first, pref(3, "third"), pref(2, "previous")):
            with self.assertRaises(Refused):
                check()(invalid, "", final=True)
        other = pref(2, "current")
        other["fields"]["unity_connect.installation_id"] = domain.hashed("alien")
        other["decoded"] = domain.hashed(other["fields"])
        with self.assertRaises(Refused):
            check()(other, "", final=True)

    def test_game_setting_needs_corresponding_private_receipt(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp).resolve() / "file"
            atomic(
                path,
                dict(
                    launch="abc",
                    batch=9,
                    keys=["CavesOfOoo.InventoryIcons|i|0", "CavesOfOoo.Audio.Sfx|f|3F000000"],
                ),
            )
            values = settling.controls(path, "abc", 9)
            self.assertEqual(values["CavesOfOoo.Audio.Sfx"], domain.hashed(0.5))
            with self.assertRaises(Refused):
                settling.controls(path, "xyz", 9)
            data = pref(1, "first")
            data["fields"].update(values)
            data["decoded"] = domain.hashed(data["fields"])

            def gate(settings):
                return settling.Expected(dict(settings=settings, restored=None, last=""), None)

            gate(values)(data, "", final=True)
            with self.assertRaises(Refused):
                gate({})(data, "", final=True)
            with self.assertRaises(Refused):
                gate(values)(pref(1, "first"), "", final=True)

    def test_camera_namespace_restored(self):
        from types import SimpleNamespace

        from starter_b.lab import engine

        with tempfile.TemporaryDirectory() as tmp:
            home = Path(tmp).resolve()
            before = engine.build.HELPERS, engine.instrument
            dest = home / validation.VERSION
            dest.mkdir()
            created = instrument.install(dest, creating=True)
            with validation.variant(SimpleNamespace(home=home), "cycles"):
                self.assertEqual(engine.build.HELPERS, created)
                self.assertEqual(engine.instrument.source(), instrument.source())
            self.assertEqual((engine.build.HELPERS, engine.instrument), before)
