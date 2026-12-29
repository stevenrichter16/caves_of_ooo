from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==10
assert len(records('finished'))==394 and set(records('finished').values())=={'Passed'}
compat=json.loads((p/'card-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
for name in ('range-red','card-red'):
 assert list(records(name).values()).count('Failed')==1
log=(p/'card.log').read_text()
assert all('OK '+who in log for who in ('card-sand','card-return','card-grass'))
assert 'Traceback' not in log
assert 'You see a sand.' in (p/'before-sand/state.txt').read_text()
assert 'You see a grass.' in (p/'before-spread/log.labels.txt').read_text()
assert 'You see the grass.' in (p/'card-grass/log.labels.txt').read_text()
assert 'You see the sand.' in (p/'card-sand/recent.labels.txt').read_text()
assert 'Entry 936 of 951' in (p/'card-sand/older.labels.txt').read_text()
record(['01-tail','02-sand','03-previous','04-grass'],'''# Reading the ground in the world log · December 15

## Finding

At the Beating wall, C called the square “the sand” while Examine logged “a sand.” In the Spread the same disagreement produced “a grass.” A larger issue became visible on opening F2. With 27 wrapped rows, the player saw just the last six words of the description. Finding the shelter cue meant paging back. Both pages also claimed the same entry range.

The selected world subject now uses one sentence in C and the short world description. Terrain uses the definite article unless the name already begins with a determiner or a capital. Generic item descriptions retain their existing articles. The change leaves prose, stack counts, cooking state, hints and visibility checks in place. Earlier saved messages retain their original text.

The log opens with recent context. Within each bounded window, pages use the same boundaries in both directions. When a short first page would hold just one tick heading, its first line of text stays with it. Each page reports the raw entries it displays. A long entry can still span pages. Reducing spacing on tall pages restored the top border at the tested resolution.

## Live comparison

* From the same earlier checkpoint at (60,4), the traveler examined the northeast square without stepping into it. F2 opened with “You see the sand.”, the shade cue and the terrain description on one screen. The visible range was 937–951. Older showed the camp box entry 936. Newer and End both brought back the same page. The bedroll to the north retained “a bedroll.” Saving and continuing retained the position, 12850, 32/40 HP and two Parched stacks. Repeating the observation did not spend a turn.
* A separate earlier controlled Workshop walk in the Spread had reached (11,10). C underfoot and the new F2 entry now agreed on “the grass.” Reading left 4310 and 343/400 HP unchanged. No new travel, work or character progression is claimed for these reader checks.

## Verification

The first run had 10 expected failures and 97 passing controls. Later tests caught the unchanged range label and a card taller than the tested gameplay area. All 394 focused cases passed on the final source. Coverage included the 111 concrete terrain, wall and floor definitions, named surfaces, ordinary stacks, generic versus world campfire text, multiple history windows at five page heights, resize, appending and restoring. No change to what the game records or to the 16-entry read limit. A partial page at a very narrow width might still contain a wrapped header.

Independent source and recorded-play review. Private Apple silicon GameBootstrap with keyboard controls at 1280 × 800. No broader resolution or full regression claim. A separate production-save copy continued and resaved at 24337, 11/43 HP with 32 carried entries, unchanged location, drams and tracked effects. All four production save files matched their hashes. Raw evidence in ~/coo-verification/runs/TerrainNames20261215. No public rebuild.

## Design lesson

An accurate clue only helps when players can recover it. Test the line after it wraps and after returning to the log. A duplicate row, missing warning, changed quantity or time cost would invalidate this result.
''',
'''## December 15 · Reading the ground again

C and the Examine log now agree about terrain. F2 opened on the description and its shade cue together. Paging both ways preserved the same text and showed the visible entry numbers. Final focused run passed 394 cases. Private Mac only.''',
'''## December 15 · Keep the subject with the observation

C and world Examine share a subject line. F2 fills its newest page with context and retains the saved text unchanged. Selected terrain, ordinary items and pile summaries still have separate roles. No machine status changes.''',
'''## December 15 · Recover a local clue

A player can reopen the world log at the wall and see which surface blocks glare. Both the Beating and the Spread kept their existing environmental rules.''',
'''From TerrainNames20261215/spent-coals-putout in the Spread, compare the existing single relight option with the three choices on dry coals. Waiting leaves 98% moisture. The existing nearby flame works at 99% but other lighting choices vanish. Keep wet torch and spreading fire rules separate.''',
'Read terrain again in F2',
'''The last line used to open by itself. The log now shows recent context and reports the entries on screen. The sand and grass agree with C, and revisiting the bedroll still names the object.''')
