"""Exhaustive named operations. No replacement identity, trial, start or dispatch."""

from dataclasses import asdict, dataclass

from player_sim.storage import canonical, digest, require

from . import plan


@dataclass(frozen=True)
class Launch:
    name: str
    parent: str | None
    scenario: str
    keys: int
    observations: int
    calls: int = 0
    argument: int = 0
    seconds: int = 240

    @property
    def playing(self):
        return self.calls > 0


def child(name, scenario, *, keys=18, observations=9, calls=0, argument=0):
    parent = "w2" if scenario in ("list", "w2") else "w1"
    return Launch(
        name,
        parent,
        scenario,
        keys,
        observations,
        calls,
        argument,
        4200 if calls == 100 else 540 if calls else 240,
    )


WITNESSES = ("w1", "w2", "conversation", "neighbor", "list")
TIMING = tuple(
    child(f"time-{key.lower()}-{age}", "timing", argument=i)
    for key in ("Enter", "Space", "D")
    for i, age in enumerate(("early", "near", "late"), -1)
)
HABITS = tuple(dict.fromkeys((s.origin, s.role) for s in plan.SLOTS if s.block == 3))
UNITS = {
    "isolation": (),
    "parents": tuple(Launch("parent-" + w, None, w, 18, 5) for w in ("w1", "w2")),
    **{
        "test-" + side: tuple(child("test-" + side + "-" + case, case) for case in WITNESSES)
        for side in ("a", "b")
    },
    "clock-a": TIMING[:5],
    "clock-b": (*TIMING[5:], child("extra-confirm", "timing"), child("withdraw", "timing")),
    "controls": tuple(
        child(name, "control") for name in ("trade", "walk", "bump", "attack", "former", "cue")
    ),
    "field-a": tuple(child(f"plant{i:02d}", "field", keys=20, argument=i) for i in range(1, 6)),
    "field-b": tuple(child(f"plant{i:02d}", "field", keys=20, argument=i) for i in range(6, 11)),
    "harvest": tuple(
        child(f"seed{i:02d}", "harvest", keys=12, observations=12, argument=i) for i in (1, 3, 5, 7)
    ),
    **{
        "fork-" + case: tuple(
            child(origin + "-" + role, origin, keys=18, calls=3)
            for origin, role in HABITS
            if origin == case
        )
        for case in plan.CONTEXTS
    },
    **{
        "life-" + w: tuple(
            child(name, w, keys=110, calls=100) for name in plan.WORLDS if name.startswith(w + "-")
        )
        for w in ("w1", "w2")
    },
}


def count(unit):
    return 2 if unit == "isolation" else len(UNITS[unit])


def freeze():
    jobs = [asdict(job) for units in UNITS.values() for job in units]
    require(
        len(jobs) == len({j["name"] for j in jobs})
        and sum(j["calls"] for j in jobs) == 436
        and max(map(len, UNITS.values())) <= 6
        and len(HABITS) == 12,
        "invalid operation manifest",
    )
    return dict(
        order=list(UNITS),
        units={u: list(map(asdict, jobs)) for u, jobs in UNITS.items()},
        scenario_seeds={"w1": 187031, "w2": 920147},
        requested_world_seeds={"w1": None, "w2": None},
        isolation=dict(launches="ABABA", batches=25, keys=10, captures=10, shutdown=5),
        budgets=dict(
            exports=len(UNITS),
            applications=2 + len(jobs),
            launches=5 + len(jobs),
            scripted_and_player_actions=10 + sum(j["keys"] for j in jobs),
            extra_captures=5 + sum(j["observations"] for j in jobs),
            player_actions=436,
            startup_and_shutdown_captures=2 * (5 + len(jobs)),
            parallel_players=1,
            build_forecast_gib=30,
            retained_forecast_gib=4,
        ),
    )


def signature():
    return digest(canonical(freeze()))
