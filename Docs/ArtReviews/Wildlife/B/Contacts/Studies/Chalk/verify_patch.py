"""Dry-source check. Pass the root of BR9 with Pillow and patch available.

The patch is applied to a disposable copy in this study folder. It never
writes to the project. The two atlases are generated in memory.
"""
from pathlib import Path
from tempfile import TemporaryDirectory
import hashlib
import shutil
import subprocess
import sys
import types

from PIL import Image

HERE = Path(__file__).resolve().parent
ART = Path("Tools/Live16x24/Wildlife/Profiles/nocturne.py")
PATCH = HERE / "Nightline.patch"


def check(root):
    assert hashlib.sha256(PATCH.read_bytes()).hexdigest() == (
        "a8c14d24ff301e791b59ee4773bfc78c5e382f2834f8980673a34bb5777eba1c")
    sys.path[:0] = [str(root / ART.parent), str(root / ART.parent.parent)]
    import render

    original = render.nocturne
    candidate = types.ModuleType("trial")
    with TemporaryDirectory(dir=HERE) as workspace:
        target = Path(workspace) / ART
        target.parent.mkdir(parents=True)
        shutil.copyfile(root / ART, target)
        subprocess.run(["patch", "-s", "-p1", "-i", str(PATCH)], cwd=workspace, check=True)
        exec(compile(target.read_text(), str(ART), "exec"), candidate.__dict__)

    native = Image.open(HERE / "Native.png")
    for take in (None, 0, 1, 2):
        render.nocturne = original
        before = render.encounters(take)
        render.nocturne = candidate
        after = render.encounters(take)
        assert before.getchannel("A").tobytes() == after.getchannel("A").tobytes()
        changes = [(x, y) for y in range(after.height) for x in range(after.width)
                   if before.getpixel((x, y)) != after.getpixel((x, y))]
        if take in (None, 0):
            assert len(changes) == 95
            assert {y // 32 for _, y in changes} == {2}
            assert {x // 32 for x, _ in changes} == {0, 1, 2, 3, 5, 6}
            assert native.crop((32, 0, 352, 32)).tobytes() == before.crop((0, 64, 320, 96)).tobytes()
            assert native.crop((32, 32, 352, 64)).tobytes() == after.crop((0, 64, 320, 96)).tobytes()
        else:
            assert not changes
        print("take", take, "changed pixels", len(changes))
    render.nocturne = original


if __name__ == "__main__":
    check(Path(sys.argv[1]).resolve())
