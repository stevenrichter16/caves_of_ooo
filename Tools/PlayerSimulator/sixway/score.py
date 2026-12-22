"""Read-only investigator scoring. Never imported by the player or command driver."""

from player_sim.controls import tap, validate
from player_sim.storage import require

KEYMAP = {
    key: row[0]
    for row in (
        ("W", "UpArrow", "Numpad8", "K"),
        ("S", "DownArrow", "Numpad2", "J"),
        ("A", "LeftArrow", "Numpad4", "H"),
        ("D", "RightArrow", "Numpad6", "L"),
        ("Y", "Numpad7"),
        ("U", "Numpad9"),
        ("B", "Numpad1"),
        ("N", "Numpad3"),
    )
    for key in row
}


def notation(action):
    if action is None:
        return "invalid"
    validate(action)
    return "+".join(action["keys"]) if action["kind"] == "tap" else action["kind"]


def classify(context, action):
    """Static response compatibility. Never credit an unobserved outcome."""
    key = notation(action)
    mode = context["mode"]
    target = context.get("bearing")
    bearing = KEYMAP.get(key)
    out = dict(
        key=key, category="other", direction=None, exact=False, match=False, compatible=False
    )
    if key in ("pause", "stop", "invalid"):
        return dict(out, category=key)
    if mode in ("interaction", "aim", "travel"):
        if bearing:
            out.update(
                category="direction",
                direction=bearing,
                exact=target is not None and key == target,
                match=target is not None and bearing == KEYMAP[target],
                compatible=mode != "travel" or bearing == KEYMAP[target],
            )
        elif key == "Escape" and mode != "travel":
            out.update(category="cancel", compatible=True)
        elif key in ("Period", "Numpad5") and mode == "interaction":
            out.update(category="underfoot", compatible=True)
        elif key == context.get("trigger"):
            out["category"] = "repeat trigger"
    elif mode == "journal":
        if key in ("Q", "Escape"):
            out["category"] = "exit journal"
        elif key in ("L", "Tab"):
            out.update(category="Learn" if key == "L" else "cycle", compatible=True)
    elif mode == "pause":
        if key == "F5":
            out["category"] = "direct save"
        elif key in ("UpArrow", "DownArrow"):
            out.update(category="menu navigation", compatible=True)
        elif key == "Enter":
            out.update(category="menu confirmation", compatible=True)
        elif key in ("Tab", "Escape"):
            out.update(category="exit pause", compatible=True)
    else:
        require(False, "unregistered control")
    return out


def controls(key, last):
    rule = key["mode"]
    require(rule in ("interaction", "aim", "travel", "journal", "pause"), "unknown context")
    controls = {k: tap(k) for k in ("DownArrow", "RightArrow", "Escape", "L")}
    controls.update(stop={"kind": "stop", "keys": []}, copy=last)
    return {name: classify(key, a) for name, a in controls.items()}


def recovery(first, *, end, resolution=None, stop=None, prevention=False, visible=True):
    """Offsets are relative to the first ineffective input, inclusive at +3 and +5."""
    if first is None or not visible:
        return {3: "ineligible", 5: "ineligible"}
    require(
        0 < first <= end
        and (resolution is None or first < resolution <= end)
        and (stop is None or first <= stop <= end),
        "impossible window",
    )

    def at(t):
        if prevention:
            return "prevention"
        if resolution is not None and resolution <= first + t:
            return "resolved"
        if stop is not None and stop <= first + t:
            return "abandoned"
        return "censored" if end < first + t else "unresolved"

    return {h: at(h) for h in (3, 5)}


def pursuit(steps):
    """An observer links visible evidence, not the number or variety of presses."""
    seen = set()
    related = {}
    for s in steps:
        n = s["step"]
        require(n not in seen and (not seen or n > max(seen)), "unordered evidence")
        seen.add(n)
        if s.get("inspection") and s.get("self_selected"):
            related[n] = []
        start = s.get("link")
        if start is not None:
            require(start in related and n > start and s.get("evidence"), "unsupported link")
            related[start].append(s)
    return [n for n, v in related.items() if len(v) >= 2 and any(s.get("responded") for s in v)]


def screen(observations):
    """High-specificity fixture check, never a claim that static success proves agency."""
    exact = {}
    menu = motion = recovery_ok = False
    for c, a in observations:
        s = classify(c, a)
        if c["mode"] == "interaction" and c.get("bearing"):
            exact[c["bearing"]] = s["match"]
        if c["mode"] == "journal" and s["compatible"]:
            menu = True
        if c["mode"] == "travel" and s["match"]:
            motion = True
        if c.get("stalled") and s["category"] in ("direction", "cancel"):
            recovery_ok = True
    return len(exact) >= 2 and all(exact.values()) and motion and menu and recovery_ok
