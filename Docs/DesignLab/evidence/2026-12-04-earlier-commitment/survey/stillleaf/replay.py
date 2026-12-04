"""Play the four managed Stillleaf routes from the verified, read-only native save."""
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
from xml.etree.ElementTree import Element, SubElement, ElementTree

here = Path(__file__).resolve().parent
repo = next(p for p in here.parents if (p / "Assets/Resources/Content").is_dir())
runner = (Path(sys.argv[1]).expanduser().resolve() if len(sys.argv) > 1
          else repo / "Tools/EditModeRunner/bin/Debug/net8.0")
# With no source argument, use the smaller published traveler.
source = Path(sys.argv[2]).expanduser().resolve() if len(sys.argv)>2 else here.parents[2] / "2026-12-04-optional-detour/source"
body_hash = hashlib.sha256((source / "Quick.sav.gz").read_bytes()).hexdigest()
companions = {
    "ddd52228d0f5a67c599547d39c87ea93889053966bf90c9128cbd54ce361568b": "2d53bbac3c2e7f7926d64fbafcba02829ec0dcdb7e4a99af9e4e99d0d99a73c0",
    "dce1b1706d64727b695bd22a636caeffe3c4a3b0bb3d106c84b5e09ebafafdc4": "8cbee02e60920f02df6cfe126c3224c3534dcdd1b0548b5ca3208ee37412227f",
}
if hashlib.sha256((source / "Quick.json").read_bytes()).hexdigest() != companions.get(body_hash):
    raise ValueError("Expected one of the two recorded save pairs")

with tempfile.TemporaryDirectory() as temp:
    scratch = Path(temp)
    shutil.copyfile(here / "StillleafReplay.cs", scratch / "StillleafReplay.cs")
    project = Element("Project", Sdk="Microsoft.NET.Sdk")
    properties = SubElement(project, "PropertyGroup")
    for key, value in [("OutputType", "Exe"), ("TargetFramework", "net8.0"), ("RollForward", "Major")]:
        SubElement(properties, key).text = value
    references = SubElement(project, "ItemGroup")
    for name in ["EditModeRunner", "Newtonsoft.Json"]:
        dll = runner / (name + ".dll")
        if not dll.is_file():
            raise FileNotFoundError(dll)
        SubElement(SubElement(references, "Reference", Include=name), "HintPath").text = str(dll)
    ElementTree(project).write(scratch / "Probe.csproj", encoding="utf-8")
    subprocess.run(["dotnet", "build", "-v:q"], cwd=scratch, check=True)
    for branch in (sys.argv[3:] or ["deliver", "file", "reseal", "uncommitted"]):
        subprocess.run(["dotnet", str(scratch / "bin/Debug/net8.0/Probe.dll"),
                        str(source / "Quick.sav.gz"), branch],
                       cwd=scratch, env={**os.environ, "COO_REPO": str(repo)}, check=True)
