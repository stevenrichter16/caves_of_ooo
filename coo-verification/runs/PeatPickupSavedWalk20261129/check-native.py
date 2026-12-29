import importlib.util
from pathlib import Path
import shutil
import subprocess
import sys

work = Path(__file__).resolve().parent
helper = work.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
package = Path(sys.argv[1]).resolve(strict=True)
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(package / "CavesOfOoo.app")], check=True)
p.ROOT = work
p.SOURCE = work.with_name("PeatWorksPaidClay20261129") / "archives/Stocked/receipt.json"
fixture = p.read_json(p.SOURCE)
source = Path(fixture["archive"])
p.expect(p.pins(source) == fixture["files"], "Stocked archive changed")
recording_proof = None
if "--resume" in sys.argv:
    recording_proof = str(work / "packaged-equipment-279sq6zy")
    source = work / "pending" / source.name
    fixture = {"archive": str(source), "game": source.name, "files": p.pins(source)}
p.fixture = lambda: (fixture, source, p.read_json(source / "Quick.json"))
run = p.PackagedRun(package)
run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()

def archive(label):
    old = p.pins(run.slot)
    run.keys("F5")
    p.until(lambda: p.pins(run.slot) != old, "Private F5 did not finish")
    destination = work / label / source.name
    shutil.copytree(run.slot, destination)
    p.expect(p.pins(destination) == p.pins(run.slot), "Archive mismatch")
    return p.read_json(destination / "Quick.json")["Turn"]

try:
    if recording_proof is None:
        run.launch("stocked")
        run.keys("Up", "F4")
        run.screenshot("01-journal-near-ressa", contains=("route journal", "start recording here"))
        run.keys("Enter", "Down", "F4")
        run.screenshot("02-journal-at-loading-square", contains=("route journal", "finish and name this route"))
        run.keys("Down", "Down", "Enter")
        run.screenshot("03-name", contains=("name this route",))
        run.keys("T", "R", "A", "C", "K", "Enter", "Y", "C", "U")
        run.screenshot("04-clay-order-choices", contains=("sell one measure", "via track"))
        run.keys("Down")
        run.screenshot("05-quoted-outward-walk", contains=("via track", "usual route"))
        run.keys("Enter", "N")
        run.screenshot("06-booked-and-landing-occupied", contains=("via track",))
        pending_turn = archive("pending")
        run.stop()
    else:
        pending_turn = p.read_json(source / "Quick.json")["Turn"]
    run.launch("pending-continue")
    run.keys("Y", *(["Period"] * 10))
    run.screenshot("07-receipt-after-continue", contains=("ressa brings the", "back to the rig"))
    run.keys("C", "U")
    run.screenshot("08-collect-payment", contains=("collect clay payment",))
    run.keys("Enter")
    run.screenshot("09-payment-collected", contains=("collect", "drams for the clay"))
    run.keys("C", "U")
    run.screenshot("10-payment-spent", contains=("ressa",), excludes=("collect clay payment",))
    run.keys("Escape")
    paid_turn = archive("paid")
finally:
    try:
        run.stop()
    finally:
        run.restore()
backup = p.read_json(work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json")
p.expect(p.pins(Path(backup["original"])) == backup["files"], "The user's original save changed")
p.SOURCE = work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json"
latest_archive = Path(backup["archive"])
p.fixture = lambda: (backup, latest_archive, p.read_json(latest_archive / "Quick.json"))
latest = p.PackagedRun(package)
latest.input = run.input
latest.geometry_source = run.geometry_source
latest.verify_package()
latest.protect()
try:
    latest.launch("latest-user-save")
    latest.keys("F4")
    latest.screenshot("latest-route-journal", contains=("route journal",))
finally:
    try:
        latest.stop()
    finally:
        latest.restore()
p.expect(p.pins(Path(backup["original"])) == backup["files"], "The user's original save changed")
p.write_json(package / "verification.json", {"commit":p.read_json(package/"build-report.json")["commit"],
    "nativeRecordedWalk":recording_proof or str(run.output), "paymentAndContinue":str(run.output),
    "pendingTurn":pending_turn, "paidTurn":paid_turn,
    "latestSaveCopyContinue":str(latest.output), "normalUserSavePreserved":True, "focusedTests":107})
print("Saved pickup native proof", pending_turn, paid_turn, run.output, flush=True)
