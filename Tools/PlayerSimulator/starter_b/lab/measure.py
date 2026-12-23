"""Two unsealed diagnostic subjects observed jointly. No model, grant or handoff."""

import time
from concurrent.futures import ThreadPoolExecutor
from contextlib import nullcontext

from player_sim.storage import atomic, file_hash, read, require, tree_hash

from .. import shutdown
from . import capture, engine, operations, scripts


def run_group(guard, st, folder, jobs, apps, delay):
    runs = [engine.mac.new_run(folder, j.name) for j in jobs]
    for job, run in zip(jobs, runs, strict=True):
        atomic(run / "registration.json", scripts.registration(job))
    guard.reserve([(app, run, None) for app, run in zip(apps, runs, strict=True)], delay)
    outcomes = []
    pending = None
    with ThreadPoolExecutor(max_workers=1) if delay is not None else nullcontext() as reader:
        for i, (job, app, run) in enumerate(zip(jobs, apps, runs, strict=True)):
            if i:
                until = guard.last["stamp"]["exit"]["mono"] + delay
                while (remaining := until - time.monotonic()) > 0:
                    guard.checkpoint()
                    time.sleep(min(remaining, 0.20))
                if pending.done():
                    pending.result()
            saved = engine.parent(st, job.parent)
            with (
                engine.fork(st, app, job, saved),
                guard.playing(app, run, None, time.monotonic() + job.seconds, i) as (bridge, _),
            ):
                setup = capture.scripted(job, capture.Trace(job, bridge), saved)
                atomic(run / "setup.json", setup)
            complete = guard.start(app)
            if delay is not None and i == 0:
                # This thread only reads the first, now exited product's files
                # and appends its own series. All calls and handles stay serial.
                pending = reader.submit(complete, st.running)
            else:
                guard.recheck()
                outcomes.append(complete(guard.checkpoint))
        if pending:
            outcomes.insert(0, pending.result())
    guard.finish(outcomes)
    if len(jobs) == 2:
        gap = outcomes[1]["stamp"]["start"]["mono"] - outcomes[0]["stamp"]["exit"]["mono"]
        print("Requested separation", delay, "seconds, observed", round(gap, 3), flush=True)
    return {r.name: dict(tree=tree_hash(r), setup=file_hash(r / "setup.json")) for r in runs}


def execute(st, space, unit, folder, apps):
    guard = shutdown.Guard(engine, st, space, unit, operations.SAMPLE)
    jobs = operations.UNITS[unit]
    results = {}
    for i in range(0, len(jobs), 2):
        if jobs[i].name.startswith("solo-"):
            for n in (i, i + 1):
                results.update(run_group(guard, st, folder, [jobs[n]], [apps[n]], None))
        else:
            gap = operations.GAPS[jobs[i].name.split("-")[0]]
            results.update(run_group(guard, st, folder, jobs[i : i + 2], apps[i : i + 2], gap))
    return results


def inspect(st, unit, folder, apps, results):
    starts = []
    for job, app in zip(operations.UNITS[unit], apps, strict=True):
        run = folder / job.name
        source = capture.Playback(run)
        trace = source.trace(job)
        saved = engine.parent(st, job.parent)
        setup = capture.scripted(job, trace, saved)
        trace.finish()
        require(
            results[job.name] == dict(tree=tree_hash(run), setup=file_hash(run / "setup.json"))
            and source.start["build"] == app
            and source.start["resume"] is None
            and read(run / "registration.json") == scripts.registration(job)
            and read(run / "setup.json") == setup
            and setup["available"]
            and not setup["restored"]["differences"],
            "unexpected witness or divergent replay",
        )
        starts.append(source.start)
    require(set(results) == {j.name for j in operations.UNITS[unit]}, "unregistered measurement")
    return starts
