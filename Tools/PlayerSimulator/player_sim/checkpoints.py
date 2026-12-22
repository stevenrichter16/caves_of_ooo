"""Read only after a clean shutdown. Refuse partial or divergent saves."""

import gzip
import pathlib
import re
import shutil

from .storage import read, require, safe, tree_hash

FIELDS = (
    "game",
    "seed",
    "build",
    "character",
    "tick",
    "inventory",
    "zone",
    "x",
    "y",
    "settings",
    "slot",
    "lastGame",
    "drams",
    "hp",
)


def identity(receipt):
    return {key: receipt[key] for key in FIELDS}


def checkpoint(domain, receipt, snapshot):
    root = safe(domain / "Saves")
    before = tree_hash(root)
    game = receipt["game"]
    require(
        re.fullmatch("[a-f0-9]{32}", game)
        and not receipt["pending"]
        and receipt["lastGame"] == game
        and receipt["build"]
        and receipt["seed"]
        and receipt["discovered"] == game,
        "unstable checkpoint",
    )
    require(list(root.iterdir()) == [root / game], "ambiguous slot")
    files = {p.name for p in (root / game).iterdir()}
    pair = {"Quick.json", "Quick.sav.gz"}
    require(
        files in (pair, pair | {name + ".bak" for name in pair}), "incomplete or interrupted save"
    )
    if "Quick.json.bak" in files:
        require(read(root / game / "Quick.json.bak")["GameID"] == game, "foreign backup")
        with gzip.open(root / game / "Quick.sav.gz.bak") as f:
            require(f.read(1), "empty backup")
            while f.read(1024 * 1024):
                pass
    meta = read(root / game / "Quick.json")
    require(
        meta["GameID"] == game
        and meta["Turn"] == receipt["tick"]
        and meta["ActiveZoneID"] == receipt["zone"],
        "stale save",
    )
    with gzip.open(root / game / "Quick.sav.gz") as f:
        require(f.read(1), "empty checkpoint")
        while f.read(1024 * 1024):
            pass
    require(not safe(snapshot).exists(), "snapshot collision")
    shutil.copytree(root, snapshot)
    require(before == tree_hash(snapshot) == tree_hash(root), "snapshot changed")
    return dict(state=identity(receipt), sha256=before, path=str(snapshot))


def verify_resume(domain, saved):
    require(
        tree_hash(safe(domain / "Saves"))
        == saved["sha256"]
        == tree_hash(pathlib.Path(saved["path"])),
        "unowned or changed resume",
    )
