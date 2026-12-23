"""Record private visible-only observations before opening arm and consequence data."""

from collections import Counter
from datetime import datetime
from itertools import groupby
from player_sim import displays, investigator, observer, replay, viewer, pixels
from player_sim.storage import atomic, checked_id, digest, file_hash, read, require, rows, safe
from . import experiment as xp, play, priority
from .reconcile import distribution
from .design import life_draw
from .score import notation
from .space import MIB


def roster(store):
    require(
        [r["index"] for r in xp.log(store, "pair_closed")] == priority.plan_order(store),
        "wait for all eligible starts",
    )
    # Random run names were chosen independently of arms before launch, never from pixels.
    offered = sorted(r["name"] for r in xp.log(store, "life"))
    require(
        len(set(offered)) == len(offered) and len(offered) + len(xp.log(store, "omitted")) == 8,
        "incomplete roster",
    )
    return {f"r{i:02}": safe(store.home / checked_id(name)) for i, name in enumerate(offered, 1)}


def visible(run):
    batches, terminal = replay.batches(run, play.launcher.VIEW)
    seq = play.timeline(batches)
    require(
        terminal is None and (run / "visible.html").read_text() == viewer.blind(seq),
        "changed review",
    )
    return seq


def compress(sequence):
    blocks = []
    for key, group in groupby(sequence, lambda v: notation(v.action)):
        steps = [v.step for v in group]
        start = str(steps[0])
        if len(steps) > 1:
            start += "-" + str(steps[-1])
        blocks.append(f"{start} {key}")
    return " | ".join(blocks)


def public_index(store):
    return {
        code: dict(
            directory=run.name,
            keys=compress(visible(run)),
            sealed=(run / "observer/sealed.json").is_file(),
        )
        for code, run in roster(store).items()
    }


def observe(store, space, code, notes):
    run = roster(store)[code]
    space.check("review-notes", 4 * MIB)
    seq = visible(run)
    require(
        (not seq or any(m.strip() for m in notes.values()))
        and not any(r["code"] == code for r in xp.log(store, "observed")),
        "empty or duplicate review",
    )
    observer.seal(run / "observer", seq, notes)
    seal = observer.verify(run / "observer", seq)
    store.journal("assignments").write(
        "observed",
        code=code,
        sha=seal["sha256"],
        run=run.name,
        source=file_hash(run / "visible.html"),
    )
    return seal["sha256"]


def reviewed(store):
    records = xp.log(store, "observed")
    result = {}
    for code, run in roster(store).items():
        (proof,) = [r for r in records if r["code"] == code]
        seal = observer.verify(run / "observer", visible(run))
        require(
            proof
            == dict(
                code=code, sha=seal["sha256"], run=run.name, source=file_hash(run / "visible.html")
            ),
            "wrong timeline seal",
        )
        result[code] = seal
    return result


def split(dates):
    return (
        datetime.fromisoformat(dates["dispatched"]) - datetime.fromisoformat(dates["selected"])
    ).total_seconds()


def timing(run, n, source, result, dates):
    """Keep host and Unity event clocks separate. Key-down is observed after queueing."""
    start = source["visual"]
    data = dict(
        wait=result["wait"]["elapsed"], host_queue=split(dates), reason=result["wait"]["reason"]
    )
    if not result["keys"]:
        return data
    root = run / "investigator" / checked_id(source["launch"])
    evt = read(root / f"input.{n}")
    pre = evt["before"]
    before = safe(root / f"before.{n}.png").read_bytes()
    require(digest(before) == pre["sha256"], "wrong pre-key comparison")
    prior = safe(root / f"{n - 1}.png").read_bytes()
    require(digest(prior) == start["sha256"], "wrong prior pixels")
    diff = displays.difference(
        pixels.normalize(prior, play.launcher.VIEW), pixels.normalize(before, play.launcher.VIEW)
    )
    controls = ("guide", "ui", "journal", "pause", "tick", "effect", "readyTurn", "saving")
    return dict(
        **data,
        age=evt["down"] - start["at"],
        pre_gap=evt["down"] - pre["at"],
        queue_to_down=evt["down"] - evt["queued"],
        hold=evt["up"] - evt["down"],
        changed=diff["changed"],
        bounds=list(diff["bounds"]) if diff["bounds"] else None,
        state_changes=[k for k in controls if start[k] != pre[k]],
        cue_lost=bool(start["guide"]) and not pre["guide"],
    )


