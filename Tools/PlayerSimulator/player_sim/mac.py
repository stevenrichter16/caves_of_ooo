"""Only this adapter may launch a game. It never attaches to a running player."""

import ctypes
import os
import plistlib
import subprocess
import time
from contextlib import contextmanager
from pathlib import Path

from . import build, settlement
from .checkpoints import checkpoint, identity, verify_resume
from .controls import tap
from .storage import (
    ROOT,
    append,
    atomic,
    checked_id,
    file_hash,
    git,
    new_dir,
    now,
    read,
    require,
    rows,
    safe,
    tree_hash,
    uid,
)
from .transport import Channel, check_ready


def executable(pid):
    buf = ctypes.create_string_buffer(4096)
    n = ctypes.CDLL("/usr/lib/libproc.dylib").proc_pidpath(pid, buf, len(buf))
    require(n > 0, "no executable for child")
    return Path(os.fsdecode(buf.value))


def verify_preference(prefs, game_id, timeout=0):
    # cfprefsd may publish the plist several seconds after a clean exit.
    deadline = time.monotonic() + timeout
    while True:
        if safe(prefs).is_file():
            actual = plistlib.loads(prefs.read_bytes()).get("CavesOfOoo.LastGameID")
            if actual is not None:
                require(actual == game_id, "wrong persisted preference")
                return
        require(time.monotonic() < deadline, "preference not persisted")
        time.sleep(0.1)


def preflight(cfg, descriptor, resume=None):
    bundle, product = descriptor["bundle"], descriptor["product"]
    root, prefs = build.domain_paths(bundle)
    app = safe(Path(descriptor["app"]))
    d = app.parent.parent
    require(
        d.parent == ROOT
        and app.parent.name == bundle.split(".")[-1]
        and app.name == product + ".app"
        and product == "PlayerSim" + app.parent.name,
        "unexpected build path",
    )
    require(
        read(app.parent / "build.json") == descriptor
        and descriptor["game"] == cfg["game"]
        and descriptor["launcher"] == build.fingerprint(cfg)
        and file_hash(d / "background.dylib") == descriptor["background"]
        and file_hash(d / "hid.dylib") == descriptor["hid"]
        and tree_hash(app) == descriptor["sha256"],
        "changed build",
    )
    exe = build.binary(app, bundle, product)
    if resume:
        require(
            root.is_dir()
            and prefs.is_file()
            and safe(root / ".sim-owner").read_text() == descriptor["sha256"],
            "foreign resume",
        )
        verify_resume(root, resume)
        verify_preference(prefs, resume["state"]["game"])
    else:
        build.fresh(bundle, product)
        new_dir(root)
        new_dir(root / "Saves")
        atomic(root / ".sim-owner", descriptor["sha256"].encode())
    return app, exe, root


def new_run(parent, name):
    run = new_dir(parent / name)
    for subdir in ("frames", "views", "player", "observer", "investigator"):
        new_dir(run / subdir)
    return run


