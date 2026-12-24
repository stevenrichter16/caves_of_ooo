"""Build and release only the new private products, using the reviewed shutdown guard."""

from phase4 import plan as proposal
from player_sim.storage import file_hash, read, require, safe, tree_hash
from sixway.experiment import log

from . import locks, operations, plan, reports, usage
from .inherit import baseline

_prior = baseline("engine")
_core = _prior._core
_core.launcher.CFG = dict(_core.launcher.CFG, game=plan.GAME)
_core.build_review.SCRIPTS = {plan.GAME: plan.SCRIPTS}
require(
    _core.launcher.HOME
    == _core.build.ROOT
    == _core.mac.ROOT
    == _core.build_review.ROOT
    == locks.HOME,
    "launcher points at another study",
)
_run = _core.run_one
execute, check_seals, check = _prior.execute, _prior.check_seals, _core.check


def sealed(st, unit, name):
    require(name in operations.order(unit) and unit != "isolation", "unknown source")
    (exit_row,) = [v for v in log(st, "exit") if v["unit"] == unit and v["run"] == name]
    folder, _ = _core.registered(st, unit)
    run = safe(folder / name)
    require(
        exit_row["seal"] == {"record": file_hash(run / "record.json"), "run": tree_hash(run)},
        "changed source",
    )
    return run, read(run / "record.json")


def parent(st, name):
    if name is None:
        return None
    unit = {"opening": "life-free", "supply": "transfer"}[name]
    run, data = sealed(st, unit, name)
    saved = data["saved"]
    path = safe(run / "snapshot")
    require(
        str(path) == saved["path"]
        and saved["sha256"] == tree_hash(path)
        and path.parent.parent.parent == st.home,
        "changed parent",
    )
    return saved


def compare(st, job, setup):
    if not job.playing:
        return None
    available = setup["available"] and not setup.get("restored", {}).get("differences")
    if job.parent == "opening":
        return {
            "available": available,
            "matched": available,
            "condition": "common saved start, independent life and unsaved randomness",
        }
    from .transfer import qualify

    sources = [
        sealed(st, "transfer", name)[1]["setup"]
        for name in (["witness"] if job.name == proposal.PAIR[0] else ["witness", proposal.PAIR[0]])
    ]
    return qualify(available, setup, sources)


def run_one(runner, unit, folder, apps, job, app):
    seal = _run(runner, unit, folder, apps, job, app)
    if job.name in proposal.FREE:
        # Verify just this life before releasing its two-frame cards. No new requests.
        _core.verify_run(runner.store, unit, folder, job, app, seal, runner.book)
        run = folder / job.name
        if read(run / "record.json")["played"]["attempted"]:
            reports.release(runner.book, run)
        usage.reading(
            runner.store, "between-lives" if job.name == proposal.FREE[0] else "after-lives"
        )
    return seal


_core.run_one = run_one
_core.parent = parent
_core.compare = compare
