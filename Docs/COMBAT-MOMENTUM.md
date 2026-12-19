# Combat Momentum

Open **F3** during play. The screen shows the three disciplines, every class used in this save, each permanent level and the current progress toward the next level. Reading it takes no turn. Inventory retains its own F3 binding.

## What the player earns

Swing a dagger at a visible creature and gain 10 Melee points and 10 Melee / Short blades points. Switch to an axe to keep building Melee while starting Axes. Throw the same dagger to train Ranged / Short blades instead. A successful Ground Surge trains Magic and Galvanism once, however many targets the wave touches.

Each track keeps a level every 100 points, up to level four. Partial progress already helps. Each track gets its own 300 game ticks of grace after use, roughly 30 ordinary waits. It then loses one point per 50 further ticks, down to its last full hundred. At 135 points, time can take the 35. The first 100 stay with the character for the rest of the save. Time spent reading menus or outside the game has no effect.

| Track | At 100 points | At 400 points |
| --- | --- | --- |
| Melee | +1 penetration | +4 penetration |
| Ranged | Recover 15% of remaining misses | Recover 60% of remaining misses |
| Magic | 5% shorter cooldowns on average | 20% shorter cooldowns on average |
| Individual class or school | +4 percentage points on eligible afflictions | +16 percentage points |

These are initial balance values. A 75% accurate throw at level one lands 78.75% of the time. A dagger's 10% chance to confuse becomes 14% at class level one. The 50% poison chance on a venom dagger becomes 54%. A class raises only chances the attack already rolls. There is no new poison roll for an ordinary dagger. Effect duration, resistance, stacking and immunities still use the usual rules.

## Resolution and scope

- Practice belongs to the player. Real melee rolls include misses, blocks and independent swings during a multi-hit attack. Direct guaranteed strikes count once. Extra damage attached to a parent strike does not earn another award.
- Ranged uses physical throws that reach a creature. The recovery roll comes after normal accuracy and any existing retry. It cannot make a projectile pass through a wall. Empty ground, hidden contacts, corpses, thrown fields and equipment preparation grant no points.
- Magic uses the successful spell command at cooldown commitment. Refusal, aiming, cooling down and ordinary weapon abilities earn no Magic. Utility spells and a wave that places charge on bare ground count when they actually spend the action.
- A swing uses the points held before its roll. Melee gains apply to penetration and its cap. A partial hundred is the percentage chance of one additional point. Cooldown savings carry fractional turns across casts. The original maximum stays intact, positive recovery stays at least one turn and zero stays zero.
- Each 25 class points adds one percentage point. Eligible rolls include existing class effects, weapon-specific afflictions, learned melee status moves and Ground Surge's electrification. No extra attack, equipment break, dismemberment, environmental exposure or guaranteed application gains a roll. A school with no probabilistic affliction still records mastery and contributes to Magic.

## Implementation

[CombatMomentum](../Assets/Scripts/Gameplay/Combat/CombatMomentum.cs) owns tuning, classification, progress and the readout. Melee and Ranged use separate families. Explicit weapon tags win over damage attributes. The game's Short Blades skills include piercing weapons such as spears. Long Blades, Axes, Cudgels and Glaives use their authored tags. Untagged cutting weapons, unarmed strikes and improvised weapons have distinct fallbacks. Magic uses the spell's school, including Rites.

The player already saves integer properties. Each track has a score and last-use tick, with a shared fractional cooldown credit for Magic. New keys appear on use. Existing flat and upper-level saves need no migration. The effective score is calculated from the game clock on demand. No world scan, per-turn countdown, idle redraw or frame update is registered. A strike carries its own class snapshot on the damage event, keeping nested counters and separate hands independent.

See [verification and play footage](Verification/CombatMomentum/README.md).

## What to throw

A harvested spine, a handful of bank gravel and an iron spike now give the thrower different options. Examine a projectile to see its base chance. These effects belong to the physical unit that leaves the hand. The original item still lands for recovery.

| Projectile | Base chance | At class level 4 | When the roll matters |
| --- | ---: | ---: | --- |
| Bank gravel, choir-iron ore, mute-stone | 15% | 31% | Confuse a surviving creature for two turns after dealing damage |
| Glow-quartz, spurgrass spine | 25% | 41% | Start ordinary bleeding after dealing damage |
| Iron spike, spear, loaner spear, ember spear | 15% | 31% | Ignore a positive armor value for this hit |

A rock that blocks the trail stays part of the terrain. Bank gravel provides loose stones. Throwing a material without a weapon class trains Ranged / Improvised. A spear or spurgrass spine still trains the existing piercing family. The new roll uses the class points held before the throw. A missed shot can't apply these effects. A point that slips past armor still rolls damage penetrations and respects resistances. It leaves the target's equipment and armor value intact.

Ordinary weapon effects keep working. A thrown hatchet already has the cutting chance to bleed, for example. A thrown spurgrass spine can bleed and retain its piercing roll. The throw adds no second roll for the same class effect. The melee cudgel still rolls stun. The stones roll confusion.

## Slingshots

An equipped [slingshot](SLINGSHOTS.md) has its own Ranged class. Press V to fire. A fired dagger earns Slingshot practice. Throw the same dagger by hand to earn Ranged / Short blades instead. A direct flask or tonic contact through the slingshot earns a single practice award against a visible creature. Secondary splash contacts and ground shots do not train the weapon.
