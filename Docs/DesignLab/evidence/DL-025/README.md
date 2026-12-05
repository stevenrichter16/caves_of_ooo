# Learning the way to Cinderhold

A traveler left a ripe emberwheat stalk behind because a viper had reduced them to 14 HP. After resting in Cinderhold, saving and starting the game again, they returned to the same stalk from the other side of the hedge and harvested it at full health. The chart got them back to the field. What they had learned on foot got them to the grain. [Return journal](release-84/journal.txt) · [Harvest](release-84/view-032.png)

The current regional sheet joins a region’s actual surface chunks. Exploring on foot fills in their terrain, and V opens the full overworld. [Seed-84 walk, regional sheets and screenshots](regional-surface-chunks/README.md)

**Journey gameplay** `ee83af8c0` on `lab/designer-capability-2026-12-01`. The two final travelers received the same purpose: visit Cinderhold and learn where food grows. They saw ordinary game frames and chose their routes. No humans participated. [Full review](JOURNEY-REVIEW.md) · [Reproduce either journey](replay/README.md)

## What the two travelers did

| Final world | What changed the traveler’s plan |
| --- | --- |
| **84** | Woodland at a marked ford looked promising for food. A “sprout” proved to be copper pipe, and a planted-looking row was a hedge. The traveler reopened the chart: “The parallel marks look like a plowed field.” They detoured south of Gantry, identified ripe emberwheat and retreated from the viper. A supposed healer’s cross was a workshop. The village fire restored 26 HP. [Chosen cell](release-84/view-011.png) · [Actual field](release-84/view-012.png) · [Ripe row](release-84/view-014.png) |
| **137** | The traveler went to Cinderhold first. Field Notes led them to the scribe, whose report described distant fallow fields. Chart Look showed a closer choice: “One cell directly south of Cinderhold, [6,7], shows fields beside a road and woodland.” They found a ripe stalk and died trying to reach it. Their last input group contained 29 keys before the next frame, limiting conclusions about how a human would react. [Scribe](release-137/v-018.png) · [Chosen cell](release-137/v-025.png) · [Ground](release-137/v-026.png) · [Ripe stalk](release-137/v-029.png) · [Journal and death](RELEASE-137.txt) |

At the fire, the 84 traveler named the stalk as their reason to return. In a **prompted recall before the resumed screen**, they remembered its position, the viper and the field marks. Asked to include one on-foot boundary on the way back, they followed the east road, entered reeds, recognized another ripe stalk, then opened the chart to check their bearings. They chose the approach to the original row themselves. The two legs comprised 239 ordinary keypresses and 1,740 game ticks on one character. This shows learned navigation on an invited return. Voluntary return after a longer break remains open. [Frames in order](release-84/FRAMES.md) · [Save and input ledger](technical/release-84-journey.json)

## Three changes that earned their place

- **Controls that stay visible.** Shift+comma opens the surface chart. L inspects, Escape returns to travel, V changes presentation, and Shift+period enters the traveler’s occupied cell. The roof and compact settlement key match their respective views. Both final travelers opened the chart directly after Continue; one credited the log. [Narrow chart](controls/84-wxga-settlement-travel.png) · [Contextual Look help](controls/84-wxga-look-help.png)
- **A local ford with recognizable ends.** A genuine crossing shows worn pale slabs and reads “stone ford” in Look. Ordinary roads retain their paving and name. One traveler recognized the crossing freely on the first combined candidate. A final visitor explicitly asked to find a ford identified both banks and correctly predicted where packed road would resume. [Before](baseline/84-packed-road-at-ford.png) · [Unprompted recognition](player-84/view-007.png) · [Final crossing](route-recheck/v-009.png) · [Far bank](route-recheck/v-011.png) · [Directed journal](ROUTE-RECHECK.txt)
- **One address for a place.** On a real return visit, a traveler noticed the local sign called Cinderhold (6,6) while the chart displayed [36,9]. The chart now uses the same 20 × 20 addresses as the signposts. The original saved character could read both directions together. [Original observation](FORMATIVE.md) · [Corrected chart and sign](sign-recheck-2/v-004.png)

## What the marks let someone decide

Given the same river-seeking purpose on both final charts, one additional observer chose **west on 84** after comparing Look, then **north on 137** on sight: “The blue double squiggle is above Gantry now.” Both choices lead to a watercourse. This was a directed chart comparison. [84 chart](release-controls/84-start-chart.png) · [137 chart](release-controls/137-start-chart.png) · [Exact words](CHART-VISITOR.txt)

A separate visitor compared two cells for food. West of Gantry, three other signs took the display slots, but Look listed fields. They chose west and harvested. North had no fields category; the visitor still spotted two ripe stalks and left them for a future northbound trip. The underlying counts were 308 crop-row tiles west and two north, against a fields threshold of 40. [Packed cell in Look](fields-exercise/view-004.png) · [Harvest](fields-exercise/view-012.png) · [Small northern patch](fields-exercise/view-014.png) · [Journal](fields-exercise/journal.txt)

The final clean Unity run passed **365/367**; the same two weaponsmith-stock cases failed on the reviewed baseline. All **30/30** focused managed geography checks passed. The full-world framing, one-cell-per-chunk scale, generation editions and protected saves are preserved. [Verification](technical/README.md) · [Starting saves and developer controls](replay/README.md)

- **Preserve** the predictable towns and the route signs that let a player choose where to look, then learn something more specific on foot.
- **Problem** a visitor standing on ripe wheat read the ground action hint as a comma command and tried to pick up grain before finding Harvest in the interaction menu. [Field journal](fields-exercise/journal.txt)
- **Next check** give a human one of the Gantry starts and a real break. Watch which place they choose to revisit, whether they consult Look on a crowded cell, and what helps them recognize the place again.
