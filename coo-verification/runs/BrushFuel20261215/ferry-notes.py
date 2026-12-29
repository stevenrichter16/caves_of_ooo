from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==4
assert list(records('oil-red').values()).count('Failed')==10
assert len(records('final'))==296 and set(records('final').values())=={'Passed'}
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'OK fuel kept' in (p/'dark.log').read_text()
assert all(x in (p/'final-live.log').read_text()for x in ('OK final-walk','OK final-reeds','OK final-slick','OK press-back'))
record(['01-earlier','02-slate','03-reeds','04-strainer','05-torch'],
"""# December 15 · The ferry slate and two uses for frog oil

What should a traveler actually try after reading the post at a deserted landing? The old slate gave live directions to knock and wait, find the pale boards and treat a burn. The post has no way to call a boat, no boards crossed this pool and the oil carries no healing use. An injured or lightly equipped visitor could waste a turn looking for any of them. A second note suggested a fare. Both editions now put the crossing in the past. One warns about slick, flammable ground. The other suggests a way to use two gourds for light. Neither promises stock. Existing document identities are unchanged.

## Two separate journeys

* Sodden, Overworld.16.8.0. From the earlier bank draw at tick 3060, walk to slate 10323 at 11,14 and read it. Check post 10319 and wait once. At tick 3130 the basket at 10,14 holds two gourds. Take 10321 and leave 10322. Back keeps the held gourd and tick 3140. From there, either C east on the reeds or spreading from the pack spends the one gourd. At 3150 the reeds report seven slippery turns. A fresh Continue keeps that result, the other gourd and the revised slate. On the final player the walk, pack branch and Continue were repeated. The alternate rubbed slate, ignition and slipping were not acted out here.
* Peat Works, Overworld.17.7.0. Reuse the earlier BatchB93AD8 pre-batch checkpoint, with gourds 13869 and 13870 from a reedfrog. These are separate supplies. From 65,0 walk eight steps to 59,6 and use the strainer to the north. Before the fix the offered action failed with both inputs intact at tick 3320. Back still keeps both and the time. Confirm now consumes both in one action, leaving lamp oil 16371 at 3330, no extra product or returned residue. Continue shows zero gourds ready. Move south away from the strainer. The lit torch has no refill offer. Extinguish it, select lamp oil and refill the single packed torch from 49.7 to 50/50. The whole measure is spent for that small gain. A second Continue at 3360 keeps the fuel, the full two-torch stack and no oil.

One gourd can change footing immediately. Saving a pair is only worthwhile with a use for the product. A near-full torch illustrates the cost of wasting most of a measure. No special ferry service, recipe unlock, stock refill or credit for reading the clue.

## What broke and what was checked

The earlier batch receipt predates the added ward-oil use on lamp oil. The strainer required the old seven Parts both before creation and when settling. It refused every valid new batch. The factory and recipient now agree on the same eight exact types and the one allowed process. Replacement Part constructors, extra payloads, changed recipients and late tampering still fail closed. Existing load repair supplies the permission on older stock. Learning a recipe stays separate.

Both shipped slate variants on ground and carried failed four checks before the edit. The broader pass exposed seven strainer failures. The targeted strainer pass had 10 failures and 52 controls before the fix. The combined run exposed four test-only failures from unrelated level-up announcements. Clear the fixture queue before reading the slate. Final focused EditMode result on clone4 was 296/296, including current and older stock through serialization. Independent design, source and recorded play review. Private Mac GameBootstrap, ordinary controls on copied checkpoints, no changed inventory fixtures in these walks. The traveler copy retained tick 24337, 11/43 HP, 705 drams, 32 pack entries and the saved effects. Four original save hashes matched. Evidence in ~/coo-verification/runs/FerrySlate20261215. No public rebuild, whole-suite, hardware comparison or performance claim.

Test a clue by doing what it says. Seeing a valid menu entry had concealed a production failure.""",
"""## December 15 · The Sodden landing and Peat Works

Both slates distinguish the old ferry from present uses for frog oil. The current strainer again accepts two actual gourds and returns usable lamp oil. A prior success predated the added ward-oil use. Separate private walks verified slick reeds and a refill after Continue. Focused 296/296. Public Mac unchanged.""",
"""## December 15 · Frog oil at the landing

Raw oil changes footing directly. A pair can instead be strained for light. Validate the same authorized lamp-oil Parts and process before construction and when settling into old or new stock. This restores an existing transformation and grants no knowledge or new machine acceptance.""",
"""## December 15 · Check the destination of a clue

Two Sodden slates describe what travelers can still do. One actual gourd slicked the reeds. A separate pair from an earned harvest went through Peat Works and fueled a torch. These were separate visits, with no new carrier or ferry service.""",
"""In the caves, compare C on stairs from one step away and underfoot against the travel keys. A real walk to 40,12 at depth one found only Examine and unrelated actions. Keep route finding and the world map separate from acting on a visible stair.""",
"""December 15 · Read the landing, then try the oil""",
"""Both ferry notes now describe a deserted crossing. One gourd spread from the pack or the reeds made the ground slippery. A second trip exposed a broken strainer. Restored two gourds to one lamp oil, used it away from the bench and checked both Continues. All four ground and carried readings and the focused 296 passed.""")
