from note import *
assert len(records('final'))==516 and set(records('final').values())=={'Passed'}
assert (p/'final-save-compatibility.json').is_file()
record(['earlier','choose','continued','mire'],'''# Which deposit can I scrape?

At (47,6) a traveler who had just emptied a steam vent could still see hot ash. The original scraper menu showed only the exhausted vent. Pressing C northeast took a grain from the ash. A nearest-only rule made the result depend on which menu the traveler opened. Choosing the first usable deposit automatically would still hide the second choice when both were good.

The scraper now lists each reachable supply once. A compass offset distinguishes alternatives, and the first usable entry gets the shortcut. A single supply keeps the short label. Each entry names a visible face, even when the shared stock lives out of sight. The stock lookup visits a connected deposit once per menu listing. It never creates a stock just to display it. C stays local, the pack reaches two cells with a clear line and the tray keeps its original automatic choice. Changing or exhausting the chosen source cannot redirect the action.

## What happened in play

An isolated GameBootstrap player continued the [retained workshop](../AshBedChoice20261201/README.md) at 2560. That scenario originally supplied the kit, high health and a 5,000 lb hard carry limit. Two steps south and four ordinary C actions emptied vent 2383. No inventory or terrain edits were made for this comparison.

* At 2620 both the original and revised C menu could use the northeast ash. The original pack could not. The revised pack offered the ash above the unavailable southeast vent. Inspecting the refusal and backing out cost nothing.
* Starting from that same save, either control took one turn. Ash 2385 went from three grains to two, vent 2383 stayed empty and stack 2755 went from five scales to six. Scraper 2144 stayed in the pack. Fresh Continue kept these values on both paths. After the help wording changed, the final build repeated the pack payment, fresh Continue and reader check.
* A step west put the sources beyond C. The pack offered the ash one north and two east. Using it left one grain there and seven scales in the original stack at 2650.
* A separate walk from 2580 reached (50,16). Two four-cell pools gave two choices, acid southwest and mire southeast. Choosing the second created a single acid crust 2756 at 2720. Only mire 2400 gained a stock record, with three of four grains left. Fresh Continue matched.

## Scope

Nine new cases first failed on the missing second entry. Four shared-supply controls passed. The first focused run passed 514 of 516. Two guide checks caught loss of the explicit one-step C directions. After restoring them all 516 passed, including all seven source types, hidden anchors, competing stock and stale selections. Tooltips keep the exact amounts private. Independent design, source and recorded-play reviews found no blocker. The useful distinction for future tools is between a visible point of interaction and the stock it draws from.

Unity 6000.3.4f1, Apple M5, isolated Mac player. A separate copy of the traveler's save retained tick 24337, position, health, currency, 32 inventory entries and the checked effects. Four original file hashes matched. No new save fields, full regression, normal acquisition, hunter encounter, measured frame timing or public package claim. The pool and two-cell branches preceded the help-only wording correction. Local receipts are in ~/coo-verification/runs/ScraperChoice20261215.''',
'**December 15 — Choose a deposit with the scraper.** A spent vent no longer hides usable ash. Pack and C each took one grain at 2630. Two connected pools offered one choice apiece. Both payments survived Continue. All 516 focused cases passed. Private player only.',
'**One scraper choice per reachable supply.** The carried tool offers a visible face for each independent stock. Connected faces share an entry, with compass offsets when there is a choice. The command stays tied to that exact face. Trays retain nearest-source selection.',
'**Local processing — choose among visible supplies.** A spent vent, fresh ash and independent multi-cell pools now have distinct pack choices without changing tray budgets, reach or daily renewal.',
'Check ground cleanup when a carried material can add another layer. Compare an existing oil slick with brine on grass. Look for actions that the ground menu files under an opposite verb. Preserve ordinary spreading and verify which layer is removed.',
'Choose a reachable deposit from the scraper','Two visible supplies now give two pack choices even when one is spent. C and the pack both took the ash. Continue kept the exact shared supply and output. All 516 focused checks passed.')
