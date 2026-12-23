"""Only the original two Astra slots. Enroll each once and stop on an open or ambiguous start."""

from player_sim.storage import git, require
from sixway.experiment import log
from sixway.space import LIFE

from . import fixed_review, plan
from .runtime import build_evidence, experiment, export_wait, launcher, play
from .runtime.budget import Ledger
from .runtime.static import WATERMARK


def guard(study, old, connection):
    study.validate(idle=True)
    book = Ledger(study)
    book.ready()
    study.authorized(connection.account)
    require(
        connection.account.vault.get(WATERMARK)
        == {"owner": study.owner, "attempts": len(book.attempts)},
        "lost watermark",
    )
    fixed_review.validated(study, old)
    require(
        not git("status", "--porcelain", "--", "Tools/PlayerSimulator"), "uncommitted simulator"
    )
    require(git("branch", "--show-current") == "feature/player-simulator", "wrong worktree")
    require(
        not git(
            "diff",
            "--name-only",
            plan.PLAN["reference"],
            "--",
            "Tools/PlayerSimulator/sixway",
            "Tools/PlayerSimulator/player_sim",
            "Tools/PlayerSimulator/BuildOnly",
            "Tools/PlayerSimulator/plans/six-v4.json",
            "Tools/PlayerSimulator/run_six.py",
        ),
        "historical driver changed",
    )
    connection.prepare()
    return book


def prefix(study):
    expected = ["isolation", *[draws[0].case for draws in plan.LIVES.values()]]
    opened = [r["unit"] for r in log(study, "opened")]
    closed = [r["unit"] for r in log(study, "closed")]
    require(opened == closed == expected[: len(opened)], "unresolved or changed assignment")
    return opened


def retired(study, key):
    require(build_evidence.check(study, key) == "verified before removal", "unit not retired")


def isolate(study, old, space, connection):
    require(not prefix(study), "isolation already assigned")
    guard(study, old, connection)
    experiment.require_time(study, plan.LIMITS["build_seconds"] + 900)
    build_evidence.open_unit(study, "isolation")
    with export_wait.compiler_barrier(space):
        proof = launcher.isolate(study, space)
    build_evidence.close(study, space, "isolation", proof)
    retired(study, "isolation")


def run(study, old, space, connection):
    opened = prefix(study)
    require(
        opened and opened[0] == "isolation" and not log(study, "pair_closed"),
        "isolation required or study closed",
    )
    retired(study, "isolation")
    book = guard(study, old, connection)
    cap = plan.CHANGE["steps_per_life"] if book.amended else plan.LIMITS["steps"]
    group = dict(index=2, provider="X", cap=cap, block="live-X")
    if not log(study, "pair"):
        study.journal("assignments").write("pair", **group)
    require(log(study, "pair") == [group], "changed life plan")
    for n, item in enumerate(plan.PLAN["live"]):
        key = plan.LIVES[item["arm"]][0].case
        if key in opened:
            retired(study, key)
            continue
        book.ready()
        study.authorized(connection.account)
        connection.prepare()
        space.phase("astra-life", builds=1, evidence=(2 - n) * LIFE)
        play.life(study, space, book, group, item["index"], None, connection)
        retired(study, key)
        if book.fault:
            book.ready()  # halt without replacing a failed attempt
    require(len(prefix(study)) == 3, "missing start")
    study.journal("assignments").write("pair_closed", index=2)
    space.boundary("lives-closed")
