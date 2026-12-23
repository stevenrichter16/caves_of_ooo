"""Eligibility for the original live and replay controller, including unpaired observations."""

from player_sim.storage import require

from . import attention, contract
from .inherit import reviewed

_core = reviewed("play")
slots, ending, live, audit = _core.slots, _core.ending, _core.live, _core.audit


def conduct(job, trace, setup, match, decide, emit, skip):
    assigned = slots(job)
    used = delivered = taps = pauses = interrupts = queued = 0
    exit_reason = None
    exploratory = job.calls == 100 and match.get("exploratory") is True and match["available"]
    if not match["matched"] and not exploratory:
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


_core.conduct = conduct
