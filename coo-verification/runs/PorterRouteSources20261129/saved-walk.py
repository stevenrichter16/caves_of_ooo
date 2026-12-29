import importlib.util
from pathlib import Path
import re
import subprocess
import sys
import shutil

work = Path(__file__).resolve().parent
helper = work.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
package = Path(sys.argv[1]).resolve(strict=True)
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(package / "CavesOfOoo.app")], check=True)
source = work.with_name("FasterPorterWalk20261129") / "fixture"
fixture = next(source.iterdir())
p.SOURCE = source
p.ROOT = work

def replay(archive, label, exercise):
    hashes = p.pins(archive)
    receipt = {"game": archive.name, "archive": str(archive), "files": hashes}
    p.fixture = lambda: (receipt, archive, p.read_json(archive / "Quick.json"))
    run = p.PackagedRun(package)
    run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
    run.geometry_source = helper.parent / "equipment-ocr.swift"
    run.verify_package()
    run.protect()
    try:
        run.launch(label)
        exercise(run)
    finally:
        try:
            run.stop()
        finally:
            run.restore()
    return str(run.output)

def saved(run):
    run.keys("Left", "F4")
    run.screenshot("01-start", contains=("route journal", "start recording here"))
    run.keys("Enter", "Up", "Left", "Up", "Up", "Right", "Right", "F4")
    run.screenshot("02-finish", contains=("route journal", "finish and name this route"))
    run.keys("Down", "Down", "Enter")
    run.screenshot("03-name", contains=("name this route",))
    run.keys("R", "I", "D", "G", "E", "Enter")
    run.keys("Left", "Left", "Down", "Down", "Right", "Down", "Right")
    run.keys("C", "Period", "Down", "Down", "Enter", "Enter")
    run.screenshot("04-standard-and-named", contains=("clay loading marker", "hire porter via ridge"),
                   excludes=("hire porter for faster walk",))
    run.keys("Down")
    run.screenshot("05-selected-named", contains=("hire porter via ridge", "walking turns"))
    run.keys("Enter", "Period", "C", "Period")
    run.screenshot("05-booked", contains=("cancel delivery", "takes the packed clay box"))
    run.keys("Escape")
    old = p.pins(run.slot)
    run.keys("F5")
    p.until(lambda: p.pins(run.slot) != old, "The private in-transit save was not written")
    run.stop()
    run.launch("in-transit")
    run.keys(*(["Period"] * 22))
    run.screenshot("06-delivered", contains=("reached the receiving shelf",))
    old = p.pins(run.slot)
    run.keys("F5")
    p.until(lambda:p.pins(run.slot) != old, "The delivered private save was not written")
    destination = work / "saved-delivered" / fixture.name
    shutil.copytree(run.slot, destination)
    p.expect(p.pins(destination) == p.pins(run.slot), "Delivery archive differs")
    print("Saved route native delivery", p.read_json(destination / "Quick.json")["Turn"], flush=True)

def current_player(run):
    run.keys("I")
    run.screenshot("equipment", contains=("body equipment", "available gear"))
    run.keys("Escape", "F4")
    run.screenshot("journal", contains=("route journal",))

tested = replay(fixture, "saved-walk", saved)
backup_path = work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json"
backup = p.read_json(backup_path)
p.expect(p.pins(Path(backup["original"])) == backup["files"], "Original save differs from its backup")
player = replay(Path(backup["archive"]), "player-copy", current_player)
p.expect(p.pins(Path(backup["original"])) == backup["files"], "Original save changed")
p.write_json(package / "verification.json", {"commit":p.read_json(package/"build-report.json")["commit"],
    "nativeRecordedWalkAndDelivery":tested, "latestSaveCopiedContinue":player, "originalSaveMatches":True})
print("Native checks complete", tested, player, flush=True)
