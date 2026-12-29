import hashlib
import json
from pathlib import Path

w = Path(__file__).resolve().parent
rows = json.loads((w / "sample-results.json").read_text())
setup = json.loads((w / "setup.json").read_text())
crossing = setup["crossing"]

def branch(name):
    events = [row for row in rows if row["sample"].startswith(name+"-")]
    assert len(events) >= 36
    assert all(row["player"] == [29,21] for row in events)
    assert name == "intact" and all(row["wall"] for row in events) or name == "opened" and all(not row["wall"] for row in events)
    loaded_crossings = {}
    crossing_empty = [r["tick"] for r in events
                      if r["well"]["at"] == crossing and r["well"]["phase"] == "Collecting"]
    for order in ("well", "kitchen"):
        loaded_crossings[order] = [r["tick"] for r in events if
                                  r[order]["at"] == crossing and r[order]["phase"] == "Carrying"]
    terminal = next(row for row in events if "continued" in row["sample"])
    well, kitchen = terminal["well"], terminal["kitchen"]
    assert well["phase"] == "Delivered" and well["Payout"] == 16 and well["Escrow"] == 0
    assert well["at"] == [40,8] and well["holder"] == setup["wellBuyer"] and well["cargo"] == setup["wellClay"]
    assert kitchen["phase"] == "Delivered" and kitchen["cookOwnsExactCargo"] and kitchen["boxAtShelf"]
    assert kitchen["workerDrams"] == kitchen["Fare"] and kitchen["sponsorDrams"] == 8-kitchen["Fare"] and kitchen["escrow"] == 0
    assert kitchen["OrderID"] and kitchen["OrderID"] == kitchen["StockedOrderID"]
    assert crossing in kitchen["route"] if name == "opened" else crossing not in kitchen["route"]
    assert (all(loaded_crossings.values()) and crossing_empty) if name == "opened" else (not any(loaded_crossings.values()) and not crossing_empty)
    return {
        "crossingWhileLoaded": loaded_crossings,
        "wellOutboundCrossing": crossing_empty,
        "firstWellPickupObserved": next(r["tick"] for r in events if r["well"]["phase"] == "Carrying"),
        "firstWellAtHomeObserved": next(r["tick"] for r in events if r["well"]["phase"] == "Delivered"),
        "kitchenReceivedAt": kitchen["ArrivedAtTick"],
        "kitchenWalkSteps": len(kitchen["route"])-1,
        "kitchenFarePaid": kitchen["Fare"],
        "wellPaymentReady": well["Payout"],
        "continuedAt": terminal["tick"],
        "sameKitchenCargo": kitchen["cookOwnsExactCargo"],
        "sameWellCargo": well["cargo"],
        "lastWellPosition": well["at"]
    }

intact, opened = branch("intact"), branch("opened")
assert intact["kitchenWalkSteps"] > opened["kitchenWalkSteps"]
assert intact["kitchenReceivedAt"] > opened["kitchenReceivedAt"]
backup = json.loads((w.parents[1] / "checkpoints/before-rainward-update-turn-44140/receipt.json").read_text())
sha = lambda f: hashlib.sha256(f.read_bytes()).hexdigest()
assert all(sha(Path(backup["original"]) / name) == digest for name, digest in backup["files"].items())
records = {case: (w / f"latest-{case}.txt").read_text().strip() for case in ("intact","opened")}
for case, subdir in records.items():
    guard = json.loads((w / subdir / "preservation.json").read_text())
    assert guard["playerStopped"] and guard["originalFixtureExact"] and guard["applicationsExact"]
    assert all(value["plistBytesRestored"] for value in guard["normalPreferences"].values())
protected_source = w.parent / "GleanersPaidBuyer20261129/archives/Booked/receipt.json"
original = json.loads(protected_source.read_text())
assert all(sha(Path(original["archive"]) / f) == v for f, v in original["files"].items())
receipt = {"commit": "e270beeb3417296040a7698df8466ce57c16374e",
           "setting": "Gleaners’ local district in a private copy of the booked well job",
           "controls": "Staged the existing Wayside shipment parts with an exact parcel and separate receiving shelf. Removed one hostile and set crossing wall to one HP in both runs. Native decision: one ordinary strike or one wait. Identical walking away and waiting steps.",
           "wall": crossing, "originalPlayerSaveExact": True,
           "intact": intact, "opened": opened, "nativeRuns": records}
(w / "verification.json").write_text(json.dumps(receipt, indent=2, ensure_ascii=False) + "\n")
print(json.dumps(receipt, indent=2, ensure_ascii=False))
