"""Compare private pre-renewal and current network.py build directories."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent


def run():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("finite", type=Path)
    parser.add_argument("current", type=Path)
    opts = parser.parse_args()
    env = dict(os.environ, COO_REPO=str(HERE.parents[1]), COO_QUIET="1")
    with tempfile.TemporaryDirectory(prefix="trade-legacy-") as folder:
        work = Path(folder)
        (work / "Audit.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
    <RollForward>Major</RollForward></PropertyGroup>
  <ItemGroup><Reference Include="EditModeRunner"><HintPath>lib/EditModeRunner.dll</HintPath>
    </Reference></ItemGroup>
</Project>""")
        shutil.copy(HERE / "TradeLegacyAudit.cs", work)
        rel = Path("bin/Debug/net8.0")
        shutil.copytree(opts.finite / rel, work / "lib")
        subprocess.run(["dotnet", "build", "-v:q"], cwd=work, env=env, check=True)
        for command, build in (("write", opts.finite), ("read", opts.current)):
            for lib in (build / rel).glob("*.dll"):
                shutil.copyfile(lib, work / rel / lib.name)
            subprocess.run(["dotnet", str(rel / "Audit.dll"), command], cwd=work, env=env, check=True)
        print("In-flight and exhausted legacy worlds matched before and after advancement.")


if __name__ == "__main__":
    run()
