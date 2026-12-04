"""Replay two possible uses of the retained goods after the Causeway firing."""
import hashlib
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

here = Path(__file__).resolve().parent
evidence = here.parent.parent
repo = next(p for p in here.parents if (p / "Assets/Resources/Content").is_dir())
runner = Path(sys.argv[1]).expanduser().resolve() if len(sys.argv) > 1 else repo / "Tools/EditModeRunner/bin/Debug/net8.0"
save = evidence / "native/field-serpent-return/campaign-pump-field-fired.sav.gz"
for file, expected in [(save, "9f69a9d2bf2dec7de142104a7602b618a91a307965631053585ff4a288d1b7c1"),
                       (save.with_suffix("").with_suffix(".json"), "ca08ab0f63629e0693e583d0481fd3e74f5ae6a6bad9cc36f9885f60e57920f1")]:
    if hashlib.sha256(file.read_bytes()).hexdigest() != expected:
        raise ValueError(f"Save identity mismatch at {file}")

version, sdk_root = re.fullmatch(r"(\S+) \[(.*)\]", subprocess.check_output(
    ["dotnet", "--list-sdks"], text=True).strip().splitlines()[-1]).groups()
compiler = Path(sdk_root) / version / "Roslyn/bincore/csc.dll"
ref_root = Path(sdk_root).parent / "packs/Microsoft.NETCore.App.Ref"
framework = max((p for p in ref_root.iterdir() if p.name.split(".")[0].isdigit()),
                key=lambda p: tuple(int(x) for x in re.findall(r"\d+", p.name)))
reference = next((framework / "ref").glob("net*"))
with tempfile.TemporaryDirectory() as scratch:
    target = Path(scratch)
    for file in [*runner.glob("*.dll"), runner / "EditModeRunner.deps.json", runner / "EditModeRunner.runtimeconfig.json"]:
        shutil.copy(file, target)
    subprocess.run(["dotnet", str(compiler), "-nologo", "-out:AfterFiringReplay.dll",
                    *["-r:"+str(r) for r in sorted(reference.glob("*.dll"))], "-r:EditModeRunner.dll",
                    str(here / "AfterFiringReplay.cs")], cwd=target, check=True)
    for branch in ("refuel","distil"):
        print(branch, flush=True)
        subprocess.run(["dotnet", "exec", "--runtimeconfig", "EditModeRunner.runtimeconfig.json",
                        "--depsfile", "EditModeRunner.deps.json", "AfterFiringReplay.dll", str(save), branch],
                       cwd=target, env={**os.environ, "COO_REPO":str(repo)}, check=True)
