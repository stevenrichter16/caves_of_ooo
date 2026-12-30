"""Check the two historical lists, then optionally rederive them from a local Git history."""
import argparse
import csv
import functools
import hashlib
import io
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
BLUEPRINTS = "Assets/Resources/Content/Blueprints/Objects.json"
TEST = "Assets/Tests/EditMode/Gameplay/World/FurrowstalkerContentTests.cs"
LOADER = "Assets/Scripts/Data/Blueprints/BlueprintLoader.cs"
FILES = [BLUEPRINTS, LOADER, "Assets/Scripts/Data/Blueprints/Blueprint.cs",
         "Assets/Scripts/Data/Factories/EntityFactory.cs",
         "Assets/Scripts/Gameplay/Anatomy/NaturalWeaponFactory.cs", TEST]
CASE = "CavesOfOoo.Tests.FurrowstalkerContentTests.ExistingGrazerCorpseChanceAndHandRecipePopulationAreUnchanged"
HISTORICAL_XML = "Docs/Verification/QuestFreeExploration/F11/Mechanics/final-green.xml"
FIRST = "24bf76155ce0e4ba16dd20a8264fb5457a305e71"
BASE = "c2bdd13ecbe874cb560cbcd47f0401ed2c538fde"
AR3 = "aae4c4a0300ca05adb4e396e94ff5f59de582a78"
REVISIONS = [
    ("Historical", FIRST), ("Baseline", BASE),
    ("Previous", "92f30a11b678bcba8308e08b616c8778de9a5fc4"),
    ("AR3", AR3), ("AR4", "656bd1f33dbcea8413dd48c62b5934f4754f149f"),
    ("AR4 test", "4e989bb3ddcc0125976c778251ed3a4b375a9777"),
]
DELTAS = {
    "158f22298": ["MarlbackCindercaller", "MarlbackSoursprayer"],
    "7f6fcfa04": ["CurationHalfSet"],
    "5988676bd": ["MarlbackPatchbearer"],
    "c7e154dbc": ["MarlbackStormbinder"],
    "9fff61389": ["PaleMatriarch"],
}


