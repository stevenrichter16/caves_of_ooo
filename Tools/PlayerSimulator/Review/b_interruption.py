"""Forensic reader for one closed study. Never write to, extend or retire its fourth export."""

from pathlib import Path
from types import SimpleNamespace

from starter_b.runtime.engine import build, build_review

from player_sim.storage import canonical, digest, file_hash, read, require, rows, safe, tree_hash
from sixway import retire
from sixway.experiment import log
from starter_b import (
    budget,
    capture,
    contract,
    dispatch,
    domain,
    engine,
    instrument,
    operations,
    plan,
    play,
    publication,
    recount,
    registration,
    scripts,
    settling,
    shutdown,
    watch,
)

from . import stop_audit

REVISION = "5c73c25fb6579dedf65c9291562a818984af794f"
HEADS = "6132a3b092f009f08db6b17985813de3ccbb83e8b30a3a0bab93a38c568f9b5e"
# First measurements after the failure, never a substitute for a live seal.
TAIL = "71960c6c93c68e2d7adda2e2128688ce767e8b470e77eeb1b9e42852ec935842"
SAMPLE = "61fba1f252dc97f4e5abcfdbbb7dcc139817e56b134b8e3472cb99af98b29856"
RETIRED = ("isolation", "parents", "test-a")
LAST = "life-w1"
ACTORS = ("w1-full", "w1-limited")
FAILURE = "subscription_sharing_user_unavailable"


def boundary(st, book):
    status = publication.timeline(st, book)
    halt = st.journal("events").items[-1]
    opening = log(st, "opened")
    require(
        st.enrollment["revision"] == REVISION
        and book.closure
        and book.pending is None
        and book.closure["reason"] == book.fault == "auth-unavailable"
        and book.closure["remaining"] == 328
        and not book.skips
        and list(book.attempts) == list(book.receipts) == [s.id for s in plan.SLOTS[:171]]
        and halt["kind"] == "halt"
        and halt["data"]["stage"] == status["interrupted"] == LAST
        and halt["data"]["category"] == book.fault
        and status["stages"] == list(registration.ORDER[:6])
        and [v["unit"] for v in opening] == [*RETIRED, LAST]
        and [v["unit"] for v in log(st, "closed")] == list(RETIRED)
        and all(
            v["revision"] == REVISION and v["operations"] == operations.signature() for v in opening
        )
        and [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "register"]
        == [*RETIRED, LAST]
        and [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "retired"]
        == list(RETIRED)
        and not list(safe(st.home / "quarantine").iterdir())
        and not st.journal("review").items
        and not log(st, "fixed")
        and not log(st, "stimuli"),
        "unexpected continuation or different stop",
    )
    require(
        digest(canonical({k: v.head for k, v in st.journals.items()})) == HEADS,
        "journal commitments changed",
    )
    return status


class Released:
    """View the saved shutdown history at a recorded boundary. No completion of the tail."""

    def __init__(self, st, count):
        self._study = st
        full = st.journal("stability")
        full._check()
        require(
            rows(full.path) == full.items
            and len(full.items) == 37
            and count in (11, 12)
            and full.items[-1]["kind"] == "reserve",
            "not the recorded interruption",
        )
        items = full.items[: count * 3]
        self.prefix = SimpleNamespace(items=items, head=full.items[len(items)]["previous"])
        if count == 11:
            require(
                self.prefix.head == log(st, "post-exit")[-1]["head"], "different shutdown prefix"
            )

    def journal(self, name):
        return self.prefix if name == "stability" else self._study.journal(name)

    def __getattr__(self, key):
        return getattr(self._study, key)


