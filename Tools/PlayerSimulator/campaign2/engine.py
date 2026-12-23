"""Owned snapshots, exact scripted restoration, inspection and retirement.

All game-side files live in the new study and generated private products. The
archive reader never launches a player, observes an active save or edits a game.
"""

import shutil
import time
from contextlib import contextmanager
from pathlib import Path

from player_sim.checkpoints import checkpoint, identity, verify_resume
from player_sim.storage import (
    atomic,
    canonical,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
    tree_hash,
)
from sixway import retire
from sixway.experiment import log
from sixway.space import GIB, MIB

from . import capture, instrument, operations, plan, scripts
from .runtime import export_wait, launcher
from .runtime.engine import build, build_review, mac


def registered(st, unit):
    folder, spec = retire.registered(st, unit)
    require(
        len(spec["tokens"]) == operations.count(unit)
        and len(set(spec["tokens"])) == len(spec["tokens"]),
        "wrong application count",
    )
    return folder, spec


def record(st, unit, name):
    require(name in {job.name for job in operations.UNITS[unit]}, "unexpected run")
    (closed,) = [v for v in log(st, "closed") if v["unit"] == unit]
    folder, _ = registered(st, unit)
    run = safe(folder / name)
    require(file_hash(run / "record.json") == closed["results"][name]["record"], "altered setup")
    return run, read(run / "record.json")


def parent(st, world):
    if not world:
        return None
    run, result = record(st, "parents", "parent-" + world)
    saved = result["saved"]
    path = safe(run / "snapshot")
    require(
        str(path) == saved["path"]
        and saved["sha256"] == tree_hash(path)
        and path.parent.parent.parent == st.home,
        "changed or foreign parent",
    )
    return saved


def compare(st, job, setup):
    if not job.playing:
        return None
    return scripts.qualify(
        setup, *[record(st, k, k + "-" + job.scenario)[1]["setup"] for k in ("test-a", "test-b")]
    )


def transplant(snapshot, domain, saved):
    """Only one named slot from a frozen, verified snapshot into a brand new Saves."""
    dest = safe(domain / "Saves")
    game = checked_id(saved["state"]["game"])
    require(
        tree_hash(snapshot) == saved["sha256"]
        and str(snapshot) == saved["path"]
        and list(snapshot.iterdir()) == [snapshot / game]
        and dest.is_dir()
        and not list(dest.iterdir()),
        "unexpected save ownership or contents",
    )
    require(
        all(safe(p).is_file() for p in (snapshot / game).iterdir()), "nested member in snapshot"
    )
    shutil.copytree(snapshot / game, dest / game, symlinks=True, dirs_exist_ok=False)
    verify_resume(domain, saved)


@contextmanager
def fork(st, app, job, saved):
    """The stock launch guard creates and verifies the fresh domain before cloning."""
    if saved is None:
        require(not job.parent, "missing snapshot")
        yield
        return
    original = mac.preflight
    seen = False

    def check(cfg, descriptor, resume=None):
        nonlocal seen
        require(
            not seen
            and cfg == launcher.CFG
            and descriptor == app
            and resume is None
            and st.home == launcher.HOME
            and saved == parent(st, job.parent),
            "wrong fork assignment",
        )
        st.validate(idle=True)
        st.running()
        out = original(cfg, descriptor, resume)
        domain = out[2]
        root, prefs = build.domain_paths(app["bundle"])
        require(
            domain == root
            and not prefs.exists()
            and (safe(domain / ".sim-owner")).read_text() == app["sha256"],
            "unexpected destination identity",
        )
        transplant(Path(saved["path"]), domain, saved)
        seen = True
        return out

    mac.preflight = check
    try:
        yield
        require(seen and parent(st, job.parent) == saved, "unverified clone")
    finally:
        mac.preflight = original


def siblings(apps, app):
    return {
        d["bundle"]: launcher.sibling_state(*build.domain_paths(d["bundle"]))
        for d in apps
        if d != app
    }


