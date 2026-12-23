"""Preserve the original reversible export. Add one scripted camera phase only."""

from importlib.util import module_from_spec, spec_from_file_location

from player_sim.storage import BASE, require

# Load the frozen builder under separate globals. All installation and source
# reversal checks use that builder, with a single substituted driver generator.
_spec = spec_from_file_location(__package__ + "._export", BASE / "campaign2/instrument.py")
_builder = module_from_spec(_spec)
_spec.loader.exec_module(_builder)
_original = _builder.source
DIALOGUE = _builder.DIALOGUE
overlay = _builder.overlay
once = _builder.once


def source():
    data = _original().decode()
    data = once(
        data,
        "        if (!StudyMotion() && overridePhase >= 0) ApplyPhase();",
        "        ScriptedCamera();\n        if (!StudyMotion() && overridePhase >= 0) ApplyPhase();",
    )
    data = once(
        data,
        "        handled = null;",
        '        if (sampledTiles.Count != 0) throw new Exception("Unrestored clock");\n'
        "        startFrame = -1; matchedTiles = 0; measuredTiles = false;\n        handled = null;",
    )
    data = once(
        data,
        "        public int batch, seed, cursor, tick, screenX, screenY, gridX, gridY, weatherSample;",
        "        public int batch, seed, cursor, tick, screenX, screenY, gridX, gridY, weatherSample, tileCount;\n"
        "        public bool cameraPhase, clocksReturned;",
    )
    data = once(
        data,
        "        if (!recording) return;",
        "        if (!recording) return;\n        ReturnClocks();",
    )
    data = once(
        data,
        "        data.hasHandler = handled != null;",
        "        data.cameraPhase = measuredTiles; data.tileCount = matchedTiles;\n"
        "        data.clocksReturned = sampledTiles.Count == 0;\n        data.hasHandler = handled != null;",
    )
    data = once(
        data,
        "            var r = Inspect(c);",
        "            var r = Inspect(c);\n            SettingsReceipt(c);",
    )
    return (data + "\n" + (BASE / "starter_b/MatchTiles.cs").read_text()).encode()


_builder.source = source
check_sources = _builder.check_sources
restored_scripts = _builder.restored_scripts
install = _builder.install


def audit_camera(run):
    """Verify the scripted scope independently, including every post-handoff capture."""
    from player_sim.storage import read, rows, safe

    start = rows(run / "launches.jsonl")[0]
    location = safe(run / "investigator" / start["info"]["launch"])
    n = len(rows(run / "investigator/receipts.jsonl"))
    handed = False
    counts = []
    for i in range(2, n + 1):
        path = safe(location / f"setup.{i}")
        command = read(path) if path.exists() else None
        evidence = read(location / f"evidence.{i}")
        require(not (handed and command), "setup after handoff")
        scheduled = bool(command and command["matched"])
        require(
            evidence["cameraPhase"] == scheduled
            and evidence["clocksReturned"] is True
            and type(evidence["tileCount"]) is int
            and evidence["tileCount"] >= 0
            and (scheduled or evidence["tileCount"] == 0),
            "unverified camera phase",
        )
        if scheduled:
            counts.append(evidence["tileCount"])
        if command and command["kind"] == "start":
            handed = True
    return counts
