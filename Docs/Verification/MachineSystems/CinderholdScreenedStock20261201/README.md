# Take the spike or make room for the clay

Cinderhold's existing workshop crate is set out for reuse when the town
is first generated. Open it to see one loose iron spike and a separate
three-pound dry clay packet. Take them independently. A hand sieve sorts
the packet into two fire clay and one coarse grit. The smith still sells
spikes and the released extraction tool still offers cold recovery.

## What makes the choice work

The first design put a reusable spike in the screened mix. The stronger
physical choice is to let a traveler lift it by hand. Leaving the clay
costs no materials and lets the player return later. An equipped traveler
has a reason to carry the extra three pounds when they need clay. In the
guided playtest the dry spoil really did exceed the carry limit after
taking the spike. The usual forge recipe gave a reason to make room.

## Standalone Mac playtest

Both builds started from the same seed 65 Morrowfast save at tick 3900.
It held the previously purchased sieve, a 22-pound carry limit and no
cached Cinderhold. The trial supplied no items or terrain changes. Both
runs used the atlas and walked to the same workshop crate at `(65,7)`.

| Checkpoint | Observed result |
| --- | --- |
| Open the crate at 4260 | The old crate was empty. The new build showed a loose spike and dry clay spoil as separate entries in the same ordinary crate. |
| Take one thing at 4270 | The traveler put the sieve down and took spike `19852` by hand. A sari-snake hit for four damage. Fresh Continue left clay packet `19853` in the crate. The three-pound packet would not fit at 20 of 22 pounds. The refusal spent no turn and preserved the packet. |
| Make room and screen at 4330 | The traveler set down six pounds of other supplies, picked the same sieve back up, and took the original packet. One action screened it into two fire clay `19991` and one coarse grit `19993`. The same sieve stayed in the pack. The menu also offered leaving the grit at the player's feet. |
| Put the finds to work at 4450–4470 | The public forge consumed the original spike and both screened clay measures to make hearth nozzle `19994`. The player spent the screened grit on `(57,6)` and stepped onto visible firm footing. Fresh Continue kept the same nozzle, empty crate and ten remaining turns of footing. This was dry ground. The trial did not measure slip prevention or use the new nozzle to heat a target. |

## Verification

Three new native expectations reproduced the missing opening stock, with
eleven controls passing. All 456 focused checks passed in 36.4 seconds.
They cover generation, normal container access and screening, and forge
and footing rules. Independent source and recorded-play reviews checked
one-time stocking, custody and both Continue checkpoints. The full-game
regression remains open.

The signed universal Mac build uses `c3e2b362f`. On Apple M5, it built in
21.8 seconds with zero errors and four warnings. The private runs checked
866 normal save files, both preference files, starting archives and
retained apps. The playtest was guided. Natural discovery frequency and
shop balance remain open.

[Both finds](01-open-crate.png) · [Clay after Continue](02-clay-left-after-continue.png) ·
[Screening choices](03-screening.png) · [The forge bill](04-forge-nozzle.png) ·
[Firm footing](05-firm-footing.png) · [Exact records](observations.json)