def run_index(st, book, job, run, registration, saved, opening, data, app, *, creating):
    """Index immutable shared records without copying credentials, calls or raw images."""
    events = rows(run / "player/events.jsonl")
    selected = [e for e in events if e["event"] == "view"]
    calls = [
        dict(
            slot=e["slot"],
            batch=e["batch"],
            utc=e["utc"],
            packet=book.attempts[e["slot"]]["packet"],
            body=book.attempts[e["slot"]]["body"],
            receipt=book.receipts[e["slot"]]["hash"],
        )
        for e in selected
    ]
    starts = data["setup"]["marks"]
    number = starts.get("exposure", starts.get("aligned", starts.get("saved", 1)))
    r = rows(run / "investigator/receipts.jsonl")[number - 1]["receipt"]
    manifest = dict(
        schema=2,
        grant=plan.GRANT,
        study=plan.STUDY,
        assignment=job.name,
        parent=job.parent,
        checkpoint=saved and saved["sha256"],
        mode="controlled" if job.calls == 3 else "silent" if job.calls else "script",
        simulator=st.enrollment["revision"],
        game=plan.PLAN["game"],
        build=app,
        contract=plan.PIN,
        operations=operations.signature(),
        requested_world=None,
        world=r["seed"],
        policy_seed=plan.SEED,
        provider_seed=None,
        initial_batch=number,
        initial_state=digest(canonical(r)),
        raw=r["sha256"],
        view=[1280, 800],
        profile="curious" if job.calls else None,
        handoff=digest(canonical(registration)),
        deadline=opening["until"],
        started=opening["started"],
        model=plan.PLAN["model"] if job.calls else None,
        transport="A1" if job.calls else None,
        privacy="local evidence, only registered public projection to provider",
        api_usd=0,
        calls=len(calls),
        known_tokens=sum(book.receipts[c["slot"]]["tokens"] or 0 for c in calls),
        unknown_usage=sum(book.receipts[c["slot"]]["tokens"] is None for c in calls),
        exit=data["played"]["end"] if job.calls else "script-ended",
    )
    if creating:
        atomic(run / "manifest.json", manifest)
        atomic(run / "calls.jsonl", b"".join(canonical(c) + b"\n" for c in calls))
    require(
        read(run / "manifest.json") == manifest and rows(run / "calls.jsonl") == calls,
        "manifest or call index changed",
    )


def run_one(runner, unit, folder, apps, job, app):
    st = runner.store
    runner.ready()
    runner.book.check(30)
    runner.capacity.check("game", 64 * MIB)
    st.validate(idle=True)
    saved = parent(st, job.parent)
    run = mac.new_run(folder, job.name)
    before = siblings(apps, app)
    reg = scripts.registration(job)
    atomic(run / "registration.json", reg)
    start = time.monotonic()
    limit = start + job.seconds
    st.journal("assignments").write(
        "launch",
        unit=unit,
        run=job.name,
        bundle=app["bundle"],
        registration=digest(canonical(reg)),
        before=before,
        restore=saved,
        started=start,
        until=limit,
    )
    played = None
    with (
        fork(st, app, job, saved),
        launcher.game(runner.capacity, app, run, until=limit) as (bridge, _),
    ):
        trace = capture.Trace(job, bridge)
        setup = capture.scripted(job, trace, saved)
        match = compare(st, job, setup)
        stamp = dict(setup=setup, match=match)
        atomic(run / "handoff.json", stamp)
        st.journal("assignments").write(
            "handoff",
            unit=unit,
            run=job.name,
            launch=bridge.launch,
            batch=trace.index,
            digest=digest(canonical(stamp)),
        )
        if job.playing:
            from .play import live

            played = live(runner, run, job, trace, setup, match, limit)
    final = None
    if not job.parent:
        r = [x["receipt"] for x in rows(run / "investigator/receipts.jsonl")]
        last = r[-2]
        require(
            setup["available"] and identity(last) == identity(r[-1]) == identity(r[-3]),
            "parent checkpoint unavailable",
        )
        root, prefs = build.domain_paths(app["bundle"])
        mac.verify_preference(prefs, last["game"], timeout=20)
        final = checkpoint(root, last, run / "snapshot")
    after = siblings(apps, app)
    require(before == after, "changed sibling")
    data = dict(**stamp, saved=final, after=after, played=played)
    run_index(
        st,
        runner.book,
        job,
        run,
        reg,
        saved,
        dict(started=start, until=limit),
        data,
        app,
        creating=True,
    )
    atomic(run / "record.json", data)
    state = dict(record=file_hash(run / "record.json"), run=tree_hash(run))
    st.journal("assignments").write(
        "exit", unit=unit, run=job.name, ended=time.monotonic(), **{"seal": state}
    )
    print(
        "Sealed",
        job.name,
        "eligible",
        setup["available"],
        "match",
        match and match["matched"],
        "attempts",
        len(runner.book.attempts),
        flush=True,
    )
    return state


