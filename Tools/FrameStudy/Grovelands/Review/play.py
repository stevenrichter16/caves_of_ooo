"""Stage the interactive Mac preview in a private Unity project. Never run a probe.

python3 -B Review/play.py COMMIT PRIVATE_PROJECT
Use the PlayHarnessBuild.Mac entry point, COO_BUILD_PRODUCT="Caves of Ooo - The
Grovelands" and COO_BUILD_OUT pointing to a new .app outside that project.
"""
from pathlib import Path
import sys

study = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(study))
from stage import sync


def replace_one(data, original, replacement):
    if data.count(original) != 1:
        raise ValueError("Unexpected build input: " + original)
    return data.replace(original, replacement)


def stage(revision, project):
    commit = sync(project, revision)
    assets = project / "Assets"
    # The built-in fresh-game policy already accepts a zone and leaves Continue alone.
    scene = assets / "Scenes/Main/SampleScene.unity"
    scene.write_text(replace_one(scene.read_text(), "  FreshGameZoneID:\n",
                                 "  FreshGameZoneID: Overworld.7.3.0\n"))
    boot = assets / "Scripts/Presentation/Bootstrap/GameBootstrap.cs"
    boot.write_text(replace_one(boot.read_text(),
                               "new OverworldZoneManager(_factory, NativeAuditBootstrapSettings.ResolveSeed())",
                               "new OverworldZoneManager(_factory, 65)"))
    builder = study.parents[1] / "PlayHarness/BuildOnly/PlayHarnessBuild.cs"
    target = assets / "Editor/PlayHarnessBuild.cs"
    target.parent.mkdir(exist_ok=True)
    code = replace_one(builder.read_text(), "com.cavesofooo.playharness",
                       "com.cavesofooo.grovelands.secondwalk")
    code = replace_one(code, "defaultScreenHeight = 800", "defaultScreenHeight = 720")
    with target.open("x") as f:
        f.write(code)
    print(commit)


if __name__ == "__main__":
    stage(sys.argv[1], Path(sys.argv[2]).resolve(strict=True))
