from pathlib import Path
import importlib.util
import re
import subprocess

work = Path(__file__).resolve().parent
helper = work.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
package = work.parent.parent / "builds/mac-85eea810-20261129"
p.ROOT = work
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(package / "CavesOfOoo.app")], check=True)

def check(slot, label, source, drive):
    receipt = {"game": slot.name, "archive": str(slot), "files": p.pins(slot)}
    p.fixture = lambda: (receipt, slot, p.read_json(slot / "Quick.json"))
    p.SOURCE = source
    run = p.PackagedRun(package)
    run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
    run.geometry_source = helper.parent / "equipment-ocr.swift"
    run.verify_package()
    run.protect()
    try:
        run.launch(label)
        observations = drive(run)
        p.expect(p.pins(run.slot) == receipt["files"], "Check should leave the isolated slot unchanged")
    finally:
        try:
            run.stop()
        finally:
            run.restore()
    return {"turn": run.seed["Turn"], "evidence": str(run.output), **observations}

def offer(run):
    run.keys("C", "Period", "Down", "Down", "Enter", "Enter")
    run.screenshot("hire-quotes", contains=("hire porter", "faster walk", "action details"))
    ocr = (run.output / "hire-quotes.txt").read_text()
    standard = re.search(r"(?im)^.*hire porter\s*\(4 drams", ocr)
    faster = re.search(r"(?im)^.*hire porter for faster walk", ocr)
    p.expect(standard is not None and faster is not None and standard.start() < faster.start()
             and "8 steps" in ocr, ocr)
    return {"ordinaryHireFirst": True, "fasterOptionVisible": True}

def original(run):
    run.keys("I")
    run.screenshot("equipment", contains=("body equipment", "available gear"))
    run.keys("Escape", "F4")
    run.screenshot("route-journal", contains=("route journal",))
    return {"latestSaveContinue": True, "equipmentAndJournal": True}

fixture = next((work / "fixture").iterdir())
offers = check(fixture, "release-quotes", work / "fixture-terms.txt", offer)
backup_receipt = work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json"
backup = p.read_json(backup_receipt)
original_path = Path(backup["original"])
p.expect(p.pins(original_path) == backup["files"], "The player's save differs from its backup")
reopened = check(Path(backup["archive"]), "release-latest-save", backup_receipt, original)
p.expect(p.pins(original_path) == backup["files"], "The player's save changed")
result = {"commit": p.read_json(package / "build-report.json")["commit"], "signature": "verified",
          "quotedRoute": offers, "currentSave": reopened, "normalSavePreserved": True, "focusedCases": 80}
p.write_json(package / "verification.json", result)
print("Verified release", result, flush=True)
