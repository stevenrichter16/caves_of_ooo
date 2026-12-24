"""Build an isolated macOS player using only the pinned local game bridge.

This tool does not run an inference service or access any study directory.
Each campaign is a new private, absolute directory outside the source tree.
"""

import argparse
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

SOURCE = Path(__file__).resolve().parents[2]
BRIDGE = "f011f0b82a09a869333e9ef7e98a6d51f9d82624"
MODULES = (
    "__init__", "build", "checkpoints", "controls", "diagnostic_controls", "mac",
    "pixels", "settlement", "storage", "transport",
)
FILES = [f"PlayerSimulator/player_sim/{module}.py" for module in MODULES]
FILES += [
    "PlayerSimulator/BuildOnly/SimulatorBuild.cs", "PlayerSimulator/BuildOnly/SimulatorDriver.cs",
    "PlayerSimulator/BuildOnly/Background.m", "PlayHarness/nohid.c",
]


def check(condition, why):
    if not condition:
        raise RuntimeError(why)


def git(*args):
    return subprocess.check_output(["git", "-C", SOURCE, *args])


def private(path):
    check(path.is_absolute() and path.resolve() == path and not path.is_relative_to(SOURCE)
          and not SOURCE.is_relative_to(path), "need a separate, canonical folder")
    check(path.is_dir() and path.stat().st_uid == os.getuid()
          and path.stat().st_mode & 0o077 == 0, "need a private directory")
    return path


def code(name):
    data = git("show", f"{BRIDGE}:Tools/{name}").decode()
    # Keep the existing safety checks paired in both the launcher and the native driver.
    for old, new in (
        ("com.cavesofooo.playersim.", "com.cavesofooo.discovery."),
        ("com.cavesofooo.simeditor.", "com.cavesofooo.discoveryeditor."),
        ("CavesPlayerSimulator", "CavesDiscovery"),
        ('"PlayerSim"', '"Explorer"'),
        ("SimulatorBuilds", "DiscoveryBuilds"),
        ('.sim-owner', '.discovery-owner'),
        ('LEGACY = Path.home() / "coo-verification/player-simulator-v1"', 'LEGACY = REPO.with_name(REPO.name + "-unused")'),
        ('ROOT = LEGACY.with_name("player-simulator-v15")', 'ROOT = REPO'),
    ):
        data = data.replace(old, new)
    check("player-simulator-v" not in data and "com.cavesofooo.playersim." not in data,
          "review paths in the transport revision")
    return data.encode()


def backend(root, create=False):
    """Use a whitelist of git objects and check their exact derived bytes before import."""
    private(root)
    sys.dont_write_bytecode = True
    for name in FILES:
        file = root / "Tools" / name
        check(file.resolve() == file, "aliased bridge")
        data = code(name)
        if create:
            file.parent.mkdir(parents=True, exist_ok=True, mode=0o700)
            with file.open("xb") as stream:
                stream.write(data)
        check(file.read_bytes() == data, "bridge changed")
    base = root / "Tools/PlayerSimulator"
    check({p.relative_to(base).as_posix() for p in base.rglob("*") if not p.is_dir()}
          == {name.split("/", 1)[1] for name in FILES if name.startswith("PlayerSimulator/")},
          "unexpected bridge code")
    sys.path.insert(0, str(base))
    from player_sim import build, mac, storage
    check(storage.ROOT == build.ROOT == mac.ROOT == root and storage.LEGACY == root.with_name(root.name + "-unused")
          and not storage.LEGACY.exists(), "shared data folder")
    storage.REPO = build.REPO = mac.REPO = SOURCE
    return build, mac, storage


def new_root(path):
    check(path.is_absolute() and path.resolve() == path and not path.is_relative_to(SOURCE)
          and not SOURCE.is_relative_to(path), "separate absolute path required")
    path.mkdir(mode=0o700)
    return private(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("game", help="full game commit")
    parser.add_argument("purpose", choices=("isolate", "build"))
    parser.add_argument("--count", type=int, choices=range(1, 6), default=1)
    parser.add_argument("--imports", type=Path, help="only reuse verified imports from this campaign")
    args = parser.parse_args()
    os.umask(0o077)
    check(re.fullmatch("[0-9a-f]{40}", args.game)
          and git("rev-parse", "--verify", args.game + "^{commit}").decode().strip() == args.game,
          "bad revision")
    check(shutil.disk_usage(args.root.parent).free > 30 * 1024**3, "low disk")
    root = new_root(args.root)
    build, mac, s = backend(root, create=True)
    cfg = dict(game=args.game, unity="6000.3.4f1")
    s.atomic(root / ".owner", {"schema": 1, "path": str(root), "uid": os.getuid()})
    with s.exclusive():
        s.atomic(root / "source.json", dict(**cfg, bridge=BRIDGE, utc=s.now(),
                                           prepared_by=s.file_hash(Path(__file__).resolve())))
        if args.imports:
            cache = build.cache_path(cfg)
            check(args.imports.parent == root.parent, "unrelated campaign")
            prior = private(args.imports)
            old = s.safe(prior / cache.name)
            check(s.read(prior / "source.json")["game"] == args.game and
                  s.tree_hash(old / "Library") == s.read(old / "receipt.json")["sha256"],
                  "changed or unrelated imports")
            subprocess.run(["/bin/cp", "-cR", old, cache], check=True)
        if args.purpose == "isolate":
            mac.isolate(cfg)
            mac.require_isolated(cfg)
            print("Two independent saves, five verified launches", flush=True)
        else:
            products = build.create(cfg, s.new_dir(root / "export"), args.count)
            check(len({p["bundle"] for p in products}) == args.count, "duplicate app")
            s.atomic(root / "products.json", products)
            print(len(products), "fresh products", flush=True)


if __name__ == "__main__":
    main()
