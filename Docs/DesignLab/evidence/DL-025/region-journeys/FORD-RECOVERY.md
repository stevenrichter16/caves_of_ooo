# Drying out after the ford

On gameplay `be8492955edb71d0f28aeebd061a6cb92faa4aa8`, the seed-84 visitor chose to leave the chart and seek the ford in a drover’s letter. They found the pale stones and reached them at 98% drenched. The trip to Cinderhold lowered that to 91%. Beside the village fire they selected **rest until the next time of day**. Height became Dusk. The visible 91% did not change. “I had hoped that would dry me out, but the traveler is still 91 percent drenched.” The visitor chose the detour, retreat and rest without a ford or recovery assignment. The same traveler is retained separately for a later unrecapped visit. [Stones](names-84/view-023.png) · [Before resting](names-84/view-029.png) · [Rest menu](names-84/view-031.png) · [After resting](names-84/view-032.png) · [First-person trip](names-84/PLAYER.txt)

### Two forks of the same visit

Both copies started at turn 600 with 40/40 HP, 91% drenched, on the packed road immediately east of Cinderhold’s fire. The builder used ordinary inputs on both. One copy took the short rest, then rested until the next time of day. The other stood on the same square and used the ordinary wait action 30 times. Neither traveler moved, entered water, changed equipment, or took damage.

| World clock | Rest menu | Standing waits |
| --- | --- | --- |
| 600 | 91%, Dusk | 91%, Dusk |
| 660 | 91% after a short rest | 85% after six waits |
| 900 | 91% after resting to the next band | 61% after thirty waits |

The short rest and the ordinary waits bought the same amount of world time. Choosing the fire’s explicit rest action was less effective than using the wait key beside it. That is a concrete setback to a traveler who has just decided to seek warmth. The comparison does not establish a heat bonus over waiting elsewhere. [Short rest](fire-rest-before/view-003.png) · [Six waits](roadside-wait/view-007.png) · [Rest to Dark](fire-rest-before/view-004.png) · [Thirty waits](roadside-wait/view-011.png) · [Reproducible starting save](towns-replay/fire-84/53f1d864d8294b72a798441f8c02758c/)

**Hypothesis being tested.** Let dry footing and time spent successfully resting advance the traveler's ordinary evaporation. Keep actual immersion, fuel, hostile interruptions and other effects truthful. A new drying command would make players learn a separate verb to get the ordinary benefit of passing time. An instant cure would erase the observed difference between a quick stop and staying through a band.

### Replayed rest and Continue

Gameplay `ad5bbb9f62830a2c2487a27dd87ba9c8e5b21a92` applies passive evaporation during a successful rest on dry footing. Resting the same character at the same fire produced **85% at turn 660 and 61% at turn 900**. Each receipt reported the change. A stop and ordinary Continue at 900 restored Dark, the same packed road beside the fire, 40/40 HP and 61% drenched. Staying to Dawn brought it to 31%, staying to Height to 1%, and a final short rest cleared Wet with one “You have dried off” line. The original character stopped at 600 and remains available for an unassigned return. [Short rest](fire-rest-after/view-003.png) · [Rest until Dark](fire-rest-after/view-004.png) · [Immediately after Continue](fire-rest-after/view-006.png) · [Dry traveler](fire-rest-after/view-009.png) · [First-person technical journal](fire-rest-after/PLAYER.txt)

The batch and paid-inn fixtures cover material porosity, creature speed, interrupted rest, immersion, steam and finite fuel. Rates at high transient temperature are capped at passive evaporation while the clock skips. The native comparison above establishes the result on this actual road square at ordinary speed. [Replay at Dark before the next action](drying-replay/dark/53f1d864d8294b72a798441f8c02758c/)

**Preserve** a quick stop and a longer stay as distinct choices. **Observed problem** The failed rest made a soaked traveler stop their outing with no change in a condition they had tried to address. **Next check** Give the original traveler their turn-600 fire after a real break and let them decide whether warmth is still worth their time.

### A last trace of moisture

The first recovery build had one misleading boundary. In a disposable designer fixture, the builder set the same traveler's moisture to 6.1% before choosing the ordinary short rest. The status still said Wet afterward, while Look and the log both read **0% drenched**. On final gameplay `8b1c6e38c9c964013d3dcf42f1cc111570d92083` the equivalent scene reads **<1% drenched** in both places. A second short rest removed Wet and announced full drying once. Full and trace moisture use the same display function. The status now describes the ignition and shock consequences of heavier soaking. [Earlier contradictory screen](trace-before/view-001.png) · [Final trace](trace-after/view-001.png) · [Full expiry](trace-after/view-002.png) · [Final fixture journal](trace-after/PLAYER.txt)

A separate source finding exposed a footing distinction. Liquid contact requires a positive pool volume, and a drained reservoir can leave a wet ground coating. Rest now permits evaporation on an emptied reservoir only after the coating is gone. A positive volume, wet coating, gas or steam still prevents projected drying. The gear rack keeps its original footing requirement. These cases were checked by fixtures. The actual free traveler encountered the Cinderhold campfire on packed road. [104-case rest, materials, hearth and gear-fixture XML](technical/rest-trace-104.xml.gz)
