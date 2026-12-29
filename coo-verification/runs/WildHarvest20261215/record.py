from note import *
from hashlib import sha256
red=records('red')
assert len(red)==42 and list(red.values()).count('Failed')==20
assert len(records('green'))==245 and set(records('green').values())=={'Passed'}
proof=records('proof')
assert len(proof)>=245 and set(proof.values())=={'Passed'}
assert set(records('green'))<=set(proof)
n=len(proof)
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
log=(p/'final-wild.log').read_text()
for term in ('field-berries-cancel (4310','field-berries-taken (4320','field-comb-cancel (4290','field-comb-taken (4300','berries-eat-used (4330','comb-coat-used (4310','comb-eat-used (4310'):
 assert term in log,term
assert 'Traceback' not in log
assert "field-berries-taken (4320, (11, 10), [], [('2738', 2, True)])" in log
assert 'You heal 2 HP.' in log and 'You heal 3 HP.' in log
assert 'covered in honey-covered' in (p/'comb-coat'/'state.txt').read_text()
assert 'LiquidCoveredEffect' in (p/'comb-coat'/'state.txt').read_text()

for kind,amount in [('field-berries','1–3'),('field-comb','1–2')]:
 for reader in ('initial','field-notes','examined'):
  assert '×'+amount in (p/kind/(reader+'.labels.txt')).read_text()
for path,cap in json.loads((p/'gallery-photos.json').read_text()):assert (p/path).is_file()
record(['berry-bush','field-notes','wild-hive','honeycomb'],f'''# Before taking the whole bush or hive

## What exactly will Harvest take?

The bush said the fruit could be gathered. The hive mentioned wax and honey. Both disappeared after a single action. A visitor deciding whether to leave a patch for later had to spend it to discover that consequence. At the same locations in the earlier player, one trial gave three berries and another gave one honeycomb. The next rolls can differ. Naming a guaranteed quantity would be misleading.

Show the possible quantity and what disappears when Harvest is highlighted. F1 repeats it. Examine also explains where overflow goes. Keep the current single action and the world’s actual harvest rule. No confirmation, new growth cycle or extra roll. Giving the warning after taking the patch would be too late. If it got in the way of choosing the action, shorten the warning rather than add another screen.

## Player comparison

An earlier controlled Workshop checkpoint supplied the character and equipment, including high HP. From (15,15) at 4260 the private GameBootstrap player walked to the sources on separate branches. Before any change these steps reached (11,10) at 4310 beside bush 2116 and (15,18) at 4290 beside hive 2117. Both had only the plain Harvest label and flavor in Examine and F1. Separate attempts from the LooseFood checkpoint ended in death before reaching the sources. No results are attributed to those attempts.

The first revision got the C hint and structured Examine right but F1 still lacked the cost because that reader had no viewer. The final player used the same older saves. Cancel, reading details and saving all kept the original source, time and location.

- The bush northwest offered one to three wild berries. At 4320 the bush was gone and the traveler held two berries. Continue kept the fruit and bare ground. Eating one left one berry and restored two HP in this trial.
- The hive southeast offered one or two honeycombs. At 4300 the hive was gone and the pack held a single comb. Separate fresh Continues from that pickup let the traveler eat it for three HP in this trial or use it as a sticky coating. Both actions spent the same single comb and a turn. The coating action revealed a separate wording problem. The log said “You are covered in honey-covered” and then described the player as “the creature.” That reader remains open.

The previous comparisons are in ~/coo-verification/runs/DewRinse20261215/forage-path.log and forage-reader.log. The first revision and final play are in ~/coo-verification/runs/WildHarvest20261215/baseline.log and final-wild.log. The live comparison is about visible ranges and source consumption, not equal random yields on replay.

## Shared rule and limits

The VisibleForage tag on a source blueprint opts a public harvest into the existing preview. Reading the definition also covers objects already saved before that tag existed. Require the original product and a disclosed, current ground object. Read the amount and chance from the live part. Never create a product to make the forecast.

Berry bush, beehive, mushroom ring, mendleaf, saltbriar, grove-red growth, stoneburr, frost lichen and the Cinderhold fire-moss patch opt in. Hidden caches, loose bones, mineral seams, timber, cultivated crops, fixed work sites and seasonal replacements have different or undisclosed terms. Existing guidance about remains, claims, load and cutting still applies where relevant.

The old behavior failed 20 of 42 focused cases. The first revision passed 245 checks. After the F1 correction, all {n} focused cases passed. All nine variants used the live action in native tests with normal capacity and zero capacity, checking source removal, no second yield and the landing cell of excess items. Other checks include hidden sources, a substituted product, absent viewer, bad range, altered odds and containers. Only berry and honey had new private gameplay checks. Overflow was checked in native tests.

Separate existing traveler-copy Continue and resave matched tick 24337, HP 11/43, location, drams, inventory IDs and stored effects. The four production hashes still matched. No save migration. Independent design, source and gameplay review. Unity 6000.3.4f1 on Apple M5, private player only. The last build reported four warnings and no errors. No full regression, public package, Intel or frame-time claim. The practical lesson is to check the quick details screen separately from full Examine.''',
f'''## December 15 · What a wild harvest takes

C, F1 and Examine show possible yield and source removal for nine visible forage sources. Walked to a berry bush and hive from an older controlled Workshop save, harvested, continued and spent the food. All {n} focused cases passed. Separate traveler copy and four original hashes checked. No public rebuild.''',
'''## December 15 · Public forage

The visible source tells a traveler what gathering consumes and the possible output. Nine ordinary sources opt in. The saved range controls the preview. Unrevealed contents, specialized sites and actual random rolls remain separate. No machine status change.''',
'''## December 15 · Take it or leave it

A traveler sees what a patch will yield before it disappears. A harvested comb can become food or a sticky coating. Existing public, finite harvests only.''',
'''Start with the confirmed honey message in ~/coo-verification/runs/WildHarvest20261215/comb-coat/state.txt. Use field-comb-taken to compare coating yourself against eating the same comb. Separate the liquid name from the adjective shown on a coated object. Then in the Beating, check a natural wall shelter or shade cistern during the Height. Compare the resting spot, the explicitly sheltered tile and open ground with the same head cover. Look for a visible way to tell where relief starts. Do not assume the wall itself blocks glare or repeat the earlier installed awning checks.''',
'''Know what happens when you harvest wild food''',
f'''In the Spread, taking fruit removed the bush and gathering honey removed the hive. Nine public sources now show the range and the removal in C, F1 and Examine. The same harvest offers food or another use after Continue. All {n} focused checks passed.''')
