from pathlib import Path
import hashlib
import json
import subprocess
import sys

package, native = map(Path, sys.argv[1:])
target = Path("/Users/steven/caves-of-ooo/Docs/Verification/StatusAfflictions20261129/mac-receipt.json")
def read(name):
    return json.loads((native/name).read_text())
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

proof = read("status-proof.json")
pins = read("package-pins.json")
preserved = read("preservation.json")
build = pins["build"]
binary = set(map(tuple, pins["universalBinaries"].values()))
app = package/"CavesOfOoo.app"
assert build["output"] == str(app) and build["result"] == "Succeeded" and not build["errors"]
assert proof["visibleBurning"] and proof["nativeMotionFrames"] == 12
assert preserved["originalFixtureExact"] and preserved["applicationsExact"] and preserved["playerStopped"]
assert all(p["plistBytesRestored"] for p in preserved["normalPreferences"].values())
assert all(set(b)=={"x86_64","arm64"} for b in binary)
subprocess.run(["/usr/bin/codesign", "--verify", "--deep", "--strict", str(app)], check=True)
info = {
    "app": str(app), "source": build["commit"], "buildBytes": build["bytes"], "buildWarnings": build["warnings"],
    "verifiedOn": subprocess.check_output(["/usr/sbin/sysctl","-n","machdep.cpu.brand_string"],text=True).strip(),
    "architectures": ["arm64","x86_64"], "intelRuntimeChecked": False,
    "freshContinue": proof["continuedTurn"], "zone": proof["zone"], "visibleBurning": True,
    "nativeMotionFrames": proof["nativeMotionFrames"], "appFilesChecked": len(pins["appFiles"]),
    "universalBinariesChecked": len(pins["universalBinaries"]),
    "normalSaveFilesPreserved": preserved["normalSaveFiles"], "normalPreferencesPreserved": True,
    "fixtureAndRetainedAppsPreserved": True, "signatureCheck": "passed", "evidence": str(native),
    "evidenceHashes": {p.name: digest(p) for p in sorted(native.glob("motion-*.png"))},
}
for name in ("status-proof.json","package-pins.json","preservation.json","status-03-restored-burning.png"):
    info["evidenceHashes"][name] = digest(native/name)
target.write_text(json.dumps(info,indent=2)+"\n")
print(info["source"], info["app"], info["verifiedOn"], info["normalSaveFilesPreserved"])