def retained(st, folder, spec, apps):
    # Use the original inventory walk in place. The live inspection routine writes a record.
    base, manifest = retire.manifest(st, LAST)
    listed = manifest["items"]
    require(
        base == folder
        and len(listed) == len(spec["items"]) == len({i["path"] for i in listed})
        and [e["kind"] for e in st.journal("cleanup").items if e["data"]["unit"] == LAST]
        == ["register", "created", "bound"],
        "unexpected fourth export",
    )
    for item in listed:
        path = safe(base / item["path"])
        require(
            retire.identity(path) == item["inode"]
            and retire.inventory(path, item["parent"]) == retire._contents(base, item),
            "retained item changed",
        )
    checked = {}
    proof = [
        [
            build_review.inspect(app, engine.launcher.CFG, checked),
            file_hash(Path(app["app"]).parent / "build.log"),
        ]
        for app in apps
    ]
    source = folder / "source/Assets/Scripts" / instrument.DIALOGUE
    target = folder / "clone/Assets/Scripts" / instrument.DIALOGUE
    require(
        instrument.overlay(safe(source).read_bytes()) == safe(target).read_bytes()
        and instrument.install(st.home) == build.HELPERS
        and set(checked) == {folder},
        "changed driver",
    )
    return dict(
        items=len(listed),
        products=len(apps),
        scripts=checked[folder],
        bytes_listed=sum(i["size"] for i in listed),
        proof=digest(canonical(proof)),
    )


def check_sample(sample, receipt):
    require(file_hash(sample) == SAMPLE, "changed last sample")
    (event,) = rows(sample)
    require(
        domain.hashed(event["state"]) == event["hash"] and 0 <= event["reading"] <= event["at"] < 1,
        "bad last sample",
    )
    settling.Expected(receipt, None)(event["state"]["pref"], receipt["last"])
    return event


def tail(st, book, run, job, app, visit, hand, sealed):
    require(
        tree_hash(run) == TAIL
        and not any(
            safe(run / f).exists() for f in ("record.json", "manifest.json", "calls.jsonl")
        ),
        "interrupted tree changed",
    )
    outstanding = st.journal("stability").items[-1]["data"]
    require(
        outstanding["unit"] == LAST
        and outstanding["policy"] == st.enrollment["settling"]
        and outstanding["protected"] == shutdown.fingerprint(sealed)
        and outstanding["trials"] == [dict(app=app, run=job.name, resume=None)]
        and outstanding["delay"] is None
        and app["bundle"] not in sealed,
        "last reservation",
    )
    receipt = watch.evidence(run, app)
    sample = check_sample(shutdown.sample_path(st, receipt), receipt)
    source = capture.Playback(run)
    info = source.start["info"]
    reg = scripts.registration(job)
    parent = engine.parent(st, job.parent)
    require(
        source.start["build"] == app
        and source.start["resume"] is None
        and info["bundle"] == visit["bundle"] == app["bundle"]
        and info["root"] == str(build.domain_paths(app["bundle"])[0])
        and visit["restore"] == parent
        and visit["until"] == visit["started"] + job.seconds
        and reg == read(run / "registration.json")
        and digest(canonical(reg)) == visit["registration"],
        "last launch",
    )
    trace = source.trace(job)
    setup = capture.scripted(job, trace, parent)
    match = engine.compare(st, job, setup)
    mark = dict(setup=setup, match=match)
    require(
        mark == read(run / "handoff.json")
        and hand["batch"] == trace.index
        and hand["launch"] == info["launch"]
        and hand["digest"] == digest(canonical(mark)),
        "interrupted handoff",
    )
    actual = play.audit(book, run, job, trace, setup, match)
    trace.finish()
    require(
        actual["end"] == "safety-stop" and actual["attempted"] == 70 and actual["delivered"] == 69,
        "last delivery",
    )
    current = domain.read_domain(app)
    require(
        domain.hashed(current) == sample["hash"] and current == sample["state"],
        "change since single observation",
    )
    return dict(
        sealed=False,
        initial_sample_s=sample["at"],
        later_reinspection_agrees=True,
        observed_quiet_window=False,
        recorded_exit=receipt["code"],
        outcome=actual,
    )


