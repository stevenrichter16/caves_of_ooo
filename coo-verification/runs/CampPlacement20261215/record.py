from note import *
checks=records('proof')
assert len(records('final'))==844 and set(records('final').values())=={'Passed'}
assert len(checks)>180 and set(checks.values())=={'Passed'}
assert (p/'done-save-compatibility.json').is_file()
play=(p/'done-play.log').read_text()
for mark in ['done-bank-placed 2780','done-tray-placed 2780','done-continued-kept 2780','done-north-placed 2790','done-dry-placed 2810','done-dry-manual 2820','Still packed · settling tray','near a source of acid','No open spot near a visible source']:
 assert mark in play,mark
assert 'Traceback' not in play
record(['before','bank','north','manual','continue'],f'''# Where will two trays fit?

At the Workshop bank a traveler with two settling trays was told that Make camp would set down every kit, starting with a fire and still they did not have. It placed one, then reported that one failed. Farther up the road it blamed the ground, even though three manual sites were available.

## A reason to take one step

Could the player tell whether moving first would help? A blanket warning about space would explain a partial camp afterwards. A guaranteed capacity would be misleading because earlier placements can obstruct later ones or reach a limit. Instead, when carrying one kind of kit, the guide counts candidate spots in view. Mixed kits get a short explanation that spare kits stay packed. A tray needs a visible source for automatic placement. The manual choice names a nearby source without promising what the tray will eventually gather.

- From the same private Continue at (50,17), C underfoot and the tray both showed one spot by a source. Back cost nothing. Each route took one turn from 2770 to 2780, put tray 2134 at (50,16) and kept 2135 packed. The log named the spare. Fresh Continue preserved both positions and the turn.
- Walking one step north to (50,16) changed the preview to three spots. One Make camp action from the pack put 2134 at (50,15) and 2135 at (51,15) by 2790. The extra cost was the walk.
- Four steps north from the original bank, C and pack explained why automatic placement would skip both trays. Trying it at 2810 kept both and the clock. Manual Set down south still placed 2134 at (50,14) by 2820.

The comparison reuses a Workshop save with supplied gear and health. It demonstrates placement and custody. No collection, double yield, natural acquisition or guarantee about every site is claimed. A count that disclosed a hidden source, or blocked deliberate manual placement, would make this worse.

## Checks

All 12 carried kit blueprints were compared against the regular placement rows. Automatic tray placement and its preview check visible sources, including when a row goes stale. Hidden cells, hidden owners across seven source blueprints, a second element at equal range, partial success, limits and rollback were covered. Initial tests had 16 expected failures and two passing controls. In a broader run the lit torches used as obstructions also blocked the middle spot. Replacing them with loose timber gave the intended single candidate. Independent review exposed an undisclosed source on a visible tile, confirmed failing before correction. All 844 focused cases passed after that fix, then {len(checks)} overlapping cases passed after the final wording and mixed-source test.

Independent design, source and recorded-play review. Private Apple M5 Mac player, Unity 6000.3.4f1. The separate traveler copy kept tick 24337, location, health, money, 32 inventory entries and three recorded effects across Continue and resave. All four original save file hashes matched. No full regression, performance benchmark or public build claimed. Local evidence in ~/coo-verification/runs/CampPlacement20261215.''',
f'**December 15 — Make camp on a narrow bank.** C and pack showed one spot. One step north revealed three and allowed both trays in one action. The dry road explained the manual alternative. One tray and its packed spare survived Continue. All 844 focused cases passed, plus {len(checks)} overlapping cases after wording. Private Mac only.',
'**December 15 — Place what fits.** Make camp counts individual candidate sites for matching kits. Mixed loads still follow actual placement order and caps. Trays seek disclosed sources and manual placement remains independent. No machine acceptance change.',
'**December 15 — Choose camp ground before committing.** Moving north one cell allowed two settling trays instead of one. A partial camp names what stayed packed. Placement counts do not promise production.',
'Change location and activity. At the Morrowfast allotment compare wet spoil after rain with dry spoil. Can a traveler tell whether to dry the packet, find a sieve or free pack space? Check the packet, the tool and the nearby heat or shelter options.',
'December 15 · A spot for each kit',
'Two carried trays now give the player a reason to move before making camp. Both controls showed one possible site and three after a step north. Manual placement still worked without a visible source.')
