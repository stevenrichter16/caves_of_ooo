"""Reversible build-only instrumentation for a disposable export.

An observer at the dialogue handler reads arguments only. No input, reveal,
selection, world or save behavior in the pinned game source is replaced.
"""

from player_sim.build import HELPERS
from player_sim.build_review import SCRIPTS
from player_sim.storage import BASE, atomic, canonical, digest, file_hash, new_dir, require, safe

from .plan import PLAN

EXTRA = BASE / "campaign2/driver"
DIALOGUE = "Presentation/UI/DialogueUI.cs"
HOOK = "            var choices = DisplayedChoices;\n\n            if (OnOffer && InputHelper.GetKeyDown(KeyCode.F1))"
OBSERVER = "            global::SimulatorDriver.Handler(this, _revealing, _revealCount, _totalRevealChars, _cursorIndex, _choiceScrollOffset, _textPage);\n"


def once(text, anchor, replacement):
    require(text.count(anchor) == 1, "instrumentation anchor changed")
    return text.replace(anchor, replacement)


def overlay(data):
    return once(data.decode(), HOOK, OBSERVER + HOOK).encode()


def source():
    text = (HELPERS / "SimulatorDriver.cs").read_text()
    for anchor, replacement in (
        (
            "        if (overridePhase >= 0) ApplyPhase();",
            "        if (!StudyMotion() && overridePhase >= 0) ApplyPhase();",
        ),
        ("public sealed class SimulatorDriver", "public sealed partial class SimulatorDriver"),
        (
            "            Schedule schedule = c.diagnostic;",
            "            BeginStudy(c);\n            Schedule schedule = c.diagnostic;",
        ),
        (
            "                yield return new WaitForEndOfFrame();\n                var pre = Capture",
            "                while (DelayTrial()) yield return null;\n                yield return new WaitForEndOfFrame();\n                var pre = Capture",
        ),
        (
            "                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));",
            "                ArmStudy(n);\n                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));",
        ),
        (
            "                ev.down = Clock;",
            "                ev.down = Clock;\n                DisarmStudy();",
        ),
        (
            "            var wait = new WaitRecord { start=Clock };",
            "            BeginSettlement();\n            var wait = new WaitRecord { start=Clock };",
        ),
        (
            "            double minimum = wait.start + ",
            "            double minimum = operation != null && operation.matched ? wait.start : wait.start + ",
        ),
        (
            "                bool scheduled = schedule != null && schedule.target &&",
            "                bool scheduled = StudyFrame() || schedule != null && schedule.target &&",
        ),
        (
            "            var r = Inspect(c);",
            "            EndStudy(c, screen);\n            var r = Inspect(c);",
        ),
    ):
        text = once(text, anchor, replacement)
    return (text + "\n" + "\n".join(p.read_text() for p in sorted(EXTRA.glob("*.cs")))).encode()


def install(home, *, creating=False):
    dest = home / "helpers"
    data = {
        "SimulatorDriver.cs": source(),
        **{name: (HELPERS / name).read_bytes() for name in ("Background.m", "SimulatorBuild.cs")},
    }
    if creating:
        new_dir(dest)
        for key, contents in data.items():
            atomic(dest / key, contents)
    require(
        {p.name for p in safe(dest).iterdir()} == set(data)
        and all(file_hash(dest / name) == digest(content) for name, content in data.items()),
        "changed build helpers",
    )
    return dest


def check_sources(folder, scripts):
    original = next(p for p in scripts if p.as_posix().endswith("/" + DIALOGUE))
    replacement = folder / "DialogueUI.cs"
    replacement.write_bytes(overlay(original.read_bytes()))
    driver = folder / "SimulatorDriver.cs"
    driver.write_bytes(source())
    return [p for p in scripts if p != original] + [replacement, driver]


def restored_scripts(folder, helpers):
    """Verify the exact two deltas and recover the original inventory digest."""
    scripts = safe(folder / "Assets/Scripts")
    data = {
        p.relative_to(scripts).as_posix(): file_hash(p)
        for p in scripts.rglob("*")
        if p.suffix in (".cs", ".asmdef", ".asmref")
    }
    require(
        data.pop("SimulatorDriver.cs")
        == file_hash(helpers / "SimulatorDriver.cs")
        == digest(source()),
        "driver mismatch",
    )
    patched = (scripts / DIALOGUE).read_bytes()
    original = once(patched.decode(), OBSERVER, "").encode()
    require(overlay(original) == patched, "handler delta")
    data[DIALOGUE] = digest(original)
    sha = digest(canonical(data))
    require(sha == SCRIPTS[PLAN["game"]], "unexpected gameplay changes")
    return len(data), sha
