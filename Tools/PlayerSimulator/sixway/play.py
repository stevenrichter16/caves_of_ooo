"""Assigned new lives. No game-specific policy, key filtering, retries or re-launches."""

from contextlib import nullcontext
import time

from player_sim import replay, viewer
from player_sim.origins import Public
from player_sim.storage import (
    atomic,
    append,
    digest,
    checked_id,
    file_hash,
    read,
    require,
    rows,
    safe,
    uid,
)
from . import experiment as xp, build_evidence, launcher, service, static, export_wait, priority
from .design import PLAN, life_draw
from .space import LIFE, MIB

PAIRS = ("Q1", "T", "X", "Q2")


def admission(budget, provider, unit, minimum):
    """An unstarted pair alone can receive verified savings."""
    if provider == "Q":
        return 80
    if not unit:
        return 0
    for n in PLAN["durations"]:
        if n >= minimum and 2 * (n - minimum) * unit <= budget:
            return n
    return minimum


def prior(store, index):
    return [r for r in xp.log(store, "pair") if r["index"] == index]


def eligible(store, a, book, index):
    require(index in range(4), "invalid pair index")
    require(xp.sealed(store, "question"), "static work not closed")
    priority.before_pair(store, index)
    if xp.log(store, "local-checkpoint"):
        priority.verify(store, book)
    require(
        build_evidence.check(store, "isolation") == "verified before removal",
        "isolation not verified",
    )
    require(xp.frozen(store)["diagnostic_review"] != "unavailable", "static only")
    block = "live-" + PAIRS[index]
    p = life_draw(2 * index, 1).provider
    if not prior(store, index):
        need = a["lives"].get(p, 0)
        unit = a["unit"].get(p, 0)
        cap = admission(book.account.summary()["remaining"], p, unit, need)
        reason = None
        if p in xp.deficit(store, book.account):
            cap, reason = 0, "provider unavailable"
        elif not cap:
            reason = "not funded"
        space_check = 2 * LIFE if cap else 0
        store.journal("assignments").write(
            "pair",
            index=index,
            provider=p,
            cap=cap,
            minimum=need,
            block=block,
            reason=reason,
            reserve=2 * cap * unit,
            estimated=space_check,
        )
    (info,) = prior(store, index)
    if info["cap"]:
        require(
            info["block"] == block and info["provider"] == p and info["cap"] in PLAN["durations"],
            "invalid assignment",
        )
        funding = sum(
            e["data"]["amount"]
            for e in book.journal.items
            if e["kind"] in ("fund", "increase") and e["data"]["block"] == block
        )
        if block not in book.account.closed:
            if block not in book.account.blocks:
                require(not funding, "lost block")
                book.fund(block, info["reserve"])
            elif funding != info["reserve"]:
                book.event("increase", block=block, amount=info["reserve"] - funding)
    return info


