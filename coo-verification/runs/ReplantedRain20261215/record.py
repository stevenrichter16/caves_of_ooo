from note import *
assert len(records('release'))==431 and set(records('release').values())=={'Passed'}
assert 'both verified' in (p/'final.log').read_text() and 'Verified original save' in (p/'final-copy.log').read_text()
assert set(records('boundary').values())=={'Passed'}
assert any('ShowerPreviewConsecutiveRain' in x for x in records('boundary'))
assert 'all the rain it can for now' in (p/'final.log').read_text()
record(['dry','wait','water'],'''# Will this shower water a second crop?

The [earlier planting comparison](../SeedDirections20261215/continued.png) showed a dry seedling in a bed that rain had already watered. With one measure left in a flask, the traveler needs to know whether waiting will help. The old line reported the history of the bed without saying what it meant for the new seed. Removing it would hide a reason to use a flask.

Examine now puts “This bed has caught all the rain it can for now.” next to current soil moisture. The roof takes precedence in a shower. A previous watering no longer overrides fair weather or says a later shower has already reached the plant. A moist crop that actually received the current shower keeps its confirmation. A crop with enough water to finish growing no longer suggests adding more. No change to water, weather, save format, action costs or crop growth.

## Matched play in the camp garden

At tick 7560, ground 19151 east of the traveler had already received rain in window 12. Sumpsieve 23330 had received none. Both branches resumed the same earned replanting checkpoint and used ordinary controls in an isolated GameBootstrap Mac player.

| What the traveler chose | At 7570 and fresh Continue | After one more turn at 7580 |
| --- | --- | --- |
| Wait during the shower | Growth paused at zero. Flask 9873 still held one. | Still zero. |
| Use one clean water from flask 9873 | One growing round elapsed. The empty flask remained. Water covered 39 of the remaining 47 rounds. | Two growing rounds elapsed and 38 moist rounds remained. |

The other flask 10242 stayed at eight measures in both runs. Neither branch gained a second dose of rain. One manual watering helped immediately but did not cover the entire crop. This comparison did not reach maturity or exercise a later live shower, roof or rain skill. Distinguish what a place has already provided from what the new occupant needs now.

## Checks

Four initial failures and one control. All 431 focused cases passed, including every crop from all 40 seed definitions, repeated reads, shelter, the next shower, fair weather, existing watering, time and planting tests. Independent review caught a subtlety in Sodden. Rain can continue across consecutive 600-tick weather periods. The final wording therefore says “for now” and avoids promising the rain must stop first. All 155 overlapping checks passed on the final wording, including the new consecutive-rain case. Independent design, source and recorded gameplay reviews completed. Local evidence is in ~/coo-verification/runs/ReplantedRain20261215.

A separate traveler copy kept tick 24337, location, 11/43 HP, 705 drams, 32 inventory entries and the checked equipment effects through Continue and saving. All four original file hashes matched. Unity 6000.3.4f1 and Apple M5. No full regression, performance benchmark or Deck pass. Eight unrelated failures from the wider planting run remain open.
''','**December 15 — Rain on a replanted bed.** The reader now explains that the bed has already caught as much rain as it can for now. Waiting left growth paused. One measure started growth and Continue kept the empty flask. The 431 focused checks and an overlapping 155 on final wording passed.',
'**Current rain on a bed.** Describe the bed’s allowance for this shower next to soil moisture. A previous crop may have used the allowance. Shelter and current weather take precedence over older observations.',
'**Second pass — Save water or grow now.** A field reader distinguishes a useful shower from one the bed has already received. A single flask measure can still buy real growth.',
'Change biome and action. Beside multiple visible deposits, can a carried scraper reach the same fresh source as C when its nearest source is spent? The pack currently resolves one source by distance and identity. Compare separate and shared stocks before changing anything. Reuse the Beating brine-rim evidence.',
'Rain after replanting','The reader explains why the dry bed cannot catch more rain right now. A matched wait and one-water comparison retained the difference across Continue.')
