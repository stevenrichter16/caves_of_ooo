"""Run the four managed Peat Works routes from the verified, read-only native save."""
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
source = here.parent / "source"
for name, expected in [
    ("Quick.sav.gz", "ddd52228d0f5a67c599547d39c87ea93889053966bf90c9128cbd54ce361568b"),
    ("Quick.json", "2d53bbac3c2e7f7926d64fbafcba02829ec0dcdb7e4a99af9e4e99d0d99a73c0"),
]:
    if hashlib.sha256((source / name).read_bytes()).hexdigest() != expected:
        raise ValueError(f"Unexpected source {name}")

with tempfile.TemporaryDirectory() as temp:
    scratch = Path(temp)
    shutil.copyfile(here / "PeatReplay.cs", scratch / "PeatReplay.cs")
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
    for branch in (sys.argv[2:] or ["direct", "follow", "public", "oak"]):
        subprocess.run(["dotnet", str(scratch / "bin/Debug/net8.0/Probe.dll"),
                        str(source / "Quick.sav.gz"), branch],
                       cwd=scratch, env={**os.environ, "COO_REPO": str(repo)}, check=True)
