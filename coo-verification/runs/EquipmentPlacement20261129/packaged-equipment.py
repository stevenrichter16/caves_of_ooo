"""Packaged Peat Works Equipment check using the mac-06e8aa4c4 isolation and input framework."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import signal
import subprocess
import tempfile
import time

ROOT = Path(__file__).resolve().parent
FRAMEWORK = ROOT.parent.parent / "builds/mac-06e8aa4c4-20261129"
SOURCE = ROOT.parent / "AnatomicalEquipment20261129/archives/EquipmentFinalLayout/receipt.json"
SUPPORT = Path.home() / "Library/Application Support"
PREFERENCES = Path.home() / "Library/Preferences"
UNITY_DOMAIN = "unity.DefaultCompany.caves-of-ooo"
ALLOWED_PREFS = {
    "Screenmanager Fullscreen mode", "Screenmanager Resolution Height",
    "Screenmanager Resolution Use Native", "Screenmanager Resolution Width",
    "Screenmanager Window Position X", "Screenmanager Window Position Y",
    "unity.player_session_count", "unity.player_sessionid",
    "unity_connect.mega_session_id", "unity_connect.session_id",
    "UnitySelectMonitor", "CavesOfOoo.LastGameID", "PT_Run",
}
ZONE = "Overworld.17.7.0"
EXPECTED_TURN = 5980


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def pins(root):
    return {str(path.relative_to(root)): digest(path) for path in sorted(root.rglob("*")) if path.is_file()}


def read_json(path):
    return json.loads(path.read_text())


def write_json(path, data):
    path.write_text(json.dumps(data, indent=2) + "\n")


def expect(condition, detail):
    if not condition:
        raise RuntimeError(detail)


def until(test, detail, seconds=24):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        result = test()
        if result:
            return result
        time.sleep(0.3)
    raise RuntimeError(detail)


def fixture():
    expect(SOURCE.is_file(), f"The final native Equipment archive is required at {SOURCE}")
    receipt = read_json(SOURCE)
    original = Path(receipt["archive"]).resolve(strict=True)
    expect(original == SOURCE.parent / receipt["game"] and original.is_dir(), "Archive is outside EquipmentFinalLayout")
    expect(pins(original) == receipt["files"], "The archived save failed its SHA-256 checks")
    metadata = read_json(original / "Quick.json")
    expect(metadata["GameID"] == receipt["game"]
           and metadata["ActiveZoneID"] == ZONE and metadata["Turn"] == EXPECTED_TURN, metadata)
    return receipt, original, metadata


def equipment_evidence(lines):
    def words(line):
        return " ".join(re.sub(r"[^a-z]+", " ", line["text"].casefold()).split())

    def heading(phrase):
        return max((line for line in lines if words(line) == phrase), key=lambda line: line["y"], default=None)

    body = heading("body equipment")
    gear = heading("available gear")
    tab = heading("equipment")
    expect(body is not None and gear is not None and tab is not None, lines)
    expect(gear["x"] > body["x"] + 0.38 and gear["x"] > 0.60 and abs(gear["y"] - body["y"]) < 0.07, (body, gear))
    expect(tab["y"] > body["y"], (tab, body))
    labels = {}
    for side in ("left", "right"):
        hand = heading(f"{side} hand")
        expect(hand is not None, lines)
        # Vision's normalized y increases upward. The equipped name is just
        # below its slot label in the same painted column.
        matches = [line for line in lines if words(line).split()[-1:] == ["greatsword"]
                   and abs(line["x"] - hand["x"]) < 0.095
                   and 0.004 < hand["y"] - line["y"] < 0.083]
        expect(matches, (side, hand, lines))
        weapon = min(matches, key=lambda line: hand["y"] - line["y"])
        labels[side] = {"slot": hand, "item": weapon}
    expect(labels["right"]["slot"]["x"] > labels["left"]["slot"]["x"] + 0.20
           and abs(labels["right"]["slot"]["y"] - labels["left"]["slot"]["y"]) < 0.065,
           labels)
    expect(labels["left"]["item"] != labels["right"]["item"], labels)
    stale = [line for line in lines if line["x"] < gear["x"] and words(line).startswith(("selected ", "wearing "))]
    expect(not stale, ("Removed body summary reappeared", stale))
    return {"bodyHeading": body, "gearHeading": gear, "equipmentTab": tab, "hands": labels,
            "bodySummaryAbsent": True}


class PackagedRun:
    def __init__(self, package):
        self.package = package.resolve(strict=True)
        self.app = self.package / "CavesOfOoo.app"
        self.identity = plistlib.loads((self.app / "Contents/Info.plist").read_bytes())
        self.executable = self.app / "Contents/MacOS" / self.identity["CFBundleExecutable"]
        self.domain = self.identity["CFBundleIdentifier"]
        self.normal_roots = (SUPPORT / "DefaultCompany/caves-of-ooo/Saves", SUPPORT / self.domain / "Saves")
        self.domains = (self.domain, UNITY_DOMAIN)
        self.archive, self.original, self.seed = fixture()
        self.output = Path(tempfile.mkdtemp(prefix="packaged-equipment-", dir=ROOT))
        self.private = self.output / "private-home"
        self.slot = self.private / "Library/Application Support" / self.domain / "Saves" / self.archive["game"]
        self.input = ROOT.parent / "AnatomicalEquipment20261129/equipment-route-input"
        self.ocr_source = FRAMEWORK / "recognize.swift"
        self.geometry_source = ROOT / "equipment-ocr.swift"
        self.started = time.time()
        self.process = None
        self.label = None
        print(f"Packaged evidence: {self.output}", flush=True)

    def normal_saves(self):
        return {str(root): pins(root) for root in self.normal_roots}

    def player_ids(self):
        result = subprocess.run(["/usr/bin/pgrep", "-x", self.executable.name], capture_output=True, text=True)
        expect(result.returncode in (0, 1), result.stderr)
        return [int(pid) for pid in result.stdout.splitlines()]

    def verify_package(self):
        report_path = self.package / "build-report.json"
        inputs_path = self.package / "input-pins.json"
        build = read_json(report_path)
        inputs = read_json(inputs_path)
        expect(build["commit"] == inputs["commit"] and build["result"] == "Succeeded"
               and build["errors"] == 0 and Path(build["output"]).resolve() == self.app, build)
        staging = Path(inputs["project"])
        changed = [name for name, expected in inputs["pins"].items()
                   if not (staging / name).is_file() or digest(staging / name) != expected]
        expect(not [name for name in changed if name.startswith("Assets/Scripts/") and name.endswith(".cs")], changed)
        retained = inputs["retainedApps"]
        expect(all(pins(Path(old)) == hashes for old, hashes in retained.items()), "A retained package changed")
        files = pins(self.app)
        architectures = {}
        mach = {"cafebabe", "cafebabf", "cffaedfe", "feedfacf"}
        for relative in files:
            candidate = self.app / relative
            with candidate.open("rb") as stream:
                magic = stream.read(4).hex()
            if magic in mach:
                arches = subprocess.check_output(["/usr/bin/lipo", "-archs", str(candidate)], text=True).split()
                expect(set(arches) == {"arm64", "x86_64"}, (candidate, arches))
                architectures[relative] = arches
        expect(len(files) > 100 and len(architectures) == 6, (len(files), architectures))
        expected = self.package / "package-pins.json"
        if expected.is_file():
            expect(read_json(expected)["appFiles"] == files, "The app differs from its package manifest")
        self.app_pins = files
        self.retained = retained
        write_json(self.output / "package-pins.json", {
            "build": build, "buildReportSha256": digest(report_path), "inputManifestSha256": digest(inputs_path),
            "committedInputs": inputs["committedInputs"], "stagingImportChanges": changed, "appFiles": files,
            "universalBinaries": architectures, "retainedAppFiles": {path: len(items) for path, items in retained.items()},
            "inputHelperSha256": digest(self.input), "recognizerSha256": digest(self.ocr_source),
            "equipmentGeometryRecognizerSha256": digest(self.geometry_source),
        })

    def protect(self):
        expect(not self.player_ids(), "A standalone game is already running")
        self.saves_before = self.normal_saves()
        write_json(self.output / "normal-saves-before.json", self.saves_before)
        self.prefs_before = {}
        for domain in self.domains:
            source = PREFERENCES / f"{domain}.plist"
            raw = source.read_bytes()
            logical = subprocess.check_output(["/usr/bin/defaults", "export", domain, "-"])
            self.prefs_before[domain] = (raw, plistlib.loads(logical))
            (self.output / f"{domain}-initial-raw.plist").write_bytes(raw)
            (self.output / f"{domain}-initial.plist").write_bytes(logical)
        self.slot.mkdir(parents=True)
        for name in self.archive["files"]:
            shutil.copyfile(self.original / name, self.slot / name)
        expect(pins(self.slot) == self.archive["files"], "Private save copy differs from its archive")
        write_json(self.output / "fixture.json", {"sourceReceipt": str(SOURCE), "archive": self.archive, "save": self.seed})

    def launch(self, label):
        expect(not self.player_ids(), "Another standalone player is active")
        expect(self.normal_saves() == self.saves_before, "Normal saves changed before launch")
        denied = [str(path) for path in self.normal_roots]
        protection = " ".join(f"(subpath {json.dumps(path)})" for path in denied)
        profile = f"(version 1)(allow default)(deny file-write* {protection})(deny file-read-data {protection})"
        log = self.output / f"player-{label}.log"
        environment = dict(os.environ, CFFIXED_USER_HOME=str(self.private))
        command = ["/usr/bin/sandbox-exec", "-p", profile, str(self.executable), "-logFile", str(log),
                   "-screen-fullscreen", "0", "-screen-width", "1440", "-screen-height", "900"]
        with (self.output / f"player-{label}-stdout.log").open("xb") as stream:
            self.process = subprocess.Popen(command, env=environment, start_new_session=True, stdin=subprocess.DEVNULL,
                                            stdout=stream, stderr=subprocess.STDOUT)
        self.label = label
        write_json(self.output / f"process-{label}.json", {
            "pid": self.process.pid, "executable": str(self.executable), "log": str(log),
            "startPrivateSave": pins(self.slot), "normalRootsDenied": denied, "privateHome": str(self.private),
        })

        def booted():
            expect(self.process.poll() is None, f"Player quit while starting. See {log}")
            return log.is_file() and "[Bootstrap] DONE." in log.read_text(errors="replace")

        until(booted, f"Boot timed out. See {log}")
        expect(self.player_ids() == [self.process.pid], "Unexpected player process after launch")
        def title_ready():
            return "continue" in self.screenshot(f"{label}-01-title")

        until(title_ready, "Continue did not appear on the title screen", seconds=18)
        self.keys("C")
        time.sleep(1.8)
        self.screenshot(f"{label}-02-continued", excludes=("new game",))

    def stop(self):
        if self.process is None:
            return
        if self.process.poll() is None:
            pid = self.process.pid
            command = subprocess.check_output(["/bin/ps", "-p", str(pid), "-o", "command="], text=True).strip()
            expect(command.startswith(str(self.executable) + " "), f"Unexpected command for player PID {pid}")
            self.process.send_signal(signal.SIGTERM)
            self.process.wait(timeout=12)
        self.process = None

    def keys(self, *sequence):
        subprocess.run([str(self.input), "keys", str(self.process.pid), str(self.executable), *sequence], check=True)

    def screenshot(self, label, contains=(), excludes=()):
        path = self.output / f"{label}.png"

        def read_window():
            window = subprocess.check_output(
                [str(self.input), "window", str(self.process.pid), str(self.executable)], text=True).strip()
            subprocess.run(["/usr/sbin/screencapture", "-x", "-l", window, str(path)], check=True)
            transcript = subprocess.check_output(["/usr/bin/swift", str(self.ocr_source), str(path)], text=True)
            (self.output / f"{label}.txt").write_text(transcript)
            flat = " ".join(re.sub(r"[^a-z]+", " ", transcript.lower()).split())
            return flat if flat and all(item in flat for item in contains) and all(item not in flat for item in excludes) else None

        return until(read_window, f"Unexpected UI in {path}. See the matching OCR transcript.", seconds=8)

    def equipment(self, extra_controls):
        self.launch("equipment")
        self.keys("I")
        label = "equipment-03-body-map"
        self.screenshot(label, contains=("body equipment", "available gear", "left hand", "right hand"))
        screenshot = self.output / f"{label}.png"
        raw = subprocess.check_output(["/usr/bin/swift", str(self.geometry_source), str(screenshot)], text=True)
        lines = json.loads(raw)
        write_json(self.output / "equipment-ocr-bounds.json", lines)
        proof = equipment_evidence(lines)
        proof["screenshot"] = str(screenshot)
        proof["seedSave"] = self.seed
        if extra_controls:
            self.keys("Space", "Enter")
            self.screenshot("equipment-04-placement-dialog",
                            contains=("place equipment", "auto equip", "choose a slot", "equip to body"))
            self.keys("Escape")
            self.screenshot("equipment-05-placement-cancelled",
                            contains=("body equipment", "available gear"), excludes=("place equipment",))
        expect(pins(self.slot) == self.archive["files"], "Browsing equipment changed the private seed save")
        write_json(self.output / "equipment-proof.json", proof)

    def restore(self):
        expect(not self.player_ids(), "A standalone player is still running")
        result = {}
        for domain, (raw, before) in self.prefs_before.items():
            name = PREFERENCES / f"{domain}.plist"
            after = plistlib.loads(subprocess.check_output(["/usr/bin/defaults", "export", domain, "-"]))
            changed = sorted(key for key in before.keys() | after.keys() if before.get(key) != after.get(key))
            expect(set(changed) <= ALLOWED_PREFS, (domain, changed))
            if "CavesOfOoo.LastGameID" in changed:
                expect(domain == self.domain and after.get("CavesOfOoo.LastGameID") == self.archive["game"], changed)
            if "PT_Run" in changed:
                expect(domain == UNITY_DOMAIN and json.loads(after["PT_Run"])["Date"] >= (self.started - 1) * 1000, changed)
            if changed:
                original = self.output / f"{domain}-initial.plist"
                subprocess.run(["/usr/bin/defaults", "import", domain, str(original)], check=True)
            expect(plistlib.loads(subprocess.check_output(["/usr/bin/defaults", "export", domain, "-"])) == before,
                   f"Logical preferences for {domain} did not restore")
            expect(plistlib.loads(name.read_bytes()) == plistlib.loads(raw), f"Raw preference changes in {name} differed")
            if name.read_bytes() != raw:
                name.write_bytes(raw)
            result[domain] = {"changedKeys": changed, "logicalRestoration": True, "plistBytesRestored": name.read_bytes() == raw}
        expect(self.normal_saves() == self.saves_before, "Real save files changed")
        expect(pins(self.original) == self.archive["files"], "The archived fixture changed")
        expect(pins(self.app) == self.app_pins and all(pins(Path(old)) == hashes for old, hashes in self.retained.items()),
               "The built or retained applications changed")
        write_json(self.output / "preservation.json", {
            "normalSaveFiles": sum(len(hashes) for hashes in self.saves_before.values()),
            "normalSaveRoots": list(self.saves_before),
            "normalPreferences": result, "originalFixtureExact": True, "applicationsExact": True,
            "privateSlotAfter": pins(self.slot), "playerStopped": True,
        })


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("package", nargs="?", type=Path, help="Built package directory containing the app and manifests")
    parser.add_argument("--check-fixture", action="store_true", help="Verify the archived fixture without launching the game")
    parser.add_argument("--gear-controls", action="store_true", help="Also capture the gear pane after pressing Space and F")
    args = parser.parse_args()
    if args.check_fixture:
        receipt, original, metadata = fixture()
        print(json.dumps({"archive": str(original), "files": receipt["files"], "save": metadata}, indent=2))
        return
    if args.package is None:
        parser.error("provide the built package directory")
    run = PackagedRun(args.package)
    run.verify_package()
    run.protect()
    try:
        run.equipment(args.gear_controls)
    finally:
        try:
            run.stop()
        finally:
            run.restore()
    print(f"Packaged Equipment Continue verified at private turn {run.seed['Turn']}. Evidence: {run.output}", flush=True)


if __name__ == "__main__":
    main()
