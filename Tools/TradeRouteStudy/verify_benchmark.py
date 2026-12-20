"""Verify the three-year study, or compare fresh network.py runs against it."""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path
from xml.etree import ElementTree as ET

from verify_renewal import ARCHIVE, PRICES, ROOT, read, without

if not __debug__:
    raise RuntimeError("Run the study with Python assertions enabled")

STUDY = ARCHIVE / "Benchmark"
SEEDS = list(dict.fromkeys(r["seed"] for r in read(ROOT / "Docs/Verification/TradeRouteStudy/dispatch.csv")))
OIL, IRON, FUEL, FOOD, SWAP, SALT = PRICES
NO_OIL = {6, 16, 20, 1729}
LOCAL = {704860946, 12, 19}
EXTRA = {64, 2026, 17, 19}
FILES = ("worlds", "routes", "accounts")
COUNTS = ("dispatch", "accepted", "home", "used", "back", "backUsed")


def benchmark_days(end):
    """Sampling dates for the three-year study and its longer replications."""
    assert end >= 1095
    return sorted({0, 30, 60, 90, 102, 104, 110, 120, 1094, end,
                   *range(365, end + 1, 365), *range(100, end + 1, 30)})


def index(rows, *keys):
    result = {tuple(r[k] for k in keys): r for r in rows}
    assert len(result) == len(rows), ("duplicate", keys)
    return result


def samples(directory, prefix="", files=FILES):
    by_seed = defaultdict(lambda: defaultdict(list))
    for name in files:
        for row in read(directory / f"{prefix}{name}.csv"):
            by_seed[row["seed"]][name].append(row)
    return by_seed


def digest(data):
    # Include each journal in recorded order. Timings vary between machines.
    rows = {name: [without(row, {"advanceMS"}) for row in items] for name, items in data.items()}
    return hashlib.sha256(json.dumps(rows, sort_keys=True, separators=(",", ":")).encode()).hexdigest()


def balances(people):
    return {a["id"]: (a["wallet"], a["escrow"], a["spendable"], a["weight"]) for a in people}


def outcome(service, rows):
    end = max(rows)
    first, last = rows[0], rows[end]
    if first["hold"] in ("Danger", "not-enrolled"):
        return first["hold"]
    if last["hold"] == "NoDemand":
        if service == IRON and last["target"] == 0 and last["completed"] == last["tickets"]:
            return "repairs only"
        if service == FOOD and last["accepted"] > last["used"]:
            return "no outlet"
    if last["used"] > rows[max(d for d in rows if d <= end - 5)]["used"]:
        return "sustained"
    raise AssertionError(("unexplained halt", last))


