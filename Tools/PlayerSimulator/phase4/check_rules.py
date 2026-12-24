"""Narrow standalone core checks, in a disposable directory with a local-only NuGet feed."""

import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from collections import Counter
from pathlib import Path

REPO = Path(__file__).resolve().parents[3]
TESTS = REPO / "Assets/Tests/EditMode/Gameplay"
RUNNER = REPO / "Tools/EditModeRunner"
PACKAGES = (
    "nunit/3.14.0",
    "nunitlite/3.14.0",
    "newtonsoft.json/13.0.3",
    "microsoft.netcore.app.ref/8.*",
    "microsoft.aspnetcore.app.ref/8.*",
    "microsoft.netcore.app.host.*/8.*",
    "netstandard.library/2.*",
    "microsoft.netcore.platforms/1.1.0",
)
FILES = (
    "World/DensityLootCensusTests",
    "World/FiftyWorldFixture",
    "World/NaturalCropRainTests",
    "Farming/CropWateringTests",
    "Items/ThrowableTonicTests",
    "Combat/FiftyCombatStatusTests",
    "World/Spatial/MultiCellAbilityConsumerTests",
)
WHERE = (
    "class =~ /NaturalCropRainTests|CropWateringTests|ThrowableTonicTests/ "
    "or method =~ /^Curing|^Phase4/"
)


def run(root, *, only_additions):
    dotnet = shutil.which("dotnet")
    if not dotnet:
        raise SystemExit("Missing local .NET SDK")
    source = Path.home() / ".nuget/packages"
    feed = root / "feed"
    feed.mkdir()
    for pattern in PACKAGES:
        for pkg in source.glob(pattern + "/*.nupkg"):
            shutil.copyfile(pkg, feed / pkg.name)
    for name in ("Program.cs", "EditModeRunner.csproj", "select_tests.py", "patch.py"):
        shutil.copyfile(RUNNER / name, root / name)
    shutil.copytree(RUNNER / "Stubs", root / "Stubs")
    (root / "NuGet.Config").write_text(
        "<configuration><packageSources><clear/></packageSources></configuration>"
    )
    env = {
        "HOME": str(root),
        "TMPDIR": str(root),
        "TMP": str(root),
        "TEMP": str(root),
        "COO_REPO": str(REPO),
        "PATH": os.defpath,
        "DOTNET_CLI_HOME": str(root),
        "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
        "DOTNET_NOLOGO": "1",
        "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE": "1",
        "DOTNET_PROCESSOR_COUNT": "2",
        "COO_QUIET": "1",
    }

    def cmd(*argv, results=False):
        code = subprocess.run(
            argv, cwd=root, env=env, capture_output=True, text=True, timeout=240, check=False
        )
        if code.returncode and not (results and (root / "result.xml").is_file()):
            raise SystemExit((code.stdout + code.stderr)[:2000])
        return code.stdout.strip()

    tests = [TESTS / (f + ".cs") for f in FILES] + sorted(
        p
        for p in (TESTS / "Economy").glob("TradeFoundingTests*.cs")
        if not p.stem.endswith((".Relief", ".Roadside"))
    )
    tests.append(TESTS.parent / "TestSupport/PartRoundTripHelper.cs")
    tests.append(Path(__file__).with_name("Mechanics.cs"))
    cmd(sys.executable, "-I", "-B", "select_tests.py", *(str(p.relative_to(REPO)) for p in tests))
    cmd(sys.executable, "-I", "-B", "patch.py")
    cmd(
        dotnet,
        "restore",
        "--source",
        str(feed),
        "--configfile",
        "NuGet.Config",
        "-p:NuGetAudit=false",
    )
    cmd(dotnet, "build", "--no-restore", "--disable-build-servers", "-v:q", "-clp:ErrorsOnly")
    cmd(
        dotnet,
        "bin/Debug/net8.0/EditModeRunner.dll",
        "--workers=1",
        "--result=result.xml",
        "--where",
        "method =~ /^Phase4/" if only_additions else WHERE,
        results=True,
    )
    report = ET.parse(root / "result.xml")
    groups = {}
    failures = {}
    for row in report.iter("test-case"):
        name = row.get("classname").split(".")[-1]
        groups.setdefault(name, Counter())[row.get("result")] += 1
        if row.get("result") != "Passed":
            failures[row.get("name")] = {
                "message": row.findtext("failure/message", "unknown")[:350],
                "source": next(
                    (
                        s.split("/")[-1]
                        for s in row.findtext("failure/stack-trace", "").splitlines()
                        if ".cs:line" in s
                    ),
                    None,
                ),
            }
    sources = [
        "Assets/Scripts/Gameplay/Economy/LocalYieldPart.cs",
        "Assets/Scripts/Gameplay/Economy/TendedPenPart.cs",
        "Assets/Scripts/Gameplay/Farming/SeedPart.cs",
        "Assets/Scripts/Gameplay/Farming/CropRain.cs",
        "Assets/Scripts/Gameplay/Farming/CropTime.cs",
        "Assets/Scripts/Gameplay/World/RegionalWeather.cs",
        "Assets/Scripts/Gameplay/Skills/Hydromancy_ConjureRain.cs",
        "Assets/Scripts/Gameplay/Inventory/Commands/Disposition/ThrowItemCommand.cs",
        "Assets/Resources/Content/Blueprints/Objects.json",
        "Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs",
        "Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs",
        "Assets/Tests/EditMode/Gameplay/Farming/CropWateringTests.cs",
        "Assets/Tests/EditMode/Gameplay/Items/ThrowableTonicTests.cs",
        "Tools/PlayerSimulator/phase4/Mechanics.cs",
        "Docs/Verification/FirstTenHours/Wicket.md",
    ]
    print(
        json.dumps(
            {
                "sdk": cmd(dotnet, "--version"),
                "groups": groups,
                "failures": failures,
                "source": {p: hashlib.sha256((REPO / p).read_bytes()).hexdigest() for p in sources},
                "baseline": json.loads(Path(__file__).with_name("game-v1.json").read_text())[
                    "game"
                ],
                "kind": "standalone core with stubs",
                "unity": False,
                "passed": sorted(
                    r.get("name") for r in report.iter("test-case") if r.get("result") == "Passed"
                ),
                "runtime": report.find(".//environment").get("clr-version"),
            },
            sort_keys=True,
            indent=2,
        )
    )
    return int(bool(failures) or not groups or report.getroot().get("result") != "Passed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--offline", required=True, action="store_true")
    parser.add_argument("--additions", action="store_true", help="Run only Phase 4's new checks")
    args = parser.parse_args()
    if not sys.flags.isolated or not sys.flags.dont_write_bytecode:
        sys.exit("Use python3 -I -B phase4/check_rules.py --offline")
    with tempfile.TemporaryDirectory(prefix="phase4-rules-") as tmp:
        sys.exit(run(Path(tmp).resolve(), only_additions=args.additions))
