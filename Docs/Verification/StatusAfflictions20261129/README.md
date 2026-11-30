# Living body animations for burning, poison and shock

Burning makes the body recoil, poison makes it buckle and heave, and
shock makes it jerk and stiffen. Venom and gas poisoning share the same
motion. If several effects are active, each gets a full cycle. The
renderer reads the effects already on the actor, so the loop can run
while the player decides their next action. Movement, damage and
durations still follow game turns.

The GIFs come from a controlled GameBootstrap Continue at Peat Works.
The test supplied a marlback scrabbler and applied each canonical
effect to the depicted living actor. They were recorded from the
actual game view, cropped and enlarged to show the bodies.

- [Burning player](burning.gif)
- [Gas-poisoned Ressa](poison.gif)
- [Electrified marlback scrabbler](shock.gif)

Native capture recorded 64 samples, including healthy and recovered
controls. The player, Ressa and scrabbler stayed at their original
positions throughout, with unchanged HP and turn 5980. The focused
run passed 283 tests. One existing allocation test skipped because
Unity's allocation counter could not detect its control.

A second private fork saved the three active effects with F5. A fresh
Continue recovered the same status durations, position and HP. An
ordinary eastward step then moved the player and advanced the game
clock. Independent review checked the effect ownership and actual
rendered frames. The run preserved 884 normal quick-save files and
87 unrelated tracked files byte for byte.

[Capture and test observations](observations.json)

The signed Mac app built from `0b8d244f0` also opened the affected
private character on Apple M5. The burning status and body animation
were visible immediately after Continue. The app includes arm64 and
x86_64 binaries. The runtime check used arm64.
[Mac verification receipt](mac-receipt.json)