@contextmanager
def game(cfg, descriptor, run, viewport, resume=None):
    require(tuple(viewport) in ((1280, 800), (1024, 640)), "invalid viewport")
    app, exe, root = preflight(cfg, descriptor, resume)
    launch = uid()
    directory = new_dir(run / "investigator" / launch)
    active = ROOT / "active.json"
    info = dict(
        bundle=descriptor["bundle"],
        product=descriptor["product"],
        root=str(root),
        launch=launch,
        width=viewport[0],
        height=viewport[1],
        batch=False,
        muted=True,
    )
    env = dict(
        build.clean_env(),
        SIM_LAUNCH=launch,
        SIM_OWNER=descriptor["sha256"],
        SIM_ROOT=str(root),
        SIM_BUNDLE=info["bundle"],
        COO_BUILD_PRODUCT=info["product"],
        COO_APP=str(app),
        COO_KEYS=str(directory),
        COO_KEY_DRIVER=str(directory),
        DYLD_INSERT_LIBRARIES=":".join(
            str(app.parent.parent / x) for x in ("hid.dylib", "background.dylib")
        ),
    )
    manifest = dict(
        schema=1,
        utc=now(),
        run=run.name,
        executable=str(exe),
        info=info,
        keys=str(directory),
        build=descriptor,
        resume=resume,
    )
    atomic(directory / "launch.json", manifest)
    atomic(active, manifest)
    with (directory / "output.log").open("xb") as output:
        child = subprocess.Popen(
            [
                exe,
                "-screen-fullscreen",
                "0",
                "-screen-width",
                str(viewport[0]),
                "-screen-height",
                str(viewport[1]),
                "-logFile",
                directory / "player.log",
            ],
            env=env,
            cwd=directory,
            stdin=subprocess.DEVNULL,
            stdout=output,
            stderr=output,
            start_new_session=True,
        )
    lease = {**manifest, "pid": child.pid}
    atomic(active, lease, replace=True)
    append(run / "launches.jsonl", event="start", **lease)

    def owner():
        require(
            child.poll() is None
            and executable(child.pid) == exe
            and read(active) == lease
            and read(directory / "launch.json") == manifest
            and safe(root / ".sim-owner").read_text() == descriptor["sha256"],
            "lost ownership or child exit",
        )

    channel = None
    closing = False
    try:
        deadline = time.monotonic() + 90
        while not safe(directory / "ready").exists():
            owner()
            require(time.monotonic() < deadline, "startup timeout")
            time.sleep(0.1)
        owner()
        check_ready(directory, dict(info, pid=child.pid))
        require(
            safe(directory / "background").read_text() == f"{child.pid} {launch}",
            "no native background confirmation",
        )
        channel = Channel(run, directory, launch, viewport, owner)
        first = channel.send()
        yield channel, first
        closing = True
        channel.send(quit_game=True)
        require(child.wait(timeout=30) == 0, "unclean quit")
    finally:
        if child.poll() is None:
            if channel is not None and not channel.pending and not closing:
                try:
                    channel.send(quit_game=True)
                    child.wait(timeout=15)
                except (OSError, RuntimeError, ValueError, subprocess.TimeoutExpired) as exc:
                    append(run / "launches.jsonl", event="quit_failed", error=type(exc).__name__)
            if child.poll() is None:
                owner()
                child.terminate()
                child.wait(timeout=15)
        require(read(active) == lease, "wrong lease")
        append(run / "launches.jsonl", event="exit", pid=child.pid, code=child.returncode)
        active.unlink()
    receipts = rows(run / "investigator/receipts.jsonl")
    for row in receipts:
        settlement.settled(row["receipt"])
    # The native observer exits 82 on actual activation. Unity's software focus is recorded
    # separately and can remain true even when macOS prohibits application activation.


def isolation_key(cfg):
    return ROOT / ("isolation-" + build.fingerprint(cfg) + ".json")


def require_isolated(cfg):
    path = safe(isolation_key(cfg))
    require(path.is_file(), "run isolate for this build configuration first")
    proof = read(path)
    require(
        proof["launcher"] == build.fingerprint(cfg)
        and proof["sequence"] == "ABABA"
        and proof["pass"] is True
        and len(set(proof["worlds"])) == 2,
        "invalid isolation evidence",
    )
    ledger = safe(Path(proof["ledger"]))
    require(
        ledger.is_relative_to(ROOT) and file_hash(ledger) == proof["sha256"],
        "isolation ledger changed",
    )
    records = rows(ledger)
    require(
        "".join(r["label"] for r in records) == "ABABA"
        and len(records) == 5
        and len({r["launch"] for r in records}) == 5
        and len({r["save_path"] for r in records}) == 2
        and len({r["prefs"] for r in records}) == 2,
        "invalid isolation sequence",
    )
    for i, r in enumerate(records):
        original = records[i % 2]
        receipts = ledger.parent / checked_id(r["run"]) / "investigator/receipts.jsonl"
        require(file_hash(receipts) == r["receipts_sha256"], "changed isolation receipts")
        for item in rows(receipts):
            settlement.settled(item["receipt"])
        require(
            r["cold"] == (i >= 2)
            and r["state"] == original["state"]
            and r["digest"] == original["digest"]
            and r["save_path"] == original["save_path"]
            and file_hash(
                ledger.parent
                / checked_id(r["run"])
                / "frames"
                / (checked_id(r["capture"]) + ".png")
            )
            == r["capture"],
            "missing or inconsistent isolation evidence",
        )
    return proof


