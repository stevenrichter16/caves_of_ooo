"""Read-only incident review. No repair, new ownership, retirement or live path.

An incomplete export cannot pass the ordinary protocol. Pin its observed boundary
separately, re-use every applicable original check and state what is unprovable.
"""

from collections import defaultdict
from datetime import datetime
from pathlib import Path

from campaign2 import (
    budget,
    capture,
    contract,
    dispatch,
    engine,
    instrument,
    operations,
    plan,
    publication,
    recount,
    registration,
    scripts,
    store,
)
from campaign2.runtime.engine import build, build_review
from player_sim import investigator, replay
from player_sim.storage import (
    canonical,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
    tree_hash,
)
from sixway import retire, space
from sixway.experiment import log

REVISION = "2421d45b60bf9b5baab4794ee4cf021cdf47cb8b"
# Post-stop commitments only. These do not confer the missing sibling check or exit seal.
HEADS = "535f283c58b777f7b7e1652e26232d63f12904813ac52df9863b26eb5bfd1016"
TAIL = "3f01f026d0c81992ba5ef0ac70820787efbb4d56aeb75444110f5d0449833498"
CLOSED = ("isolation", "parents", "test-a")
LAST = "test-b"
OPENED = (*CLOSED, LAST)


def boundary(st, book):
    status = publication.timeline(st, book)
    registered = [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "register"]
    retired = [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "retired"]
    failure = st.journal("events").items[-1]
    require(
        st.enrollment["revision"] == REVISION
        and book.closure
        and book.fault == "infrastructure"
        and book.pending is None
        and not book.skips
        and list(book.attempts) == [plan.SLOTS[0].id]
        and failure["kind"] == "halt"
        and failure["data"]["stage"] == status["interrupted"] == LAST
        and failure["data"]["location"][-2] == ["engine.py", "run_one", 266]
        and tuple(status["stages"]) == registration.ORDER[:6]
        and registered == [e["unit"] for e in log(st, "opened")] == list(OPENED)
        and retired == [e["unit"] for e in log(st, "closed")] == list(CLOSED)
        and not list(safe(st.home / "quarantine").iterdir()),
        "outside the observed stop",
    )
    require(
        digest(canonical({k: st.journal(k).head for k in store.NAMES})) == HEADS,
        "post-stop journal heads differ",
    )
    require(
        not st.journal("review").items and not log(st, "stimuli") and not log(st, "fixed"),
        "unexpected downstream evidence",
    )
    return status


def retained(st, folder, spec, apps):
    """Inspect in place. Never call the write-on-inspection variant of engine.inspect."""
    base, manifest = retire.manifest(st, LAST)
    listed = manifest["items"]
    require(
        base == folder
        and len(listed) == len(spec["items"]) == len({i["path"] for i in listed})
        and [e["kind"] for e in st.journal("cleanup").items if e["data"]["unit"] == LAST]
        == ["register", "created", "bound"],
        "disputed export inventory",
    )
    for item in listed:
        path = safe(base / item["path"])
        require(
            retire.identity(path) == item["inode"]
            and retire.inventory(path, item["parent"]) == retire._contents(base, item),
            "disputed export file changed",
        )
    checked = {}
    proof = []
    for app in apps:
        review = build_review.inspect(app, engine.launcher.CFG, checked)
        proof.append([review, file_hash(Path(app["app"]).parent / "build.log")])
    source = folder / "source/Assets/Scripts" / instrument.DIALOGUE
    target = folder / "clone/Assets/Scripts" / instrument.DIALOGUE
    require(
        instrument.overlay(safe(source).read_bytes()) == safe(target).read_bytes()
        and instrument.install(st.home) == build.HELPERS
        and set(checked) == {folder},
        "observer or helper drift",
    )
    return dict(
        items=len(listed),
        products=len(apps),
        scripts=checked[folder],
        bytes_listed=sum(i["size"] for i in listed),
        proof=digest(canonical(proof)),
    )


def tail(run, job, app, opening, handoff, parent):
    """A clean process exit and a durable handoff are less than a sealed assignment."""
    require(
        not job.playing
        and not any(
            safe(run / p).exists()
            for p in ("record.json", "manifest.json", "calls.jsonl", "player/events.jsonl")
        ),
        "altered missing exit",
    )
    require(tree_hash(run) == TAIL, "last run differs from first forensic measurement")
    pb = capture.Playback(run)
    info = pb.start["info"]
    reg = scripts.registration(job)
    require(
        pb.start["build"] == app
        and pb.start["resume"] is None
        and info["bundle"] == opening["bundle"] == app["bundle"]
        and info["root"] == str(build.domain_paths(app["bundle"])[0])
        and opening["restore"] == parent
        and opening["until"] == opening["started"] + job.seconds
        and reg == read(run / "registration.json")
        and digest(canonical(reg)) == opening["registration"],
        "unsealed startup mismatch",
    )
    trace = pb.trace(job)
    mark = dict(setup=capture.scripted(job, trace, parent), match=None)
    trace.finish()
    require(
        mark == read(run / "handoff.json")
        and handoff["batch"] == trace.index
        and handoff["launch"] == info["launch"]
        and handoff["digest"] == digest(canonical(mark)),
        "unsealed handoff changed",
    )


