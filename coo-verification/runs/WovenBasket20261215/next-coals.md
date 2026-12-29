## Is the player making supper or starting a spreading fire?

On Choir ground a traveler has 20 fuel, one fire-moss and two choices on the very same campfire. A new visitor choosing Light coals may assume it differs from Set campfire ablaze. What does each choice cost, and can someone judge that before spending their only fire-moss? Could a traveler who wants to keep standing simply leave the fire cold?

Use the same private BeamSalvage20261215/next-visit-revisited at (28,2), campfire 15346 north. Check actual standing before and after, carried moss, heat, cooking and whether the two actions offer different results. The current evidence puts Rot Choir at -18. Never tell someone that the coals alone cost 40 without proving it. GroveLaw.OnIgnite follows actual ThermalPart catch. A physical flame, a cooking fire, a tile coating and propagation can be distinct. Compare a harmless region before changing any shared rule. Reuse the previous digging evidence, but do not infer a fire result from a mining test.

## Matched baseline, private Mac

See coals.py, coals-cook.log and coals-blaze.log. Both C north previews and cancellations preserved the exact moss 7133, standing -18, fuel 20, temperature 25 and tick 3650. Each choice spent one moss and one action. Light coals at 3660 left standing -18, fuel 19.5, temperature 441.5, no BurningEffect on 15346, the menu estimated about 39 turns. Set campfire ablaze at 3660 changed standing to -58, showed Disliked, left fuel 18.625, temperature 799.2, and BurningEffect on the same object. The menu disclosed spread and directed cooks to the coals but gave no hint of the additional 40 standing cost until it was spent.

Independent design review supports retaining both choices. Distinguish direct cooking heat from actual ignition. Compare the same starting state after a wait, the target and item menus, and a non-Choir control. Check the exact on-ignite write, clamping, access and current player state before stating a number. Do not imply spread charges the player again, tile-only effects are penalized, or benign lighting is guaranteed to prevent every consequence. No fire changes in the basket commit.
