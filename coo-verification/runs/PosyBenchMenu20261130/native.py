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
label = sys.argv[2] if len(sys.argv) > 2 else "merchant"
source = next((work / label).iterdir())
receipt = {"archive": str(source), "game": source.name, "files": p.pins(source)}
p.ROOT = work
p.SOURCE = work / "native-setup.json"
setup = p.read_json(p.SOURCE).get(label, {})
p.fixture = lambda: (receipt, source, p.read_json(source / "Quick.json"))
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(package / "CavesOfOoo.app")], check=True)
run = p.PackagedRun(package)
run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()

def archive(label):
    before = (run.slot / "Quick.sav.gz").stat().st_mtime_ns
    run.keys("F5")
    p.until(lambda: (run.slot / "Quick.sav.gz").stat().st_mtime_ns != before, "Private F5 did not arrive")
    destination = work / label / source.name
    shutil.copytree(run.slot, destination)
    p.expect(p.pins(destination) == p.pins(run.slot), "The archived checkpoint changed")
    tick = p.read_json(destination / "Quick.json")["Turn"]
    print("Checkpoint", label, tick, flush=True)
    return tick

try:
    run.launch(source.parent.name)
    print("READY", setup, flush=True)
    for raw in sys.stdin:
        command = raw.split()
        if not command: continue
        if command[0] == "quit": break
        if command[0] == "snap":
            run.screenshot(command[1])
            print((run.output / (command[1]+".txt")).read_text(), flush=True)
        elif command[0] == "save":
            archive(command[1])
        elif command[0] == "relaunch":
            run.stop()
            run.launch(command[1])
            print("RELAUNCHED", command[1], flush=True)
        elif command[0] == "path":
            run.keys(*setup["steps"])
        elif command[0] == "buyer-path":
            run.keys(*setup["toBuyer"])
        elif command[0] == "wait":
            count = int(command[1])
            if not 1 <= count <= 50: raise ValueError("Use one to fifty turns.")
            run.keys(*(["Period"] * count))
        elif command[0] == "aim":
            run.keys("C", setup["aim"])
        else:
            run.keys(*command)
finally:
    try:
        run.stop()
    finally:
        run.restore()
backup = p.read_json(work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json")
p.expect(p.pins(Path(backup["original"])) == backup["files"], "The user's original save changed")
print("Complete:", run.output, flush=True)
