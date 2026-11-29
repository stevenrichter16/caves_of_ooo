# From Pell’s counter to The Dry Hem stove

On November 29, 2026, ordinary keyboard play in Unity 6000.3.4f1 started
from the paid seed-65 west-bank walk. Pell had paid eight drams for the
exact hearthbulb carried out of the allotment. The player had 58 drams,
13 health, a spare bulb and one saved seed. The guesthouse door was shut.
[Paid saved walk](../WestBankSavedWalk20261129/README.md)

1. **Assign the paid unit.** The player chose “bring Pell’s bulb to The
   Dry Hem” on Nell. She picked up the only counter unit. At tick 2120
   she held it at (21,14) and the counter told the player to check the
   guesthouse door. The exact held item, position and closed door came
   back on a fresh Continue.
2. **Open the route.** The player walked over the western footbridge and
   opened the actual door. Nell followed across with the same load. At
   tick 2440 she reached (33,11) and cooked the raw bulb into one roasted
   hearthbulb in the real stove’s serving compartment. The raw ID was
   consumed, the runner and counter held no crop, and the stove held the
   single exact result. Fresh Continue restored the serving and the action
   to collect it. The reader also showed why the stocked stove could not
   be removed.
3. **Use the result.** The paid seller took that serving, then chose Eat
   in the ordinary inventory menu. At tick 2460 health rose from 13 to
   17 and cold resistance from zero to 20 with 100 turns remaining.
   Fresh Continue preserved the empty stove, consumed serving and meal
   effect. The purse stayed at 58 drams. The spare bulb, seed and Farra’s
   existing provisions and storylet markers stayed intact.

[Assign Nell](01-send-to-the-warming-stove.png) · [Closed-door report](02-holding-at-the-closed-door.png) · [Serving at the stove](03-ready-guest-serving.png) · [Eat from inventory](04-ordinary-meal-action.png)

The stove uses its existing campfire rules and the ordinary roast recipe.
The order keeps the paid crop, return to the counter and serving in a
single chain of custody. The stove accepts one serving for the paid
seller. The closed-door trip used Nell in native play. Native Edit Mode
also exercised Mira, Farra’s active cloth storylet, private collection,
stale actions after collection and removal of the exact stove before
pickup. Both targeted cases failed on the baseline at the missing
booking. The focused regression passed 246 cases in 44.48 seconds with
one opt-in save contract generator skipped. An independent review
checked the archived play states, screenshots and end-to-end custody.

[State snapshots and archive hashes](observations.json) · [Baseline Unity report](native-baseline.xml.gz) · [Final Unity report](native-verified.xml.gz)

## Standalone Mac

The app was built at `3f5a412c1` from 32,390 pinned inputs. The
Player build took 22.81 seconds with zero errors and four warnings.
Signature validation passed and all six Mach-O binaries contain arm64
and x86_64 slices. Apple M5 native play loaded the exact stove checkpoint,
took its serving, saved at tick 2450 and closed the app. A fresh launch
showed the serving in the pack and cleared the take action at the stove.
All 866 regular files under the two save directories and both preference
plists matched their starting hashes. The protected rollback packages and
M3c matched their starting hashes too. Intel execution and a full regression
remain open.

[Packaged stove](05-mac-stove-ready.png) · [Pack after restart](06-mac-serving-after-restart.png) · [Build and preservation receipt](mac-receipt.json)
