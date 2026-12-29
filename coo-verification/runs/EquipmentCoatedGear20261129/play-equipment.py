"""Capture the actual Equipment ledger in a private GameBootstrap Continue."""
import argparse
from collections import deque
import hashlib
import json
from pathlib import Path
import time

from helpers import archive, enter_game, keys, snap, stop
from play_helpers import ROOT, call

SOURCE = ROOT.with_name("PeatWorksSupply20261129") / "archives/AuthorizedRepaired/receipt.json"
ZONE = "Overworld.17.7.0"
WORN = {"Dagger", "Buckler", "Cloak"}
SPARES = {"Greatsword", "LeatherArmor", "Torch"}
ARROWS = (
    ("UpArrow", 0, -1), ("DownArrow", 0, 1), ("LeftArrow", -1, 0), ("RightArrow", 1, 0),
)


def expect(condition, detail):
    if not condition:
        raise RuntimeError(detail)


def fixture():
    receipt = json.loads(SOURCE.read_text())
    directory = Path(receipt["archive"]).resolve(strict=True)
    expect(directory == SOURCE.parent / receipt["game"], directory)
    expect(set(receipt["files"]) == {"Quick.json", "Quick.sav.gz", "Quick.json.bak", "Quick.sav.gz.bak"}, receipt)
    for name, expected in receipt["files"].items():
        with (directory / name).open("rb") as stream:
            actual = hashlib.file_digest(stream, "sha256").hexdigest()
        expect(actual == expected, f"Archive SHA-256 differs for {name}")
    metadata = json.loads((directory / "Quick.json").read_text())
    expect(metadata["GameID"] == receipt["game"] and metadata["ActiveZoneID"] == ZONE and metadata["Turn"] == 5980,
           metadata)
    return receipt, directory, metadata


def ordinary_quick_saves():
    support = Path.home() / "Library/Application Support"
    roots = (support / "DefaultCompany/caves-of-ooo", support / "com.DefaultCompany.2D-URP")
    pins = {}
    for root in roots:
        for path in sorted(root.rglob("Quick.*")):
            if path.is_file():
                with path.open("rb") as stream:
                    pins[str(path)] = hashlib.file_digest(stream, "sha256").hexdigest()
    return pins


def state(label=None):
    return call("equipment-live-state", label)


def worn_by_blueprint(observation):
    return {item["blueprint"]: item for item in observation["worn"] if item["blueprint"] in WORN}


def visible(observation, *words):
    return [label for label in observation["labels"]
            if all(word.casefold() in label.casefold() for word in words)]


def gear_items(observation):
    return [row for row in observation["gear"] if row["id"] is not None]


def open_equipment():
    keys("I")
    opened = state()
    expect(opened["open"] and opened["mode"] == "InventoryOpen" and opened["panel"] == 0
           and not opened["gearFocus"], opened)
    return opened


def body_path(observation, target):
    slots = observation["slots"]
    start = observation["activeSlotIndex"]
    expect(start < len(slots) and all(slot["grid"] is not None for slot in slots), observation)
    pending = deque([(start, [])])
    seen = {start}
    while pending:
        index, path = pending.popleft()
        if index == target:
            return path
        x, y = slots[index]["grid"]
        for key, dx, dy in ARROWS:
            choices = []
            for slot in slots:
                sx, sy = slot["grid"]
                if sx < 0:
                    continue
                ahead = (sx - x) * dx + (sy - y) * dy
                if ahead > 0:
                    aside = abs((sx - x) * dy - (sy - y) * dx)
                    choices.append((100 * ahead + aside, slot["index"]))
            if not choices:
                continue
            _, next_index = min(choices)
            if next_index not in seen:
                seen.add(next_index)
                pending.append((next_index, path + [key]))
    raise RuntimeError(("Could not reach the exact body slot with arrows", start, target, slots))


def choose_body(blueprint):
    observation = state()
    slots = [slot for slot in observation["slots"] if slot["blueprint"] == blueprint]
    expect(len(slots) == 1 and not observation["gearFocus"], observation)
    target = slots[0]
    path = body_path(observation, target["index"])
    if path:
        keys(*path)
    selected = state("equipment-03-hand-selected")
    expect(not selected["gearFocus"] and selected["activeSlotIndex"] == target["index"]
           and selected["slots"][target["index"]]["id"] == target["id"], selected)
    return selected, target


