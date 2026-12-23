"""Retain original matching, script playback and retirement. Add domain seals to every export."""

from player_sim.storage import canonical, digest, require
from sixway.experiment import log

from . import instrument, operations, shutdown
from .inherit import reviewed

_core = reviewed("engine")
_original_verify = _core.verify


def __getattr__(name):
    return getattr(_core, name)


def admit(unit, names, delay, prior):
    expected = [(key, name) for key in operations.UNITS for name in operations.order(key)]
    actual = [(g["unit"], j["run"]) for g, j, _ in prior] + [(unit, name) for name in names]
    require(
        delay is None and len(names) == 1 and expected[: len(actual)] == actual,
        "unregistered, repeated or overlapping start",
    )


def witnesses(st, scenario):
    unit = "test-a" if scenario in ("w1", "w2") else "test-b"
    return [
        _core.record(st, unit, side + "-" + scenario)[1]["setup"] for side in ("test-a", "test-b")
    ]


def worlds(st):
    names = ("w1", "w2")
    require(len({_core.parent(st, w)["state"]["seed"] for w in names}) == 2, "world collision")
    return {w: _core.scripts.witnesses(*witnesses(st, w)) for w in names}


def remove_images(value):
    if isinstance(value, list):
        return [remove_images(v) for v in value]
    if isinstance(value, dict):
        signature = "revision" in value and "state" in value and {"raw", "view"} <= value.keys()
        return {
            k: remove_images(v)
            for k, v in value.items()
            if not signature or k not in ("raw", "view")
        }
    return value


def compare(st, job, setup):
    if not job.playing:
        return None
    a, b = witnesses(st, job.scenario)
    result = _core.scripts.qualify(setup, a, b)
    # A rendered disagreement is never a paired success. A valid restored
    # single life may still produce an independently labelled observation.
    eligible = job.calls == 100 and all(v["available"] for v in (a, b, setup))
    image_only = (
        eligible
        and not result["matched"]
        and (
            remove_images(a["proof"]) == remove_images(b["proof"])
            and remove_images({k: v for k, v in a["proof"].items() if k != "suffix"})
            == remove_images(setup["proof"])
        )
    )
    return dict(result, exploratory=bool(image_only))


def verify(st, unit, intact, book):
    original = _original_verify(st, unit, intact, book)
    completed = log(st, "closed")
    expected = []
    for row in completed:
        name = row["unit"]
        order = operations.order(name)
        if name != "isolation":
            order = order[: len(row["results"])]
        expected.extend((name, k) for k in order)
    shutdown.order_check(st.journal("stability"), expected)
    proof = shutdown.audit_unit(_core, st, unit, st.enrollment["settling"])
    folder, _ = _core.registered(st, unit)
    cameras = (
        {}
        if unit == "isolation"
        else {
            name: instrument.audit_camera(folder / name)
            for group, name in expected
            if group == unit
        }
    )
    ready = worlds(st) if unit == "test-a" else None
    return digest(canonical([original, proof, cameras, ready]))


_core.compare = compare
_core.verify = verify


def check_seals(st):
    exits = log(st, "post-exit")
    closed = [r["unit"] for r in log(st, "closed")]
    stability = st.journal("stability")
    require(
        [r["unit"] for r in exits] == closed
        and (exits[-1]["head"] == stability.head if exits else not stability.items),
        "missing launch release",
    )
    if "test-a" in closed:
        require(exits[closed.index("test-a")]["worlds"] == worlds(st), "changed world verification")


def execute(runner, unit):
    st = runner.store
    check_seals(st)
    st.admit_launch = admit
    guard = shutdown.Guard(_core, st, runner.capacity, unit, st.enrollment["settling"])
    with guard.install():
        _core.execute(runner, unit)
    ready = worlds(st) if unit == "test-a" else None
    st.journal("assignments").write(
        "post-exit", unit=unit, head=st.journal("stability").head, worlds=ready
    )
    if ready:
        print("Exact witness comparisons", {k: v["matched"] for k, v in ready.items()}, flush=True)
