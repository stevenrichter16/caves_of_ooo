"""Descriptor-relative retirement for a closed v4 build. Never remove a run or build root."""

import ctypes
import gzip
import hashlib
import json
import os
import re
import stat
import sys
from contextlib import contextmanager

from player_sim.storage import (
    atomic,
    canonical,
    checked_id,
    digest,
    file_hash,
    new_dir,
    read,
    require,
    safe,
    uid,
)
from .store import identity

RD = os.O_RDONLY | os.O_NOFOLLOW | os.O_CLOEXEC
DIR = RD | os.O_DIRECTORY


def allowed(tokens):
    items = {
        "source": "original export",
        "clone": "generated Unity project and imports",
        "project.tar": "pinned export archive",
        "hid.dylib": "private input helper",
        "background.dylib": "private focus helper",
        "scratch": "private temporary files",
    }
    for token in tokens:
        require(re.fullmatch("s[0-9a-f]{32}", token), "unsafe product")
        stem = token + "/PlayerSim" + token
        items[stem + ".app"] = "isolated application"
        items[stem + "_BurstDebugInformation_DoNotShip"] = "intermediate compiler output"
    return items


def _id(info):
    return [info.st_dev, info.st_ino, info.st_uid]


def _metadata(s, dev):
    require(
        s.st_dev == dev
        and s.st_uid == os.getuid()
        and (stat.S_ISDIR(s.st_mode) or stat.S_ISREG(s.st_mode) and s.st_nlink == 1),
        "unexpected link, mount, type or owner",
    )
    return [*_id(s), s.st_mode, s.st_size, s.st_mtime_ns]


@contextmanager
def directory(path, expected):
    """Walk from / without following any component, verify the open directory."""
    fd = os.open("/", DIR)
    try:
        for part in path.parts[1:]:
            nxt = os.open(part, DIR, dir_fd=fd)
            os.close(fd)
            fd = nxt
        require(_id(os.fstat(fd)) == expected, "parent replaced")
        yield fd
    finally:
        os.close(fd)


def _exclusive_move(a, x, b, y):
    libc = ctypes.CDLL(None, use_errno=True)
    fn, flag = (libc.renameatx_np, 4) if sys.platform == "darwin" else (libc.renameat2, 1)
    if fn(a, os.fsencode(x), b, os.fsencode(y), flag) != 0:
        raise OSError(ctypes.get_errno(), "exclusive rename refused")
    os.fsync(a)
    os.fsync(b)


def _walk(fd, name, dev, files, prefix="", *, remove=False):
    """Pin each original object. Never use path recursion or remove an unlisted member."""
    s = os.stat(name, dir_fd=fd, follow_symlinks=False)
    info = _metadata(s, dev)
    is_dir = stat.S_ISDIR(s.st_mode)
    child = os.open(name, DIR if is_dir else RD, dir_fd=fd)
    try:
        require(_metadata(os.fstat(child), dev) == info, "object changed on open")
        if is_dir:
            names = sorted(os.listdir(child))
            info.append(digest(canonical(names)))
        else:
            with os.fdopen(os.dup(child), "rb") as f:
                info.append(hashlib.file_digest(f, "sha256").hexdigest())
        if remove:
            require(files.get(prefix) == info, "foreign or changed member")
        else:
            files[prefix] = info
        if is_dir:
            for n in names:
                _walk(child, n, dev, files, prefix + "/" + n, remove=remove)
        if remove:
            # Move exclusively to an unpredictable slot before unlink. If a name was
            # exchanged between lookup and rename, keep it and fail the identity check.
            slot = ".retiring-" + uid()
            _exclusive_move_unsynced(fd, name, slot)
            actual = os.stat(slot, dir_fd=fd, follow_symlinks=False)
            require(
                _id(actual) == _id(os.fstat(child))
                and (is_dir or _metadata(actual, dev) == info[:-1]),
                "changed during retirement",
            )
            (os.rmdir if is_dir else os.unlink)(slot, dir_fd=fd)
        else:
            require(_metadata(os.fstat(child), dev) == info[:-1], "changing writer")
    finally:
        os.close(child)


def _exclusive_move_unsynced(fd, x, y):
    # The enclosing item is durably marked "removing" first. An interruption within
    # one object always requires reconciliation. Never restart a partial traversal.
    if _rename(fd, os.fsencode(x), fd, os.fsencode(y), _flag) != 0:
        raise OSError(ctypes.get_errno(), "member changed")


_lib = ctypes.CDLL(None, use_errno=True)
_rename, _flag = (_lib.renameatx_np, 4) if sys.platform == "darwin" else (_lib.renameat2, 1)


