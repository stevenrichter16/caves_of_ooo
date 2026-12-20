"""Audit the independent renewal runs. Pass a directory of replay CSVs to compare."""
import argparse
import csv
import statistics
from collections import defaultdict
from pathlib import Path
from xml.etree import ElementTree


ROOT = Path(__file__).resolve().parents[2]
ARCHIVE = ROOT / "Docs/Verification/AutonomousTrade/Renewal"
PRICES = {
    "sill-quillhold": (18, 20),
    "cinderhold-gantry": (10, 10),
    "sill-gantry": (18, 18),
    "sill-tally": (7, 7),
    "tally-wellmeet": (0, 0),
    "tally-marrowstye": (12, 12),
}
WORK = "oil ink spikes fuel rations barter meals salt blanks lunch preserved supper".split()
TIMINGS = {"weekMS", "openingMS", "advanceMS"}


def read(path):
    with path.open(encoding="utf-8") as f:
        return [{k: int(v) if v.lstrip("-").isdigit() else v for k, v in row.items()}
                for row in csv.DictReader(f)]


def group(path):
    result = defaultdict(list)
    for row in read(path):
        result[row["day"]].append(row)
    return result


def without(row, omit):
    return {k: v for k, v in row.items() if k not in omit}


def history(directory, mode):
    summary, accounts, routes, sources = [
        group(directory / f"{mode}{suffix}.csv") for suffix in ("", "-accounts", "-routes", "-sources")]
    end = max(summary)
    assert end >= 1095 and (mode != "continuous" or end >= 3650)
    assert summary.keys() == accounts.keys() == routes.keys() == sources.keys()
    assert {0, 30, 100, 365, 730, 1095, *range(100, end + 1, 30)} <= summary.keys()
    facts, intervals = {}, []
    settled = None
    previous = 0
    for day, entries in summary.items():
        row, = entries
        assert day >= previous and row["drams"] == 17360 and row["zones"] == 27, (mode, row)
        assert 0 < row["active"] <= row["appointments"] <= 35
        if day - previous == 30 and day > 100:
            intervals.append(row["advanceMS"])
        previous = day
        if day in (30, 100, 365, 730, 1095, end):
            assert row["bytes"] > 0
        if mode == "full":
            assert row["archived"] == 0
        else:
            assert row["live"] <= 110
        sites = sources[day]
        assert len(sites) == len({(s["source"], s["goods"]) for s in sites}) == 12
        for site in sites:
            assert site["harvested"] >= 0 and site["held"] >= 0
            if site["goods"] == "Starapple":
                assert site["served"] + site["held"] == site["harvested"] and site["held"] <= 3
        people = accounts[day]
        assert len(people) == len({a["id"] for a in people}) == 18
        assert all(0 <= a["spendable"] <= a["wallet"] and a["escrow"] >= 0 for a in people)
        assert sum(a["wallet"] + a["escrow"] for a in people) == 4150
        trips = routes[day]
        assert len(trips) == 6 and {r["service"] for r in trips} == PRICES.keys()
        assert all(r["hold"] == "None" for r in trips)
        for r in trips:
            price, back = PRICES[r["service"]]
            assert r["pricePaid"] == price * r["accepted"]
            assert r["returnPaid"] == back * r["returnAccepted"]
            assert r["wages"] == 2 * (r["accepted"] if price else r["home"])
            assert r["returnWages"] == (2 * r["returnAccepted"] if back else 0)
            assert r["used"] <= r["accepted"] <= r["departures"]
            assert r["returnUsed"] <= r["returnAccepted"]
        pay = sum(r["wages"] + r["returnWages"] for r in trips)
        reserve = sum(a["wallet"] for a in people if a["role"] in ("Nell", "Bram", "Minn"))
        assert pay == sum(s["tableRevenue"] for s in sites) + reserve
        if day >= 30 and day % 2 == 0:
            n = day // 2
            assert all(r["home"] == r["departures"] == r["used"] == n for r in trips)
            assert [row[k] for k in WORK] == [n] * 8 + [n - 1] * 2 + [n - 2] * 2
            assert row["live"] + row["archived"] == sum(
                r["accepted"] + r["returnAccepted"] for r in trips if r["service"] != "tally-wellmeet")
            assert row["discounts"] == n // 4
            assert pay == 22 * n - 10 and reserve == 8
            if day >= 130:
                state = [without(a, {"day"}) for a in people]
                if settled is None:
                    settled = state
                assert state == settled and row["roasts"] == row["reclaimed"] == n - 1, (mode, day)
        if day >= 130 and (day - 100) % 30 == 0:
            prior, = summary[day - 30]
            assert all(row[k] - prior[k] == 15 for k in WORK), (mode, day)
        facts[day] = (without(row, TIMINGS | {"live", "archived", "bytes"}), people, trips, sites)
    print(f"{mode} through day {end}, {len(summary)} checkpoints, "
          f"median active 30 days {statistics.median(intervals)} ms")
    return facts


