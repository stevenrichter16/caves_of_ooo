"""Offline C# type check against the installed 2D template and the verified game tree.

No Editor, player, network, authentication, persistent binary or write to the game.
"""

import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from player_sim import build, build_review
from player_sim.storage import BASE, REPO, config, require


def check():
    cfg = config()
    source = REPO / "Assets" / "Scripts"
    count, sha = build_review.scripts(REPO)
    require(sha == build_review.SCRIPTS[cfg["game"]], "use matching checkout for typecheck")
    resources = build.unity(cfg).parent.parent / "Resources"
    scripting = resources / "Scripting"
    packages = next(
        (resources / "PackageManager/ProjectTemplates/libcache").glob(
            "com.unity.template.2d-*/ScriptAssemblies"
        )
    )
    libraries = [
        scripting / "NetStandard/ref/2.1.0/netstandard.dll",
        *sorted((scripting / "NetStandard/compat/2.1.0/shims").rglob("*.dll")),
        *sorted((scripting / "Managed/UnityEngine").glob("UnityEngine*.dll")),
        scripting / "Managed/Newtonsoft.Json.dll",
        *(
            packages / (component + ".dll")
            for component in (
                "UnityEngine.UI",
                "Unity.InputSystem",
                "Unity.RenderPipelines.Universal.Runtime",
                "Unity.RenderPipelines.Core.Runtime",
                "Unity.RenderPipelines.Universal.2D.Runtime",
                "Unity.Mathematics",
                "Unity.Collections",
                "Unity.Burst",
            )
        ),
    ]
    dotnet = Path(shutil.which("dotnet")).resolve()
    if (dotnet.parents[1] / "libexec/dotnet").is_file():
        dotnet = dotnet.parents[1] / "libexec/dotnet"
    compiler = sorted((dotnet.parent / "sdk").glob("*/Roslyn/bincore/csc.dll"))[-1]
    with tempfile.TemporaryDirectory(prefix="c2-static-") as tmp:
        env = dict(
            PATH="/usr/bin:/bin",
            DOTNET_CLI_TELEMETRY_OPTOUT="1",
            DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
            DOTNET_CLI_HOME=tmp,
            HOME=tmp,
            TMPDIR=tmp,
        )
        folder = Path(tmp)
        scripts = sorted(source.rglob("*.cs"))
        if (BASE / "campaign2/instrument.py").is_file():
            if sys.argv[1:] == ["--starter-b"]:
                from starter_b import instrument
            else:
                from campaign2 import instrument

            scripts = instrument.check_sources(folder, scripts)
        else:
            scripts.append(build.HELPERS / "SimulatorDriver.cs")
        response = folder / "check.rsp"
        flags = [
            "-target:library",
            "-out:" + str(folder / "CavesOfOoo.dll"),
            # Bind every method body as well as declarations. A reference-only
            # emission skips errors in executable code. Never load this DLL.
            "-langversion:9",
            "-warn:0",
            "-nostdlib+",
            "-define:UNITY_6000_0_OR_NEWER;UNITY_6000_3_OR_NEWER;UNITY_STANDALONE_OSX;UNITY_STANDALONE;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER",
            *(f'-reference:"{p}"' for p in libraries),
            *(f'"{p}"' for p in scripts),
        ]
        response.write_text("\n".join(flags))
        subprocess.run(
            [dotnet, compiler, "-nologo", "-noconfig", "@" + str(response)],
            check=True,
            cwd=folder,
            env=env,
            timeout=180,
        )
        print("C# type check passed", count, "pinned source entries and disposable driver")


if __name__ == "__main__":
    check()