def verify_run(st, unit, folder, job, app, seal, book):
    run = safe(folder / job.name)
    require(
        seal == dict(record=file_hash(run / "record.json"), run=tree_hash(run)), "changed run tree"
    )
    (opening,), (hand,), (exited,) = (
        [v for v in log(st, k) if v["unit"] == unit and v["run"] == job.name]
        for k in ("launch", "handoff", "exit")
    )
    saved = parent(st, job.parent)
    reg = scripts.registration(job)
    source = capture.Playback(run)
    info = source.start["info"]
    require(
        opening["bundle"] == info["bundle"] == app["bundle"]
        and source.start["build"] == app
        and source.start["resume"] is None
        and info["root"] == str(build.domain_paths(app["bundle"])[0])
        and reg == read(run / "registration.json")
        and opening["registration"] == digest(canonical(reg))
        and opening["restore"] == saved
        and exited["seal"] == seal
        and opening["until"] == opening["started"] + job.seconds
        and exited["ended"] >= opening["started"],
        "unexpected game lifecycle",
    )
    trace = source.trace(job)
    setup = capture.scripted(job, trace, saved)
    match = compare(st, job, setup)
    stamp = dict(setup=setup, match=match)
    require(
        hand["batch"] == trace.index
        and hand["launch"] == info["launch"]
        and read(run / "handoff.json") == stamp
        and digest(canonical(stamp)) == hand["digest"],
        "setup replay diverged",
    )
    final = played = None
    if job.playing:
        from .play import audit

        played = audit(book, run, job, trace, setup, match)
    elif not job.parent:
        snapshot = run / "snapshot"
        state = identity(trace.frame(trace.index).receipt)
        final = dict(state=state, path=str(snapshot), sha256=tree_hash(snapshot))
        meta = read(snapshot / checked_id(state["game"]) / "Quick.json")
        require(
            meta["GameID"] == state["game"]
            and meta["Turn"] == state["tick"]
            and meta["ActiveZoneID"] == state["zone"],
            "checkpoint no longer matches",
        )
    trace.finish()
    run_index(
        st, book, job, run, reg, saved, opening, read(run / "record.json"), app, creating=False
    )
    require(
        read(run / "record.json")
        == dict(**stamp, saved=final, after=opening["before"], played=played),
        "end state changed",
    )
    return source.start


def inspect(st, unit, folder, spec, apps, starts, intact):
    """App, helpers, reversible script digest, source logs and every launch link."""
    result = folder / "inspection.json"
    require(
        len(starts) == len({r["info"]["launch"] for r in starts})
        and all(r["build"] in apps and r["info"]["bundle"] == r["build"]["bundle"] for r in starts),
        "extra consumer",
    )
    require(instrument.install(st.home) == build.HELPERS, "unregistered driver")
    scripts_sha = build_review.SCRIPTS[plan.PLAN["game"]]
    if intact:
        checked = {}
        review = [build_review.inspect(d, launcher.CFG, checked) for d in apps]
        require(len(checked) == 1 and checked[folder] > 0, "invalid source inventory")
        source = file_hash(folder / "source/Assets/Scripts" / instrument.DIALOGUE)
        modified = file_hash(folder / "clone/Assets/Scripts" / instrument.DIALOGUE)
        require(source != modified, "missing handler observer")
        atomic(
            result,
            dict(
                review=review,
                observer=[source, modified],
                entries=checked[folder],
                driver=digest(instrument.source()),
                consumers=digest(canonical(starts)),
                plan=file_hash(folder / "retire.json"),
                logs=[file_hash(folder / t / "build.log") for t in spec["tokens"]],
            ),
        )
    rec = read(result)
    require(
        rec["driver"] == digest(instrument.source())
        and rec["plan"] == file_hash(folder / "retire.json")
        and rec["consumers"] == digest(canonical(starts))
        and rec["entries"] > 0,
        "missing export evidence",
    )
    for token, d, r, sha in zip(spec["tokens"], apps, rec["review"], rec["logs"], strict=True):
        parent = folder / checked_id(token)
        require(
            d["bundle"] == build.PREFIX + token
            and d["product"] == "PlayerSim" + token
            and d["app"] == str(parent / (d["product"] + ".app"))
            and d["game"] == plan.PLAN["game"]
            and d["launcher"] == build.fingerprint(launcher.CFG)
            and sha == file_hash(parent / "build.log")
            and f"SIM_RESULT {d['bundle']} Succeeded errors=0 "
            in (parent / "build.log").read_text(errors="replace")
            and r
            == dict(
                bundle=d["bundle"],
                app_sha256=d["sha256"],
                scripts=rec["entries"],
                scripts_sha256=scripts_sha,
            ),
            "archived build proof changed",
        )
    return file_hash(result)