def census(directory):
    rows = []
    for name in ("absent", "watches"):
        lines = read(directory / f"{name}.csv")
        assert len(lines) == len({(r["seed"], r["service"]) for r in lines}) == 192
        assert {r["service"] for r in lines} == PRICES.keys()
        assert all(r["balance"] == 0 for r in lines)
        visits = {r["seed"]: max(0, r["watchBookings"]) for r in lines}
        assert len(visits) == 32 and sum(visits.values()) == (84 if name == "watches" else 0)
        missing = [(r["seed"], r["service"], r["hold"]) for r in lines if not r["delivered"]]
        expected = [(n, s, "Danger") for n in (6, 16, 20, 1729) for s in ("sill-quillhold", "sill-gantry")]
        expected += [(11, "tally-wellmeet", "Danger"), (11, "tally-marrowstye", "not-enrolled")]
        assert sorted(missing) == sorted(expected), missing
        assert sum(r["delivered"] for r in lines) == 635 and sum(r["homes"] for r in lines) == 633
        rows.append([without(r, TIMINGS | {"watchBookings"}) for r in lines])
    assert rows[0] == rows[1]
    print("32 seeds, both staffing conditions, 182/192 delivering, 635 deliveries, 633 home")


def controls():
    old, full = [read(ARCHIVE / f"baseline-{mode}.csv") for mode in ("compact", "full")]
    omit = {"ms", "bytes", "liveOrders", "reduced"}
    assert [without(r, omit) for r in old] == [without(r, omit) for r in full]
    assert all(r["drams"] == 17360 for r in old)
    for row in old[-3:]:
        assert [row[k] for k in ("dispatches", "ink", "returns", "uses")] == [253, 51, 51, 302]
    for rounds in (3, 50):
        trace = group(ARCHIVE / f"trace{rounds}.csv")
        stop = rounds * 2
        assert len(trace[stop]) == 7 and all(r["used"] == rounds for r in trace[stop])
        assert [r["hold"] for r in trace[stop + 4]] == [
            "NoDemand", "NoDemand", "NoDemand", "NoDemand", "NoSurplus", "NoSurplus", "Closed"]
        assert all([r["used"] for r in rows] == [rounds, rounds+1, rounds, rounds, rounds+1, rounds, rounds]
                   for day, rows in trace.items() if day > stop)
    failed, fixed = [read(ARCHIVE / f"{name}.csv") for name in ("before-pickup", "recovery")]
    assert failed[-1]["salt"] == failed[-2]["salt"] == 181
    assert len(fixed) == 25 and fixed[-1]["day"] == 500
    assert all(r["drams"] == 15198 for r in fixed)
    for i, (line, key) in enumerate(zip(PRICES, ("oil", "spikes", "fuel", "rations", "barter", "salt"))):
        pre, stopped, loaded, warm, stable = fixed[4 * i:4 * i + 5]
        assert stopped["closed"] == loaded["closed"] == line
        assert pre[key] == stopped[key] == loaded[key]
        assert stable["day"] - warm["day"] == 30
        assert all(stable[k] - warm[k] == 15 for k in WORK + ["roasts", "reclaimed"])
    rerun = read(ARCHIVE / "finite-rerun.csv")
    assert [without(r, omit) for r in old] == [without(r, omit) for r in rerun]
    legacy = (ARCHIVE / "legacy.txt").read_text()
    assert "In-flight and exhausted legacy worlds matched" in legacy and legacy.count("/InTransit") == 2
    print("Both finite cutoffs reproduced. All six interruptions recovered.")


def short_kits():
    rows = group(ARCHIVE / "range.csv")
    assert set(rows) == {6, 30, 60}
    early = read(ARCHIVE / "watches.csv")
    qualified = {r["seed"] for r in early} - {r["seed"] for r in early if r["delivered"] == 0}
    assert len(qualified) == 27
    for day, samples in rows.items():
        assert {(r["seed"], r["service"]) for r in samples} == {(r["seed"], r["service"]) for r in early}
        assert len(samples) == 192 and all(r["change"] == 0 for r in samples)
        for row in samples:
            seed, line = row["seed"], row["service"]
            if seed == 11 and line in ("sill-tally", "tally-wellmeet", "tally-marrowstye"):
                assert row["used"] == 0
            elif seed in (6, 16, 20, 1729) and line in ("sill-quillhold", "sill-gantry", "cinderhold-gantry"):
                assert row["used"] == (3 if line == "cinderhold-gantry" else 0)
            else:
                lag = {"cinderhold-gantry": 1, "sill-gantry": 1, "sill-tally": 2, "tally-marrowstye": 2}
                assert row["used"] == day // 2 and row["returnUsed"] == day // 2 - lag.get(line, 0), row
    print("Three opening rounds sustained all six services in the 27 fully connected seeds.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, nargs="?", default=ARCHIVE)
    directory = parser.parse_args().directory
    compact, full, continuous = [history(directory, mode) for mode in ("compact", "full", "continuous")]
    assert compact == full == {d: f for d, f in continuous.items() if d <= 1095}
    census(directory)
    controls()
    short_kits()
    for name in ("baseline", "finite-rerun", "FiniteTrace", "RenewalRange", "compact", "full", "continuous", "absent", "watches", "RenewalRecovery", "pickup", "native", "native-pickup"):
        root = ElementTree.parse(ARCHIVE / f"{name}.xml").getroot()
        assert root.get("result") == "Passed" and int(root.get("passed")) > 0, name
    smoke = (ARCHIVE / "play64.txt").read_text()
    assert smoke.count("paid and used") == 5 and "Salt returned" in smoke
    assert "Continue restored" in smoke and "Cleanup complete, exit=0" in smoke
    print("Matched every shared checkpoint, including all accounts, route receipts and yields")


if __name__ == "__main__":
    main()
