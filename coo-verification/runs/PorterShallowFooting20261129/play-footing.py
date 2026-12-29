"""Compare the same earned Gleaners order before and after surface-water admission."""
import hashlib
import json
from pathlib import Path
import sys
import time

from helpers import archive, enter_game, keys, snap, stop
from play_helpers import ROOT, call

original = ROOT.with_name("PorterGritFooting20261128") / "source-pin.json"
zone = "Overworld.11.10.0"
tag = sys.argv[1]
assert tag in ("legacy", "dry", "candidate")
seed = json.loads(original.read_text())
source = Path(seed["archive"])
regular_path = Path.home() / "Library/Application Support"

def normal_saves():
    roots = [regular_path / name for name in ("DefaultCompany/caves-of-ooo", "com.DefaultCompany.2D-URP")]
    return {str(path): hashlib.sha256(path.read_bytes()).hexdigest()
            for root in roots for path in root.rglob("Quick.*") if path.is_file()}

def state(label):
    return call("footing-state", f"{tag}-{label}")

def same_order(first, latest):
    for key in ("worker", "workerHp", "wetWorker", "order", "fare", "box", "cargo", "shelf"):
        assert first[key] == latest[key], (key, first, latest)

before = call("final-environment", f"{tag}-before-environment")
assert not before["playing"] and not before["changing"] and before["saveRoot"] is None and not before["sceneDirty"], before
regular = normal_saves()
try:
    enter_game(source, seed["files"], zone, tag)
    dry = state("dry")
    assert dry["tick"] == 1060 and dry["player"] == [28,19] and dry["porter"] == [27,20], dry
    assert dry["phase"] == "Carrying" and dry["holder"] == dry["worker"] and dry["workerHp"] == 28, dry
    assert dry["route"][0] == [27,19] and [27,19] in dry["cone"] and not dry["targeted"] and dry["water"] == 0, dry
    slot = next((row["slot"] for row in dry["abilities"] if row["command"] == "CommandJetBlast"), None)
    if slot is None:
        supplied = call("supply-jet", f"{tag}-controlled-skill")
        slot = supplied["slot"]
    if tag == "dry":
        keys("Period")
    else:
        keys(f"Digit{slot % 10}", "LeftArrow")
    wet = state("after-native-action")
    assert wet["tick"] == 1070 and wet["charge"] == 0 and not wet["pool"], wet
    assert (wet["water"] == 0 if tag == "dry" else 0 < wet["water"] <= 6), wet
    same_order(dry, wet)
    assert wet["porter"] == ([27,20] if tag == "legacy" else [27,19]), wet
    snap(f"{tag}-01-crossing")
    if tag == "candidate":
        keys("F5")
        saved = archive("CandidateWet1070", f"{tag}-fork.json", 1070)
        stop("candidate-restart")
        enter_game(Path(saved["archive"]), saved["files"], zone, "candidate-return")
        fresh = state("fresh-continue")
        same_order(wet, fresh)
        for key in ("tick", "player", "porter", "water", "phase", "holder"):
            assert wet[key] == fresh[key], (key, wet, fresh)
        snap("candidate-02-fresh-continue")
        keys(*["Period"] * 27)
        final = state("receipt")
        same_order(dry, final)
        assert final["phase"] == "Delivered" and final["delivered"] and final["holder"] == final["shelf"], final
        assert final["water"] == 0, final
        snap("candidate-03-delivered")
    print(f"{tag} native result verified", flush=True)
finally:
    stop(f"{tag}-cleanup")
    after = call("final-environment", f"{tag}-after-environment")
    assert before == after, (before, after)
    current = normal_saves()
    assert regular == current, sorted(k for k in regular.keys() | current.keys() if regular.get(k) != current.get(k))
    (ROOT / f"{tag}-preservation.json").write_text(json.dumps({"normalQuickFiles":len(current),"editorRestored":True})+"\n")
