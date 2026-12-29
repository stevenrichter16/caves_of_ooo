from note import *
assert len(records('release'))==661 and set(records('release').values())=={'Passed'}
assert (p/'release-save-compatibility.json').is_file()
record(['earlier','transfer','ground','pack'],'''# Two nearly empty flasks at the acid pool

I had two measures of clean water. Rinsing was available with both in one flask, but disappeared when I carried one in each. I tried transferring a measure. Nine destinations looked identical. Selecting the first put the water into empty flask 2232. I still had two flasks with one each.

## A direct rinse or a deliberate transfer

From the pack or with C on the affected square, rinse with two measures in one vessel or one from each of two otherwise empty vessels. The selected pair is explicit. A fuller vessel stays a separate choice. A single remaining measure explains the shortfall. Visible nearby companions can be helped under the same rules. Empty, non-water, inaccessible or truly stacked supplies cannot qualify by accident. A pack row can still represent two distinct, individually payable flasks.

Transfer shows the destination label, numbers indistinguishable containers and previews the fill change. I could identify the partly full one without guessing. A later change to either vessel invalidates that selection. Older immediate engine commands by destination ID still work. The highlighted choices in the screenshots are previews.

## Matched play

The [retained Workshop](../ScraperChoice20261215/README.md) supplied equipment, high health and a raised carry limit. Starting at (50,16) at 2710, I drank three times in each branch. This left 2233 and 2234 with either 1 and 1 or 0 and 2. I walked southwest onto pool 2397. At 2750 I had 340 health, 60 acid and 37% wetness. No coating was injected.

| First action | Water remaining in 2233 and 2234 | Acid left at 2760 | Wetness |
| --- | --- | --- | --- |
| Transfer into the other partly filled flask | 0 and 2 | 25 | 36% |
| Rinse from a single flask | 0 and 0 | 5 | 99% |
| Rinse from the pair through C | 0 and 0 | 5 | 99% |
| Rinse from the pair through the pack | 0 and 0 | 5 | 99% |

Each action ended at 337 health. Rinsing removed 20 acid and ordinary drying removed 35. This was a turn saved and an earlier reduction in exposure. No health advantage was demonstrated. Transfer then rinse took until 2770. In an earlier bank comparison just transferring let the last 25 acid dry away. Leaving the pool is a practical alternative.

Back left the selected state unchanged. Four brine in 2235 stayed untouched. Fresh Continue retained the direct payment, empty vessels, five acid and 99% wetness. Stepping east cleared the last acid through ordinary drying at 2770.

## Checks

The first native run had 77 expected failures and 40 passes. The first implementation passed 549 focused checks. Independent review identified a false Wet word after a veto and transfers that could spend a changed balance. Eight new failures reproduced these with two passing controls. Final run passed 661 of 661, including all 64 ordered pairs of the eight water-capable blueprints, alternate targets, interruptions, refill and same-ID substitutions. Waterskin, drawgourd shell, sunbladder shell, raingourd cup, liquid flask, tonic flask, greybladder cup and a writing ink vial emptied and filled with clean water were represented. Real play used liquid flasks. No new save fields.

Independent design, source and recorded-play reviews completed. Unity 6000.3.4f1, Apple M5, isolated GameBootstrap Mac player. A separate copy of the normal traveler retained tick 24337, position, health, funds, all 32 checked pack entries and the three recorded effects on the tempered item through Continue and save. All four production hashes matched. Focused regression only. No public rebuild or performance benchmark.

When two actions seem interchangeable, compare both the time spent and what the environment does during that time. The next issue spotted here was an offer to plant ordinary seeds right inside the pool.''',
'**December 15 — Rinse from two water supplies.** A single full payment and two one-measure flasks through C or the pack each left five acid and 99% wetness. Transfer remained a separate two-action route. All 661 focused cases passed.',
'**Finite rinsing.** One vessel with two clean water or a named pair holding one each pays one action. Both sources, coating and target must still match. Only paid wetness announces itself. Transfer names its receiver and binds the previewed quantities.',
'**Outdoor work — two small water supplies.** The same finite cleanup can use a flask, a skin or two single measures. At the Workshop a transfer alone allowed 35 acid to dry. Rinsing removed 20 more. No health difference claimed.',
'Check underfoot planting on the active acid pool compared with the grass beside it. Two ordinary seeds actually made crops in that pool. Keep watered soil, prepared beds, existing crops and legitimate water fittings distinct.',
'Rinsing with the last water in two flasks','C and the carried water can use the same pair. Explicit transfers distinguish the partial receiver from empty flasks. Both menus and fresh Continue verified.')
