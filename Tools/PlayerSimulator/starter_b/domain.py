"""Read only assigned Mac domains. No preference API, defaults command or daemon control.

The complete plist and identifiers stay on disk in their original locations. Store
digests of typed values by key. Preserve byte order changes, replacements, time
and identity even when two deserializations are equal.
"""

import os
import plistlib
import re
import stat
from pathlib import Path

from player_sim.build import domain_paths
from player_sim.storage import canonical, digest, require, safe
from sixway.retire import inventory
from sixway.store import identity

LAST = "CavesOfOoo.LastGameID"
SCREEN = {
    "Screenmanager " + name + suffix: pair[i]
    for name, pair in (
        ("Fullscreen mode", (3, 3)),
        ("Resolution Height", (800, 800)),
        ("Resolution Width", (1280, 1280)),
        ("Resolution Use Native", (0, 1)),
    )
    for i, suffix in enumerate(("", " Default"))
}
SESSION = {
    "unity_connect.session_id",
    "unity_connect.mega_session_id",
    "unity_connect.installation_id",
    "unity.player_session_count",
    "unity.player_sessionid",
    "unity.cloud_userid",
}
BASE_KEYS = SESSION | set(SCREEN)


def hashed(value):
    return digest(canonical(value))


def plist(path):
    safe(path)
    try:
        fd = os.open(path, os.O_NOFOLLOW | os.O_RDONLY | os.O_CLOEXEC | os.O_NONBLOCK)
    except FileNotFoundError:
        return None
    with os.fdopen(fd, "rb") as stream:
        s = os.fstat(fd)
        require(
            s.st_uid == os.getuid()
            and stat.S_ISREG(s.st_mode)
            and s.st_nlink == 1
            and 0 < s.st_size <= 65536,
            "unsafe preference file",
        )
        raw = stream.read(65537)
        after = os.fstat(fd)
        require(
            len(raw) == s.st_size == after.st_size and s.st_mtime_ns == after.st_mtime_ns,
            "unstable preference read",
        )
    data = plistlib.loads(raw)
    require(
        type(data) is dict
        and data
        and all(type(k) is str and type(v) in (int, float, str) for k, v in data.items()),
        "malformed preferences",
    )
    for k, v in data.items():
        if k in SCREEN:
            require(type(v) is int and v == SCREEN[k], "unexpected window setting")
        elif k in SESSION:
            require(type(v) is str and 1 <= len(v) <= 128, "invalid session preference")
        elif k == LAST:
            require(type(v) is str and re.fullmatch("[0-9a-f]{32}", v), "invalid game preference")
    fields = {k: hashed(v) for k, v in data.items()}
    return dict(
        sha=digest(raw),
        size=len(raw),
        device=s.st_dev,
        inode=s.st_ino,
        mode=s.st_mode,
        mtime=s.st_mtime_ns,
        ctime=s.st_ctime_ns,
        decoded=hashed(fields),
        fields=fields,
    )


def expected(pref, last, *, final=False):
    if pref is None:
        require(not final, "missing preference file")
        return
    values = pref["fields"]
    require(
        pref["decoded"] == hashed(values) and values and set(values) <= BASE_KEYS | {LAST},
        "unrecognized preference content",
    )
    require(
        all(values[k] == hashed(v) for k, v in SCREEN.items() if k in values), "unexpected display"
    )
    if LAST in values:
        require(last and values[LAST] == hashed(last), "wrong persisted game")
    if final:
        require(
            set(values) == (BASE_KEYS | ({LAST} if last else set())), "incomplete preference file"
        )


def owner(app):
    bundle = app["bundle"]
    root, path = domain_paths(bundle)
    token = bundle.split(".")[-1]
    program = safe(Path(app["app"]))
    product = "PlayerSim" + token
    require(
        app["product"] == product
        and program.name == product + ".app"
        and program.parent.name == token
        and not safe(root.parent / "CavesPlayerSimulator" / product).exists(),
        "foreign or legacy identity",
    )
    return root, path


def support(root, sha):
    names = inventory(root, identity(root.parent))
    require(
        names["/.sim-owner"][-1] == digest(sha.encode())
        and "/Saves" in names
        and stat.S_ISDIR(names["/Saves"][3]),
        "unexpected save domain",
    )
    members = {k[1:]: None if stat.S_ISDIR(v[3]) else v[-1] for k, v in names.items() if k}
    saves = {k[6:]: v for k, v in members.items() if k.startswith("Saves/")}
    return dict(
        root=names[""][:3], tree=hashed(members), save=hashed(saves), inventory=hashed(names)
    )


def read_domain(app):
    root, path = owner(app)
    return dict(tree=support(root, app["sha256"]), pref=plist(path))


def protect(sealed):
    for bundle, record in sealed.items():
        require(
            bundle == record["app"]["bundle"] and record["state"] == read_domain(record["app"]),
            "sealed sibling changed",
        )
    return hashed({k: v["state"] for k, v in sealed.items()})


def unique(apps):
    paths = [path for a in apps for path in owner(a)]
    require(
        len(set(paths)) == len(paths) and len({a["sha256"] for a in apps}) == len(apps),
        "shared identity",
    )
    existing = [tuple(identity(p)) for p in paths if p.exists()]
    require(len(existing) == len(set(existing)), "aliased domain")


def changes(before, after):
    if before == after:
        return None
    left, right = (v["fields"] if v else {} for v in (before, after))
    keys = sorted(k for k in left.keys() | right.keys() if left.get(k) != right.get(k))
    kind = (
        "created"
        if before is None
        else "removed"
        if after is None
        else "content"
        if keys
        else "serialization"
        if before["sha"] != after["sha"]
        else "metadata"
    )
    return dict(
        kind=kind, keys=keys, replaced=bool(before and after and before["inode"] != after["inode"])
    )
