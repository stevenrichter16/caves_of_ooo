"""Public input grammar. No mode-dependent legal action filtering."""

from string import ascii_uppercase

from .pixels import normalize as normalize
from .storage import require

KEYS = (
    tuple(ascii_uppercase)
    + tuple(f"Digit{i}" for i in range(10))
    + tuple(f"Numpad{i}" for i in range(10))
    + tuple(f"F{i}" for i in range(1, 13))
    + tuple(
        "UpArrow DownArrow RightArrow LeftArrow Enter Escape Space Tab Backspace Delete Home End "
        "PageUp PageDown Comma Period Slash Backslash Semicolon Quote LeftBracket RightBracket "
        "Minus Equals Backquote NumpadEnter NumpadPlus NumpadMinus".split()
    )
)
MODIFIERS = ("LeftShift", "LeftCtrl", "LeftAlt")


def validate(action):
    require(
        type(action) is dict
        and set(action) == {"kind", "keys"}
        and action["kind"] in ("tap", "pause", "stop")
        and type(action["keys"]) is list,
        "invalid action",
    )
    keys = action["keys"]
    if action["kind"] == "tap":
        require(
            1 <= len(keys) <= 2 and keys[-1] in KEYS and (len(keys) == 1 or keys[0] in MODIFIERS),
            "invalid chord",
        )
    else:
        require(not keys, "non-key action")
    return action


def tap(*keys):
    return validate({"kind": "tap", "keys": list(keys)})