def isolate(cfg, window=None):
    case = new_dir(ROOT / ("iso-" + uid()))
    print("Scripted isolation", case, flush=True)
    atomic(
        case / "assignment.json",
        dict(
            schema=1,
            utc=now(),
            id=case.name,
            mode="scripted",
            sequence="ABABA",
            game=cfg["game"],
            simulator=git("rev-parse", "HEAD"),
        ),
    )
    ledger = case / "results.jsonl"
    builds = (
        build.create(cfg, case, 2, deadline=window.until) if window else build.create(cfg, case, 2)
    )
    require(builds[0]["bundle"] != builds[1]["bundle"], "duplicate identities")
    saved = {}
    for n, letter in enumerate("ABABA", 1):
        if window:
            # Restrict measurement accounting to run directories. Build exports are separate.
            spent = sum(
                f.stat().st_size
                for run in case.glob("[1-5]-[AB]")
                for f in run.rglob("*")
                if f.is_file()
            )
            window.check(spent, 128 * 1024**2)
        build_info = builds[letter == "B"]
        root, prefs = build.domain_paths(build_info["bundle"])
        sibling, _ = build.domain_paths(builds[letter == "A"]["bundle"])
        require(sibling.exists() == (n > 1), "unexpected sibling domain")
        before = tree_hash(sibling) if sibling.exists() else None
        run = new_run(case, f"{n}-{letter}")
        print(run, flush=True)
        with game(cfg, build_info, run, (1280, 800), saved.get(letter)) as (bridge, _):
            if letter in saved:
                bridge.send(tap("C"))
            else:
                if letter == "B":
                    bridge.send(tap("DownArrow"))
                bridge.send(tap("Enter"))
                bridge.send(tap("Period"))
                bridge.send(tap("F5"))
            bridge.send()
        require((tree_hash(sibling) if sibling.exists() else None) == before, "sibling changed")
        events = [r["receipt"] for r in rows(run / "investigator/receipts.jsonl")]
        for event in events:
            settlement.settled(event)
        last = events[-2]
        require(
            identity(last) == identity(events[-1]) == identity(events[-3]),
            "capture or shutdown changed game",
        )
        require(last["inventory"] and last["character"], "missing character")
        verify_preference(prefs, last["game"], timeout=20)
        if letter in saved:
            require(identity(last) == saved[letter]["state"], "divergent cold resume")
            verify_resume(root, saved[letter])
        else:
            require(events[-4]["tick"] > events[-5]["tick"], "action not verified")
            saved[letter] = checkpoint(root, last, run / "snapshot")
        append(
            ledger,
            label=letter,
            run=run.name,
            state=identity(last),
            save_path=str(root),
            prefs=str(prefs),
            sibling=before,
            digest=saved[letter]["sha256"],
            capture=last["sha256"],
            receipts_sha256=file_hash(run / "investigator/receipts.jsonl"),
            launch=last["launch"],
            cold=n > 2,
        )
    for field in ("game", "seed", "build", "character"):
        require(saved["A"]["state"][field] != saved["B"]["state"][field], "shared " + field)
    proof = {
        "pass": True,
        "launcher": build.fingerprint(cfg),
        "sequence": "ABABA",
        "worlds": [saved[k]["state"]["seed"] for k in "AB"],
        "ledger": str(ledger),
        "sha256": file_hash(ledger),
    }
    atomic(isolation_key(cfg), proof, replace=True)
    return proof