def verify(st, unit, intact, book):
    st.validate(idle=True)
    (opened,) = [r for r in log(st, "opened") if r["unit"] == unit]
    (closed,) = [r for r in log(st, "closed") if r["unit"] == unit]
    folder, spec = registered(st, unit)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    require(
        opened["operations"] == operations.signature()
        and opened["revision"] == st.enrollment["revision"],
        "different execution plan",
    )
    if unit == "isolation":
        starts, proof = launcher.audit_isolation()
        require(
            Path(proof["ledger"]).parent == folder and closed["results"] == proof,
            "changed isolation",
        )
    else:
        jobs = operations.UNITS[unit]
        count = len(closed["results"])
        require(
            count == len(jobs) or (book.fault and 0 < count < len(jobs)), "unaccounted launches"
        )
        require(
            [r["run"] for r in log(st, "launch") if r["unit"] == unit]
            == [j.name for j in jobs[:count]],
            "launch order",
        )
        starts = [
            verify_run(st, unit, folder, j, apps[i], closed["results"][j.name], book)
            for i, j in enumerate(jobs[:count])
        ]
    inspection = inspect(st, unit, folder, spec, apps, starts, intact)
    return digest(canonical([opened, closed, inspection]))


def check(st, unit, book):
    return retire.audit(st, unit, lambda intact: verify(st, unit, intact, book))


def finish(runner, unit):
    st, space = runner.store, runner.capacity
    st.validate(idle=True)
    folder, _ = registered(st, unit)
    space.known.clear()
    space.check("before-retirement", 128 * MIB)
    launcher.guard_workers(st, folder)
    launcher.guard_workers(st, st.home / "quarantine")

    def confirm(intact):
        space.check("replay", 32 * MIB)
        if not intact:
            launcher.guard_workers(st, st.home / "quarantine")
        return verify(st, unit, intact, runner.book)

    retire.retire(st, unit, confirm)
    return space.boundary("retired-" + unit)


def execute(runner, unit):
    st, space, book = runner.store, runner.capacity, runner.book
    require(
        unit in operations.UNITS
        and [x["unit"] for x in log(st, "opened")]
        == [x["unit"] for x in log(st, "closed")]
        == list(operations.UNITS)[: list(operations.UNITS).index(unit)],
        "wrong unit or interrupted execution",
    )
    book.check(plan.LIMITS["build_seconds"])
    runner.ready()
    instrument.install(st.home)
    if unit != "isolation":
        mac.require_isolated(launcher.CFG)
    st.journal("assignments").write(
        "opened", unit=unit, operations=operations.signature(), revision=st.enrollment["revision"]
    )
    print("Beginning", unit, flush=True)
    with export_wait.compiler_barrier(space):
        if unit == "isolation":
            results = launcher.isolate(st, space)
        else:
            n = operations.count(unit)
            space.phase(unit, builds=n, evidence=GIB if unit.startswith("life-") else 384 * MIB)
            folder, apps = launcher.create(st, space, unit, n)
    if unit != "isolation":
        results = {}
        for job, app in zip(operations.UNITS[unit], apps, strict=True):
            results[job.name] = run_one(runner, unit, folder, apps, job, app)
            if book.fault:
                break
    st.journal("assignments").write("closed", unit=unit, results=results)
    if book.fault:
        # No remaining dispatch or launch. Use the shutdown reserve only for
        # replay and cleanup of unequivocally finished, owned artifacts.
        space.guard = None
    finish(runner, unit)
    book.check()
