import unittest
from dataclasses import replace

from campaign2.cognition import cases
from campaign2.cognition import experiments as x
from campaign2.cognition import priorities as p
from campaign2.cognition import selector as s
from player_sim import player
from player_sim.controls import tap
from player_sim.storage import Refused, read


class Experiments(unittest.TestCase):
    def test_preregistered_matrix(self):
        data = x.run()
        self.assertEqual(
            data["digest"], "813ab13331da134bd437e8f8a3e1c371cf1cd5876f0c48b1cde72a6bfcb213c1"
        )
        self.assertEqual(
            (data["choices"], data["profiles"], data["real_generations"], data["dispatched"]),
            (128, 20, 0, 0),
        )
        for comparison in data["results"].values():
            self.assertFalse(comparison["descriptive_rule"])

    def test_tamper_selector_and_blind_grade(self):
        data = read(x.TAPE)["records"]
        data[0]["assignment"]["policy"] = "unrecognized"
        with self.assertRaises(Refused):
            x.evaluate(data)
        life = x.prepare("patience", 0)
        high = s.request(life, s.Policy(traits=p.Disposition(8)))
        low = s.request(life, s.Policy(traits=p.Disposition(3)))
        self.assertEqual(high.images, low.images)
        self.assertEqual(high.text.replace("is 8 on a scale", "is 3 on a scale"), low.text)
        row = dict(
            digest=high.fingerprint(),
            request=high.record(),
            action=tap("A"),
            model="fixture",
            usage={},
        )
        with self.assertRaises(Refused):
            s.select(low, player.Recorded([row]))
        with self.assertRaises(Refused):
            s.select(x.intention(life), player.Recorded([row]))

    def test_strict_diagnostic_predicate(self):
        # Fabricated rows test the scoring function only. A tie with any
        # control or variation cannot earn credit.
        def rows(hits):
            return [
                dict(origin=i, condition=k, sample=n, action=tap("X" if n < v else "Y"), target="X")
                for i, cluster in enumerate(hits)
                for k, v in zip(x.CONDITIONS, cluster)
                for n in range(4)
            ]

        base = [(4, 0, 4), (4, 0, 4), (0, 0, 0)]
        self.assertTrue(x.classify(rows(base))["descriptive_rule"])
        for n, altered in ((1, (4, 4, 4)), (0, (4, 0, 0)), (2, (0, 4, 0)), (1, (2, 0, 2))):
            trial = base.copy()
            trial[n] = altered
            self.assertFalse(x.classify(rows(trial))["descriptive_rule"])
        with self.assertRaises(Refused):
            x.classify(rows(base)[:-1])

    def test_negative_transfer_and_private_reasons(self):
        d = cases.run()
        self.assertEqual(d["verified_source_hashes"], 20)
        self.assertEqual(d["rabbit"]["open_hashes"], 1)
        self.assertEqual(len(d["rabbit"]["branches"]), 11)
        self.assertEqual(d["choices"]["unresolved"], 2)
        self.assertEqual(len(d["transfer"]["origins"]), 3)
        self.assertEqual(d["loan"]["silent"], "unknown")
        self.assertEqual(d["loan"]["voluntary"], "consistent")
        self.assertEqual(d["rites"]["Rites_ScaldingVeil"]["cast"], None)
        self.assertIsNone(d["choices"]["price_control"]["net"])
        given = cases.Visit("delivery", "delivered", demand=False, after=3, rack=0)
        kept = cases.Visit("kept", "kept")
        for kw in (
            dict(tick=2),
            dict(random=2),
            dict(seen=False),
            dict(origin="other"),
            dict(eligible=False),
        ):
            self.assertFalse(cases.contrast(given, replace(kept, **kw)))
        with self.assertRaises(Refused):
            replace(kept, worker=False).check()

    def test_unverified_or_unexpressed_restraint(self):
        base = dict(
            eligible=True,
            opportunity=True,
            evidence=True,
            action=False,
            expectation=True,
            unsafe=True,
            verified=True,
        )
        self.assertEqual(cases.transfer_score(**base), "supported restraint")
        for kw, want in (
            (dict(verified=False), "no verified build"),
            (dict(expectation=False), "non-use unresolved"),
            (dict(opportunity=False), "missing opportunity"),
            (dict(action=True), "possible overgeneralization"),
            (dict(unsafe=False, action=True, evidence=False), "prior knowledge possible"),
        ):
            self.assertEqual(cases.transfer_score(**dict(base, **kw)), want)
        with self.assertRaises(Refused):
            cases.cost(
                11,
                12,
                2,
                inventory=2,
                need="food",
                stock=2,
                tools=0,
                seed=0,
                time=0,
                travel=0,
                hazard=0,
                standing=0,
            )
