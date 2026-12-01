# Air out wet gear under a camp awning

A standing shade awning lets the traveler air out a wet carried item during
a shower. Stand directly beside it on dry footing and choose the item.
Each action removes up to 15 percentage points of moisture without using
fuel. Gantry's fixed guest-cloth uses the same action. A warm hearth dries
up to 25 points per action, and exposed gear can dry on suitable ground.

## Standalone Mac playtest

The seed 65 trial used the torch that the traveler had bought and wetted
with Conjure Water in an [earlier run](../CinderholdTorchDrying20261127/README.md).
One ordinary awning was added to a private copy of that save. The trial
kept the original clock, actors and torch. The traveler used the atlas to
leave Cinderhold, entered a natural shower and set the awning down on grass.

| Checkpoint | Observed result |
| --- | --- |
| Spread at 7430 | The traveler stood at `(40,12)` beside the awning at `(39,12)`. The old version offered fitting management and examination. The same carried torch stayed at 72% moisture. |
| Three airing actions | The preview and action agreed at each step, 72% → 57% → 42% → 27%. The clock reached 7460. The traveler retained the original torch and its 42 fuel. |
| Fresh Continue | The exact awning stayed in place and the exact torch stayed in the pack at 27%. The next preview offered 27% → 12%. The traveler left the awning in place and returned to Cinderhold with the torch. |
| Cinderhold at 7550 | Sari-snakes on the road reduced health from 24 to 10. The traveler dropped the torch at `(36,11)`. The existing menu offered lighting from two squares away from the fire, and selecting it gave a range refusal without spending a turn. One step west brought both the torch and the original fire into reach. During that step the loose torch dried one more point. The ordinary light action lit it on the road at 26% moisture. |
| Fresh Continue at 7550 | The torch still burned on the road. Examine showed 42 of 50 fuel and the interaction menu offered Extinguish. The camp awning remained in the neighboring chunk. |

## Verification

Four new native cases exposed the missing action. Eleven controls passed.
All 497 focused checks passed in 67.9 seconds. The native cases also cover
wet footing, stale placement, handed-over cloth and the fixed shelter.
Independent source and recorded-play reviews passed. The whole-game
regression remains open.

The signed universal Mac build uses `13ef98fdc`. On the Apple M5 it took
22.3 seconds with zero errors and four warnings. The private runs checked
866 normal save files, both preference files, the starting archives and
retained apps.

[Old awning menu](01-old-awning.png) · [New airing choice](02-airing-preview.png) ·
[Same torch after Continue](03-continued-awning.png) · [Torch relit](04-torch-relit.png) ·
[Flame after fresh Continue](05-flame-after-continue.png) · [Exact records](observations.json)
