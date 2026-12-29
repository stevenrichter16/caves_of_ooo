from note import *
from hashlib import sha256
for name,count in [('green',462),('finaltimber',464)]:
 assert len(records(name))==count and set(records(name).values())=={'Passed'}
assert (p/'release-save-compatibility.json').is_file()
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
record(['log','contents','tree'],'''# Keep the hollow log or take the timber?

## The bank in Sodden

The traveler stood at (47,4) at 2140. North and south, C and Examine described reeds. The grass to the west and these jointed stems have no harvest product. Dry brush can burn and break, but yields no stock either. They and the bush are negative controls. I left the plants alone. A plain stem should not substitute for a crop with a real use and harvest season.

The tool offered to go **inside** the hollow log to the east. To cut that same log required leaving the pack, selecting the direction again and finding the action on the log. The [earlier guide](../TimberReader20261214/README.md) had made that possible to discover. Now the item offers the same wood directly. An intact log still works as a cache. Choosing a tree instead spares it. If selecting a source from the tool changed payment or quietly chose another tool, the shortcut would fail this comparison.

## The same haul from either menu

* The [earned cache](../LogCache20261215/README.md) at 2160 held a duelist's knot (10337), fire-moss (10338) and the traveler's rough field haft (7519). The tool row named the direction and yield. Highlighting warned that this destroys the container and spills its contents, without listing them. Back kept everything at 2160.
* C east and the carried tool each reached 2170 with the same timber (10345) in the pack and all three originals at (48,4). The log was gone and the carried tool (7420) remained. Both the cut and deposit rows disappeared. Fresh Continue preserved the spill. Take all at 2180 packed the moss and haft and equipped the knot. The first check assumed all three would be packed. The equip message and the original knot's equipped owner explain the difference.
* In the Grovelands at 25827 the southeast tree offered three. At 25837 the tree (82656) was gone, timber stack 60007 had gone from two to five, and tool 5013 remained packed. The traveler stepped onto the cleared square (57,18) at 25847. This branch used an older private copy of the traveler's outing. Only the log was compared both ways on this build.

## What changed and what was checked

The guide and the pack share the same visible stock. Each available choice keeps its own source, bearing, yield and exact tool. The source still handles harvesting, payment, one-time stock, overflow and container contents. C still finds an available tool. Choosing a particular tool cannot borrow a spare. No new item, save field or picker.

The tests cover all eight timber sources, including the dry branch's weather and fixed spent state, two competing sources, an equipped tool, a spare, movement, replacement, hidden cells and objects, late breakage, and the cost of losing a workshop. After a test setup compile error was corrected, 18 of 40 initial checks failed on the missing choices. The first focused pass was 462/462. The overlapping final pass was 464/464 with the individual visibility and dropped-tool checks. Independent design, source and recorded-play reviews completed. Real play used the carried tool. No live overflow, storm or dismantled workshop claim.

Private GameBootstrap player, Apple M5, Unity 6000.3.4f1. Build reported 17.2 seconds, four warnings and zero errors. Continue and resave on a separate copy retained tick 24337, location, purse, HP, 32 inventory entries and tracked equipment effects. All four original files matched. No public build, whole-suite pass or performance benchmark. Private records in ~/coo-verification/runs/SoddenReeds20261215 include stems.log, matched.log, visit.log, ids.log, grove.log, finaltimber.xml and release-save-compatibility.json.

The useful check was to compare the two intentions on the very same object. One plausible item action can hide the absence of another.
''',
'**December 15 • Cut from the tool.** The traveler could stow the tool in a hollow log but could only cut from C. Both routes now yield one timber and the same three items on the ground at 2170 through Continue. The Grovelands tree gave three and opened the way. Final 464/464 focused. Private player.',
'**December 15 • Choose the source without losing the tool choice.** Ordinary timber, storage and a workshop share the harvest transaction. The pack keeps the exact cutter and names the source, direction, quantity and irreversible cost. Ordinary reeds and brush do not grant stock.',
'**December 15 • A field cache or a clear path.** The carried tool now offers visible timber choices, including a warning before sacrificing storage. In Sodden the paid spill survived Continue. In the Grovelands the tree gave three lengths and left walkable ground.',
'The same traveler walked to (58,16) beside the greatdew. Can they see the risk before stepping on it, and if held can they tell which actions will advance the hold? Compare the path around the plant and check the wine-leaf sundew too.',
'Choose timber from the carried tool',
'A hatchet beside a hollow log could be stored in it but had no direct cutting choice. The new action keeps the exact tool, warns before spilling the contents and uses the ordinary harvest. All eight sources checked. Plain reeds remain unchanged.')
