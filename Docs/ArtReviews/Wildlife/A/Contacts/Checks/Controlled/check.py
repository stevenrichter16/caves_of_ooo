"""Recheck the exported A contact evidence with Python 3.10+. Optional --repo also reads Git and PNGs."""
import argparse
import csv
import hashlib
import io
import json
import math
import os
import re
import subprocess
import zipfile
from collections import Counter
from pathlib import Path

BASE = "e9de244d329cc30ac84887c0611308f791fe66c8"
CONTROL = "5e65468bc0ad99cc5ef0005b50eac7cc8d319a80"
ROUTES_SHA = "70f4cdbbdf2d6340c7f6a021c08c20eb8f31d297e7c24b19c964c4ee04cab420"
ART_SHA = "337fb4b602b2074db47d03e712c6029884ff91555c964d7586bdc67d4803e7fe"
GLYPHS = {"01cE", "01cW", "01cNW", "01cSE"}
CUTS = (.060, .106, .160, .222, .300)
GRAZER, STALKER, GIN, WARDEN, GECKO = ("ReedbackGrazer", "Furrowstalker", "GinFrog",
                                     "Riverwarden", "PrickleBrowGecko")
ROWS = [GRAZER, GRAZER+"-Field", GRAZER+"-Field-Night", STALKER, GIN,
        GIN+"-Marsh", GIN+"-Marsh-Night", WARDEN, GECKO]
ROOT = "Assets/Resources/Sprites/Live16x24/"
FOLLOW = ROOT+"WildlifeProfiles/wildlife_followthrough.png"
BODIES = {0: ROOT+"reedback-grazer.png"}
BODIES.update({i:ROOT+"Wildlife/Bodies/"+k+".png" for i,k in (
    (3,"wild_furrowstalker"),(4,"wild_gin_frog"),(7,"wild_riverwarden"),(8,"wild_pricklebrow_gecko"))})
FRAME_FIELDS = "sample frame seconds tick hp facing visible owner defender travelerVisible state tile".split()


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def encode(obj):
    return json.dumps(obj, sort_keys=True, separators=(",", ":"), allow_nan=False).encode()


def table(rows, fields=None):
    buf = io.StringIO()
    w = csv.DictWriter(buf, fieldnames=fields or list(rows[0]), lineterminator="\n")
    w.writeheader()
    w.writerows(rows)
    return buf.getvalue().encode()


def inventory():
    art = list(BODIES.values())+[ROOT+"Wildlife/"+name+".png" for name in ROWS]
    art += [ROOT+"Wildlife/Context/"+name+".png" for name in ["CloseQuarters"]+[k+"-Herd" for k in ROWS[:3]]]
    return sorted(art + [p+".meta" for p in art] + ["Tools/Live16x24/Wildlife/behaviors.json"] +
                  ["Assets/Scripts/Presentation/Rendering/PeatWorksPalette."+k+".cs" for k in ("Field","Copse")])


def registration(m):
    """Return the expected named row and native source, independently of the recorded attack tile."""
    animal, area, tick, step = m["id"], m["map"], m["tick"], m["light"]
    require({3610: 0, 5890: 9, 6000: 10, 6110: 11, 9010: 20}[tick] == step, "light step")
    mixed = 0 < step < 20
    if animal == GRAZER and area == "Overworld.16.13.0":
        return -1, "Live16x24 World Glyph Fallback", 112, 144, 24
    if animal == GRAZER and area == "Overworld.11.3.0":
        return 24+int(step == 20), "Peat Works relief", 96, 7584 if step == 20 else 2496, 24
    if animal == GIN and area == "Overworld.16.8.0":
        return 28+int(step == 20), "Peat Works relief", 480, 6744 if step == 20 else 1656, 24
    require(not mixed, "unexpected twilight owner")
    row, texture = {GRAZER: (23, "reedback-grazer"), STALKER: (26, "wild_furrowstalker"),
                    GIN: (27, "wild_gin_frog"), WARDEN: (30, "wild_riverwarden"),
                    GECKO: (31, "wild_pricklebrow_gecko")}[animal]
    return row, texture, 0, 0, 24 if row == 23 else 16


