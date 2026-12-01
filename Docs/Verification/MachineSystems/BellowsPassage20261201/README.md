# Push a cloud through Brine Camp

The hand bellows name the direction in the action row and show one
square of movement and the current density in the preview. The
action moves the exact visible cloud before it finishes. If
placement fails, the action refuses. The cloud keeps its own
creator and density until the usual gas simulation advances.

## Match the two ways through

The previous signed Mac app continued the earlier Brine Camp
checkpoint at tick 7350. The earlier run had supplied one pair of
bellows and produced the marsh gas through the game's ordinary
burning mire. One east step put the traveler at `(46,12)` at 7360.
The disclosed cloud at `(47,12)` had density 12. The old menu
described its destination as `48,12`. Saving and closing the menu
kept the exact cloud, bellows and original ground.

One attempt southeast hit a peat bank. The north-side replay from
7360 took four movement inputs, including one that stayed in place,
to reach `(48,11)` at 7400. The traveler had 20 of 42 HP. The detour
left the bellows unused. [Previous menu](old-pass-preview.png)
The same local cloud had already dissipated by the first detour
checkpoint, which shows how quickly the opening can change.

## Walk through the displaced cloud's square

The new Mac opened the same private checkpoint with 22 of 42 HP.
The action read “push marsh gas east.” Its preview showed one square,
density 12, and the chance of drift or harm. The normal F1 reader and
closing both menus left the clock and physical state alone.
[Action preview](compass-preview.png)

One push moved the same cloud to `(48,12)`. Ordinary gas upkeep
left density 11 at tick 7370. Fresh Continue kept that exact cloud,
creator, position and density. The traveler stepped through the old
cloud square and reached `(48,11)` at 7390 with 19 of 42 HP. This
particular path took one fewer paid action than the detour and cost
one more HP. The terrain still held mire and the nearby fire continued.
[Crossing the former cloud square](crossed-former-cloud.png)

From there the traveler used the dagger to skim one acid crust from
the mire at `(47,12)`. Fresh Continue kept crust 23322 and bellows
23320, the new position and 18 of 42 HP at 7400. This is a field
recovery check. [Acid crust recovered](bank-crust-gathered.png)

## Native checks

Six checks initially failed. Four saw coordinates in the action
row, one could activate a stale quote for an obscured cloud, and
one returned success when the synthetic cloud could not be placed.
The added commit test checks rollback of just the staged movement,
with controls for a later move of a different cloud and a later
move of the same cloud. The synthetic placement case combines
existing traits that exercise the general movement rule.

All 177 targeted Unity checks passed across route tools, gas, the
sumpsieve, and local porter pickup. The signed arm64 and Intel Mac
package was built from `f31b248cf3596a24a7f12e62b0851c88e92c445f`.
Packaged play ran on an Apple M5. The full regression, Intel hardware
play and Steam Deck play remain open.

Independent review checked the source and separate gameplay receipts.
The three closed play sessions confirmed all 866 normal save files,
both preference files, the starting checkpoints and the retained apps
were byte-exact afterward.