def classify_step(key, previous, current, prior_key, prior):
    old, new = previous["visual"], current["visual"]
    move = any(previous[k] != current[k] for k in ("x", "y", "zone"))
    changed = [k for k in ("ui", "journal", "pause") if old[k] != new[k]]
    effects = [e["kind"] for e in investigator.effects(previous, current)]
    tick = current["tick"] - previous["tick"]
    return dict(
        key=key,
        mode=previous["ui"],
        after=current["ui"],
        journal=[old["journal"], new["journal"]],
        position=[current[k] - previous[k] for k in ("x", "y")],
        moved=move,
        zone=previous["zone"] != current["zone"],
        tick=tick,
        health=current["hp"] - previous["hp"],
        effects=effects,
        panels=changed,
        guide=old["guide"],
        drops=old["drops"],
        wet=old["wet"],
        copy=prior_key == key,
        repeat_move=bool(move and prior_key == key and prior and prior["moved"]),
        repeated_quiet=bool(prior_key == key and not effects and not changed),
    )


def describe(timeline):
    c = Counter()
    for v in timeline:
        c["delivered"] += 1
        c["keys"] += int(v["key"] != "pause")
        c["ticks"] += int(v["tick"] > 0)
        c["tick_delta"] += v["tick"]
        for k in ("moved", "copy", "repeat_move", "repeated_quiet", "zone"):
            c[k] += int(v[k])
        c["drops"] += int(v["drops"] > 0)
        c["panel_change"] += int(bool(v["panels"]))
        c["mode_change"] += int(v["mode"] != v["after"])
        t = v["timing"]
        c["rgb_change"] += int(bool(t.get("changed")))
        c["cue_lost"] += int(bool(t.get("cue_lost")))
        c["control_change"] += int(bool(t.get("state_changes")))
        c["delayed_settle"] += int(t["reason"] != "none")
    times = {
        k: distribution([r["timing"][k] for r in timeline if k in r["timing"]])
        for k in (
            "count",
            "inference",
            "age",
            "queue_to_down",
            "host_queue",
            "pre_gap",
            "hold",
            "wait",
        )
    }
    return dict(counters=dict(c), times=times)


def measure(store, book, code, run, seal):
    (assignment,) = [v for v in xp.log(store, "life") if v["name"] == run.name]
    index = assignment["index"]
    # Only this second pass reads actual controls, consequences, timing or arm identity.
    play.audit(store, assignment["unit"], book)
    facts = investigator.sources(run)
    events = rows(run / "decisions.jsonl")
    result = []
    for choice in seal["evidence"]:
        n = choice["batch"]
        step = choice["step"]
        d = life_draw(index, step)
        dates = {r["event"]: r["utc"] for r in events if r["batch"] == n}
        previous, current = facts[n - 1], facts[n]
        prior = result[-1] if result else None
        v = classify_step(
            notation(choice["action"]), previous, current, prior["key"] if prior else None, prior
        )
        t = timing(run, n, previous, current, dates)
        for suffix, key in (("count", "count"), ("generate", "inference")):
            f = store.home / "requests" / (d.key + "-" + suffix + ".json")
            if f.is_file():
                t[key] = read(f)["elapsed"]
        result.append(dict(**v, step=step, batch=n, timing=t))
    identity = life_draw(index, 1)
    return dict(
        code=code,
        arm=identity.arm,
        rep=identity.rep,
        cap=assignment["cap"],
        stop=read(run / "outcome.json")["reason"],
        notes=seal["sha256"],
        detail=result,
        **describe(result),
    )


def join(store, space, book):
    seals = reviewed(store)
    material = {}
    for code, run in roster(store).items():
        data = measure(store, book, code, run, seals[code])
        dest = store.home / "records" / (code + ".json")
        if not dest.exists():
            space.check("observer-join", 4 * MIB)
            atomic(dest, data)
        require(read(dest) == data, "joined record changed")
        material[code] = file_hash(dest)
    if not xp.log(store, "joined"):
        store.journal("assignments").write("joined", records=material)
    require(xp.log(store, "joined") == [dict(records=material)], "inconsistent investigator joins")
    return len(material)


def verify(store):
    seals = reviewed(store)
    (proof,) = xp.log(store, "joined")
    require(set(proof["records"]) == set(seals), "missing life")
    for code, sha in proof["records"].items():
        path = store.home / "records" / (code + ".json")
        require(
            file_hash(path) == sha and read(path)["notes"] == seals[code]["sha256"],
            "measurement changed",
        )
    return len(seals)
