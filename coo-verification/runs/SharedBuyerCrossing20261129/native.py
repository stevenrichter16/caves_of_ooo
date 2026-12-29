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
package = work.parents[1] / "builds/mac-e270beeb-20261129"
source = next((work / "fixture").iterdir())
receipt = {"archive": str(source), "game": source.name, "files": p.pins(source)}
branch = sys.argv[1]
p.expect(branch in {"intact", "opened"}, "Unknown control branch")
p.ROOT = work
p.SOURCE = work / "setup.json"
p.fixture = lambda: (receipt, source, p.read_json(source / "Quick.json"))
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(package / "CavesOfOoo.app")], check=True)
run = p.PackagedRun(package)
run.input = work.with_name("StandaloneMac4d4b20261129") / "route-input"
run.geometry_source = helper.parent / "equipment-ocr.swift"
run.verify_package()
run.protect()
sample_root = work / "samples"
sample_root.mkdir(exist_ok=True)

def sample(label):
    previous = (run.slot / "Quick.sav.gz").stat().st_mtime_ns
    run.keys("F5")
    p.until(lambda: (run.slot / "Quick.sav.gz").stat().st_mtime_ns != previous, "Checkpoint did not advance", seconds=6)
    turn = p.read_json(run.slot / "Quick.json")["Turn"]
    file = sample_root / f"{branch}-{turn:04d}-{label}.sav.gz"
    shutil.copyfile(run.slot / "Quick.sav.gz", file)
    print("Sample", branch, label, turn, flush=True)
    return turn

try:
    run.launch(branch)
    run.keys("Up")
    run.screenshot(f"01-{branch}-before")
    run.keys("Up" if branch == "opened" else "Period")
    run.screenshot(f"02-{branch}-decision")
    run.keys("Down", "Right", "Down", "Down")
    run.screenshot(f"03-{branch}-clear-view")
    start = sample("decision")
    for step in range(1, 62):
        run.keys("Period")
        if 3 <= step <= 40 or step % 3 == 0:
            turn = sample("watch")
            if str(turn) in sys.argv[2:]:
                run.screenshot(f"watch-{turn}")
    run.screenshot(f"04-{branch}-finished")
    before = p.digest(run.slot / "Quick.sav.gz")
    run.keys("F5")
    p.until(lambda: p.digest(run.slot / "Quick.sav.gz") != before, "Finish missing", seconds=6)
    end = work / f"{branch}-finish" / source.name
    shutil.copytree(run.slot, end)
    run.stop()
    run.launch(f"{branch}-reload")
    run.screenshot(f"05-{branch}-continued")
    sample("continued")
finally:
    try:
        run.stop()
    finally:
        run.restore()

backup = p.read_json(work.parent.parent / "checkpoints/before-rainward-update-turn-44140/receipt.json")
p.expect(p.pins(Path(backup["original"])) == backup["files"], "The user's original save changed")
(work / f"latest-{branch}.txt").write_text(run.output.name + "\n")
print("Completed", branch, run.output, flush=True)
