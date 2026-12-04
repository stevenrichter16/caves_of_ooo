"""Replay the unchanged Sill or Gantry alternatives against a built game-core assembly."""
import argparse
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from xml.etree.ElementTree import Element, SubElement, ElementTree

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("town", choices=["sill", "gantry"])
parser.add_argument("runner", type=Path, help="directory containing EditModeRunner.dll and Newtonsoft.Json.dll")
parser.add_argument("branches", nargs="*")
args = parser.parse_args()
here = Path(__file__).resolve().parent
repo = next(p for p in here.parents if (p / "Assets/Resources/Content").is_dir())
evidence = here.parents[2]
if args.town == "gantry":
    sample = evidence / "2026-12-04-posy-harvest-choice/native/pick-return/campaign-posy-decision-resolved"
    expected = ("8aa26e0c0ceccf32bdeb97784ced6e91da0136e60d6a5dec76fd975332dc4c21",
                "7f14097f42ab6b27c647242191292376170590b53bb0f86d6d42a31b79346c5f")
    branches = ["six", "five", "decline"]
else:
    sample = evidence / "2026-12-04-optional-detour/source/Quick"
    expected = ("ddd52228d0f5a67c599547d39c87ea93889053966bf90c9128cbd54ce361568b",
                "2d53bbac3c2e7f7926d64fbafcba02829ec0dcdb7e4a99af9e4e99d0d99a73c0")
    branches = ["hand", "contract", "decline"]
for ext, digest in zip([".sav.gz", ".json"], expected):
    if hashlib.sha256(sample.with_suffix(ext).read_bytes()).hexdigest() != digest:
        raise ValueError(f"Unexpected save {sample}{ext}")
if set(args.branches) - set(branches):
    parser.error(f"choose from {branches}")

with tempfile.TemporaryDirectory() as temp:
    scratch = Path(temp)
    for file in [here / "TravelReplay.cs", here.parent / args.town / (args.town.title() + "Survey.cs")]:
        shutil.copy(file, scratch)
    project = Element("Project", Sdk="Microsoft.NET.Sdk")
    properties = SubElement(project, "PropertyGroup")
    for key, value in [("OutputType", "Exe"), ("TargetFramework", "net8.0"), ("RollForward", "Major")]:
        SubElement(properties, key).text = value
    refs = SubElement(project, "ItemGroup")
    for name in ["EditModeRunner", "Newtonsoft.Json"]:
        dll = args.runner.resolve() / (name + ".dll")
        if not dll.exists():
            raise FileNotFoundError(dll)
        SubElement(SubElement(refs, "Reference", Include=name), "HintPath").text = str(dll)
    ElementTree(project).write(scratch / "Probe.csproj", encoding="utf-8")
    subprocess.run(["dotnet", "build", "-v:q"], cwd=scratch, check=True)
    for branch in args.branches or branches:
        print(f"--- {args.town} / {branch} ---", flush=True)
        subprocess.run(["dotnet", str(scratch / "bin/Debug/net8.0/Probe.dll"),
                        str(sample.with_suffix(".sav.gz")), branch], cwd=scratch,
                       env={**os.environ, "COO_REPO": str(repo)}, check=True)
