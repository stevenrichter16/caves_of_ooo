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
p.SOURCE = work / "fixture-terms.txt"
seed = next((work / "fixture").iterdir())
source = Path(sys.argv[2]) if len(sys.argv) > 2 else seed
receipt = {"game": source.name, "archive": str(source), "files": p.pins(source)}
p.fixture = lambda: (receipt, source, p.read_json(source / "Quick.json"))
run = p.PackagedRun(package)
run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()

def archive(label):
    before = p.pins(run.slot)
    run.keys("F5")
    p.until(lambda: p.pins(run.slot) != before, "Could not save in private folder")
    destination = work / label / source.name
    shutil.copytree(run.slot, destination)
    p.expect(p.pins(destination) == p.pins(run.slot), "Checkpoint copy changed")
    print("Checkpoint", destination, p.read_json(destination / "Quick.json")["Turn"], flush=True)

try:
    run.launch("forge")
    delta = p.SOURCE.read_text().splitlines()[0]
    aim = {"0,-1":"Up", "0,1":"Down", "-1,0":"Left", "1,0":"Right",
           "-1,-1":"Y","1,-1":"U","-1,1":"B","1,1":"N"}[delta]
    print("Ready, aim", aim, run.output, flush=True)
    for line in sys.stdin:
        fields = line.split()
        if not fields: continue
        if fields[0] == "quit": break
        try:
            if fields[0] == "aim": run.keys("C", aim)
            elif fields[0] == "snap":
                run.screenshot(fields[1])
                print((run.output / (fields[1] + ".txt")).read_text(), flush=True)
            elif fields[0] == "save": archive(fields[1])
            else: run.keys(*fields)
        except Exception as error:
            print("Input:",error, flush=True)
finally:
    try:
        run.stop()
    finally:
        run.restore()
