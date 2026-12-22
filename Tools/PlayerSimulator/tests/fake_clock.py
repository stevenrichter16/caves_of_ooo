"""Deterministic synthetic Unity clock, independent of elapsed host test time."""

from player_sim.storage import atomic, digest


def sample(
    n=1,
    *,
    seconds=0.05,
    ui="Normal",
    status="settled",
    pending=False,
    fx=False,
    turn=True,
    reason="none",
):
    start = n + 0.15
    now = start + seconds
    return dict(
        clock=now,
        ui=ui,
        pending=pending,
        fx=fx,
        turn=turn,
        wait=dict(
            version=2,
            start=start,
            deadline=start + 8,
            captured=now,
            elapsed=seconds,
            sawSave="save" in reason,
            sawEffect="effect" in reason,
            sawTurn="turn" in reason,
            reason=reason,
            status=status,
        ),
    )


def press(folder, cmd, png, released=True):
    n = cmd["batch"]
    atomic(folder / f"before.{n}.png", png)
    atomic(
        folder / f"input.{n}",
        dict(
            **cmd,
            pressed=True,
            released=released,
            tick=n,
            ui="Normal",
            before=dict(at=n - 0.2, stable=True, tick=n, ui="Normal", sha256=digest(png)),
            queued=n - 0.1,
            down=n,
            up=n + 0.1,
        ),
    )