def pose(row, outcome, dx, dy, phase, open_corners=False):
    """Expected cel, X sign and whole-pixel translation. Screen north is positive Y in the tile matrix."""
    frog = 27 <= row <= 29
    facing = -1 if dx > 0 and not (frog and phase == 4) else 1
    flat = (facing, 0, 0)
    if phase == 4:
        pivot = not frog and ((facing < 0) != (row in (24, 25, 26, 31)))
        return (12 if pivot else 4, *flat)
    if phase == 3:
        return (3, *flat)
    if outcome == "miss":
        return (13 if phase == 2 else {-1:14, 0:5, 1:16}[dy]+phase, *flat)
    if outcome == "stop" and phase == 1:
        phase = 2
    if not dy:
        return (phase, *flat)
    if phase == 2:
        cel = (25 if dx == 0 else 27) + int(dy > 0)
        return (cel, *flat)
    if row <= 25:
        x, y = (4*dx, -4*dy) if dx else (0, 7 if dy < 0 else -3)
    elif row in (26, 31):
        x, y = 2*dx, -dy*(5 if dx else 3)
    else:
        x, y = 0, -4*dy
    pair = {(-1,False): (7,9), (1,False): (8,18), (-1,True): (10,20), (1,True): (11,19)}
    if open_corners and outcome == "hit" and dx:
        pair[-1, True] = (21,23)
        pair[1, True] = (22,24)
    return pair[dy, bool(dx)][phase], facing, x, y


def decision(action):
    """Match hands by strike cause, never by the nearest damage or UI message."""
    m, r, rec, events = (action[k] for k in ("meta", "result", "records", "events"))
    require((m["width"],m["height"],m["scale"],m["count"],m["trigger"],m["worldSeed"]) ==
            (1280,800,1,92,18,"65"), "unexpected camera, seed or timing")
    require((m["tx"]-m["ax"], m["ty"]-m["ay"]) == (m["dx"],m["dy"]) and
            max(abs(m["dx"]),abs(m["dy"])) == 1, "not adjacent")
    require((m["targetX"]-m["sx"], m["targetY"]-m["sy"]) == (16*m["dx"],24*m["dy"]), "cell scale")
    require(r["attempted"] and r["attacks"] == 1 and r["sameRoot"] and r["defenses"] == 0, "action")
    require(r["startEnergy"] == r["endEnergy"] == 1000 and m["tick"] == r["endTick"], "energy or tick")
    require(r["startHP"] == m["startHP"] and r["endHP"] > 0, "health")
    require(all(e["sample"] == 18 and e["tick"] == m["tick"] for e in events), "event clock")
    require([e["kind"] for e in events].count("attack") == 1 and events[0]["kind"] == "begin" and
            events[-1]["kind"] == "resolved", "attack callbacks")
    hands, actions, traces = {}, set(), set()
    for e in rec:
        kind, cause, p = e["Kind"], e["CauseTraceId"], e["payload"]
        require(e["TargetId"] == "target" and e["ActorId"] == (None if kind == "Dismemberment" else "actor")
                and e["Turn"] == m["tick"], "wrong participant or turn")
        require(e["TraceId"] and e["TraceId"] not in traces, "duplicate trace")
        traces.add(e["TraceId"])
        if kind == "StrikeStarted":
            require(cause == p["StrikeId"] == p["RootStrikeId"] and cause not in hands and
                    p["ParentStrikeId"] is None and p["origin"] == "Ordinary", "strike ancestry")
            hands[cause] = {}
            actions.add(p["ActionId"])
        require(cause in hands and kind not in hands[cause], "orphan or repeated record")
        hands[cause][kind] = p
    require(len(actions) == 1 and None not in actions and len(hands) in (1,2), "hand grouping")
    landed = damage = 0
    rolls = []
    for h in hands.values():
        hit = h["HitRoll"]["landed"]
        require(hit == ("Penetration" in h), "hit roll")
        penetrated = hit and h["Penetration"]["penetrations"] > 0
        require(penetrated == ("DamageRoll" in h) == ("DamageDealt" in h), "armor result")
        damage += h.get("DamageDealt", {}).get("ActualDamage", 0)
        landed += int(hit)
        rolls.append("hit" if penetrated else "stop" if hit else "miss")
    receipts = [e for e in events if e["kind"] == "receipt"]
    require(sum(e["detail"] == "SwingNatural" for e in receipts) == len(hands), "swing count")
    require(damage == r["damage"] == r["hpLoss"] == r["impacts"] == r["startHP"]-r["endHP"] ==
            sum(e["amount"] for e in events if e["kind"] == "damage") ==
            sum(e["amount"] for e in receipts if e["detail"] == "HitNatural"), "damage or impact")
    return ("hit" if damage else "stop" if landed else "miss"), " ".join(rolls)


