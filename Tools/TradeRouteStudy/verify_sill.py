"""Compare a fresh pen benchmark to the pre-pen three-year journals."""
import argparse
import csv
from pathlib import Path

from verify_benchmark import NO_OIL, PRICES, STUDY, read, samples, without
from verify_decade import recovery_checks


def compare(seed, observed, original):
    days = [w["day"] for w in observed["worlds"]]
    assert days and days[-1] in (130, 1095), seed
    previous = {k: [r for r in rows if r["day"] <= days[-1]] for k, rows in original.items()}
    assert all(len(previous[k]) == len(observed[k]) for k in previous), seed
    assert days == [w["day"] for w in previous["worlds"]], seed

    # Removing the opening raw stock and adding the enclosure changes subsequent
    # entity numbers. Require a single, one-to-one mapping over the entire run.
    identities = {}
    for new, old in zip(observed["accounts"], previous["accounts"]):
        assert identities.setdefault(old["id"], new["id"]) == new["id"], (seed, new)
        before = dict(old, id=new["id"])
        if new["role"] == "LampOil":
            before["weight"] -= max(0, 200 - new["day"] * 2)
        assert new == before, (seed, new, before)
    assert len(set(identities.values())) == len(identities), seed

    for new, old in zip(observed["routes"], previous["routes"]):
        before = dict(old)
        for key in ("seller", "buyer", "porter"):
            if old[key] != "":
                before[key] = identities[old[key]]
        assert new == before, (seed, new, before)
    for new, old in zip(observed["worlds"], previous["worlds"]):
        assert new["change"] == 0 and new["drams"] == previous["worlds"][0]["drams"], (seed, new)
        expected = 0 if seed in NO_OIL else new["day"] * 2
        assert new["oilHarvest"] == 2 * new["oilBatches"] == expected, (seed, new)
        assert without(new, {"advanceMS", "oilHarvest"}) == without(old, {"advanceMS", "oilHarvest"}), (seed, new, old)

    last = observed["worlds"][-1]
    row = {k: last[k] for k in ("seed", "day", "oilHarvest", "oilBatches", "drams", "change")}
    row["samples"] = len(days)
    row.update({r["service"]: r["used"] for r in observed["routes"][-len(PRICES):]})
    return row


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="network.py --benchmark output for day 130 or 1095")
    parser.add_argument("--summary", type=Path, help="Write final counts per world")
    args = parser.parse_args()
    fresh = samples(args.directory)
    original = samples(STUDY)
    assert fresh and fresh.keys() <= original.keys()
    rows = [compare(seed, data, original[seed]) for seed, data in fresh.items()]
    print(len(rows), "worlds,", sum(r["samples"] for r in rows), "samples, oil inputs, accounts and routes verified")
    if (args.directory / "recovery.csv").is_file():
        summary = [r for r in read(STUDY / "summary.csv") if r["seed"] in fresh]
        active = recovery_checks(read(args.directory / "recovery.csv"), fresh, summary)
        for r in rows:
            r["reopenings"] = len(active[r["seed"]])
        print(sum(map(len, active.values())), "closures and recoveries verified")
    if args.summary:
        with args.summary.open("w", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=rows[0].keys(), lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)


if __name__ == "__main__":
    main()