def member(store, key):
    (item,) = [r for r in xp.log(store, "life") if r["unit"] == key]
    (group,) = prior(store, item["index"] // 2)
    require(
        item["unit"] == life_draw(item["index"], 1).case and item["cap"] == group["cap"],
        "life changed",
    )
    return safe(store.home / checked_id(item["name"])), item


def public_step(previous, current, actions):
    return Public(previous, current, tuple(actions[-8:]))


def drive(runner, run, index, group, a, bridge, first, until):
    previous, current = None, first
    actions = []
    reason = "cap"
    for n in range(1, group["cap"] + 1):
        if time.monotonic() + 225 >= until:
            reason = "resources"
            break
        d = life_draw(index, n)
        public = public_step(previous, current, actions)
        t0 = time.monotonic()
        row = static.decide(runner, public, "curious", d, group["block"], a)
        elapsed = time.monotonic() - t0
        action = row["action"]
        if row["error"]:
            reason = row["error"]
        elif action["kind"] == "stop":
            reason = "stop"
        elif time.monotonic() + 30 >= until:
            reason = "resources"
        deliver = reason == "cap"
        append(
            run / "choices.jsonl",
            draw=d.key,
            step=n,
            source=digest(current),
            action=action,
            operation=row["operation"],
            error=row["error"],
            elapsed=elapsed,
            batch=n + 1 if deliver else None,
        )
        if not deliver:
            break
        previous, current = current, bridge.send(action)
        actions.append(action)
        if n % 10 == 0:
            xp.announce(runner.ledger, "delivered", steps=n, cap=group["cap"])
    return reason


def timeline(batches):
    return [
        replay.Visible(
            n,
            dict(kind=s["kind"], keys=s["keys"]),
            batches[n - 1][1]["view"],
            after["view"],
            s["batch"],
        )
        for n, (s, after, _) in enumerate(batches[1:-1], 1)
    ]


def summary(run, reason):
    return dict(
        name=run.name,
        reason=reason,
        journal=file_hash(run / "decisions.jsonl"),
        choices=file_hash(run / "choices.jsonl"),
        launches=file_hash(run / "launches.jsonl"),
        receipts=file_hash(run / "investigator/receipts.jsonl"),
        visible=file_hash(run / "visible.html"),
        count=len(rows(run / "choices.jsonl")),
    )


def audit(store, key, book):
    run, record = member(store, key)
    s, receipts, batches = build_evidence.driver(run)
    require(
        s["resume"] is None and all("diagnostic" not in x[0] for x in batches), "non-native play"
    )
    choices = rows(run / "choices.jsonl")
    outcome = read(run / "outcome.json")
    reason = outcome["reason"]
    require(0 < len(choices) <= record["cap"] and summary(run, reason) == outcome, "bad closure")
    events = []
    actions = []
    expected = "cap"
    for n, c in enumerate(choices, 1):
        d = life_draw(record["index"], n)
        current = batches[n - 1][2]
        public = public_step(batches[n - 2][2] if n >= 2 else None, current, actions)
        ops = static.check_row(store, book.account, public, "curious", d)
        require(
            c["step"] == n
            and c["draw"] == d.key
            and c["operation"] in ops
            and c["source"] == digest(current)
            and 0 <= c["elapsed"] < PLAN["limits"]["life_seconds"],
            "bad decision link",
        )
        req = read(store.home / "requests" / (d.key + "-" + c["operation"] + ".json"))
        require(
            c["error"] == req["error"]
            and c["action"] == req["action"]
            and (c["operation"] == "generate" or req["error"]),
            "reply mismatch",
        )
        for op in ops:
            oid = d.key + "-" + op
            entry = book.account.final.get(oid) or book.account.inflight[oid]
            require(entry["block"] == "live-" + PAIRS[record["index"] // 2], "wrong funding source")
            events.append(oid)
        if c["batch"] is None:
            require(n == len(choices), "resumed closed life")
            expected = c["error"] or ("stop" if c["action"]["kind"] == "stop" else "resources")
            break
        selected = batches[n][0]
        require(
            c["batch"] == n + 1
            and selected["batch"] == n + 1
            and c["action"] == dict(kind=selected["kind"], keys=selected["keys"])
            and not c["error"],
            "wrong key delivered",
        )
        actions.append(c["action"])
    if expected == "cap" and len(choices) < record["cap"]:
        expected = "resources"
    require(
        expected == reason
        and len(batches) == len(actions) + 2
        and set(events)
        == {
            k
            for k in book.account.final.keys() | book.account.inflight.keys()
            if f"-live-{key}-" in k
        },
        "unaccounted choices",
    )
    require(
        (run / "visible.html").read_text() == viewer.blind(timeline(batches)),
        "visible replay changed",
    )
    return [s], outcome


def life(store, space, book, group, index, a, cloud):
    key = life_draw(index, 1).case
    xp.require_time(store, PLAN["limits"]["build_seconds"] + 300)
    until = time.monotonic() + min(
        PLAN["limits"]["life_seconds"], PLAN["limits"]["seconds"] - xp.elapsed(store) - 45
    )
    if index == 1 and xp.log(store, "local-checkpoint"):
        slot = priority.take(store, book)
        require(slot["cap"] == group["cap"], "changed deferred horizon")
        name = slot["name"]
    else:
        build_evidence.open_unit(store, key)
        name = "life-" + uid()
        store.journal("assignments").write(
            "life", unit=key, name=name, index=index, cap=group["cap"]
        )
    with export_wait.compiler_barrier(space):
        _, apps = launcher.create(store, space, key, 1)
    run = launcher.mac.new_run(store.home, name)
    ctx = service.server(store, space) if group["provider"] == "Q" else nullcontext(None)
    with ctx as send:
        runner = static.Runner(book, space, cloud=cloud, local_send=send)
        with launcher.game(space, apps[0], run, until=until) as (bridge, first):
            reason = drive(runner, run, index, group, a, bridge, first, until)
    space.check("before-closure", 64 * MIB)
    batches, terminal = replay.batches(run, launcher.VIEW)
    require(terminal is None, "unexpected game terminal")
    atomic(run / "visible.html", viewer.blind(timeline(batches)).encode())
    data = summary(run, reason)
    atomic(run / "outcome.json", data)
    require(not (store.home / "service.json").exists(), "outstanding server lease")
    require(
        not any(f"-live-{key}-" in op for op in book.account.inflight),
        "life has unresolved receipts, preserve its build",
    )
    build_evidence.close(store, space, key, data)
    print("closed life", data["count"], reason, flush=True)


def run_pair(store, space, book, index, cloud, allow_local):
    store.validate(idle=True)
    require(not (store.home / "service.json").exists(), "server lease still present")
    plan = xp.frozen(store)
    a = xp.allocation(store)
    for stage in ("silent", "question"):
        static.audit(store, book, stage, plan, a)
    p = life_draw(2 * index, 1).provider
    require(
        allow_local
        if p == "Q"
        else (cloud is not None or p not in a["limits"] or p in xp.deficit(store, book.account)),
        "wrong provider opt-in",
    )
    group = eligible(store, a, book, index)
    xp.announce(book, "pair", **group)
    block = group["block"]
    for seq in range(2):
        offset = 2 * index + seq
        key = life_draw(offset, 1).case
        deferred = (
            offset == 1
            and xp.log(store, "local-checkpoint")
            and not xp.log(store, "local-continued")
        )
        if deferred:
            priority.verify(store, book)
        elif any(e["unit"] == key for e in xp.log(store, "opened")):
            require(
                build_evidence.check(store, key) == "verified before removal",
                "earlier life unresolved",
            )
            continue
        if not group["cap"] or p in xp.deficit(store, book.account):
            if not any(e["unit"] == key for e in xp.log(store, "omitted")):
                store.journal("assignments").write(
                    "omitted", unit=key, reason=group["reason"] or "provider fault"
                )
            continue
        require(block in book.account.blocks, "unfunded life")
        if p == "Q":
            service.installed()
            require(not service.listeners(), "local endpoint occupied before build")
        else:
            require(
                block in book.account.blocks
                and book.account.blocks[block] >= (2 - seq) * group["cap"] * a["unit"][p],
                "short pair reserve",
            )
        space.phase(
            "pair-admit" if not seq else "second-admit", builds=1, evidence=(2 - seq) * LIFE
        )
        life(store, space, book, group, offset, a, cloud)
    if block in book.account.blocks:
        book.close(block)
    store.journal("assignments").write("pair_closed", index=index)
    space.boundary("pair-closed")
    xp.announce(book, "pair-closed", index=index)
