"""Dedicated build, resource monitoring and private Mac players. No shared Editor."""

import os
import subprocess
import time
from contextlib import contextmanager
from pathlib import Path

from player_sim.storage import (
    BASE,
    atomic,
    canonical,
    checked_id,
    config,
    digest,
    file_hash,
    git,
    new_dir,
    read,
    require,
    rows,
    safe,
    sync_dir,
    tree_hash,
    uid,
)
from .engine import build, build_review, mac, settlement, isolation_review, transport
from .engine.checkpoints import checkpoint, identity, verify_resume
from .engine.controls import tap
from .store import HOME
from . import retire
from .space import MIB, GIB, measure
from .design import PLAN

CFG = config()
VIEW = (1280, 800)
_ORIGINAL = build.fingerprint
_clean = build.clean_env


def fingerprint(cfg):
    return digest(
        canonical(
            [
                _ORIGINAL(cfg),
                "six-way-v4",
                *[
                    file_hash(BASE / "sixway" / p)
                    for p in (
                        "engine/__init__.py",
                        "launcher.py",
                        "space.py",
                        "retire.py",
                        "store.py",
                    )
                ],
            ]
        )
    )


build.fingerprint = fingerprint
# Each study export is fresh. Never populate or consume an old import cache.
build.save_imports = lambda cfg, clone: None


def worker(args, *, store, space, timeout, **kw):
    flag = store.home / "worker.json"
    store.validate(idle=True)
    space.check("child-start", monitor=True)
    until = time.monotonic() + timeout
    check = kw.pop("check", False)
    child = subprocess.Popen(args, stdin=subprocess.DEVNULL, start_new_session=True, **kw)
    marker = dict(pid=child.pid, owner=store.owner, command=Path(args[0]).name)
    atomic(flag, marker)
    try:
        while child.poll() is None:
            try:
                child.wait(timeout=min(3, max(0.01, until - time.monotonic())))
            except subprocess.TimeoutExpired:
                require(time.monotonic() < until, "build operation timeout")
                space.check("build-poll", monitor=True)
        require(child.returncode == 0 or not check, "private build worker failed")
        return subprocess.CompletedProcess(args, child.returncode)
    finally:
        if child.poll() is None:
            require(read(flag) == marker and os.getpgid(child.pid) == child.pid, "unowned worker")
            child.terminate()
            try:
                child.wait(timeout=20)
            except subprocess.TimeoutExpired:
                require(
                    read(flag) == marker and os.getpgid(child.pid) == child.pid, "unowned worker"
                )
                child.kill()
                child.wait(timeout=10)
        require(read(flag) == marker, "worker lease replaced")
        flag.unlink()
        sync_dir(store.home)


def guard_workers(store, folder):
    """Require absence of surviving writers in the export before any retirement."""
    store.validate(idle=True)
    # No command line or environment enumeration, only paths held open under this unit.
    result = subprocess.run(
        ["/usr/sbin/lsof", "-nP", "-t", "+D", folder],
        stdin=subprocess.DEVNULL,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        timeout=90,
        env=_clean(),
    )
    require(
        result.returncode == 1 and not result.stdout.strip() and not result.stderr.strip(),
        "build artifacts may still be open",
    )


class Builder:
    def __init__(self, store, space, root, until):
        self.store, self.space, self.root, self.until = store, space, root, until
        self.tmp = store.home / ("t" + uid()[:8])
        # Keep macOS IPC socket names short. Preserve any ambiguous leftover IPC files.
        store.journal("assignments").write(
            "builder_tmp",
            directory=self.tmp.name,
            parent=root.name,
            purpose="private worker temporary files",
            keep=True,
        )
        new_dir(self.tmp)

    def run(self, args, **kw):
        timeout = min(kw.pop("timeout", 1500), self.until - time.monotonic())
        require(timeout > 1, "build time exhausted")
        env = kw.pop("env", _clean())
        require("OPENAI_API_KEY" not in env, "credential in child environment")
        env.update(TMPDIR=str(self.tmp) + "/", UPM_CACHE_ROOT=str(self.root / "scratch/upm"))
        return worker(args, store=self.store, space=self.space, env=env, timeout=timeout, **kw)


def create(store, space, key, count):
    require(
        store.home == HOME == mac.ROOT == build.ROOT == build_review.ROOT
        and not build.cache_path(CFG).exists(),
        "incorrect launcher root or unexpected cache",
    )
    require(not git("status", "--porcelain", "--", "Tools/PlayerSimulator"), "commit changes first")
    folder, tokens = retire.enroll_build(store, key, count)
    space.check("export", monitor=True)
    until = time.monotonic() + PLAN["limits"]["build_seconds"]
    job = Builder(store, space, folder, until)
    # Copy only package content and the lookup index. Keep the shared cache read-only.
    cache = Path.home() / "Library/Caches/Unity/upm/db"
    dest = new_dir(new_dir(folder / "scratch/upm") / "db")
    for name in ("content-v2", "index-v5"):
        if safe(cache / name).is_dir():
            job.run(["/bin/cp", "-cR", cache / name, dest], check=True)
    assigned = iter([uid(), *(token[1:] for token in tokens)])
    prior = (build.uid, build.subprocess)
    build.uid, build.subprocess = lambda: next(assigned), job
    try:
        descriptors = build.create(CFG, folder, count, deadline=until)
    finally:
        build.uid, build.subprocess = prior
    require(
        [v["bundle"] for v in descriptors] == [build.PREFIX + t for t in tokens],
        "unexpected build domains",
    )
    guard_workers(store, folder)
    guard_workers(store, job.tmp)
    space.check("manifest", 128 * MIB)
    retire.bind(store, key)
    for rec in descriptors:
        space.external.update(build.domain_paths(rec["bundle"]))
    # Cache measurement only for sealed artifacts with no active writers.
    for rec in read(folder / "retire.json")["items"]:
        p = folder / rec["path"]
        if p.is_dir():
            space.known[p] = sum(measure(p).values()) + max(
                p.stat().st_blocks * 512, p.stat().st_size
            )
    space.check("built", 128 * MIB, announce=True)
    return folder, descriptors