def inventory(p, parent):
    files = {}
    with directory(p.parent, parent) as fd:
        _walk(fd, p.name, parent[0], files)
    return files


def _events(store, key):
    return [r for r in store.journal("cleanup").items if r["data"]["unit"] == key]


def _record(store, key, event, **data):
    store.journal("cleanup").write(event, unit=key, **data)


def enroll_build(store, key, count):
    store.validate(idle=True)
    checked_id(key)
    require(
        (key == "isolation" and count == 2) or (key != "isolation" and count == 1),
        "only isolation may keep two apps",
    )
    events = store.journal("cleanup").items
    opened = {r["data"]["unit"] for r in events if r["kind"] == "register"}
    retired = {r["data"]["unit"] for r in events if r["kind"] == "retired"}
    require(key not in opened and opened == retired, "build still present or repeated")
    require(len(opened) < 10, "build limit")
    require(not list((store.home / "quarantine").iterdir()), "unresolved staging")
    descriptor = dict(
        directory=("iso-" if count == 2 else "build-") + uid(),
        owner=store.owner,
        tokens=["s" + uid() for _ in range(count)],
        last="full unit review",
    )
    descriptor["items"] = allowed(descriptor["tokens"])
    _record(store, key, "register", spec=descriptor)
    root = new_dir(store.home / descriptor["directory"])
    atomic(root / "unit.json", descriptor)
    new_dir(root / "scratch")
    _record(store, key, "created", inode=identity(root))
    return root, descriptor["tokens"]


def registered(store, key):
    entries = _events(store, key)
    require([x["kind"] for x in entries[:2]] == ["register", "created"], "no registered unit")
    spec = entries[0]["data"]["spec"]
    require(
        re.fullmatch(r"(iso|build)-[a-f0-9]{32}", spec["directory"])
        and spec["owner"] == store.owner
        and spec["items"] == allowed(spec["tokens"]),
        "invalid registration",
    )
    root = store.home / spec["directory"]
    require(
        identity(root) == entries[1]["data"]["inode"]
        and root.stat().st_dev == store.home.stat().st_dev
        and read(root / "unit.json") == spec,
        "unit substituted",
    )
    return root, spec


def bind(store, key):
    """Called by the exclusive builder when the generated tree stops changing."""
    store.validate(idle=True)
    root, spec = registered(store, key)
    require(_events(store, key)[-1]["kind"] == "created", "duplicate binding")
    items = []
    for rel, purpose in spec["items"].items():
        p = safe(root / rel)
        if not p.exists() and rel.endswith("_DoNotShip"):
            continue
        require(p.exists() and identity(p)[0] == root.stat().st_dev, "missing or mounted artifact")
        if rel == "clone":
            require(
                {v.name for v in p.iterdir()}
                <= {
                    "Assets",
                    "ProjectSettings",
                    "Packages",
                    "Library",
                    "Logs",
                    "UserSettings",
                    "Temp",
                    "obj",
                },
                "unknown project member",
            )
        if rel == "source":
            require(
                {v.name for v in p.iterdir()} == {"Assets", "ProjectSettings", "Packages"},
                "unknown export member",
            )
        parent = identity(p.parent)
        files = inventory(p, parent)
        name = uid()
        manifest = root / (name + ".json.gz")
        atomic(manifest, gzip.compress(canonical(files), compresslevel=1, mtime=0))
        items.append(
            dict(
                item=name,
                path=rel,
                why=purpose,
                parent=parent,
                inode=identity(p),
                size=sum(v[4] for v in files.values()),
                sha=file_hash(manifest),
            )
        )
    plan = dict(items=items, quarantine=identity(store.home / "quarantine"))
    atomic(root / "retire.json", plan)
    _record(store, key, "bound", plan=digest(canonical(plan)))
    return items


def manifest(store, key):
    root, spec = registered(store, key)
    plan = read(root / "retire.json")
    bound = [e for e in _events(store, key) if e["kind"] == "bound"]
    require(
        len(bound) == 1
        and bound[0]["data"]["plan"] == digest(canonical(plan))
        and plan["quarantine"] == identity(store.home / "quarantine"),
        "retirement plan changed",
    )
    for item in plan["items"]:
        require(
            item["path"] in spec["items"]
            and re.fullmatch("[0-9a-f]{32}", item["item"])
            and file_hash(root / (item["item"] + ".json.gz")) == item["sha"],
            "unowned artifact",
        )
    return root, plan


