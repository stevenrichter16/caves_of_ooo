"""Check the published status build with the separately verified private Peat Works save."""
import importlib.util
import json
import subprocess
import sys
import time
from pathlib import Path

root = Path(__file__).resolve().parent
previous = root.with_name("EquipmentPlacement20261129") / "packaged-equipment.py"
spec = importlib.util.spec_from_file_location("packaged_equipment", previous)
package_checks = importlib.util.module_from_spec(spec)
spec.loader.exec_module(package_checks)
checkpoints = [path for path in (root / "checkpoints").iterdir() if path.is_dir()]
assert len(checkpoints) == 1, checkpoints
source = checkpoints[0]
metadata = package_checks.read_json(source / "Quick.json")
assert metadata["GameID"] == source.name and metadata["Turn"] == 5980 and metadata["ActiveZoneID"] == "Overworld.17.7.0"
receipt = {"archive": str(source), "game": source.name, "files": package_checks.pins(source)}
receipt_path = root / "packaged-fixture.json"
package_checks.write_json(receipt_path, receipt)
package_checks.fixture = lambda: (receipt, source, metadata)
package_checks.SOURCE = receipt_path
package_checks.ROOT = root

run = package_checks.PackagedRun(Path(sys.argv[1]))
run.verify_package()
run.protect()
try:
    run.launch("status")
    run.screenshot("status-03-restored-burning", contains=("st burning", "set ablaze"))
    window = subprocess.check_output([str(run.input), "window", str(run.process.pid), str(run.executable)], text=True).strip()
    for index in range(12):
        target = run.output / f"motion-{index:02d}.png"
        subprocess.run(["/usr/sbin/screencapture", "-x", "-l", window, str(target)], check=True)
        time.sleep(.073)
    assert package_checks.pins(run.slot) == receipt["files"]
    package_checks.write_json(run.output / "status-proof.json", {
        "continuedTurn": metadata["Turn"], "zone": metadata["ActiveZoneID"],
        "visibleBurning": True, "nativeMotionFrames": 12, "statusScreenshot": str(run.output / "status-03-restored-burning.png")
    })
finally:
    try:
        run.stop()
    finally:
        run.restore()
print(f"Packaged active status verified. Evidence: {run.output}", flush=True)
