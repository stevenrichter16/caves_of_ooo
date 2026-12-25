"""Synthetic tests of the published road counts. No Unity installation required."""
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import unittest
import xml.etree.ElementTree as ET

import match_crossings as crossings
import sample_traffic as study


def example():
    lines = [
        "OUT r1 town,27,1 road,35,10 road,36,10 port,37,10",
        "BACK r1 port,37,10 road,36,10 road,35,10 town,27,1",
        "OUT r2 port,37,10 moor,32,10 shop,19,12",
        "BACK r2 shop,19,12 moor,32,10 port,37,10",
        "WHO 4 GleanersPorter Brin",
        "WHO 7 Creature Grey",
        "AT 50 4 traveler town 33 10 1 40 Moved 1 False",
        "AT 50 7 freight road 44 10 1 40 Moved 1 False",
        "AT 150 4 traveler road 38 11 2 145 Moved 2 False",
        "AT 150 7 freight road 40 11 2 149 Moved 2 False",
        "AT 250 7 freight road 40 11 3 246 Blocked 2 False",
        "AT 350 7 freight road 40 11 4 344 Blocked 2 False",
        "AT 550 7 freight road 41 11 5 548 Moved 3 False",
    ]
    observed = {50: 2, 150: 2, 250: 1, 350: 1, 550: 1}
    lines.extend(f"SAMPLE {t} {observed.get(t, 0)}" for t in study.TICKS)
    lines.extend(f"DAY {t} 0 report" for t in range(11950, 72000, 12000))
    return "\n".join(lines)


class SampleTests(unittest.TestCase):
    def test_map_entry_saved_position_and_a_second_session(self):
        def row(area, x, y, input_held=True):
            return dict(zone=area, x=x, y=y, keys=["key"] if input_held else [])

        first = [row("Overworld.4.9.0", 12, 7, False), row("WorldMap", 34, 12),
                 row("WorldMap", 35, 12), row("WorldMap", 35, 12)]
        second = [row("WorldMap", 35, 12, False), row("WorldMap", 34, 12),
                  row("Overworld.4.9.0", 13, 7)]
        steps, landings = crossings.locations([first, second])
        self.assertEqual(steps, [("Overworld.5.9.0", 40, 12), ("Overworld.4.9.0", 12, 7)])
        self.assertEqual(landings, [("Overworld.4.9.0", 13, 7)])
        with self.assertRaisesRegex(ValueError, "ascent"):
            crossings.locations([[first[0], first[2]]])

    def test_crossings_share_a_tick_and_town_is_counted_separately(self):
        data = {6: study.parse(example())}
        positions = [("road", 34, 10), ("town", 33, 10)]
        stats = crossings.overlap(data, positions, 6)
        self.assertEqual((stats["hits"], stats["road_hits"]), (2, 1))
        self.assertEqual((stats["pairs"], stats["road_pairs"]), (1440, 720))
        self.assertEqual(crossings.overlap(data, positions, 10)["hits"], 4)
        self.assertEqual(crossings.overlap(data, positions * 2, 10)["hits"], 8)

    def test_people_places_and_silence(self):
        numbers = study.count(study.parse(example()))
        self.assertEqual(numbers["areas"], 2)
        self.assertEqual(numbers["area_samples"], 1440)
        self.assertEqual(numbers["present"], 5)
        self.assertEqual(numbers["near"], 4)
        self.assertEqual(numbers["moving"], 1)
        self.assertEqual(numbers["near_moving"], 1)
        self.assertEqual(numbers["center_moving"], 1)
        self.assertEqual(numbers["moving_by_area"], {"road": 1, "moor": 0})
        self.assertEqual(numbers["actors_in_motion"], 2)
        self.assertEqual(numbers["moving_person_samples"], {"porter": 1, "freight": 1})
        self.assertEqual(numbers["longest_blocked_run"], {"freight": 2})
        self.assertEqual(numbers["longest_same_position"]["freight"], 3)
        self.assertEqual(numbers["balance_deltas"], [0] * 6)

    def test_incomplete_or_duplicated_log_never_counts_as_an_empty_road(self):
        for damaged in [
            example().replace("SAMPLE 50 2", "SAMPLE 50 3"),
            example().replace("SAMPLE 650 0", ""),
            example().replace("AT 250 7", "AT 150 7"),
            example().replace("AT 50 4", "AT 50 9"),
            example().replace("DAY 11950", "DAY 12000"),
            example().replace("road 44", "road 80"),
            example().replace("2 145 Moved", "2 155 Moved"),
            example().replace("BACK r1", "BACK r3"),
            example() + "\nORPHAN 150 1",
        ]:
            with self.assertRaises(ValueError):
                study.parse(damaged)

    def test_xml_requires_every_passing_case_and_same_paths(self):
        def replay(path, data, seeds=study.SEEDS, status="Passed"):
            xml = ET.Element("test-run")
            for seed in seeds:
                case = ET.SubElement(xml, "test-case", name=f"SampleTraffic({seed})", result=status)
                ET.SubElement(case, "output").text = data
            ET.ElementTree(xml).write(path)
        with TemporaryDirectory() as tmp, redirect_stdout(StringIO()):
            a, b = Path(tmp, "a.xml"), Path(tmp, "b.xml")
            replay(a, example())
            study.compare([a, a])
            replay(b, example().replace("11950 0 report", "11950 0 held").replace("road 44 10", "road 42 10"))
            with redirect_stdout(StringIO()) as capture:
                study.compare([a, b])
            rows = [json.loads(row) for row in capture.getvalue().splitlines()]
            self.assertEqual(len(rows), 12)
            self.assertTrue(all(not r["changed_days"] for r in rows[:6]))
            self.assertTrue(all(r["changed_days"] == {"11950": [0, "held"]} for r in rows[6:]))
            self.assertTrue(all(not r["changed_freight_times"] for r in rows[:6]))
            self.assertTrue(all(r["changed_freight_times"] == 1 for r in rows[6:]))
            replay(b, example().replace("road,36", "road,39"))
            with self.assertRaisesRegex(ValueError, "road mismatch"):
                study.compare([a, b])
            replay(b, example(), [6])
            with self.assertRaisesRegex(ValueError, "seeds"):
                study.read(b)
            replay(b, example(), status="Failed")
            with self.assertRaisesRegex(ValueError, "invalid case"):
                study.read(b)


if __name__ == "__main__":
    unittest.main()