def inspect(label, take, data, result, samples, open_corners):
    a = data["action"]
    m, r, tiles = a["meta"], a["result"], data["tiles"]
    row, texture, left, top, height = registration(m)
    dx, dy = m["dx"], m["dy"]
    facing = ("East" if dx > 0 else "West") if dx else ("South" if dy > 0 else "North")
    frames = [dict(zip(FRAME_FIELDS, x, strict=True)) for x in data["frames"]]
    require(len(frames) == 92 and frames[18]["seconds"] == 0 and frames[-1]["seconds"] >= .300, "length")
    require(all(b["seconds"] > x["seconds"] for x,b in zip(frames,frames[1:])), "nonmonotone clock")
    require(re.fullmatch("[0-9a-f]{64}", data["rgbSha256"]), "missing RGB archive digest")
    flank_log = data.get("flanks")
    diagonal = bool(dx and dy)
    if flank_log is not None:
        require(len(flank_log) == len(frames), "incomplete flank log")
        for pair in flank_log:
            require(len(pair) == 2 and (all(type(v) is bool for v in pair) if diagonal else pair == [None,None]),
                    "incorrect diagonal flags or unexpected cardinal observation")
    require(not (take and open_corners and diagonal) or flank_log is not None, "missing diagonal occupancy")
    home = tiles[frames[17]["tile"]]
    require(home["name"] and not home["name"].startswith("Wild strike"), "unknown rest tile")
    seen = Counter()
    release = None
    for i,f in enumerate(frames):
        time = f["seconds"]
        note = f"{label} take {take} sample {i}"
        require(i == f["sample"] == f["frame"] and math.isfinite(time), note+" continuity")
        require(f["visible"] and f["owner"] and f["defender"] and f["travelerVisible"], note+" owner")
        require(f["tick"] == m["tick"] and f["hp"] == r["startHP" if i < 18 else "endHP"] and
                f["facing"] == (m["facing"] if i < 18 else facing), note+" gameplay state")
        require(f["state"] in ("Idle", "Hurt"), note+" traveler")
        if i < 18 or i == 91 or result != "hit" or i == 18:
            require(f["state"] == ("Hurt" if i == 18 and result == "hit" else "Idle"), note+" response")
        t = tiles[f["tile"]]
        b = t["body"]
        source = (b["texture"], b["x"], b["y"], b["w"], b["h"])
        transform = (t["m00"], t["m03"]*16, t["m13"]*16)
        require((t["m10"],t["m01"],t["m11"]) == (0,0,1), note+" skew or vertical flip")
        clear_v, clear_h = flank_log[i] if flank_log is not None else (None,None)
        active = take and row != -1 and 0 <= time < .300
        cel = ""
        phase = "glyph" if row == -1 else "rest"
        if active:
            phase = sum(time >= cut for cut in CUTS)
            seen[phase] += 1
            cel, sign, x, y = pose(row, result, dx, dy, phase, open_corners)
            if open_corners and diagonal and result == "hit" and phase < 2:
                require(clear_v and clear_h, note+f" blocked corner at reach or press, clearV={clear_v}, clearH={clear_h}")
            mix = 0 < m["light"] < 20
            sheet = "Wildlife in half-light" if mix else "wildlife_followthrough"
            require(t["name"] == b["sprite"] == f"Wild strike {row} {cel}",
                    note+f" expected row {row} cel {cel}, saw {t['name']}")
            require(source == (sheet, 32*cel, 0 if mix else 32*(31-row), 32, 32), note+" wrong source")
            require(transform == (sign,x,y), note+" wrong offset or facing")
        else:
            require(t["key"] == home["key"] and t["name"] == home["name"] and transform == (1,0,0),
                    note+" original owner tile did not hold or return")
            if row in (24,25):
                require(b["x"] in (96,160,224) and b["sprite"] == "Peat Works "+str(
                    int(t["name"].split()[-1]) + (int(b["x"])-96)//16), note+" grazer sway")
                left = b["x"]
            else:
                require(b == home["body"], note+" changed native source")
            require(source == (texture,left,top,16,height), note+" original crop")
        if take and i >= 18 and release is None:
            if time >= .300:
                release = round(time*1000,6)
            samples.append(dict(case=label,take=take,sample=i,ageMs=round(time*1000,6),
                                clearV=clear_v,clearH=clear_h,
                                phase=phase,row=row,cel=cel,mirror=int(transform[0]<0),
                                xPx=int(transform[1]),yPx=int(transform[2]),texture=source[0],
                                sourceX=int(source[1]),sourceY=int(source[2]),w=int(source[3]),h=int(source[4])))
    require({f["tile"] for f in frames} == set(range(len(tiles))), "unused tile")
    if not take:
        return
    missing = sorted(set(range(5))-seen.keys()) if row != -1 else []
    missing_cels = sorted({pose(row,result,dx,dy,p,open_corners)[0] for p in missing} -
                          {pose(row,result,dx,dy,p,open_corners)[0] for p in seen})
    return dict(case=label,take=take,frames=len(frames),active=sum(seen.values()),
                phaseSamples=" ".join(str(seen[p]) for p in range(5)) if row != -1 else "",
                skipped=" ".join(map(str,missing)),missingCels=" ".join(map(str,missing_cels)),
                firstRestMs=release if row != -1 else "",
                coverage="glyph" if row == -1 else "skipped" if missing else "complete",
                bothClearFrames=sum(v and h for v,h in flank_log) if diagonal and flank_log else "",
                rgbSHA256=data["rgbSha256"])


def evaluate(cases, open_corners):
    """Reconstruct every public CSV from exported observations, without using CSV verdicts as evidence."""
    require(type(open_corners) is bool, "corner expectation must be explicit")
    actions, takes, samples, glyphs = [], [], [], set()
    signatures, failures = {}, []
    for label,case in sorted(cases.items()):
        control = case["control"]
        a = control["action"]
        m, r = a["meta"], a["result"]
        require(m["label"] == label, "control label")
        signatures[label] = [case["scene"], a]
        row = registration(m)[0]
        if row == -1:
            glyphs.add(label)
        try:
            result, hands = decision(a)
            inspect(label, 0, control, result, samples, open_corners)
            def home_name(shot):
                return shot["tiles"][shot["frames"][17][-1]]["name"]
            group = []
            for n, data in sorted(case["takes"].items(), key=lambda p:int(p[0])):
                require(n == str(int(n)) and int(n)>0, "take index")
                for key in ("meta", "result", "events", "records"):
                    require(encode(data["action"][key]) == encode(a[key]), f"take {n} differs in {key}")
                require(home_name(control) == home_name(data), "wrong initial tile")
                group.append(inspect(label, int(n), data, result, samples, open_corners))
            require(not group or group[0]["take"] == 1, "retake without primary capture")
            takes.extend(group)
        except (ValueError, KeyError, IndexError) as exc:
            failures.append(str(exc) if str(exc).startswith(label+" ") else f"{label} {exc}")
            continue
        first = group[0] if group else {}
        complete = next((g["take"] for g in group if g["coverage"] == "complete"), "")
        drawn = next((g["take"] for g in group if row != -1 and not g["missingCels"]), "")
        corner = ""
        if row >= 0 and result == "hit" and m["dx"] and m["dy"]:
            corner = "open" if open_corners else "compact"
        actions.append(dict(case=label,scene=case["scene"],animal=m["id"],map=m["map"],
                            ax=m["ax"],ay=m["ay"],dx=m["dx"],dy=m["dy"],seed=m["seed"],
                            tick=m["tick"],light=m["light"],row=row,expectedCorner=corner,outcome=result,hands=hands,
                            hpStart=r["startHP"],damage=r["damage"],hpEnd=r["endHP"],
                            energyStart=r["startEnergy"],energyEnd=r["endEnergy"],tickEnd=r["endTick"],
                            records=len(a["records"]),events=len(a["events"]),
                            primary=first.get("coverage","pending"),skipped=first.get("skipped",""),
                            retakes=max(0,len(group)-1),firstComplete=complete,firstAllCels=drawn,
                            actionSHA256=sha(encode(a))))
    require(not failures, "\n".join(failures))
    require(glyphs == GLYPHS and len(cases) == 126, "glyph controls or case count")
    require(sum(bool(a["expectedCorner"]) for a in actions) == 30, "diagonal hit count")
    require(Counter(a["outcome"] for a in actions) == {"hit":76,"miss":40,"stop":10}, "outcomes")
    require(sha(encode(signatures)) == ROUTES_SHA, "AR0 actions or scene assignments changed")
    require(takes and samples, "no candidate captures")
    return actions, takes, samples


def git_art(repo, paths, revs):
    """Read committed bytes only. Resolve all blobs in each snapshot in one read-only Git invocation."""
    def read(rev, names):
        require(re.fullmatch("[a-f0-9]{40}",rev), "revision")
        want = "".join(f"{rev}:{p}\n" for p in names).encode()
        raw = subprocess.check_output(["git","-C",str(repo),"cat-file","--batch"], input=want,
                                      env=dict(os.environ,GIT_OPTIONAL_LOCKS="0",GIT_NO_LAZY_FETCH="1"))
        stream, contents = io.BytesIO(raw), {}
        for p in names:
            head = stream.readline().split()
            require(len(head) == 3 and head[1] == b"blob", f"missing {p} at {rev[:9]}")
            contents[p] = stream.read(int(head[2]))
            require(stream.read(1) == b"\n", "Git batch framing")
        return contents
    old = read(BASE,paths)
    control = read(CONTROL,paths)
    candidate = read(revs["candidate"],paths+[FOLLOW,FOLLOW+".meta"])
    rows = []
    for p in paths:
        require(old[p] == control[p] == candidate[p], "changed A14 source "+p)
        rows.append(dict(asset=p,a14=sha(old[p]),control=sha(control[p]),candidate=sha(candidate[p])))
    return rows, candidate


def verify_art(rows, info, repo=None):
    manifest = {r["asset"]:r["a14"] for r in rows}
    require(len(rows) == len(manifest) == 39 and sha(encode(manifest)) == ART_SHA, "A14 manifest")
    require(all(r["a14"] == r["control"] == r["candidate"] for r in rows), "A14 digest mismatch")
    if repo is None:
        return
    actual, files = git_art(repo, list(manifest), info)
    require(actual == rows and sha(files[FOLLOW]) == info["atlasSHA256"], "Git digest mismatch")
    importer = files[FOLLOW+".meta"]
    require(sha(importer) == info["atlasImporterSHA256"], "importer digest")
    lines = {line.strip() for line in importer.decode().splitlines()}
    require({"isReadable: 1", "filterMode: 0", "enableMipMap: 0", "spritePixelsToUnits: 16",
             "nPOTScale: 0", "textureCompression: 0"}.issubset(lines), "unexpected importer")
    from PIL import Image
    def img(name):
        return Image.open(io.BytesIO(files[name])).convert("RGBA")
    def cell(im,x,y):
        return im.crop((32*x,32*y,32*x+32,32*y+32))
    def opaque(im):
        return {(x,y):im.getpixel((x,y)) for x in range(32) for y in range(32) if im.getpixel((x,y))[3] == 255}
    atlas = img(FOLLOW)
    width = 29 if info["openCorners"] else 21
    require(atlas.size == (32*width,288) and list(atlas.size) == info["atlasPixels"],
            f"expected a {32*width} by 288 attack atlas, saw {atlas.size}")
    for row, name in enumerate(ROWS):
        idle = img(ROOT+"Wildlife/"+name+".png")
        require(idle.size == (576,640), name+" idle pitch")
        if row in BODIES:
            source = img(BODIES[row])
            require(source.size == (16,24 if row == 0 else 16), name+" standing size")
            padded = Image.new("RGBA",(32,32))
            padded.paste(source,(8,(32-source.height)//2))
            require(opaque(padded) == opaque(cell(idle,0,0)), name+" standing pixels")
        for j in range(10):
            require(cell(idle,0,j*2).tobytes() == cell(idle,17,j*2+1).tobytes(), name+" idle bookends")
        cels = [cell(atlas,c,row) for c in range(width)]
        rest = cels[4]
        if row in (1,2,3,8):
            rest = rest.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        require(opaque(rest) == opaque(cell(idle,0,0)), name+" changed opaque stance")
        for c,t in enumerate(cels):
            x,y,r,b = t.getbbox()
            require(min(x,y,32-r,32-b) >= 1 and set(t.getchannel("A").tobytes()) == {0,255}, name+" coverage")
            if row in (1,5):
                require(t.getchannel("A").tobytes() == cell(atlas,c,row+1).getchannel("A").tobytes(),
                        name+" dusk contour")
        require(len(set(t.tobytes() for t in cels)) == width, name+" duplicate attack cel")


def summary(actions,takes,samples):
    captured = [a for a in actions if a["primary"] != "pending"]
    return dict(controls=len(actions),pairs=len(captured),retakes=len(takes)-len(captured),
                primaryOutcomes=dict(Counter(a["outcome"] for a in captured)),
                diagonalHits=sum(bool(a["expectedCorner"]) for a in captured),
                diagonalTakesWithFlanks=sum(t["bothClearFrames"] != "" for t in takes),
                primaryCoverage=dict(Counter(a["primary"] for a in captured)),
                completeAfterRetakes=sum(bool(a["firstComplete"]) for a in captured),
                unsampledAfterRetakes=[a["case"] for a in captured if a["row"] != -1 and not a["firstComplete"]],
                missingDrawingsAfterRetakes=[a["case"] for a in captured if a["row"] != -1 and not a["firstAllCels"]],
                events=sum(a["events"] for a in captured),records=sum(a["records"] for a in captured),
                controlSamples=len(actions)*92,candidateSamples=len(takes)*92,
                activeSamples=sum(t["active"] for t in takes),submittedRows=len(samples))


def check(folder, repo=None, partial=False, require_open=False):
    meta = json.loads((folder/"Index.json").read_bytes())
    require(meta["a14"] == BASE and meta["control"] == CONTROL and meta["frameFields"] == FRAME_FIELDS,
            "unexpected evidence format")
    require(not require_open or meta["openCorners"], "expected open-corner contacts")
    require(meta["atlasPixels"] == ([928,288] if meta["openCorners"] else [672,288]), "atlas mode")
    for name in ("Actions.csv","Takes.csv","Submitted.csv","Art.csv","Receipts.zip"):
        require(sha((folder/name).read_bytes()) == meta["sha256"][name], name+" changed")
    with (folder/"Art.csv").open(newline="") as f:
        verify_art(list(csv.DictReader(f)), meta, repo)
    with zipfile.ZipFile(folder/"Receipts.zip") as z:
        require(len(z.namelist()) == len(set(z.namelist())) == 126 and
                all(re.fullmatch("[0-9A-Za-z]+[.]json", n) for n in z.namelist()), "case archive")
        cases = {n[:-5]:json.loads(z.read(n)) for n in z.namelist()}
    data = evaluate(cases, meta["openCorners"])
    for name, entries in zip(("Actions.csv","Takes.csv","Submitted.csv"), data):
        require(table(entries) == (folder/name).read_bytes(), name+" disagrees with recorded observations")
    totals = summary(*data)
    require(meta["counts"] == totals, "counts disagree")
    print(json.dumps(totals, indent=2))
    require(partial or totals["pairs"] == 126, "partial set, rerun with --partial for an in-progress study")
    print("Checked captured records and submitted geometry. No game launch or movie decoding.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo",type=Path,help="Pilot Git checkout for optional byte and pixel audit. Requires Pillow.")
    parser.add_argument("--partial",action="store_true",help="Allow missing primary captures during recording.")
    parser.add_argument("--open-corners",action="store_true",help="Require the 928 px atlas and open diagonal cels.")
    args = parser.parse_args()
    try:
        check(Path(__file__).resolve().parent, args.repo, args.partial, args.open_corners)
    except (ValueError, KeyError, FileNotFoundError) as exc:
        raise SystemExit(f"Verification stopped. {exc}") from exc
