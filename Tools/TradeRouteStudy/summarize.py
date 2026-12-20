"""Check the two experiments and print observed service and safety totals."""
import csv
from collections import Counter
from pathlib import Path
from statistics import median
import sys

root = Path(sys.argv[1])


def read(name):
    with (root / (name + ".csv")).open() as rows:
        return list(csv.DictReader(rows))


def pairs(rows):
    for key in dict.fromkeys((r["from"], r["to"]) for r in rows):
        yield "–".join(key), [r for r in rows if (r["from"], r["to"]) == key]


def total(rows, key):
    return sum(int(row[key]) for row in rows)


survey, trips = read("survey"), read("dispatch")
seeds = {row["seed"] for row in survey}
print("Seeds", len(seeds))
for rows, n in [(survey, 10), (trips, 6)]:
    assert Counter(row["seed"] for row in rows) == Counter({s: n for s in seeds})
    assert len({(r["seed"], r["from"], r["to"]) for r in rows}) == len(rows)
print("Counter tests    center / flexible / with detour    stocked A / B")
for name, rows in pairs(survey):
    print(name, *(sum(int(r[key] or 0) > 0 for r in rows)
                  for key in ("center", "flexible", "detour", "unitsA", "unitsB")))

print("Service    rounds / median steps / median ticks / exposure (short, fixed desk, best desk) / clean seeds")
for name, rows in pairs(trips):
    print(name, total(rows, "rounds"),
          *(median(int(r[key]) for r in rows) for key in ("plannedSteps", "ticks")),
          *(total(rows, key) for key in ("shortExposure", "counterExposure", "plannedExposure")),
          sum(r["plannedExposure"] == "0" for r in rows))
print("Total rounds", total(trips, "rounds"), "wages", total(trips, "wages"))
print("Total steps (one way, one pass)", total(trips, "shortSteps"), total(trips, "plannedSteps"))
print("Exposed cells (one way, one pass)", total(trips, "shortExposure"),
      total(trips, "counterExposure"), total(trips, "plannedExposure"))
print("Residual exposure", [(r["seed"], r["service"], r["plannedExposure"])
                            for r in trips if int(r["plannedExposure"]) > 0])
print("Changed desk at Wellmeet", [r["seed"] for r in trips if r["receiver"] == "Quartermaster"])
for row in trips:
    if row["status"] != "ok":
        print("Held", row)
        continue
    assert int(row["rounds"]) == 6
    assert int(row["wages"]) == (24 if row["return"] == "InkVial" else 12)
    assert 0 < int(row["ticks"]) <= 12000

# Reconstruct all walks from the retained corners, verifying lengths and sight counts.
summary = {(r["seed"], r["service"]): r for r in trips if int(r["plannedSteps"])}
walks = read("paths")
assert len(walks) == len(summary) * 2
assert len({(r["seed"], r["service"], r["mode"]) for r in walks}) == len(walks)
for walk in walks:
    row = summary[walk["seed"], walk["service"]]
    prefix = "short" if walk["mode"] == "short" else "planned"
    points = [tuple(map(int, p.split("."))) for p in walk["waypoints"].split()]
    length = 0
    for (x, y), (u, v) in zip(points, points[1:]):
        assert (x == u) != (y == v)
        length += abs(u - x) + abs(v - y)
    assert length == int(row[prefix + "Steps"])
    assert len(walk["exposure"].split()) == int(row[prefix + "Exposure"])
