# Check the fish trap at a glance

The carried guide says to set the trap on open shore beside fishable
water. The placed guide shows the catch, condition of the pond and next
expected catch. Stand beside the trap and use its interaction menu to
take as many fish as the pack can hold. The trap catches up to one fish
per half day and holds up to four.

If the water becomes unfishable, a placed trap still shows fish it
already holds. The move action says the trap keeps its catch. A hearth's
move hint still warns that the fire goes out and its fuel stays. Details
keeps the shared pond budget, one-fish-per-day recovery, placement limits
and wicker description.

## Real Stump play

Both private Continues used the exact mended trap 71547 that the
traveler bought in Morrowfast for 35 drams. The earlier field run set
it beside the cascade. At tick 8450 the live menu named one fish ready
and still offered take-up and move. The first page gave Dusk as the next
expected catch. The apparent one fish was a projection. Examine kept
the stored count at zero and created no pond stock record.

The carried fork at tick 8460 showed the same trap holding one fish.
It told the player to set it down to collect the catch. The pack menu
offered no collection action and the pond remained at six of seven.
Both first reads fit on one page. Tab opened Details, and Escape
restored the same page. Position, health, tick, fixture, stock and pack
quantities matched before and after reading.

## Native regression

The old code failed three expected reader and move-hint cases and
passed two controls. The dry-water countercase intentionally removes
the test pond after a valid catch. The existing stored fish remains
visible and the real collection action transfers it. The emptied
trap then reports that it has no fishable pond. All 655 focused native
checks passed, including the earlier 490 forge, oil, torch and reader cases.

[Placed](01-placed-trap.png) · [Carried](02-carried-trap.png) · [Actions](03-placed-trap-actions.png) · [Details](04-trap-details.png) · [Observations](observations.json)

## Universal Mac release

The app built from 7477468e0 includes the camp still, oil strainer,
forge and fish trap guides. Build verification found six universal
binaries, zero errors and four warnings. The signing check passed.
Twenty-four retained apps matched their original files.

On Apple M5, native Continue opened the same Stump save and Examine
showed one fish and a next catch around Dusk. A private F5 kept tick
8450 and 38 HP. The ordinary Take the fish action gave one perch and
cost one action. A sky-sari hit for 13 damage. A fresh standalone
process continued at tick 8460 with 25 HP, an empty trap and the perch
in the pack. The starting archive and normal saves matched their
original files. Intel slices were verified in the package.

[Mac overview](mac-stump-trap-overview.png) · [Package and play receipt](mac-package.json)
