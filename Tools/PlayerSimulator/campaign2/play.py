"""One player controller with interchangeable live and recorded I/O.

Every queue check follows one confirmed key and uses only public images. A
handler sample or statement of intention is never a controller input.
"""

import time

from player_sim.storage import append, canonical, require, rows
from subscription.network import Halt

from . import attention, contract, dispatch, plan


def slots(job):
    tokens = tuple(
        s
        for s in plan.SLOTS
        if s.block in (3, 4) and (s.origin if s.block == 4 else s.cell) == job.name
    )
    require(len(tokens) == job.calls and tokens and tokens[0].limit == job.calls, "unassigned arm")
    return tokens


def ending(frame):
    # Safety and lifecycle only. No control or target selection from receipts.
    if frame.evidence["death"]:
        return "death"
    if frame.evidence["boot"]:
        return "early-end"
    return None


def conduct(job, trace, setup, match, decide, emit, skip):
    assigned = slots(job)
    used = delivered = taps = pauses = interrupts = queued = 0
    exit_reason = None
    if not match["matched"]:
        exit_reason = "unmatched" if match["available"] else "unavailable"
    else:
        require(trace.frozen and setup["available"], "unsealed start")
        state = attention.Attention(job.name.endswith("-limited"))
        frame = trace.frame(setup["marks"]["exposure"])
        history = setup["proof"]["permitted_history"].copy()
        if history:
            require(job.scenario == "neighbor" and len(history) == 1, "unexpected inherited inputs")
            state.view(trace.frame(setup["marks"]["previous"]).view, [])
        public, meta = state.view(frame.view, history)
        queue = []
        index = 0
        while delivered < job.calls:
            require(not exit_reason, "play after stop")
            if not queue:
                slot = assigned[used]
                context = {"available": job.calls - delivered} if slot.block == 3 else {}
                emit(
                    "view",
                    slot=slot.id,
                    batch=frame.n,
                    attention=meta,
                    history=history[-8:],
                    context=context,
                )
                result = decide(slot, public, context)
                used += 1
                if result is None:
                    exit_reason = "safety-stop"
                    emit("withheld", slot=slot.id, batch=frame.n)
                    break
                req, choice = result
                queue = list(contract.actions(req, choice))
                emit(
                    "decision",
                    slot=slot.id,
                    batch=frame.n,
                    commitment=queue.copy(),
                    intention=choice.get("intention"),
                )
                queued += len(queue) - 1
                index = 0
            key = queue.pop(0)
            if key["kind"] == "stop":
                require(not queue and not index, "stop in queue")
                emit("stop", slot=slot.id, batch=frame.n)
                exit_reason = "voluntary-stop"
                break
            emit(
                "select",
                slot=slot.id,
                offset=index,
                action=key,
                batch=frame.n + 1,
                before=meta,
                remaining=len(queue),
            )
            # If the bridge throws there is no append to player memory or retry.
            after = trace.take(key)
            require(after.n == frame.n + 1, "out of order")
            delivered += 1
            taps += int(key["kind"] == "tap")
            pauses += int(key["kind"] == "pause")
            history.append(key)
            following, next_meta = state.view(after.view, history)
            interrupt = attention.interruption(public.current, following.current) if queue else None
            emit(
                "settled",
                slot=slot.id,
                offset=index,
                after=next_meta,
                batch=after.n,
                interruption=interrupt,
                remaining=len(queue),
            )
            exit_reason = ending(after)
            if exit_reason:
                break
            if queue and interrupt["interrupt"]:
                interrupts += 1
                emit("interrupt", slot=slot.id, batch=after.n, discarded=queue.copy())
                queue.clear()
            frame, public, meta = after, following, next_meta
            index += 1
    if not exit_reason:
        exit_reason = "sequence-used" if used < job.calls else "window-ended"
    if exit_reason != "safety-stop":
        for slot in assigned[used:]:
            skip(slot, exit_reason)
    return dict(
        assigned=job.calls,
        attempted=used,
        delivered=delivered,
        physical=taps,
        pauses=pauses,
        queued=queued,
        interruptions=interrupts,
        end=exit_reason,
    )


def live(runner, run, job, trace, setup, match, limit):
    book = runner.book
    path = run / "player/events.jsonl"
    require(not rows(path), "no replay in live launch")

    def decide(slot, public, context):
        if time.monotonic() + plan.LIMITS["operation_seconds"] + 30 >= limit:
            raise Halt("life-deadline")
        try:
            return runner.decide(slot, public, **context)
        except Halt:
            if book.fault and slot.id in book.receipts:
                return None
            raise

    def emit(event, **data):
        if event in ("select", "view"):
            book.check()
            require(time.monotonic() < limit, "time limit")
            runner.connection.account.ready()
        append(path, event=event, **data)
        if event == "settled" and data["batch"] % 10 == 0:
            print(
                job.name,
                "delivered",
                data["batch"] - setup["marks"]["exposure"],
                "remaining grant",
                book.summary()["remaining"],
                flush=True,
            )

    return conduct(job, trace, setup, match, decide, emit, book.skip)


def audit(book, run, job, trace, setup, match):
    journal = iter(rows(run / "player/events.jsonl"))

    def decide(slot, public, context):
        r = dispatch.replay(book, slot, public, **context)
        if (
            r is None
            or r["result"]["fault"]
            or (
                book.fault in ("usage-monitor", "timeout")
                and slot.id == next(reversed(book.receipts))
            )
        ):
            return None
        req = contract.request(slot, public, **context)
        return req, dispatch.verified(req, r["result"])

    def emit(event, **data):
        expected = next(journal, None)
        require(
            expected
            and expected.get("utc")
            and expected.get("schema") == 1
            and canonical({k: v for k, v in expected.items() if k not in ("utc", "schema")})
            == canonical(dict(event=event, **data)),
            "replay diverged from controller",
        )

    def skip(slot, reason):
        require(book.skips[slot.id] == reason and slot.id not in book.attempts, "reused skip")

    actual = conduct(job, trace, setup, match, decide, emit, skip)
    require(next(journal, None) is None, "unexplained player events")
    return actual
