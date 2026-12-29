"""Compare a fresh pen benchmark to the pre-pen three-year journals."""
import argparse
import csv
from pathlib import Path

from verify_benchmark import NO_OIL, PRICES, STUDY, read, samples, without
from verify_decade import recovery_checks


def compare(seed, observed, original, curing=False, opening=None, wellmeet=False, intake=False):
    days = [w["day"] for w in observed["worlds"]]
    assert days and days[-1] in (130, 1095), seed
    previous = {k: [r for r in rows if r["day"] <= days[-1]] for k, rows in original.items()}
    assert all(len(previous[k]) == len(observed[k]) for k in previous), seed
    assert days == [w["day"] for w in previous["worlds"]], seed

    # Removing the opening raw stock and adding the enclosure changes subsequent
    # entity numbers. Require a single, one-to-one mapping over the entire run.
    # The archived shop counted a paid return supper as food for sale.
    # The curer now fills that shelf vacancy before the supper is eaten.
    # Predict the extra sale solely from the old delivery ledger and check
    # both sides of its five-dram payment, carried mass and physical stock.
    reserved = {r["day"]: r["seller"] for r in previous["routes"]
                if curing and r["service"] == "sill-tally" and r["returnsDue"] == 1}
    identities = {}
    for new, old in zip(observed["accounts"], previous["accounts"]):
        assert identities.setdefault(old["id"], new["id"]) == new["id"], (seed, new)
        before = dict(old, id=new["id"])
        if new["role"] == "LampOil":
            before["weight"] -= max(0, 200 - new["day"] * 2)
        if intake and new["role"] == "intake":
            # No reserve in the founding pack or speculative odd-day cut.
            before["weight"] -= 2 * max(50 - new["day"] // 2, new["day"] % 2)
        if curing and new["role"] == "DriedMeat":
            # The former curer carried 50 finished portions and, after day
            # zero, a permanent raw reserve. Each portion weighs two.
            before["weight"] -= max(0, 100 - new["day"]) + 2 * int(new["day"] > 0)
        if old["day"] in reserved:
            if old["id"] == reserved[old["day"]]:
                before["weight"] += 2
                before["wallet"] -= 5
                before["spendable"] -= 5
            elif old["role"] == "DriedMeat":
                before["wallet"] += 5
                before["spendable"] += 5
        if wellmeet and new["role"] == "PaleSalt":
            # Previously carried 50 portions at founding, then one spare
            # on odd days after that initial stock was exhausted.
            before["weight"] -= max(50 - new["day"] // 2, new["day"] % 2)
        assert new == before, (seed, new, before)
    assert len(set(identities.values())) == len(identities), seed

    for new, old in zip(observed["routes"], previous["routes"]):
        before = dict(old)
        if old["service"] == "sill-tally" and old["day"] in reserved:
            before["stock"] += 1
        for key in ("seller", "buyer", "porter"):
            if old[key] != "":
                before[key] = identities[old[key]]
        assert new == before, (seed, new, before)
    staffed = any(person["role"] == "DriedMeat" for person in previous["accounts"])
    pan_worker = any(person["role"] == "PaleSalt" for person in previous["accounts"])
    provisioner = any(person["role"] == "intake" for person in previous["accounts"])
    if opening is None:
        opening = previous["worlds"][0]["drams"]
    for new, old in zip(observed["worlds"], previous["worlds"]):
        assert new["change"] == 0 and new["drams"] == opening, (seed, new)
        expected = 0 if seed in NO_OIL else new["day"] * 2
        assert new["oilHarvest"] == 2 * new["oilBatches"] == expected, (seed, new)
        before = dict(old, drams=opening)
        if wellmeet:
            before["appointments"] += 1  # natural seep and drying cycle
            if pan_worker:
                before["saltHarvest"] += min(50, new["day"] // 2) - (new["day"] % 2 if new["day"] > 100 else 0)
        if intake and provisioner:
            before["meatHarvest"] += min(50, new["day"] // 2) - (new["day"] % 2 if new["day"] > 100 else 0)
        if curing and staffed:
            # Other towns' meat production is unchanged. The old curer
            # gathered one reserve plus replacements after the first 50.
            portions = (new["day"] + 1) // 2
            before["meatHarvest"] += min(50, portions) - int(portions > 0) + int(old["day"] in reserved)
        assert without(new, {"advanceMS", "oilHarvest"}) == without(before, {"advanceMS", "oilHarvest"}), (seed, new, before)

    last = observed["worlds"][-1]
    row = {k: last[k] for k in ("seed", "day", "oilHarvest", "oilBatches", "drams", "change")}
    if curing:
        row["meatHarvest"] = last["meatHarvest"]
        row["curers"] = int(staffed)
    if wellmeet:
        row["panWorkers"] = int(pan_worker)
        row["saltHarvest"] = last["saltHarvest"]
    row["samples"] = len(days)
    row.update({r["service"]: r["used"] for r in observed["routes"][-len(PRICES):]})
    return row


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="network.py --benchmark output for day 130 or 1095")
    parser.add_argument("--summary", type=Path, help="Write final counts per world")
    parser.add_argument("--curing", action="store_true", help="Check new worlds with the Sill rabbit pen and drying rack")
    parser.add_argument("--wellmeet", action="store_true", help="Verify physical brine, salt and barter payments")
    parser.add_argument("--intake", action="store_true", help="Verify Marrowstye's pen, salt receipts and paid preservation")
    parser.add_argument("--control", type=Path, help="Day-zero journals before adding the pen, for towns with changed starting residents")
    args = parser.parse_args()
    fresh = samples(args.directory)
    original = samples(STUDY)
    assert fresh and fresh.keys() <= original.keys()
    opening = {}
    if args.control:
        for r in read(args.control):
            assert r["day"] == r["tick"] == r["change"] == 0 and r["seed"] not in opening
            opening[r["seed"]] = r["drams"]
    rows = [compare(seed, data, original[seed], args.curing, opening.get(seed), args.wellmeet, args.intake) for seed, data in fresh.items()]
    print(len(rows), "worlds,", sum(r["samples"] for r in rows), "samples, oil inputs, accounts and routes verified")
    if args.curing:
        pens = samples(args.directory, files=("curing",))
        assert pens.keys() == fresh.keys()
        for row in rows:
            seed = row["seed"]
            checks = pens[seed]["curing"]
            assert [p["day"] for p in checks] == [w["day"] for w in fresh[seed]["worlds"]]
            for pen in checks:
                sold = row["curers"] * ((pen["day"] + 1) // 2)
                births = row["curers"] * (pen["day"] // 2)
                assert pen["staffed"] == row["curers"] and pen["breeders"] == 2, pen
                assert pen["animals"] == 3 + births - sold and pen["births"] == births, pen
                assert pen["gateClosed"] == "True" and not pen["drying"], pen
                assert all(pen[k] == sold for k in ("culled", "gathered", "dried", "sold")), pen
            row["sillDried"] = checks[-1]["dried"]
        print(sum(r["sillDried"] for r in rows), "portions from individual Sill rabbits verified")
    if args.wellmeet:
        pans = samples(args.directory, files=("saltworks",))
        assert pans.keys() == fresh.keys()
        for row in rows:
            seed, staffed = row["seed"], row["panWorkers"]
            checks = pans[seed]["saltworks"]
            assert [p["day"] for p in checks] == [w["day"] for w in fresh[seed]["worlds"]]
            for pan in checks:
                sold = staffed * (pan["day"] // 2)
                ready = int(pan["day"] > 0 and (not staffed or pan["day"] % 2))
                left = 4 if pan["day"] == 0 else 0
                assert pan["staffed"] == staffed and pan["carried"] == 0, pan
                assert all(pan[k] == sold for k in ("received", "consumed", "gathered", "sold")), pan
                assert pan["ready"] == ready and pan["dried"] == sold + ready, pan
                assert pan["brineLeft"] == left and pan["brineSupplied"] == 4 * pan["dried"] + left, pan
            row["brineUsed"] = checks[-1]["dried"] * 4
        print(sum(r["saltHarvest"] for r in rows), "salt deliveries verified against brine, crusts and meals")
    if args.intake:
        pens = samples(args.directory, files=("intake",))
        assert pens.keys() == fresh.keys()
        for row in rows:
            seed = row["seed"]
            checks = pens[seed]["intake"]
            routes = [r for r in fresh[seed]["routes"] if r["service"] == "tally-marrowstye"]
            assert [p["day"] for p in checks] == [r["day"] for r in routes], seed
            for pen, route in zip(checks, routes):
                staffed = int(route["buyer"] != "")
                batches = staffed * (pen["day"] // 2)
                births = staffed * max(0, (pen["day"] - 1) // 2)
                assert pen["staffed"] == staffed and pen["breeders"] == 2 * staffed, pen
                assert pen["animals"] == 3 * staffed + births - batches and pen["births"] == births, pen
                assert not staffed or pen["gateClosed"] == "True", pen
                assert pen["held"] == 0 and route["used"] == route["accepted"] == batches, (pen, route)
                assert all(pen[k] == batches for k in ("culled", "gathered", "preserved", "paid", "sold")), pen
            row["intakeRabbits"] = checks[-1]["culled"]
            row["preserved"] = checks[-1]["preserved"]
        print(sum(r["preserved"] for r in rows), "Marrowstye batches verified against rabbits and paid salt")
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
