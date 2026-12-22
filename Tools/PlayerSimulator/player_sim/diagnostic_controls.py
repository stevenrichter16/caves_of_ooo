"""Opt-in scripted measurement options. The player action language cannot express them."""

from .storage import require
from .settlement import valid_time


def validate_schedule(schedule, kind):
    require(type(schedule) is dict, "invalid measurement")
    if set(schedule) == {"age", "anchor"}:
        require(
            kind == "tap"
            and schedule["anchor"] in ("mode", "guide")
            and type(schedule["age"]) is int
            and schedule["age"] in (1, 9, 11, 18),
            "invalid timed input",
        )
    else:
        require(
            set(schedule) == {"variants", "phase", "fixedAmbient", "target"}
            and schedule["variants"] is True
            and type(schedule["target"]) is bool
            and kind in ("tap", "capture", "pause")
            and type(schedule["phase"]) is int
            and 0 <= schedule["phase"] < 2**31
            and (not schedule["target"] or schedule["phase"] > 0)
            and valid_time(schedule["fixedAmbient"])
            and schedule["fixedAmbient"] < 86400,
            "invalid presentation schedule",
        )
    return schedule
