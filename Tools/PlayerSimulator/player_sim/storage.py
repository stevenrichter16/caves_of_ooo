"""Local, single-owner evidence store. No user supplied paths for live writes."""

import fcntl
import hashlib
import json
import os
import re
import stat
import subprocess
import uuid
from contextlib import ExitStack, contextmanager
from datetime import UTC, datetime
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
REPO = BASE.parents[1]
LEGACY = Path.home() / "coo-verification/player-simulator-v1"
ROOT = LEGACY.with_name("player-simulator-v15")
DEFAULT = BASE / "configs/local.json"


class Refused(RuntimeError):
    pass


def require(ok, message):
    if not ok:
        raise Refused(message)


def now():
    return datetime.now(UTC).isoformat()


def uid():
    return uuid.uuid4().hex


def canonical(obj):
    return json.dumps(
        obj, sort_keys=True, ensure_ascii=False, allow_nan=False, separators=(",", ":")
    ).encode()


def digest(data):
    return hashlib.sha256(data).hexdigest()


def file_hash(path):
    safe(path)
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def checked_id(name):
    require(isinstance(name, str) and re.fullmatch(r"[A-Za-z0-9_-]{1,80}", name), "invalid id")
    return name


def safe(path):
    require(
        path.is_absolute() and ".." not in path.parts and path.resolve() == path, "aliased path"
    )
    for part in (path, *path.parents):
        require(not part.is_symlink(), "symbolic link")
    if path.exists():
        info = path.stat()
        require(
            stat.S_ISDIR(info.st_mode) or (stat.S_ISREG(info.st_mode) and info.st_nlink == 1),
            "unsafe file",
        )
    return path


def tree_hash(root):
    safe(root)
    require(root.is_dir(), "missing tree")
    return digest(
        canonical(
            {
                str(p.relative_to(root)): file_hash(p) if p.is_file() else None
                for p in root.rglob("*")
                if safe(p)
            }
        )
    )


def new_dir(path):
    safe(path).mkdir(mode=0o700)
    return path


def atomic(path, data, *, replace=False):
    """Publish complete files only, never overwrite evidence."""
    safe(path)
    if not isinstance(data, bytes):
        data = canonical(data) + b"\n"
    tmp = path.with_name("." + uid())
    with tmp.open("xb") as out:
        out.write(data)
        out.flush()
        os.fsync(out.fileno())
    try:
        if replace:
            tmp.replace(path)
        else:
            os.link(tmp, path)
    finally:
        tmp.unlink(missing_ok=True)
    sync_dir(path.parent)


def sync_dir(path):
    fd = os.open(path, os.O_RDONLY)
    try:
        os.fsync(fd)
    finally:
        os.close(fd)


def append(path, **fields):
    row = {"schema": 1, "utc": now(), **fields}
    with safe(path).open("ab") as f:
        f.write(canonical(row) + b"\n")
        f.flush()
        os.fsync(f.fileno())
    sync_dir(path.parent)
    return row


def read(path):
    return json.loads(safe(path).read_bytes())


def rows(path):
    if not safe(path).exists():
        return []
    data = path.read_bytes()
    require(not data or data.endswith(b"\n"), "truncated journal")
    return [json.loads(x) for x in data.splitlines()]


def git(*args):
    return subprocess.check_output(["git", "-C", REPO, *args], text=True).strip()


def config(path=DEFAULT):
    cfg = read(Path(path).absolute())
    template = read(DEFAULT)
    require(cfg.keys() == template.keys() and cfg["schema"] == 1, "unknown configuration")
    for key in ("game", "unity", "destination", "profiles", "model", "retries", "max_cost_usd"):
        require(cfg[key] == template[key], "unapproved " + key)
    for key, value in template.items():
        if type(value) is int and value:
            require(type(cfg[key]) is int and 0 < cfg[key] <= value, "budget out of range")
    checked_id(cfg["campaign"])
    require(
        cfg["destination"] == "http://127.0.0.1:19571"
        and cfg["max_cost_usd"] == 0
        and cfg["retries"] == 0
        and cfg["model"] == "qwen3-vl:8b-instruct",
        "local inference only",
    )
    return cfg


def separate(source, target):
    safe(source)
    safe(target)
    require(
        not source.is_relative_to(target) and not target.is_relative_to(source),
        "overlapping source and destination",
    )


@contextmanager
def shared_lock(archive):
    """Serialize with the old runner without creating or modifying a historical file."""
    if safe(archive).exists():
        lock = safe(archive / "lock")
        require(lock.is_file() and lock.stat().st_uid == os.getuid(), "foreign archive lock")
        with lock.open("rb") as f:
            try:
                fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError as e:
                raise Refused("another simulator owns the common lock") from e
            require(not safe(archive / "active.json").exists(), "unreconciled historical child")
            yield
    else:
        yield


@contextmanager
def exclusive(root=ROOT):
    """Fail closed on crash. Recovery requires checking the surviving process."""
    separate(LEGACY, root)
    with ExitStack() as stack:
        if root == ROOT:
            stack.enter_context(shared_lock(LEGACY))
        yield stack.enter_context(_exclusive(root))


@contextmanager
def _exclusive(root):
    separate(REPO, root)
    if not root.parent.exists():
        new_dir(root.parent)
    marker = root / ".owner"
    if not root.exists():
        new_dir(root)
        atomic(marker, {"schema": 1, "path": str(root), "uid": os.getuid()})
    require(
        root.stat().st_uid == os.getuid()
        and root.stat().st_mode & 0o077 == 0
        and marker.is_file()
        and read(marker) == {"schema": 1, "path": str(root), "uid": os.getuid()},
        "foreign store",
    )
    with safe(root / "lock").open("a+") as f:
        try:
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError as e:
            raise Refused("another simulator owns the lock") from e
        require(not safe(root / "active.json").exists(), "unreconciled child, check ownership")
        yield f
