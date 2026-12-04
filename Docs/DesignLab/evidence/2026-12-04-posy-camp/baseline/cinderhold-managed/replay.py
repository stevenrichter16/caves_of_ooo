"""Run the five Cinderhold approaches against the authenticated native F5."""
import hashlib
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

here = Path(__file__).resolve().parent
repo = next(p for p in here.parents if (p / "Assets/Resources/Content").is_dir())
runner = Path(sys.argv[1]).expanduser().resolve() if len(sys.argv) > 1 else repo / "Tools/EditModeRunner/bin/Debug/net8.0"
evidence = repo / "Docs/DesignLab/evidence/2026-12-03-pump-lesson/native/field-first-camp"
saves = [("town", evidence / "campaign-pump-oil-carried.sav.gz",
          "abd909f9d8ac0644ab505e03c68fe6f6a5bf1cb0b2186bdb1b0bca2c581a1bad",
          "d7d1d06216fc0fd28e7cf6a187cbfda2fb6be0c6b67c451a33201a1475c451c4")]
for _, save, sha, meta in saves:
    for file, expected in [(save, sha), (save.with_suffix("").with_suffix(".json"), meta)]:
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
    subprocess.run(["dotnet", str(compiler), "-nologo", "-out:CinderholdReplay.dll",
                    *["-r:"+str(r) for r in sorted(reference.glob("*.dll"))], "-r:EditModeRunner.dll",
                    str(here / "CinderholdReplay.cs")], cwd=target, check=True)
    for label, save, _, _ in saves:
        cases = [["Cinderhold", route] for route in ("direct", "morrow", "keeper", "camp", "camp-spare")]
        for case in cases:
            print(label, *case, flush=True)
            subprocess.run(["dotnet", "exec", "--runtimeconfig", "EditModeRunner.runtimeconfig.json",
                            "--depsfile", "EditModeRunner.deps.json", "CinderholdReplay.dll", str(save), *case],
                           cwd=target, env={**os.environ, "COO_REPO":str(repo)}, check=True)
