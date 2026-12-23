"""Synthetic suffix with a physical prefix and a second pass under read-only ownership."""

import time
from contextlib import redirect_stdout
from io import StringIO

from player_sim.controls import tap
from player_sim.storage import atomic, canonical, digest, new_dir, read, require, tree_hash
from sixway.space import GIB
from starter_b import operations as prior

from . import budget, capture, dispatch, operations, plan, play, recount, restore, scripts, store
from . import fixtures as f
from . import synthetic as sim
from .inherit import reviewed

_core = reviewed("rehearsal")
PACKETS = ORDERED = "55f3f8feaf12cac45339ff4cb869a2cfc4a22b8ab520bb17203fe226855d43c1"
arm_jobs, scene, denied = _core.arm_jobs, _core.scene, _core.denied


def opening(job):
    trace = sim.Sequence()
    setup = trace.setup(job)
    if job == operations.TAIL:
        actions = [tap("B") for _ in range(restore.LENGTH)]
        # Two synthetic setup frames precede the W1 scripted opening.
        for action in [tap("B"), tap("B"), *actions]:
            trace.take(action)
        setup["marks"]["exposure"] = restore.FINAL
        setup["reconstruction"] = dict(complete=True, actions=actions)
    return trace, setup


def full():
    controls = {job.name: sim.simulate(job) for group in operations.UNITS.values() for job in group}
    controls.update({j.name: sim.simulate(j) for j in prior.UNITS["test-a"]})
    require(
        len(controls) == 56 and all(v["available"] for v in controls.values()), "script coverage"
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
            for job in arm_jobs():
                if job == operations.UNITS[operations.HABITS[0]][0]:
                    for slot in plan.SLOTS[230:292]:
                        public, context = scene(slot, images)
                        runner.decide(slot, public, **context)
                siblings = [controls["test-" + side + "-" + job.scenario] for side in "ab"]
                require(
                    scripts.qualify(controls[job.name], *siblings)["matched"], "synthetic match"
                )
                run = new_dir(root / job.name)
                new_dir(run / "player")
                trace, setup = opening(job)
                with redirect_stdout(StringIO()):
                    result = play.live(
                        runner, run, job, trace, setup, dict(matched=True), time.monotonic() + 4200
                    )
                require(result["attempted"] == result["delivered"] == job.calls, "incomplete life")
                atomic(run / "outcome.json", result)
            require(b.summary()["spent"] == 328 and b.next is None, "ceiling")
            with denied():
                b.reserve(plan.SLOTS[0], b"329", {})
            b.close("complete")
        sealed = tree_hash(root)
        with f.study(root, create=False, readonly=True) as st:
            b = budget.Book(st, vault=authority)
            b.reconcile()
            with denied():
                f.commit(b)
            for slot in plan.SLOTS[230:292]:
                public, context = scene(slot, images)
                dispatch.replay(b, slot, public, **context)
            for job in arm_jobs():
                run = root / job.name
                trace, setup = opening(job)
                result = play.audit(b, run, job, trace, setup, dict(matched=True))
                require(read(run / "outcome.json") == result, "readback mismatch")
            data, results = recount.calls(st)
            require(
                data["successes"] == len(results) == 328
                and data["unknown"] == data["outstanding"] == 0
                and data["known_tokens"] == b.known == 328 * 3080,
                "independent synthetic counts",
            )
            require(list(results) == [s.id for s in plan.SLOTS], "unexpected order")
            ordered = digest(canonical([r["packet"] for r in results.values()]))
            proof = ordered
            require(proof == PACKETS, "changed synthetic public packets")
        require(tree_hash(root) == sealed, "modified on playback")
    return dict(
        fixture="synthetic",
        assignments=328,
        attempt_329="denied",
        cells=12,
        lives=3,
        scripted_or_player_starts=52,
        replay=proof,
        ordered=ordered,
        cumulative_ceiling=499,
        prefix_actions=69,
        closed_restart="blocked",
        api_usd=0,
        network=0,
        real_attempts=0,
    )