def jobs(st, book):
    """Return the exact existing runs in execution order. No new archive is written."""
    visits = log(st, "launch")
    handoffs = log(st, "handoff")
    exits = log(st, "exit")
    expected = [j.name for u in OPENED for j in operations.UNITS[u]]
    require(
        [v["run"] for v in visits] == [v["run"] for v in handoffs] == expected[:-3]
        and [v["run"] for v in exits] == expected[:-4],
        "unexplained run",
    )
    roster = {}
    tokens = set()
    folder, spec = engine.registered(st, LAST)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    retained_proof = retained(st, folder, spec, apps)
    first, second = operations.UNITS[LAST][:2]
    engine.verify_run(st, LAST, folder, first, apps[0], exits[-1]["seal"], book)
    tail(
        folder / second.name,
        second,
        apps[1],
        visits[-1],
        handoffs[-1],
        engine.parent(st, second.parent),
    )
    for unit in OPENED:
        folder, spec = engine.registered(st, unit)
        require(not tokens.intersection(spec["tokens"]), "reused products")
        tokens.update(spec["tokens"])
        if unit in CLOSED:
            require(
                engine.check(st, unit, book) == "verified before removal", "missing closed audit"
            )
        names = (
            [r["run"] for r in rows(folder / "results.jsonl")]
            if unit == "isolation"
            else [v["run"] for v in visits if v["unit"] == unit]
        )
        require(
            len(set(names)) == len(names)
            and set(names) == {p.parent.name for p in folder.glob("*/launches.jsonl")},
            "unassigned process",
        )
        for name in names:
            path = safe(folder / name)
            require(name not in roster, "duplicate run")
            roster[name] = (unit, path)
    require(
        len(tokens) == 14
        and len(roster) == 14
        and engine.parent(st, "w1")["state"]["seed"] != engine.parent(st, "w2")["state"]["seed"],
        "wrong roster or world count",
    )
    return roster, retained_proof


def metric(samples):
    """Replay capacity accounting without granting an exception to the retention limit."""
    require(samples, "no measurements")
    floor = {}
    peak = 0
    history = []
    for row in samples:
        d = row["data"]
        for volume, n in d["free"].items():
            floor[volume] = min(floor.get(volume, n), n)
        peak = max(peak, d["used"])
        require(
            d["used"] == sum(d["by_category"].values())
            and d["peak"] == peak
            and d["minimum"] == floor
            and d["margin"] == space.MARGIN,
            "incorrect storage sample",
        )
        space.admit(d["free"], d["used"], d["additional"], retained=d["persistent"])
        if row["kind"] == "built" or row["kind"].startswith("retired-"):
            history.append(dict(event=row["kind"], bytes=d["used"], free=d["free"]))
    d = samples[-1]["data"]
    return dict(
        samples=len(samples),
        peak=peak,
        minimum_free=floor,
        boundaries=history,
        last=d["used"],
        categories=d["by_category"],
        target=space.TARGET,
        last_exceeds_target=d["used"] > space.TARGET,
    )


def partition(event, viewed):
    """The down record is confirmation after a frame. The queue receipt comes first."""
    sampled = event["before"]["at"]
    queued = event["queued"]
    down = event["down"]
    require(viewed <= sampled <= queued <= down <= event["up"], "keyboard clock inversion")
    return dict(
        visual_to_queue=queued - viewed,
        last_sample_to_queue=queued - sampled,
        queue_to_confirmation=down - queued,
    )