def check_service(seed, service, rows):
    status = outcome(service, rows)
    previous = None
    for day, r in rows.items():
        detail = seed, day, service
        if previous:
            assert all(r[k] >= previous[k] for k in COUNTS), detail
        previous = r
        if status in ("Danger", "not-enrolled"):
            assert r["hold"] == status and not r["porter"] and r["windows"] == 0, detail
            assert not any(r[k] for k in (*COUNTS, "wages", "price", "returnPrice", "returnWages")), detail
            continue
        assert r["porter"] and r["waitSince"] == -1, detail
        assert 0 <= r["used"] <= r["accepted"] <= r["dispatch"] <= r["windows"], detail
        assert r["home"] <= r["accepted"] and 0 <= r["backUsed"] <= r["back"], detail
        assert r["returnsDue"] == r["back"] - r["backUsed"] <= 1, detail
        price, back = PRICES[service]
        if seed == 11 and service == OIL:
            back = 18  # No preservation contract to change the ink price.
        assert r["price"] == price * r["accepted"] and r["returnPrice"] == back * r["back"], detail
        assert r["wages"] == 2 * (r["home"] if service == SWAP else r["accepted"]), detail
        assert r["returnWages"] == (0 if service == SWAP else 2 * r["back"]), detail
        if r["completed"] != "":
            local = int(day > 0 and seed in LOCAL and service == FUEL)
            assert r["tickets"] >= r["completed"] == r["used"] + local, detail
        if status == "repairs only":
            assert seed in NO_OIL and r["backUsed"] <= r["used"], detail
            assert r["hold"] == ("NoDemand" if day >= 104 else "None"), detail
            if day >= 100:
                assert r["target"] == 0 and r["completed"] == r["tickets"] == r["used"] == 50, detail
                assert r["back"] == r["backUsed"] == (49 if day == 100 else 50), detail
        elif status == "no outlet":
            assert seed == 11, detail
            if day:
                assert r["accepted"] == r["home"] == r["dispatch"] == 1 and r["used"] == 0, detail
                assert r["hold"] == "NoDemand" and r["target"] == 1, detail
        else:
            assert r["hold"] == "None", detail
            if day and day % 2 == 0:
                assert all(r[k] == day // 2 for k in COUNTS[:4]), detail
                lag = {IRON: 1, FUEL: 1, FOOD: 2, SALT: 2}.get(service, 0)
                assert r["backUsed"] == day // 2 - lag, detail
            if day % 2 == 1 and day % 365 == 0:
                assert r["used"] == day // 2 + int(service in (OIL, IRON)), detail
            if day >= 130 and (day - 100) % 30 == 0:
                assert all(r[k] - rows[day - 30][k] == 15 for k in COUNTS), detail
    return status


def check_world(seed, data, end=1095):
    days = benchmark_days(end)
    worlds = data["worlds"]
    assert [r["day"] for r in worlds] == days, seed
    routes = index(data["routes"], "day", "service")
    assert len(routes) == len(days) * 6, seed
    accounts = defaultdict(list)
    for a in data["accounts"]:
        accounts[a["day"]].append(a)
    assert sorted(accounts) == days, seed
    opening = None
    settled = None
    for w in worlds:
        day = w["day"]
        detail = seed, day
        assert w["tick"] == max(0, 12000 * day - 1), detail
        assert w["drams"] == worlds[0]["drams"] and w["change"] == 0, detail
        assert w["zones"] == worlds[0]["zones"] and w["live"] <= 110, detail
        assert w["watchBookings"] == (0 if seed in NO_OIL else 3 if day else 1), detail
        people = accounts[day]
        ids = set(a["id"] for a in people)
        assert len(ids) == len(people), detail
        assert all(0 <= a["spendable"] <= a["wallet"] and a["escrow"] >= 0 for a in people), detail
        cash = sum(a["wallet"] + a["escrow"] for a in people)
        if opening is None:
            opening = ids, cash
        assert opening == (ids, cash), detail
        if day >= 130 and day % 2 == 0:
            state = balances(people)
            if settled is None:
                settled = state
            assert settled == state, detail
        lines = [routes[day, s] for s in PRICES]
        assert all(r[key] in ids for r in lines if r["porter"] for key in ("seller", "buyer", "porter")), detail
        pay = sum(r["wages"] + r["returnWages"] for r in lines)
        reserve = sum(a["wallet"] for a in people if a["role"] == "porter")
        assert pay == reserve + sum(a["tableIncome"] for a in people), detail
        assert w["fruitHarvest"] == w["fruitHeld"] + sum(a["meals"] for a in people), detail
        if day and day % 2 == 0:
            paid = sum(r["accepted"] + r["back"] for r in lines if r["service"] != SWAP)
            assert w["live"] + w["archived"] == paid, detail
            assert w["oilBatches"] == routes[day, OIL]["used"] + routes[day, FUEL]["used"], detail
            assert w["inkBatches"] == routes[day, OIL]["backUsed"], detail
            assert w["spikeBatches"] == routes[day, IRON]["used"], detail
            assert routes[day, SWAP]["back"] == routes[day, SALT]["used"], detail
            n = day // 2
            north = int(seed not in NO_OIL)
            south = int(seed != 11)
            assert w["roasts"] == north * (n - 1 + int(seed in LOCAL)), detail
            assert w["discounts"] == south * (n // 4), detail
            assert w["oilHarvest"] == north * max(0, n - 50) * 4, detail
            assert w["pulpHarvest"] == 2 * w["resinHarvest"] == north * max(0, n - 49) * 2, detail
            assert w["saltHarvest"] == south * max(0, n - 50), detail
            if day >= 130:
                assert w["reclaimed"] == (w["roasts"] if north else 50), detail
                assert w["meatHarvest"] == north * (n + int(seed in LOCAL)) + south * (1 + 2 * (n - 50)), detail
    summary = []
    for s in PRICES:
        rows = {d: routes[d, s] for d in days}
        status = check_service(seed, s, rows)
        milestones = sorted({100, 1094, end, *range(365, end + 1, 365)})
        summary.append({"seed": seed, "service": s, "result": status,
                        **{f"uses{d}": rows[d]["used"] for d in milestones},
                        f"home{end}": rows[end]["home"], f"returnUses{end}": rows[end]["backUsed"],
                        "drams": worlds[0]["drams"]})
    return summary


def compare_pilot(data, mode="compact"):
    """Compare the prior seed 64 result on every overlapping sample."""
    for name, suffix, keys, aliases in [
        ("worlds", "", ("day",), {}),
        ("routes", "-routes", ("day", "service"),
         dict(departures="dispatch", pricePaid="price", returnAccepted="back",
              returnUsed="backUsed", returnPaid="returnPrice")),
        ("accounts", "-accounts", ("day", "id"), {}),
    ]:
        lookup = index(data[name], *keys)
        for old in read(ARCHIVE / f"{mode}{suffix}.csv"):
            row = lookup[tuple(old[k] for k in keys)]
            for key, value in old.items():
                field = aliases.get(key, key)
                if field in row and key not in ("role", "advanceMS"):
                    assert row[field] == value, (name, old["day"], key)


def check_controls(directory, baseline):
    for method, passed in [("BenchmarkApproaches", 5), ("BenchmarkLocalFuel", 1)]:
        report = ET.parse(directory / f"{method}.xml").getroot()
        assert report.get("result") == "Passed" and int(report.get("passed")) == int(report.get("total")) == passed
    fuel = read(directory / "local-fuel.csv")
    assert {r["seed"] for r in fuel} == LOCAL | {64} and len(fuel) == 4
    for r in fuel:
        assert r["dispatch"] == r["remaining"] == r["change"] == 0
        assert r["opening"] == r["refills"] == int(r["seed"] in LOCAL) and r["earned"] == 20 * r["refills"]
    probes = read(directory / "approaches.csv")
    assert {r["seed"] for r in probes} == NO_OIL | {11}
    for seed in NO_OIL | {11}:
        for moved in ("False", "True"):
            trial = [r for r in probes if r["seed"] == seed and r["moved"] == moved]
            roles = {"Provisioner"} if seed in NO_OIL else {"Quartermaster", "Merchant", "Farmer", "WellKeeper"}
            assert {r["role"] for r in trial} == roles and len(trial) == len(roles)
            assert any(r["clear"] == "True" for r in trial) == (moved == "True")
            for r in trial:
                assert r["change"] == 0
                counts = [r[k] for k in ("oil", "spikes", "fuel", "rations", "barter", "salt")]
                if moved == "True":
                    assert counts == [80] * 6
                else:
                    assert r["exposed"] > 0, r
                    assert counts == [x["used"] for x in baseline[seed]["routes"] if x["day"] == 160]
                    assert r["heldRations"] == int(seed == 11)


def check_reports(directory, baseline):
    extra = samples(directory, "extra-")
    runs = ET.parse(directory / "runs.xml").getroot()
    reports = {(r.get("mode"), int(r.get("world"))): r for r in runs}
    assert len(reports) == len(runs) == 2 * len(SEEDS) + len(EXTRA)
    assert extra.keys() == EXTRA
    for seed, data in baseline.items():
        expected = digest(data)
        for mode in ("compact", "continuous", "extra"):
            if mode == "extra":
                if seed not in EXTRA:
                    continue
                sample = extra[seed]
                assert [r["day"] for r in sample["worlds"]] == [1096]
                world, = sample["worlds"]
                assert world["change"] == world["travelling"] == 0 and world["drams"] == data["worlds"][0]["drams"]
                assert balances(sample["accounts"]) == balances(a for a in data["accounts"] if a["day"] == 1094)
                assert len(sample["routes"]) == 6 and {r["service"] for r in sample["routes"]} == PRICES.keys()
                for r in sample["routes"]:
                    assert r["day"] == 1096 and r["dispatch"] == r["home"] == r["used"] == r["accepted"] == 548
                    if r["service"] == FOOD:
                        assert r["backUsed"] == 546
                expected = digest({name: data[name] + sample[name] for name in FILES})
            node = reports[mode, seed]
            case, = node.findall("test-case")
            assert case.get("methodname") == "BenchmarkEndurance" and case.get("result") == "Passed"
            assert node.get("sha256") == expected, (mode, seed)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, nargs="?", default=STUDY)
    parser.add_argument("--replay", type=Path, help="Compare a fresh 1,095-day run, including any seed subset")
    args = parser.parse_args()
    data = samples(args.directory)
    assert len(SEEDS) == 32 and set(SEEDS) == data.keys()
    summary = [row for seed in SEEDS for row in check_world(seed, data[seed])]
    assert read(args.directory / "summary.csv") == summary
    refusals = {(r["seed"], r["service"], r["result"]) for r in summary
                if r["result"] in ("Danger", "not-enrolled")}
    assert refusals == {(r["seed"], r["service"], r["hold"]) for r in read(ARCHIVE / "watches.csv")
                        if r["delivered"] == 0}
    compare_pilot(data[64])
    check_reports(args.directory, data)
    check_controls(args.directory, data)
    print("32 worlds, 45 checkpoints each. Currency, earnings, use, inventory weight and production checks passed.")
    print("Continuous runs matched all 32 reload runs. Four day-1096 extensions and both controls passed.")
    print(Counter(r["result"] for r in summary))
    for service in PRICES:
        rows = [r for r in summary if r["service"] == service]
        print(service, sum(r["result"] == "sustained" for r in rows), "sustained,", sum(r["uses1095"] for r in rows), "uses")
    if args.replay:
        fresh = samples(args.replay)
        assert fresh and fresh.keys() <= data.keys()
        for seed, rows in fresh.items():
            assert digest(rows) == digest(data[seed]), seed
        print(len(fresh), "fresh runs matched")


if __name__ == "__main__":
    main()
