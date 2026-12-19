#!/usr/bin/env python3
"""Check guide coverage against the game data and inspect each MP4 and looping GIF."""
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import subprocess

from PIL import Image

root = Path(__file__).resolve().parents[2]
guide = root / "Docs/Verification/WorldVisualPass/ToolFieldGuide"
content = root / "Assets/Resources/Content"

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

blueprints = {b["Name"]: b for b in read(content / "Blueprints/Objects.json")["Objects"]}
def parts(key):
    item = blueprints[key]
    base = item.get("Inherits")
    result = parts(base) if base in blueprints else {}
    for part in item.get("Parts", []):
        params = result.setdefault(part["Name"], {})
        params.update({p["Key"]: p["Value"] for p in part.get("Params", [])})
    return result

actions = set("""Scraper ScreeningTool SettlingTray CuttingTool Hoe CastNet LiquidVessel
Waterskin DirectLiquidPump TorchLight FlintStriker SpringTrapKit FishTrap SoundingRod
DirectedAir LayableDevice FieldWorkTool PackableFixture AlchemyStill Forge AnvilWork
SeedFrame SteepTrough CargoSled""".split())

def is_tool(key):
    props = parts(key)
    return props.get("Physics", {}).get("Category") == "Tools" or bool(actions & props.keys())

def check(condition, message):
    if not condition:
        raise ValueError(message)

def check_mp4(path, count):
    info = subprocess.check_output(["ffprobe", "-v", "error", "-show_streams",
                                    "-show_format", "-of", "json", str(path)])
    meta = json.loads(info)
    video, audio = meta["streams"]
    check((video["codec_name"], video["width"], video["height"], video["avg_frame_rate"],
           int(video["nb_frames"])) == ("h264", 1920, 1080, "30/1", count * 180), path)
    check((audio["codec_name"], audio["channels"], audio["sample_rate"]) == ("aac", 2, "48000"), path)
    for track in (video, audio, meta["format"]):
        check(float(track["start_time"]) == 0 and abs(float(track["duration"]) - 6 * count) < .001, path)

def check_gif(path):
    with Image.open(path) as gif:
        check(gif.n_frames == 90 and gif.info.get("loop") == 0, path)
        gif.seek(89)
        gif.load()

def check_chapter(key):
    check_mp4(guide / "Clips" / (key + ".mp4"), 1)
    check_gif(guide / "Previews" / (key + ".gif"))

volumes = {v: read(guide / (v + ".json")) for v in ("Tools", "Magic")}
ids = [r["id"] for rows in volumes.values() for r in rows]
check(len(ids) == len(set(ids)), "Duplicate file names")
tools = {x["id"] for x in volumes["Tools"]}
required = {key for key in blueprints if is_tool(key)}
check(required <= tools, sorted(required - tools))
# The public seed frame is a world station. The mallet is assembled in play.
known = blueprints.keys() | {"SeedFrame", "PeatMallet"}
check(tools <= known, sorted(tools - known))
schools = "Pyromancy Cryomancy Galvanism Corrosion Hydromancy Spellcraft Rites".split()
expected = {power["Class"] for name in schools
            for skill in read(content / "Data/Skills" / (name + ".json"))["Skills"]
            for power in skill["Powers"]}
expected.update(row["ID"] for row in read(content / "Data/SpellVisuals.json")["Definitions"])
magic = {x["id"] for x in volumes["Magic"]}
check(expected == magic, sorted(expected ^ magic))
for name, rows in volumes.items():
    check_mp4(guide / (name + ".mp4"), len(rows))
    for i in range((len(rows) + 3) // 4):
        check_gif(guide / "Sheets" / f"{name}{i + 1:02}.gif")
    print(name, len(rows), "chapters", flush=True)
with ThreadPoolExecutor(max_workers=4) as pool:
    list(pool.map(check_chapter, ids))
print("Verified", len(ids), "individual clips and previews, both reels and all grid previews")