def verify(st, closed, previous):
    st.validate(idle=True)
    book = budget.Book(st)
    status = boundary(st, book)
    # The first eleven releases correspond exactly to the three retired exports.
    released = Released(st, 11)
    registration.verify(released, closed, previous, full=True)
    roster = {}
    tokens = set()
    for unit in (*RETIRED, LAST):
        folder, spec = engine.registered(st, unit)
        require(not tokens.intersection(spec["tokens"]), "reused identity")
        tokens.update(spec["tokens"])
        if unit in RETIRED:
            require(engine.check(released, unit, book) == "verified before removal", "retirement")
        names = operations.order(unit)
        require(
            set(names) == {p.parent.name for p in folder.glob("*/launches.jsonl")},
            "unassigned player",
        )
        for name in names:
            require(name not in roster, "duplicate player")
            roster[name] = (unit, safe(folder / name))
    require(len(tokens) == 10 and len(roster) == 13, "changed launch count")
    visits, hands, exits = (log(st, k) for k in ("launch", "handoff", "exit"))
    names = [name for name, (unit, _) in roster.items() if unit != "isolation"]
    require(
        [v["run"] for v in visits] == [v["run"] for v in hands] == names
        and [v["run"] for v in exits] == names[:-1],
        "missing handoff",
    )
    folder, spec = engine.registered(st, LAST)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    kept = retained(st, folder, spec, apps)
    released = Released(st, 12)
    sealed, trials = shutdown.order_check(
        released.prefix, [(unit, k) for k, (unit, _) in roster.items()][:-1]
    )
    shutdown.audit_unit(engine, released, LAST, st.enrollment["settling"])
    domain.unique([*(v["app"] for v in sealed.values()), apps[-1]])
    first, second = operations.UNITS[LAST]
    engine.verify_run(st, LAST, folder, first, apps[0], exits[-1]["seal"], book)
    end = tail(st, book, folder / second.name, second, apps[1], visits[-1], hands[-1], sealed)
    actors = {name: roster.pop(name)[1] for name in ACTORS}
    for run in actors.values():
        instrument.audit_camera(run)
        match = read(run / "handoff.json")["match"]
        require(match["exploratory"] and not match["matched"], "changed eligibility")
    scripts_only = stop_audit.inputs(roster)
    pilot = dispatch.replay(book, plan.SLOTS[0], contract.pilot())
    counted, receipts = recount.calls(st)
    last = receipts[plan.SLOTS[170].id]["result"]
    require(
        all(book.summary()[k] == v for k, v in counted.items() if k != "roles")
        and pilot["result"]["fault"] is None
        and last["fault"] == book.fault
        and last["status"] == 503
        and last["code"] == FAILURE
        and "action" not in last
        and len(receipts) == 171,
        "unaccounted attempt",
    )
    native = {name: recount.native_run(path, receipts) for name, path in actors.items()}
    require(
        [s for v in native.values() for s in v["calls"]] == [s.id for s in plan.SLOTS[1:171]]
        and [r["delivered"] for r in native.values()] == [100, 69]
        and sum(v["usage_known"] for v in native.values())
        + pilot["result"]["usage"]["total_tokens"]
        == book.known,
        "delivery or token count",
    )
    metric = stop_audit.metric(st.journal("capacity").items)
    deleted = [e["data"] for e in st.journal("cleanup").items if e["kind"] == "removed"]
    metric.update(removed_items=len(deleted), removed_bytes=sum(e["size"] for e in deleted))
    totals = {
        name: {k: v for k, v in r.items() if k not in ("calls", "dialogue")}
        for name, r in native.items()
    }
    data = dict(
        revision=REVISION,
        whole_study_verified=False,
        paired_worlds=0,
        clock=status,
        releases=len(trials),
        launches=13,
        products=len(tokens),
        retired=list(RETIRED),
        retained=kept,
        tail=end,
        error=FAILURE,
        budget=book.summary(),
        recount=counted,
        actors=totals,
        storage=metric,
        scripts=scripts_only,
        pilot=pilot["result"]["usage"],
    )
    return data, book, actors
