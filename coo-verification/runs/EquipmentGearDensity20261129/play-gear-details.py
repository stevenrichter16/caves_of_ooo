"""Replay and capture selected gear facts from an isolated authored checkpoint."""
import argparse
import json
from pathlib import Path
import runpy

from helpers import enter_game, keys, snap, stop
from play_helpers import ROOT, call

BASE = runpy.run_path(str(ROOT / "play-equipment.py"))
SUBJECTS = (
    ("FlamingSword", "Dagger", "flaming sword", "DMG 1d8 PEN +2",
     ("Damage type: heat.", "ON DAMAGING HITS", "30%: Set ablaze"), "01-flaming-sword"),
    ("ColdwardCloak", "Cloak", "coldward cloak", "AV +0 DV -1",
     ("Cold resistance +50",), "02-coldward-cloak"),
    ("Torch", "Dagger", "torch", None,
     ("FLAME AND FUEL", "hand or pack"), "03-torch"),
)


def expect(ok, detail):
    if not ok:
        raise RuntimeError(detail)


def normalize(text):
    return " ".join(text.split()).casefold()


def state(label=None):
    return BASE["state"](f"gear-details-{label}" if label else None)


def choose_matching_slot(worn_blueprint):
    now = state()
    if now["gearFocus"]:
        keys("Space")
        now = state()
    candidates = [slot for slot in now["slots"] if slot["blueprint"] == worn_blueprint]
    expect(len(candidates) == 1 and not now["gearFocus"], now)
    target = candidates[0]
    path = BASE["body_path"](now, target["index"])
    if path:
        keys(*path)
    chosen = state()
    expect(chosen["activeSlotIndex"] == target["index"] and not chosen["gearFocus"], chosen)
    keys("Space")
    return target


def verify_painted_details(blueprint, item_id, title, stats, facts, label):
    rendered = call("gear-details-state", f"gear-details-{label}-painted")
    expect(rendered["blueprint"] == blueprint and rendered["selected"] == item_id
           and not rendered["fitsOnly"], rendered)
    rows = [entry for entry in rendered["labels"] if 175 <= entry["y"] < 458]
    details = [entry for entry in rendered["labels"] if 495 <= entry["y"] < 646]
    expect(any(normalize(entry["Content"]) == normalize(title) for entry in details), rendered)
    expect(not any(normalize(entry["Content"]) == "fits" for entry in rows), rows)
    visible = {round(entry["y"]/3)*3 for entry in rows if 182 <= entry["y"] < 458 and entry["x"] < 1040}
    expect(len(visible) == 12, visible)
    selected_row = next((entry for entry in rows if normalize(entry["Content"]) == normalize(title)), None)
    expect(selected_row is not None, rows)
    if stats:
        expect(any(normalize(entry["Content"]) == normalize(stats)
                   and abs(entry["y"] - selected_row["y"]) < 5 and entry["x"] > selected_row["x"]
                   for entry in rows), rows)
    pane = " ".join(normalize(entry["Content"]) for entry in details)
    expect(all(normalize(fact) in pane for fact in facts), details)
    if blueprint != "FlamingSword":
        expect("damage type: heat." not in pane and "on damaging hits" not in pane, details)
    if blueprint != "ColdwardCloak":
        expect("cold resistance +50" not in pane, details)
    if blueprint != "Torch":
        expect("flame and fuel" not in pane, details)
    return rendered


def replay(receipt, source):
    enter_game(source, receipt["files"], BASE["ZONE"], "gear-details")
    original = state("00-earned-continue")
    worn = BASE["worn_by_blueprint"](original)
    expect(original["tick"] == 5980 and original["at"] == [56, 4] and original["purse"] == 16
           and set(worn) == BASE["WORN"], original)
    supplied = call("gear-details-supplied", "gear-details-00-supplied-spares")
    ids = {item["BlueprintName"]: item["ID"] for item in supplied["spares"]}
    expect(len(ids) == 13 and {subject[0] for subject in SUBJECTS} <= set(ids), supplied)
    BASE["open_equipment"]()
    for blueprint, slot, title, stats, facts, label in SUBJECTS:
        target = choose_matching_slot(slot)
        selection = BASE["choose_gear"](blueprint)
        expect(selection["open"] and selection["panel"] == 0 and selection["gearFocus"]
               and selection["selectedGear"] == ids[blueprint] and selection["activeSlotIndex"] == target["index"]
               and BASE["worn_by_blueprint"](selection) == worn and selection["tick"] == original["tick"]
               and selection["purse"] == original["purse"] and selection["confirm"] is None, selection)
        verify_painted_details(blueprint, ids[blueprint], title, stats, facts, label)
        snap(f"gear-details-{label}")
    print("Verified three selected gear views. Screens:", ROOT / "screens", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check-fixture", action="store_true", help="Verify the archived seed without starting the editor")
    args = parser.parse_args()
    receipt, source, metadata = BASE["fixture"]()
    if args.check_fixture:
        print(json.dumps({"archive": str(source), "files": receipt["files"], "save": metadata}, indent=2))
        return
    before = call("final-environment", "gear-details-environment-before")
    expect(not before["playing"] and not before["changing"] and before["saveRoot"] is None and not before["sceneDirty"], before)
    ordinary = BASE["ordinary_quick_saves"]()
    (ROOT / "gear-details-ordinary-saves-before.json").write_text(json.dumps(ordinary, indent=2) + "\n")
    try:
        replay(receipt, source)
    finally:
        stop("gear-details-cleanup")
        after = call("final-environment", "gear-details-environment-after")
        expect(before == after, (before, after))
        BASE["fixture"]()
        current = BASE["ordinary_quick_saves"]()
        changed = sorted(path for path in ordinary.keys() | current.keys() if ordinary.get(path) != current.get(path))
        (ROOT / "gear-details-ordinary-saves-after.json").write_text(
            json.dumps({"count": len(current), "changed": changed}, indent=2) + "\n")
        expect(not changed, ("Ordinary saves changed", changed))


if __name__ == "__main__":
    main()
