import gzip
import importlib.util
from pathlib import Path

root = Path(__file__).resolve().parent
helper = root.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
p.SOURCE = root.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json"
receipt = p.read_json(p.SOURCE)
archive = Path(receipt["archive"])
checkpoint = p.read_json(archive / "Quick.json")
p.expect(p.pins(archive) == receipt["files"], "Backup changed before verification")
p.fixture = lambda: (receipt, archive, checkpoint)
p.ROOT = root
run = p.PackagedRun(root.parent.parent / "builds/mac-ed94d537-20261129")
run.input = root.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()
result = {"turn": checkpoint["Turn"], "activeZone": checkpoint["ActiveZoneID"], "level": checkpoint["PlayerLevel"]}
try:
    run.launch("latest")
    result["continuedLatestSave"] = True
    run.keys("I")
    run.screenshot("latest-03-equipment", contains=("body equipment", "available gear"))
    result["equipmentScreenOpened"] = True
    run.keys("Escape", "F4")
    run.screenshot("latest-04-journal", contains=("route journal", "start recording here"))
    result["routeJournalOpened"] = True
    run.keys("Escape", "X")
    run.screenshot("latest-05-skills", contains=("skills field manual",))
    run.keys(*(["E"] * 7))
    hydromancy = run.screenshot("latest-06-hydromancy", contains=("drench lob", "undertow", "quench", "already learned"))
    result["hydromancyScreenOpened"] = True
    result["hydromancyAlreadyLearnedWithGearEquipped"] = "gear rank" in hydromancy
    run.keys("Down", "Down", "Down", "Down")
    power = run.screenshot("latest-07-quench", contains=("quench",))
    result["hydromancyPowerScreenOpened"] = True
    print("Hydromancy:", hydromancy, "\nQuench:", power, flush=True)
    run.keys("Escape")
    p.expect(p.pins(run.slot) == receipt["files"], "Browsing unexpectedly wrote the private save")
    run.keys("F5")

    def rewrite_finished():
        quick = run.slot / "Quick.json"
        if not quick.is_file() or p.digest(quick) == receipt["files"]["Quick.json"]:
            return False
        revised = p.read_json(quick)
        return revised if revised["SaveTimestampUtc"] != checkpoint["SaveTimestampUtc"] else False

    updated = p.until(rewrite_finished, "The private F5 save did not finish")
    p.expect((updated["GameID"],updated["Turn"],updated["ActiveZoneID"],updated["HPSummary"],updated["PlayerLevel"]) ==
             (checkpoint["GameID"],checkpoint["Turn"],checkpoint["ActiveZoneID"],checkpoint["HPSummary"],checkpoint["PlayerLevel"]),updated)
    with gzip.open(run.slot / "Quick.sav.gz", "rb") as file:
        while file.read(1024 * 1024):
            pass
    result["privateSaveRoundTrip"] = True
    run.stop()
    run.launch("resaved")
    run.keys("I")
    run.screenshot("resaved-03-equipment", contains=("body equipment", "available gear"))
    result["continuedPrivateResave"] = True
finally:
    try:
        run.stop()
    finally:
        run.restore()
    p.write_json(run.output / "latest-save-proof.json", result)
print("Latest save verification complete:", run.output, flush=True)
