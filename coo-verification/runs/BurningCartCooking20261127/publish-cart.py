
import hashlib
import json
from pathlib import Path
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).resolve().parent
results = run.parent.parent / "results"
target = Path("/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/BurningCartCooking20261127")

def observation(name):
    return json.loads((run / (name + ".json")).read_text())["data"]["result"]

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def tests(name):
    path = results / ("overturned-cart-" + name + "-20261127.xml")
    suite = ET.parse(path).getroot()
    return {
        "file": path.name,
        "sha256": sha(path),
        "total": int(suite.get("total")),
        "passed": int(suite.get("passed")),
        "failed": int(suite.get("failed")),
        "failed_names": [row.get("fullname") for row in suite.iter("test-case") if row.get("result") == "Failed"],
    }

stages = [
    "bought-continue", "paid-food-and-torch", "south-wild-generated", "ready-for-ordinary-ignition",
    "equipped-earned-torch", "ordinary-cart-ignition", "pack-cook-preview", "world-cook-preview",
    "just-cooked-over-cart", "cooked-fresh-continue", "burning-fresh-continue",
    "waiting-for-burn-1", "doused-cart", "doused-cook-menu", "cold-cart-refused",
]
observations = {stage: observation(stage) for stage in stages if (run / (stage + ".json")).is_file()}
assert all(stage in observations for stage in stages[:12])
assert all(observations["cooked-fresh-continue"][key] == observations["just-cooked-over-cart"][key] for key in ("zone", "x", "y", "tick", "hp", "drams", "pack", "equipped", "carts"))
assert observations["waiting-for-burn-1"]["carts"] == []
assert any(e["ID"]=="9881" for e in observations["waiting-for-burn-1"]["pack"])
archives = {}
for p in sorted((run / "archives").glob("*/receipt.json")):
    info = json.loads(p.read_text())
    path = Path(info["archive"])
    assert all(sha(path / name) == value for name, value in info["files"].items()), path
    archives[p.parent.name] = info
guard = json.loads((run / "guard-after.json").read_text())
assert all(not group["changed"] for group in guard.values())
test_runs = {name: tests(name) for name in ("cooking-red", "cooking-final", "cooking-green", "existing-reader-control")}
assert test_runs["cooking-final"]["passed"] == test_runs["cooking-final"]["total"] and test_runs["cooking-final"]["failed"] == 0
assert set(test_runs["cooking-green"]["failed_names"]) == set(test_runs["existing-reader-control"]["failed_names"])
target.mkdir(exist_ok=True)
pictures = {}
for p in sorted((run / "screens").glob("0*.png")):
    shutil.copy2(p, target / p.name)
    pictures[p.name] = sha(target / p.name)
output = {"observations": observations, "archives": archives, "screenshots": pictures, "tests": test_runs, "preservation": guard}
(target / "observations.json").write_text(json.dumps(output, indent=2, sort_keys=True) + "\n")
print(len(observations), len(archives), len(pictures))