def _locate(store, root, item):
    old = safe(root / item["path"])
    q = safe(store.home / "quarantine" / item["item"])
    require(
        identity(old.parent) == item["parent"] and not (old.exists() and q.exists()),
        "conflict or replaced parent",
    )
    return old, q


def _contents(root, item):
    return json.loads(gzip.decompress((root / (item["item"] + ".json.gz")).read_bytes()))


def _move(store, plan, root, it, *, restore=False):
    store.validate(idle=True)
    old, q = _locate(store, root, it)
    a, b = (q, old) if restore else (old, q)
    left, right = (
        (plan["quarantine"], it["parent"]) if restore else (it["parent"], plan["quarantine"])
    )
    require(identity(a) == it["inode"] and not b.exists(), "unverified source or occupied target")
    with directory(a.parent, left) as fd, directory(b.parent, right) as out:
        _exclusive_move(fd, a.name, out, b.name)
        require(
            _id(os.stat(b.name, dir_fd=out, follow_symlinks=False)) == it["inode"],
            "moved identity mismatch",
        )


def retire(store, key, verify, *, interrupt=None):
    """Verify returns identical sealed facts before staging, in quarantine and afterwards."""
    store.validate(idle=True)
    root, plan = manifest(store, key)
    events = _events(store, key)
    stages = [e["kind"] for e in events]
    require(
        "retired" not in stages and "conflict" not in stages and "restored" not in stages,
        "closed or disputed retirement",
    )
    done = {e["data"]["item"] for e in events if e["kind"] == "removed"}
    started = {e["data"]["item"] for e in events if e["kind"] == "removing"}
    require(started == done, "interrupted removal needs manual reconciliation")
    expected = [e["data"]["proof"] for e in events if e["kind"] == "verified"]
    if not expected:
        require(stages[-1] == "bound", "unverified retirement")
        proof = verify(True)
        require(proof, "no verification")
        _record(store, key, "verified", proof=proof)
    else:
        proof = expected[0]
        require(verify(False) == proof, "prior verification no longer holds")
    items = plan["items"]
    staged = {e["data"]["item"] for e in events if e["kind"] == "stage"}
    for it in items:
        old, q = _locate(store, root, it)
        if it["item"] in done:
            require(not old.exists() and not q.exists(), "retired path reused")
            continue
        if it["item"] not in staged:
            require(not q.exists() and old.exists(), "unexpected quarantine entry")
            _record(store, key, "stage", item=it["item"])
        if old.exists():
            if interrupt:
                interrupt("before")
            _move(store, plan, root, it)
            if interrupt:
                interrupt("after")
        require(q.exists() and identity(q) == it["inode"], "missing staged item")
    try:
        for it in items:
            if it["item"] not in done:
                _, q = _locate(store, root, it)
                require(
                    inventory(q, plan["quarantine"]) == _contents(root, it), "unexpected contents"
                )
        require(verify(False) == proof, "staged replay failed")
    except Exception:
        if not done:
            for it in items:
                try:
                    _move(store, plan, root, it, restore=True)
                except Exception:
                    _record(store, key, "conflict", item=it["item"])
                    raise
            _record(store, key, "restored")
        raise
    _record(store, key, "replayed", proof=proof)
    for it in items:
        if it["item"] in done:
            continue
        store.validate(idle=True)
        old, q = _locate(store, root, it)
        require(not old.exists() and identity(q) == it["inode"], "old path reused or item changed")
        files = _contents(root, it)
        _record(store, key, "removing", item=it["item"])
        with directory(q.parent, plan["quarantine"]) as fd:
            _walk(fd, q.name, it["inode"][0], files, remove=True)
            os.fsync(fd)
        _record(store, key, "removed", item=it["item"], size=it["size"])
    require(verify(False) == proof, "post-cleanup replay failed")
    _record(store, key, "retired", proof=proof)


def audit(store, key, verify):
    root, plan = manifest(store, key)
    events = _events(store, key)
    kinds = [e["kind"] for e in events]
    if kinds[-1] == "bound":
        require(verify(True), "retained artifacts unverified")
        return "retained"
    require(
        kinds[-1] == "retired"
        and "replayed" in kinds
        and {e["data"]["item"] for e in events if e["kind"] == "removed"}
        == {it["item"] for it in plan["items"]},
        "incomplete retirement",
    )
    for it in plan["items"]:
        a, b = _locate(store, root, it)
        require(not a.exists() and not b.exists(), "retired location reused")
    result = verify(False)
    require(
        result and all(e["data"]["proof"] == result for e in events if "proof" in e["data"]),
        "archived inspection mismatch",
    )
    return "verified before removal"
