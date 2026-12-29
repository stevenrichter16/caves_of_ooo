import importlib.util
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
helper = root.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
checkpoints = root.with_name("SoftFooting20261129") / "site-save"
slots = [path for path in checkpoints.iterdir() if path.is_dir()]
assert len(slots) == 1
slot = slots[0]
metadata = p.read_json(slot / "Quick.json")
assert metadata["Turn"] == 3435 and metadata["ActiveZoneID"] == "Overworld.17.7.0"
fixture = {"archive": str(slot), "game": slot.name, "files": p.pins(slot)}
p.SOURCE = root / "source.json"
p.write_json(p.SOURCE, fixture)
p.fixture = lambda: (fixture, slot, metadata)
p.ROOT = root
run = p.PackagedRun(Path(sys.argv[1]))
run.input = root / "route-input"
run.verify_package()
run.protect()
try:
    run.launch("peat")
    run.screenshot("peat-03-soft-footing", contains=("soft peat",))
    run.keys("F4")
    run.screenshot("route-01-journal", contains=("route journal", "start recording here"))
    run.keys("Enter")
    run.keys("Down")
    run.keys("F4")
    run.screenshot("route-02-recorded-step", contains=("recording", "finish and name this route"))
    run.keys("Down", "Down", "Enter")
    run.screenshot("route-03-name", contains=("name this route",))
    run.keys("T", "R", "A", "C", "K", "Enter", "F4")
    run.screenshot("route-04-saved", contains=("route journal", "track", "start recording here"),
                   excludes=("finish and name this route",))
    assert p.pins(run.slot) == fixture["files"]
    p.write_json(run.output / "smoke.json", {"continueTurn": 3435, "visibleSoftPeat": True,
                                           "recordedAndNamedRoute": "track", "savesReadOnly": True})
finally:
    try:
        run.stop()
    finally:
        run.restore()
print("Standalone Continue, walking, and route recording verified. Evidence:", run.output, flush=True)
