"""Eligibility for the original live and replay controller, including unpaired observations."""

from player_sim.storage import require

from . import attention, contract, operations, plan, restore
from .inherit import reviewed

_core = reviewed("play")
ending = _core.ending


def slots(job):
    if job == operations.TAIL:
        assigned = plan.SLOTS[: job.calls]
        require(
            all(s.origin == job.name and s.step == 71 + i for i, s in enumerate(assigned)),
            "changed continuation",
        )
        return assigned
    return _core.slots(job)


def live(runner, run, job, trace, setup, match, limit):
    trace.interruptions = runner.book.interruptions
    return _core.live(runner, run, job, trace, setup, match, limit)


def audit(book, run, job, trace, setup, match):
    trace.interruptions = book.interruptions
    return _core.audit(book, run, job, trace, setup, match)


def projection(job, trace, setup):
    if job == operations.TAIL:
        return restore.views(trace, setup)
    state = attention.Attention(job.name.endswith("-limited"))
    frame = trace.frame(setup["marks"]["exposure"])
    history = setup["proof"]["permitted_history"].copy()
    if history:
        require(job.scenario == "neighbor" and len(history) == 1, "unexpected inherited inputs")
        state.view(trace.frame(setup["marks"]["previous"]).view, [])
    public, meta = state.view(frame.view, history)
    return state, history, public, meta


def conduct(job, trace, setup, match, decide, emit, skip):
    assigned = slots(job)
    used = delivered = taps = pauses = interrupts = queued = 0
    exit_reason = None
    exploratory = job.calls in (30, 100) and match.get("exploratory") is True and match["available"]
    if not match["matched"] and not exploratory:
        exit_reason = "unmatched" if match["available"] else "unavailable"
    else:
        require(trace.frozen and setup["available"], "unsealed start")
        state, history, public, meta = projection(job, trace, setup)
        frame = trace.frame(setup["marks"]["exposure"])
        gaps = 0
        queue = []
        index = 0
        while delivered + gaps < job.calls:
            require(not exit_reason, "play after stop")
            if not queue:
                slot = assigned[used]
                context = {"available": job.calls - delivered - gaps} if slot.block == 3 else {}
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
                    emit("withheld", slot=slot.id, batch=frame.n)
                    if slot.id not in trace.interruptions:
                        exit_reason = "safety-stop"
                        break
                    gaps += 1
                    if delivered + gaps == job.calls:
                        exit_reason = "window-ended"
                        break
                    if trace.observations >= job.observations:
                        exit_reason = "censored"
                        break
                    # A rejection is neither a player pause nor a decision. Allow
                    # only one fresh no-key frame, and never reuse the failed body.
                    current = trace.refresh(slot.id)
                    emit("refresh", slot=slot.id, batch=current.n)
                    exit_reason = ending(current)
                    if exit_reason:
                        break
                    if not history:
                        state = attention.Attention(job.name.endswith("-limited"))
                    new_public, meta = state.view(current.view, history)
                    if (
                        new_public.current == public.current
                        and new_public.previous == public.previous
                    ):
                        exit_reason = "censored"
                        break
                    frame, public = current, new_public
                    continue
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


_core.conduct = conduct
