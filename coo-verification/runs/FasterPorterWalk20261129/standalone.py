from pathlib import Path
import importlib.util
import shutil
import sys
import time

work = Path(__file__).resolve().parent
helper = work.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", helper)
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)
app = work.parent.parent / "builds/mac-faster-porter-20261129"
seed = next((work / "fixture").iterdir())
slot = Path(sys.argv[1]) if len(sys.argv) > 1 else seed
location = "resumed" if slot != seed else "faster-walk"
assert slot.name == seed.name and slot.is_dir()
fixture = {"game": slot.name, "archive": str(slot), "files": p.pins(slot)}
p.fixture = lambda: (fixture, slot, p.read_json(slot / "Quick.json"))
p.SOURCE = work / "fixture-terms.txt"
p.ROOT = work
verification = p.read_json(app.parent / "mac-ed94d537-20261129/input-pins.json")
for line in (work / "runtime-pins.txt").read_text().splitlines():
    digest, rel = line.split(maxsplit=1)
    verification["pins"][rel] = digest
verification["commit"] = p.read_json(app / "build-report.json")["commit"]
old = app.parent / "mac-ed94d537-20261129/CavesOfOoo.app"
verification["retainedApps"][str(old)] = p.pins(old)
p.write_json(app / "input-pins.json", verification)
run = p.PackagedRun(app)
run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()
try:
    run.launch(location)
    print("Ready", run.output, flush=True)
    counter = 0
    for line in sys.stdin:
        counter += 1
        fields = line.split()
        if not fields:
            continue
        try:
            if fields[0] == "quit":
                break
            if fields[0] == "save":
                current = p.pins(run.slot)
                run.keys("F5")
                p.until(lambda: p.pins(run.slot) != current, "F5 did not write this isolated save")
                path = work / "checkpoints" / fields[1] / slot.name
                shutil.copytree(run.slot, path)
                assert p.pins(path) == p.pins(run.slot)
                print("Archived", path, p.read_json(path / "Quick.json")["Turn"], flush=True)
            elif fields[0] == "snap":
                run.screenshot(fields[1])
                print((run.output / (fields[1] + ".txt")).read_text(), flush=True)
            else:
                run.keys(*fields)
                print("Keys sent", counter, flush=True)
        except Exception as error:
            print("Input failed:",error, flush=True)
finally:
    try:
        run.stop()
    finally:
        run.restore()
