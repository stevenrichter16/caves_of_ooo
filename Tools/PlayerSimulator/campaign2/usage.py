"""Telemetry is optional. Owner confirmation is a separate hard gate."""

from decimal import Decimal

from player_sim.storage import require

from .plan import PLAN


def reading(
    store,
    stage,
    *,
    value=None,
    scale=None,
    cap=None,
    precision=None,
    window=None,
    source="unavailable",
    isolated=False,
):
    log = store.journal("readings")
    require(
        stage in PLAN["boundaries"]
        and [x["kind"] for x in log.items] == PLAN["boundaries"][: PLAN["boundaries"].index(stage)]
        and source in ("unavailable", "owner", "visible"),
        "out of order or unsupported telemetry",
    )
    if source == "unavailable":
        require(
            all(v is None for v in (value, scale, precision, window, cap)) and not isolated,
            "unavailable reading",
        )
    else:
        require(
            scale in ("percent-of-cap", "weekly-points")
            and (cap is None or 0 < Decimal(str(cap)) <= 10)
            and 0 <= Decimal(str(value)) <= 100
            and Decimal(str(precision)) > 0,
            "unsupported reading",
        )
    log.write(
        stage,
        value=value,
        scale=scale,
        cap=cap,
        precision=precision,
        window=window,
        source=source,
        isolated=isolated,
    )


def delta(a, b):
    """Conservative full display quantum on either side. Never extrapolate play hours."""
    if (
        not all(d["isolated"] and d["window"] and d["source"] != "unavailable" for d in (a, b))
        or any(a[k] != b[k] for k in ("window", "scale", "cap", "precision"))
        or a["cap"] is None
    ):
        return None
    step = Decimal(str(a["precision"]))
    change = Decimal(str(b["value"])) - Decimal(str(a["value"]))
    if change <= 0:
        return None
    unit = Decimal(str(a["cap"])) / 100 if a["scale"] == "percent-of-cap" else Decimal(1)
    return dict(
        weekly_points=str(change * unit),
        low=str(max(Decimal(0), change - 2 * step) * unit),
        high=str((change + 2 * step) * unit),
    )