@contextmanager
def game(space, descriptor, run, resume=None, *, until):
    class Checked(transport.Channel):
        def send(self, action=None, *, quit_game=False, diagnostic=None):
            if not quit_game:
                require(time.monotonic() < until, "life deadline")
                space.check("input", 32 * MIB)
            return super().send(action, quit_game=quit_game, diagnostic=diagnostic)

    short = "t" + uid()[:8]
    space.store.journal("assignments").write(
        "player_tmp",
        directory=short,
        parent=run.name,
        purpose="private player temporary files",
        keep=True,
    )
    tmp = new_dir(space.store.home / short)
    previous = mac.Channel, build.clean_env
    mac.Channel = Checked
    build.clean_env = lambda: dict(_clean(), TMPDIR=str(tmp) + "/")
    try:
        with mac.game(CFG, descriptor, run, VIEW, resume) as pair:
            yield pair
    finally:
        mac.Channel, build.clean_env = previous


def sibling_state(root, prefs):
    return [
        tree_hash(root) if root.exists() else None,
        file_hash(prefs) if prefs.exists() else None,
    ]


def isolate(store, space):
    key = "isolation"
    space.phase(key, builds=2, evidence=GIB)
    folder, apps = create(store, space, key, 2)
    ledger = folder / "results.jsonl"
    atomic(
        folder / "assignment.json",
        dict(
            game=CFG["game"],
            mode="scripted",
            simulator=git("rev-parse", "HEAD"),
            sequence="ABABA",
            id=folder.name,
        ),
    )
    saved = {}
    until = time.monotonic() + 600
    for n, label in enumerate("ABABA", 1):
        app = apps[label == "B"]
        root, prefs = build.domain_paths(app["bundle"])
        other = build.domain_paths(apps[label == "A"]["bundle"])
        before = sibling_state(*other)
        require(bool(before[0]) == bool(before[1]) == (n > 1), "unexpected sibling domain")
        run = mac.new_run(folder, f"{n}-{label}")
        with game(space, app, run, saved.get(label), until=until) as (bridge, _):
            if label in saved:
                bridge.send(tap("C"))
            else:
                if label == "B":
                    bridge.send(tap("DownArrow"))
                for k in ("Enter", "Period", "F5"):
                    bridge.send(tap(k))
            bridge.send()
        receipts = run / "investigator/receipts.jsonl"
        events = [r["receipt"] for r in rows(receipts)]
        for r in events:
            settlement.settled(r)
        last = events[-2]
        require(
            identity(last) == identity(events[-1]) == identity(events[-3])
            and last["inventory"]
            and last["character"],
            "unstable save",
        )
        mac.verify_preference(prefs, last["game"], timeout=20)
        if n > 2:
            require(identity(last) == saved[label]["state"], "cold resume changed")
            verify_resume(root, saved[label])
        else:
            require(events[-4]["tick"] > events[-5]["tick"], "failed scripted input")
            saved[label] = checkpoint(root, last, run / "snapshot")
        after = sibling_state(*other)
        require(after == before, "sibling domain or preference changed")
        from player_sim.storage import append

        append(
            ledger,
            label=label,
            run=run.name,
            state=identity(last),
            save_path=str(root),
            prefs=str(prefs),
            sibling=before,
            sibling_after=after,
            digest=saved[label]["sha256"],
            capture=last["sha256"],
            receipts_sha256=file_hash(receipts),
            launch=last["launch"],
            cold=n > 2,
        )
        print("isolated launch", n, "closed", flush=True)
    for k in ("game", "seed", "build", "character"):
        require(saved["A"]["state"][k] != saved["B"]["state"][k], "shared save identity")
    proof = {
        "pass": True,
        "ledger": str(ledger),
        "sha256": file_hash(ledger),
        "sequence": "ABABA",
        "worlds": [saved[l]["state"]["seed"] for l in ("A", "B")],
        "launcher": fingerprint(CFG),
    }
    atomic(mac.isolation_key(CFG), proof)
    return proof


def audit_isolation():
    proof = mac.require_isolated(CFG)
    results = isolation_review.review(CFG)
    require(results["batches"] == 25, "isolation batch count")
    parent = Path(proof["ledger"]).parent
    launches = []
    for row in rows(Path(proof["ledger"])):
        run = parent / checked_id(row["run"])
        require(row["sibling"] == row["sibling_after"], "divergent sibling record")
        launches.append(rows(run / "launches.jsonl")[0])
    return launches, proof