def inputs(roster):
    """Second count from original game commands. Keep script timing apart from inference."""
    timings = defaultdict(list)
    detail = {}
    processes = set()
    groups = defaultdict(list)
    for name, (unit, run) in roster.items():
        start, end = rows(run / "launches.jsonl")
        records = investigator.sources(run)
        events = rows(run / "decisions.jsonl")
        selected = [r for r in events if r["event"] == "selected"]
        completed = [r for r in events if r["event"] == "driver_completed"]
        taps = 0
        keys = 0
        require(
            len(records) == len(selected) == len(completed)
            and start["info"]["launch"] not in processes
            and not start["info"]["batch"]
            and start["info"]["muted"]
            and end["code"] == 0,
            "launch or delivery loss",
        )
        processes.add(start["info"]["launch"])
        for i, (action, result) in enumerate(zip(selected, completed, strict=True), 1):
            require(action["batch"] == result["batch"] == i, "batch order")
            replay.verified_view(run, result, contract.VIEW)
            if not action["keys"]:
                continue
            taps += 1
            keys += len(action["keys"])
            d = run / "investigator" / start["info"]["launch"]
            if unit == "isolation":
                input_event = read(d / f"input.{i}")
                require(
                    file_hash(d / f"before.{i}.png") == input_event["before"]["sha256"],
                    "unverified isolation pre-key image",
                )
                continue
            cmd, times, _ = recount.press(d, i)
            require(cmd["kind"] == "tap" and cmd["keys"] == action["keys"], "wrong key")
            times.update(partition(read(d / f"input.{i}"), records[i - 1]["visual"]["at"]))
            groups["boot" if i == 2 and unit != "parents" else "other"].append(
                times["queue_to_confirmation"]
            )
            for channel, value in times.items():
                timings[channel].append(value)
        require(taps == sum(r["event"] == "consumed" for r in events), "delivery count")
        if unit != "isolation":
            second = recount.native_run(run, {})
            require(second["scripted"] == taps and not second["delivered"], "input channel mix")
        detail[name] = dict(unit=unit, batches=len(records), taps=taps, keys=keys)
    return dict(
        confirmations={name: recount.spread(sample) for name, sample in groups.items()},
        runs=detail,
        launches=len(processes),
        taps=sum(x["taps"] for x in detail.values()),
        keys=sum(x["keys"] for x in detail.values()),
        timings={k: recount.spread(v) for k, v in timings.items()},
    )


def verify(st, closed, old):
    st.validate(idle=True)
    registration.verify(st, closed, old, full=True)
    book = budget.Book(st)
    status = boundary(st, book)
    pilot = dispatch.replay(book, plan.SLOTS[0], contract.pilot())
    counted, receipts = recount.calls(st)
    require(
        len(receipts) == 1
        and all(book.summary()[k] == v for k, v in counted.items() if k != "roles")
        and not pilot["result"]["fault"],
        "attempt disagreement",
    )
    roster, proof = jobs(st, book)
    totals = inputs(roster)
    storage = metric(st.journal("capacity").items)
    removed = [e["data"] for e in st.journal("cleanup").items if e["kind"] == "removed"]
    storage.update(
        initial=st.enrollment["initial"],
        removed=len(removed),
        bytes_listed_removed=sum(r["size"] for r in removed),
    )
    result = dict(
        schema=1,
        revision=REVISION,
        whole_study_verified=False,
        clock=status,
        cause="sibling mismatch",
        tail="unsealed",
        budget=book.summary(),
        recount=counted,
        pilot={k: pilot[k] for k in ("duration", "decision_seconds")},
        usage=pilot["result"]["usage"],
        echo=pilot["result"]["echo"],
        retired=list(CLOSED),
        retained=proof,
        storage=storage,
        **totals,
    )
    return result, roster


def survey(st, roster):
    """Volatile reinspection of only private, registered products. Never read plist values."""
    observations = {}
    prior = log(st, "launch")
    for launch in prior:
        unit, run = roster[launch["run"]]
        start, exit = rows(run / "launches.jsonl")
        app = start["build"]
        bundle = launch["bundle"]
        require(bundle == app["bundle"] and unit == launch["unit"], "product binding")
        root, prefs = build.domain_paths(bundle)
        require(safe(root / ".sim-owner").read_text() == app["sha256"], "unknown private domain")
        saved = launch["restore"] or read(run / "record.json")["saved"]
        now = engine.launcher.sibling_state(root, prefs)
        before = [
            entry["before"][bundle] for entry in prior if entry["before"].get(bundle, [None])[0]
        ]
        observations[run.name] = dict(
            saves_equal=tree_hash(root / "Saves") == saved["sha256"],
            later_comparisons=len(before),
            domain_still_equal=all(v[0] == now[0] for v in before) if before else None,
            prefs_still_equal=all(v[1] == now[1] for v in before) if before else None,
            preferences_after_exit=round(
                prefs.stat().st_mtime - datetime.fromisoformat(exit["utc"]).timestamp(), 6
            )
            if now[1]
            else None,
        )
    categories, free = store.Capacity(st).sample()
    return dict(
        reinspection_only=True,
        private_domains=observations,
        categories=categories,
        bytes=sum(categories.values()),
        free=free,
    )