def choose_gear(blueprint):
    observation = state()
    rows = gear_items(observation)
    alternatives = [i for i, row in enumerate(rows) if row["blueprint"] == blueprint]
    current = next((i for i, row in enumerate(rows) if row["id"] == observation["selectedGear"]), None)
    expect(observation["gearFocus"] and len(alternatives) == 1 and current is not None, observation)
    count = alternatives[0] - current
    if count:
        keys(*(["DownArrow" if count > 0 else "UpArrow"] * abs(count)))
    selection = state()
    expect(selection["selectedBlueprint"] == blueprint and selection["gearFocus"], selection)
    return selection


def replay(receipt, directory, supply_spares):
    enter_game(directory, receipt["files"], ZONE, "equipment")
    start = state("equipment-00-earned-continue")
    expected_worn = worn_by_blueprint(start)
    expect(start["tick"] == 5980 and start["at"] == [56, 4] and start["purse"] == 16
           and set(expected_worn) == WORN, start)

    open_equipment()
    native = state("equipment-01-original-body-map")
    expect(visible(native, "BODY", "EQUIPMENT") and visible(native, "AVAILABLE GEAR")
           and all(visible(native, word.lower()) for word in WORN), native)
    snap("01-original-dagger-buckler-and-cloak")
    keys("Escape")
    expect(not state()["open"], "Equipment should close to the same world.")

    existing = {row["blueprint"] for row in start["pack"]} & SPARES
    if not existing and supply_spares:
        provided = call("equipment-supplied-spares", "equipment-02-controlled-spares")
        expect({row["BlueprintName"] for row in provided["spares"]} == SPARES, provided)
        print(provided["note"], flush=True)
    else:
        expect(existing == SPARES, "The save holds no three suitable spares. Use --supply-spares for the controlled fixture.")
    open_equipment()
    all_gear = state("equipment-02-all-gear")
    expect(SPARES <= {item["blueprint"] for item in gear_items(all_gear)}
           and worn_by_blueprint(all_gear) == expected_worn and all_gear["tick"] == start["tick"], all_gear)
    snap("02-all-spare-gear")

    selected, hand = choose_body("Dagger")
    expect(hand["type"] == "Hand" and selected["tick"] == start["tick"], hand)
    keys("F")
    filtered = state("equipment-04-fits-selected-hand")
    choices = {item["blueprint"] for item in gear_items(filtered)}
    expect(not filtered["gearFocus"] and filtered["fitsOnly"] and visible(filtered, "Fits selected slot")
           and {"Greatsword", "Torch"} <= choices and "LeatherArmor" not in choices
           and all(item["fits"] for item in gear_items(filtered))
           and filtered["tick"] == start["tick"], filtered)

    event = call("equipment-hover", "equipment-05-queued-pointer")
    for _ in range(12):
        hovered = state()
        expect(hovered["open"] and hovered["panel"] == 0, hovered)
        if hovered["gearFocus"] and hovered["selectedGear"] == event["torch"]:
            break
        time.sleep(0.2)
    else:
        raise RuntimeError(("Pointer did not select the exact gear row in Equipment", event, hovered))
    light = state("equipment-05-pointer-enters-available-gear")
    expect(light["mouse"]["name"] == "EquipmentGearDensity20261129Mouse"
           and not light["mouse"]["pressed"] and light["confirm"] is None and not light["equipPopup"]
           and light["tick"] == start["tick"], light)
    expect(visible(light, "Replaces", "dagger") and not visible(light, "Replaces", "buckler")
           and worn_by_blueprint(light) == expected_worn,
           light)
    expect(not any(label.strip().lower().startswith(("selected ", "wearing ")) for label in light["labels"]),
           "The body map still showed the removed summary panel.")
    snap("03-pointer-keeps-equipment-and-previews-torch")

    preview = choose_gear("Greatsword")
    greatsword_id = preview["selectedGear"]
    expect(visible(preview, "Damage") and visible(preview, "Replaces", "dagger", "buckler")
           and worn_by_blueprint(preview) == expected_worn and preview["tick"] == start["tick"], preview)
    state("equipment-06-greatsword-before-confirm")
    snap("04-two-handed-inline-comparison")

    keys("Enter")
    confirmation = state("equipment-07-exact-displacement-confirmation")
    pending = confirmation["confirm"]
    expect(pending is not None and pending["candidate"] == greatsword_id and pending["target"] == hand["id"]
           and {(entry["part"], entry["item"]) for entry in pending["replacements"]} ==
           {(expected_worn[name]["partId"], expected_worn[name]["id"]) for name in ("Dagger", "Buckler")}
           and worn_by_blueprint(confirmation) == expected_worn and confirmation["tick"] == start["tick"], confirmation)
    snap("05-confirm-both-exact-replacements")

    keys("Escape")
    cancelled = state("equipment-08-cancel-keeps-current")
    expect(cancelled["confirm"] is None and worn_by_blueprint(cancelled) == expected_worn
           and cancelled["tick"] == start["tick"], cancelled)
    if cancelled["equipPopup"]:
        keys("Escape")
        cancelled = state("equipment-08-returned-to-available-gear")
        expect(not cancelled["equipPopup"] and cancelled["open"] and cancelled["panel"] == 0, cancelled)
    # The second Enter after reopening the confirmation is the actual native equip.
    if not cancelled["gearFocus"]:
        keys("Space")
    choose_gear("Greatsword")
    keys("Enter")
    pending = state()["confirm"]
    expect(pending is not None and pending["candidate"] == greatsword_id, pending)
    if not pending["yes"]:
        keys("LeftArrow")
    keys("Enter")
    equipped = state("equipment-09-committed-by-keyboard")
    both_hands = [slot for slot in equipped["worn"] if slot["id"] == greatsword_id]
    pack_ids = {item["id"] for item in equipped["pack"]}
    expect(equipped["open"] and equipped["panel"] == 0 and equipped["confirm"] is None
           and {slot["partId"] for slot in both_hands} == {expected_worn[name]["partId"] for name in ("Dagger", "Buckler")}
           and {expected_worn[name]["id"] for name in ("Dagger", "Buckler")} <= pack_ids
           and greatsword_id not in pack_ids and worn_by_blueprint(equipped).get("Cloak") == expected_worn["Cloak"]
           and equipped["purse"] == 16 and equipped["zone"] == ZONE and equipped["at"] == [56, 4], equipped)
    snap("06-greatsword-equipped-on-both-hands")
    keys("Escape")
    closed = state("equipment-10-world-after-equip")
    expect(not closed["open"] and closed["tick"] == start["tick"], closed)
    keys("F5")
    fork = json.loads((ROOT / "equipment-fork.json").read_text())["data"]["result"]
    slot = Path(fork["target"])
    for _ in range(30):
        changed_save = hashlib.sha256((slot / "Quick.sav.gz").read_bytes()).hexdigest() != receipt["files"]["Quick.sav.gz"]
        changed_header = hashlib.sha256((slot / "Quick.json").read_bytes()).hexdigest() != receipt["files"]["Quick.json"]
        if changed_save and changed_header:
            break
        time.sleep(0.2)
    else:
        raise RuntimeError("Native quicksave did not write the equipped private slot.")
    saved = archive("EquipmentFinalLayout", "equipment-fork.json", closed["tick"])
    stop("equipment-after-save")
    enter_game(Path(saved["archive"]), saved["files"], ZONE, "equipment-reload")
    open_equipment()
    restored = state("equipment-11-fresh-continue")
    expect(restored["tick"] == closed["tick"] and restored["worn"] == equipped["worn"]
           and restored["pack"] == equipped["pack"] and restored["panel"] == 0
           and not restored["gearFocus"], restored)
    print("Normal keyboard equip and fresh Continue verified. Screens:", ROOT / "screens", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--supply-spares", action="store_true", help="Add one authored Greatsword, LeatherArmor and unlit Torch to the private player")
    parser.add_argument("--check-fixture", action="store_true", help="Verify the four archived files without starting the editor")
    args = parser.parse_args()
    receipt, directory, metadata = fixture()
    if args.check_fixture:
        print(json.dumps({"archive": str(directory), "files": receipt["files"], "save": metadata}, indent=2))
        return
    before = call("final-environment", "equipment-environment-before")
    expect(not before["playing"] and not before["changing"] and before["saveRoot"] is None and not before["sceneDirty"], before)
    ordinary_saves = ordinary_quick_saves()
    (ROOT / "equipment-ordinary-saves-before.json").write_text(json.dumps(ordinary_saves, indent=2) + "\n")
    try:
        replay(receipt, directory, args.supply_spares)
    finally:
        stop("equipment-cleanup")
        after = call("final-environment", "equipment-environment-after")
        expect(before == after, (before, after))
        fixture()
        current = ordinary_quick_saves()
        changed = sorted(path for path in ordinary_saves.keys() | current.keys() if ordinary_saves.get(path) != current.get(path))
        (ROOT / "equipment-ordinary-saves-after.json").write_text(
            json.dumps({"count": len(current), "changed": changed}, indent=2) + "\n")
        expect(not changed, ("Ordinary saves changed", changed))


if __name__ == "__main__":
    main()
