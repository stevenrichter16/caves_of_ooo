"""Replay a Posy route from the archived town arrival without writing the save."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
REPO = next(path for path in HERE.parents if (path / "Assets/Resources/Content").is_dir())
TOWN = HERE.parent.parent / "town"
ACCEPT = ["Is something wrong", "I'll see"]
REPORT = ["About the unfinished", "hand over", "wait", "talk", "It's done", "Glad to help"]
WORK = ["sort", "bench"]
AIM = "PAID CLOAK 2705 AV=2 DV=1 cash=86 frameRegard=8"
ROUTES = {
    "note": (["Where can I find", "Mark the pitchpod"], "JOURNAL Possible pitchpod ground (8,12)"),
    "pose": (ACCEPT + ["About the unfinished", "Stand where", "wait", "talk", "It's done", "Glad to help"],
             "cash=86 xp=80 regard=8 held=1 reported=1"),
    "wild-handover": (ACCEPT + ["room", "patch8", "cut", "town"] + REPORT, "cash=86 xp=80 regard=4 held=0 reported=1"),
    "planted-return": (ACCEPT + ["room", "patch8", "cut", "bed", "rain", "waits8", "rain", "town"] +
                       REPORT + ["sort", "patch8", "status", "cut", "land", "bench"], AIM),
    "planted-wait": (ACCEPT + ["room", "patch8", "cut", "bed", "rain", "waits8", "rain", "waits40", "status",
                                "cut", "town"] + REPORT + WORK, AIM),
    "rooted-wait": (ACCEPT + ["lightpack", "patch8", "pick", "rain", "ripe", "cut", "town"] + REPORT + WORK, AIM),
    "two-wild": (ACCEPT + ["lightpack", "patch8", "cut", "patch11", "cut", "town"] + REPORT + WORK, AIM),
    "survey": (ACCEPT + ["room", "patch8", "cut", "land", "survey"], "SOIL/STOCK Overworld.8.12.0"),
}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("runner", type=Path, help="directory containing a built EditModeRunner.dll")
    parser.add_argument("routes", nargs="*", help="route names, or all; defaults to all")
    args = parser.parse_args()
    routes = list(ROUTES) if not args.routes or args.routes == ["all"] else args.routes
    if any(name not in ROUTES for name in routes):
        parser.error("Valid routes: " + ", ".join(ROUTES))
    runner = args.runner.expanduser().resolve()
    provenance = json.loads((TOWN / "provenance.json").read_text())
    if provenance["game"] != "c6079358f8fc4e4d83fd8416612932e3" or provenance["turn"] != 16590:
        raise ValueError("Unexpected Posy game or clock")
    for name, expected in provenance["sha256"].items():
        if hashlib.sha256((TOWN / name).read_bytes()).hexdigest() != expected:
            raise ValueError("Save identity mismatch: " + name)
    metadata = json.loads((TOWN / "Quick.json").read_text())
    if (metadata["GameID"], metadata["Turn"], metadata["ActiveZoneID"]) != (provenance["game"], 16590, "Overworld.5.9.0"):
        raise ValueError("Unexpected Posy metadata")

    sdk = subprocess.check_output(["dotnet", "--list-sdks"], text=True).strip().splitlines()[-1]
    version, sdk_root = re.fullmatch(r"(\S+) \[(.*)\]", sdk).groups()
    compiler = Path(sdk_root) / version / "Roslyn/bincore/csc.dll"
    packs = Path(sdk_root).parent / "packs/Microsoft.NETCore.App.Ref"
    framework = max(packs.iterdir(), key=lambda p: tuple(map(int, p.name.split("-")[0].split("."))))
    references = next((framework / "ref").glob("net*"))
    with tempfile.TemporaryDirectory(prefix="posy-journeys-") as scratch:
        tmp = Path(scratch)
        for path in [*runner.glob("*.dll"), runner / "EditModeRunner.deps.json", runner / "EditModeRunner.runtimeconfig.json"]:
            shutil.copy(path, tmp)
        subprocess.run(["dotnet", str(compiler), "-nologo", "-out:PosyJourney.dll",
                        *["-r:"+str(ref) for ref in sorted(references.glob("*.dll"))],
                        "-r:EditModeRunner.dll", str(HERE / "PosyJourney.cs")], cwd=tmp, check=True)
        adverse = []
        for name in routes:
            actions, required = ROUTES[name]
            print("\n" + name, flush=True)
            run = subprocess.run(["dotnet", "exec", "--roll-forward", "Major", "--runtimeconfig",
                                  "EditModeRunner.runtimeconfig.json", "--depsfile", "EditModeRunner.deps.json",
                                  "PosyJourney.dll", str(TOWN / "Quick.sav.gz"), *actions],
                                 cwd=tmp, env={**os.environ, "COO_REPO":str(REPO)},
                                 capture_output=True, text=True)
            print(run.stdout, end="")
            if run.stderr:
                print(run.stderr, end="")
            if run.returncode or required not in run.stdout:
                adverse.append(name)
                print("OUTCOME incomplete; consult the final state above.")
        if adverse:
            raise SystemExit("Incomplete routes: " + ", ".join(adverse))

if __name__ == "__main__":
    main()