def need(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def csv_bytes(records):
    stream = io.StringIO(newline="")
    csv.writer(stream, lineterminator="\n").writerows(records)
    return stream.getvalue().encode()


def blueprints(raw):
    rows = json.loads(raw)["Objects"]
    by_name = {item["Name"]: item for item in rows}
    need(len(rows) == len(by_name), "Duplicate blueprint name")

    @functools.lru_cache(None)
    def weapon(name):
        # BlueprintLoader stores the last local property, then fills from the parent.
        item = by_name[name]
        props = {entry["Key"]: entry.get("Value") for entry in item.get("Props") or []}
        if "NaturalWeapon" in props:
            return props["NaturalWeapon"], (name,)
        parent = item.get("Inherits")
        if parent in by_name:
            value, chain = weapon(parent)
            return value, (name,) + chain
        return None, ()

    resolved = {n: weapon(n) for n in by_name if weapon(n)[0]}
    need("ReedbackGrazer" not in resolved and "Furrowstalker" not in resolved,
         "Unexpected wildlife hand property")
    corpse, = [item for item in by_name["ReedbackGrazer"]["Parts"] if item["Name"] == "Corpse"]
    params = {p["Key"]: p["Value"] for p in corpse["Params"]}
    need(params.get("CorpseChance") == "70" and params.get("CorpseBlueprint") == "ReedbackGrazerCorpse"
         and not params.get("HarvestBlueprint"), "Grazer corpse data changed")
    return len(rows), resolved


def test_record(revision, raw):
    node, = [n for n in ET.fromstring(raw).iter("test-case") if n.get("fullname") == CASE]
    outcome, message = node.get("result"), " ".join(node.findtext("failure/message", "").split())
    if revision == FIRST:
        need((outcome, message) == ("Passed", ""), "Historical test")
    else:
        need(revision in (BASE, AR3) and outcome == "Failed" and message == "Expected: 48 But was: 54",
             "Expected baseline or AR3 observation")
    return revision, sha(raw), outcome, message


def derive(repo):
    def git(*args):
        return subprocess.check_output(["git", "-C", str(repo), *args],
                                      env=dict(os.environ, GIT_NO_LAZY_FETCH="1", GIT_OPTIONAL_LOCKS="0"))

    def read(rev, path):
        return git("cat-file", "blob", rev + ":" + path)

    edits = git("rev-list", "--first-parent", "--reverse", FIRST + ".." + BASE, "--",
                BLUEPRINTS).decode().splitlines()
    need(len(edits) == 156, "Need the recorded first-parent history")
    ledger = [["revision", "jsonSha256", "objects", "direct", "inherited", "resolved", "added"]]
    previous, first_seen, deltas = {}, {}, {}
    for rev in [FIRST] + edits:
        raw = read(rev, BLUEPRINTS)
        total, resolved = blueprints(raw)
        direct = sum(len(path) == 1 for value, path in resolved.values())
        need(previous.items() <= resolved.items(), "Assignment changed at " + rev)
        added = sorted(resolved.keys() - previous.keys())
        if previous and added:
            deltas[rev[:9]] = added
        for name in added:
            first_seen[name] = rev
        ledger.append([rev, sha(raw), total, direct, len(resolved) - direct, len(resolved),
                       " ".join(added) if previous else "initial set"])
        previous = resolved
    need(deltas == DELTAS and len(previous) == 54, "Unexpected change to the roster")
    roster = [["name", "recipe", "chain", "firstSeenInStudy"]]
    for name, (recipe, chain) in sorted(previous.items()):
        roster.append([name, recipe, " > ".join(chain), first_seen[name]])
    identity = [["stage", "revision", "objects", "recipes", *FILES]]
    for stage, rev in REVISIONS:
        data = {f: read(rev, f) for f in FILES}
        total, now = blueprints(data[BLUEPRINTS])
        need(now == {n: val for n, val in previous.items() if rev != FIRST or first_seen[n] == FIRST},
             "Recipe drift in " + stage)
        need(b'Assert.AreEqual(48,factory.Blueprints.Values.Count' in data[TEST], "Fixture changed")
        identity.append([stage, rev, total, len(now), *(sha(data[path]) for path in FILES)])
    need(all(row[4:] == identity[2][4:] for row in identity[3:]), "Pilot source drift")
    need(all(identity[1][k] == identity[2][k] for k in (5, -1)), "Loader or test changed")
    need(not git("rev-list", BASE + ".." + REVISIONS[-1][1], "--", *FILES),
         "Intermediate source edit during pilot")
    return {"History.csv": csv_bytes(ledger), "Population.csv": csv_bytes(roster),
            "Sources.csv": csv_bytes(identity)}, test_record(FIRST, read(FIRST, HISTORICAL_XML))


def check(repo=None, xml=None, control=None):
    for line in (HERE / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ", 1)
        need(Path(name).name == name and sha((HERE / name).read_bytes()) == digest, "Receipt mismatch " + name)

    def rows(name):
        with (HERE / name).open(encoding="utf-8", newline="") as f:
            return list(csv.reader(f))[1:]

    history = rows("History.csv")
    roster = rows("Population.csv")
    identity = rows("Sources.csv")
    historical, original, recorded = rows("Unity.csv")
    need(len(history) == 157 and len(roster) == 54 and len({r[0] for r in roster}) == 54, "Row counts")
    need([(row[0], row[1]) for row in identity] == REVISIONS, "Snapshot identities")
    need(all(row[4:] == identity[1][4:] for row in identity[2:]), "Pilot source hashes")
    need(historical[0] == FIRST and historical[2:] == ["Passed", ""], "Historical row")
    need(recorded[0] == AR3 and recorded[2:] == ["Failed", "Expected: 48 But was: 54"], "AR3 row")
    need(original[0] == BASE and original[2:] == recorded[2:], "Original baseline row")
    seen = set()
    for rev, _, _, direct, inherited, count, additions in history:
        new = sorted(name for name, _, _, entered in roster if entered == rev)
        if rev == FIRST:
            need(len(new) == 48 and additions == "initial set", "Initial set")
        else:
            need(new == DELTAS.get(rev[:9], []) and new == additions.split(), "Delta " + rev)
        seen.update(new)
        declared = sum(" > " not in chain for name, _, chain, _ in roster if name in seen)
        need((int(direct), int(inherited), int(count)) == (declared, len(seen)-declared, len(seen)), "Subtotal")
    need(len(seen) == 54 and declared == 44, "Final set")
    print("Receipts agree. The original 48 are present, with 6 later names and 54 total.")
    if repo:
        derived, old_test = derive(repo)
        for name, expected in derived.items():
            need(expected == (HERE / name).read_bytes(), "Local history mismatch " + name)
        need(list(old_test) == historical, "Historical Unity source mismatch")
        print("Git verified 157 blueprint snapshots, six source comparisons and the historical test record.")
    if control:
        need(list(test_record(BASE, control.read_bytes())) == original, "Baseline XML mismatch")
        print("The supplied baseline XML matches the recorded failure.")
    if xml:
        need(list(test_record(AR3, xml.read_bytes())) == recorded, "AR3 XML mismatch")
        print("The supplied AR3 XML matches the recorded failure.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, help="Checkout with full history. Reads committed files only.")
    parser.add_argument("--ar3-xml", type=Path, help="Optional original AR3-all.xml")
    parser.add_argument("--control-xml", type=Path, help="Optional original A-factory-control.xml")
    args = parser.parse_args()
    check(args.repo, args.ar3_xml, args.control_xml)
