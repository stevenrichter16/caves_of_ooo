import unittest

from player_sim import water
from player_sim.storage import Refused


def flask(key, amount):
    return f"{key}|Bottle|1|{'water' if amount else ''}|{amount}|"


def sample(keys=("P", "RightArrow", "Enter"), two=True):
    events = ["", "C", "Numpad7", *keys]
    records = {}
    for n, k in enumerate(events, 1):
        records[n] = dict(
            batch=n,
            launch="L",
            game="G",
            seed=1,
            character="A",
            zone="zone",
            x=8,
            y=6,
            keys=[k] if k else [],
            stable=True,
            pending=False,
            inventory=[flask("a", 3), flask("b", 4)] if two else [flask("a", 1)],
            pools=["p|water|5|7|5", "nearby|water|9|9|6"],
        )
    return records


def credit(record):
    record["pools"] = ["changed|water|4|7|5", "second|water|2|7|5", "nearby|water|9|9|6"]


def fixture():
    r = sample()
    credit(r[6])
    r[6]["inventory"] = [flask("a", 2), flask("b", 4)]
    return r


def pour(r, source="a"):
    return water.compare_v2(r, 1, 5, "Numpad7", "pour", source=source, commit=5)


class Multi(unittest.TestCase):
    def test_positive_control_pool_aggregation_and_other_source(self):
        r = fixture()
        a = pour(r)
        self.assertEqual(a["status"], "passed")
        self.assertEqual(a["samples"][-1]["ground"], 6)
        self.assertEqual([s["ground_delta"] for s in a["intervals"]], [0, 0, 0, 0, 1])
        self.assertEqual(a["intervals"][-1]["vessel_delta"], {"a": -1, "b": 0})
        r[6]["inventory"] = [flask("b", 3), flask("a", 3)]
        self.assertEqual(pour(r, "b")["status"], "passed")
        self.assertEqual(pour(r, "a")["status"], "failed")
        with self.assertRaises(Refused):
            water.samples(r[1], r[1]["inventory"][0].split("|"), (7, 5))

    def test_last_measure_direct_no_extra_enter(self):
        r = sample(("P",), False)
        credit(r[4])
        r[4]["inventory"] = [flask("a", 0)]
        effect = water.compare_v2(r, 1, 3, "Numpad7", "pour", source="a", commit=3)
        self.assertEqual(effect["status"], "passed")
        self.assertEqual(effect["samples"][-1]["vessels"], {"a": 0})

    def test_wrong_tile_or_extra_debit_fails_even_if_aggregate_matches(self):
        r = fixture()
        r[6]["pools"] = ["p|water|5|7|5", "other|water|10|9|6"]
        observed = pour(r)
        self.assertEqual(observed["status"], "failed")
        self.assertEqual(observed["intervals"][-1]["nearby_delta"], {"9,6": 1})
        r = fixture()
        r[6]["inventory"] = [flask("a", 2), flask("b", 3)]
        self.assertEqual(pour(r)["status"], "failed")

    def test_changed_nearby_or_unaccounted_ground_is_not_a_clean_result(self):
        r = fixture()
        r[6]["pools"].append("other|water|1|8|7")
        effect = pour(r)
        self.assertEqual(effect["status"], "not evaluable")
        self.assertEqual(effect["intervals"][-1]["ground_delta"], 1)

    def test_context_and_cancel_and_transient_debit(self):
        r = sample(("C", "Enter"))

        def chat():
            return water.compare_v2(r, 1, 4, "Numpad7", "chat")

        self.assertEqual(chat()["status"], "passed")
        r[4]["inventory"] = [flask("a", 3), flask("b", 3)]
        credit(r[4])
        self.assertEqual(chat()["status"], "failed")
        self.assertEqual(chat()["intervals"][-1]["vessel_delta"]["b"], 1)
        del r[5]
        self.assertEqual(chat()["status"], "failed")
        self.assertTrue(chat()["uncertainty"])
        r = sample(("P", "DownArrow", "Escape"))
        self.assertEqual(water.compare_v2(r, 1, 5, "Numpad7", "cancel")["status"], "passed")
        self.assertEqual(pour(r)["status"], "not evaluable")

    def test_early_debit_refunded_before_intended_transfer(self):
        r = fixture()
        credit(r[4])
        r[4]["inventory"] = [flask("a", 2), flask("b", 4)]
        result = pour(r)
        self.assertEqual(result["status"], "failed")
        self.assertTrue(result["intervals"][-1]["matched"])
        self.assertFalse(result["intervals"][2]["matched"])

    def test_uncertain_input_or_identity_does_not_pass(self):
        for bad in (
            dict(x=7),
            dict(zone="other"),
            dict(character="B"),
            dict(launch="R"),
            dict(pending=True),
            dict(batch=4),
            dict(inventory=[flask("other", 3), flask("b", 4)]),
            dict(inventory=[flask("a", 3), flask("b", 4).replace("Bottle", "Other")]),
            dict(pools=["p|water|4|7|5"] * 2),
        ):
            with self.subTest(bad=bad):
                r = fixture()
                r[5].update(bad)
                self.assertEqual(pour(r)["status"], "not evaluable")
        r = fixture()
        del r[4]
        self.assertEqual(pour(r)["status"], "not evaluable")
        self.assertEqual(pour(fixture(), "other")["status"], "not evaluable")
