"""Run registered requests on synthetic pixels in a temporary fixture. No account."""

import time
from contextlib import contextmanager, redirect_stdout
from io import StringIO

from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import Refused, atomic, canonical, digest, new_dir, read, require, tree_hash
from sixway import retire
from sixway.space import GIB
from subscription.network import Halt

from . import budget, capture, contract, dispatch, operations, plan, play, recount, scripts, store
from . import fixtures as f
from . import synthetic as sim
from .runtime import retire as batches

PACKETS = "d53278fdf50385de3e3fa0de351f408bed4975f6ad0b5961c635e6c11249fb63"


@contextmanager
def denied():
    try:
        yield
    except (Refused, Halt):
        return
    raise AssertionError("unsafe continuation")


def retirement(st):
    folder, tokens = batches.enroll_build(st, "isolation", 2)
    source = new_dir(folder / "source")
    for k in ("Assets", "Packages", "ProjectSettings"):
        new_dir(source / k)
    clone = new_dir(folder / "clone")
    new_dir(clone / "Library")
    for k in ("project.tar", "hid.dylib", "background.dylib"):
        atomic(folder / k, b"synthetic")
    for token in tokens:
        new_dir(new_dir(folder / token) / ("PlayerSim" + token + ".app"))
    atomic(folder / "keep", b"evidence")
    retire.bind(st, "isolation")

    def interruption(stage):
        if stage == "after":
            raise InterruptedError

    def verify(intact):
        return digest((folder / "keep").read_bytes())

    try:
        retire.retire(st, "isolation", verify, interrupt=interruption)
    except InterruptedError:
        require(list((st.home / "quarantine").iterdir()), "no interruption recorded")
    else:
        raise AssertionError("missing interruption")
    with denied():
        batches.enroll_build(st, "parents", 2)
    retire.retire(st, "isolation", verify)
    require(
        retire.audit(st, "isolation", verify) == "verified before removal"
        and verify(False) == digest(b"evidence")
        and not list((st.home / "quarantine").iterdir()),
        "retirement",
    )
    with denied():
        retire.retire(st, "isolation", verify)


def controller_exits():
    b, clock = f.base()
    f.commit(b)
    b.skip(b.next, "unavailable")
    b.skip(b.next, "unmatched")
    with denied():
        b.reserve(plan.SLOTS[1], b"again", {})
    clock.advance(plan.LIMITS["seconds"])
    with denied():
        f.commit(b)
    b, t = f.base()
    b.store.halt = True
    with denied():
        f.commit(b)
    b, t = f.base()
    b.reserve(b.next, b"pending", {})
    other = budget.Book(b.store, vault=b.vault, clock=t.clock)
    with denied():
        f.commit(other)
    require(other.summary()["outstanding"] == 1, "unknown attempt")
    other.close("safety-stop")
    with f.folders() as root, f.study(root) as st:
        b = budget.Book(st, vault=f.Vault())
        f.start(b)
        runner = sim.runner(b, store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB))
        runner.connection.account.failed.add(b.next.id)
        with denied():
            runner.decide(b.next, contract.pilot())
        require(
            b.fault == "quota" and b.index == 1 and b.unknown == 1,
            "failed response was not terminal",
        )
        with denied():
            f.commit(b)
        b.close("safety-stop")
        require(recount.calls(st)[0]["unfilled"] == 498, "failure slots")
        retirement(st)


def arm_jobs():
    return [j for group in operations.UNITS.values() for j in group if j.playing]


def scene(slot, art):
    if slot.block == 0:
        return contract.pilot(), {}
    if slot.block == 1:
        return art[slot.origin].public, {}
    require(slot.block == 2, "unknown fixture")
    return Public(None, sim.picture(True), ()), dict(position=[312, 214])


def full():
    controller_exits()
    controls = {job.name: sim.simulate(job) for group in operations.UNITS.values() for job in group}
    require(
        len(controls) == 59 and all(v["available"] for v in controls.values()), "script coverage"
    )
    images, _ = sim.art()
    require(len(images) == 8, "change cells")
    with f.folders() as root:
        authority = f.Vault()
        with f.study(root) as st:
            b = budget.Book(st, vault=authority)
            f.start(b)
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 * GIB)
            runner = sim.runner(b, cap)
            with sim.game(root, "bridge") as channel:
                job = operations.UNITS["life-w1"][0]
                trace = capture.Trace(job, channel)
                setup = capture.scripted(job, trace)
                trace.take(tap("B"))
                trace.take(tap("B"))
            again = capture.Playback(channel.run).trace(job)
            require(setup == capture.scripted(job, again), "bridge setup")
            again.take(tap("B"))
            again.take(tap("B"))
            again.finish()
            for slot in plan.SLOTS[:63]:
                public, context = scene(slot, images)
                runner.decide(slot, public, **context)
            for job in arm_jobs():
                siblings = [controls["test-" + side + "-" + job.scenario] for side in "ab"]
                require(
                    scripts.qualify(controls[job.name], *siblings)["matched"], "synthetic match"
                )
                run = new_dir(root / job.name)
                new_dir(run / "player")
                trace = sim.Sequence()
                setup = trace.setup(job)
                with redirect_stdout(StringIO()):
                    result = play.live(
                        runner, run, job, trace, setup, dict(matched=True), time.monotonic() + 4200
                    )
                require(result["attempted"] == result["delivered"] == job.calls, "incomplete life")
                atomic(run / "outcome.json", result)
            require(b.summary()["spent"] == 499 and b.next is None, "ceiling")
            with denied():
                b.reserve(plan.SLOTS[0], b"500", {})
            b.close("complete")
        sealed = tree_hash(root)
        with f.study(root, create=False, readonly=True) as st:
            b = budget.Book(st, vault=authority)
            b.reconcile()
            with denied():
                f.commit(b)
            for slot in plan.SLOTS[:63]:
                public, context = scene(slot, images)
                dispatch.replay(b, slot, public, **context)
            for job in arm_jobs():
                run = root / job.name
                trace = sim.Sequence()
                result = play.audit(b, run, job, trace, trace.setup(job), dict(matched=True))
                require(read(run / "outcome.json") == result, "readback mismatch")
            data, results = recount.calls(st)
            require(
                data["successes"] == len(results) == 499
                and data["unknown"] == data["outstanding"] == 0
                and data["known_tokens"] == b.known == 499 * 3080,
                "independent synthetic counts",
            )
            proof = digest(canonical([r["packet"] for r in results.values()]))
        require(tree_hash(root) == sealed, "modified on playback")
    return dict(
        fixture="synthetic",
        assignments=499,
        attempt_500="denied",
        cells=12,
        lives=4,
        scripted_or_player_starts=59,
        replay=proof,
        first_failure="stopped",
        interrupted_cleanup="reconciled",
        pending="blocked",
        clock="blocked",
        closed_restart="blocked",
        api_usd=0,
        network=0,
        real_attempts=0,
    )
