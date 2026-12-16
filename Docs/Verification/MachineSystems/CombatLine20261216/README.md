# Who else is in the line?

East of North Works the traveler has two sari-snakes nearby. One is beside the traveler to the north. The other is two steps away to the east, with a frost lichen trap over water between them. Which way can Undertow pull a snake onto the trap?

Earlier, the hotbar gave a range of three. Focus showed the traveler, their health and the grass they stood on. The direction key immediately spent a cast if it found a target. A range alone could not tell you which snake would move or whether someone behind it would also be hit.

## What changed

Focus lists the directions, distances and names of visible targets while the player chooses a line. Undertow flags a nearby creature that cannot move closer. When space runs out, a visible bystander gets priority over an enemy in the same group. A count shows how many more targets are visible. A larger creature can show up in several directions. Each direction counts the same body only once.

The preview shares the spell's path through the map. Reading it records no spell effects. It ends at a gap in sight and ignores undisclosed occupants. It cannot predict reactions, survival, invisible blockers or where a creature will finish after a slide. The cast still checks the world at the moment of use. No new input, confirmation, turn charge or save data.

| Spell | What the player needs to know |
| --- | --- |
| Undertow | An adjacent creature can still take damage and get wet. A pull needs room. An empty line costs no turn. |
| Rail Spike | It can hit more than one target. The last one may take the charge if it survives. An empty line costs no turn. |
| Ground Surge | An open stretch can spend a turn even without a creature. A solid target can be hit on the first tile. |
| Oilmark | Even a single open tile can cost a turn. A solid first tile leaves no room to lay oil. |

The four spells use the entire list of direct contacts. First-contact spells, jets, chain reactions, Caustic Trail's film and Rime Grip's water fallback have different rules. They do not inherit the new summary just because they take a direction.

## What happened in play

We started from the existing ArmedWater checkpoint east of North Works. The traveler had 29 of 43 HP and stood immediately west of a loaded trap over a unit of water. In a private copy we granted the four spells on keys 3–6. For the pull comparison we moved one snake from (42,11) to (42,12). For Rail Spike we put the other directly behind it. We left everyone in place for the open-ground casts and the visit to Sill. We used the regular hotbar and direction controls to aim, cancel and cast.

| Choice | Observation |
| --- | --- |
| Aim Undertow, cancel, then choose east | The preview still showed the same two snakes. The eastern snake moved from (42,12) to (41,12) and froze on the trap. It had 12 of 14 HP. The other snake hit the traveler, leaving 27 HP. |
| Choose north from the same start | The adjacent snake got wet and remained on its square. The spell moved nobody. The eastern snake then stepped onto the trap on its own turn. |
| Send Rail Spike east | Focus listed two snakes at distances two and three. The message reported two bodies. They went from 14 HP each to 9 and 6. The impact message alone still cannot distinguish which identically named snake took the charge. |
| Aim west over empty ground | Rail Spike left the clock at 3820 and stayed ready. Ground Surge crackled across the ground. Oilmark reported “You lay a slick of oil across 4 paces.” Each ground spell spent one turn. |
| Check Dovrin in Sill | All four previews named the farmer and showed a vine wall farther east. Escape kept him at 20/20 HP and the clock at 2490. Interact still offered Chat. The narrow Undertow line now reads “Dovrin T. (no pull)” and Rail Spike fits “Dovrin Ternfold”. |

An earlier [walking comparison](../CombatLanding20261216/README.md) let a pursuer trigger the same trap without a spell. With an adjacent snake and a second one across the trap, the player can now judge when pulling is useful. The bystander test also caught a name ending mid-word. Both spell readers now drop a profession before abbreviating a surname when room is tight.

![Undertow distinguishes north at one step, with no pull, from east at two.](1-look3.png)
![The eastern snake lands on the frost trap. The northern one still gets a turn.](2-outcome.png)
![Rail Spike shows two different sari-snakes in the east line.](3-look4.png)
![In Sill, Dovrin and the vine wall behind him are both visible.](4-look3.png)
![Oilmark warns that casting on open ground takes a turn.](5-look6.png)

## Costs and Continue

Escape preserved the pack, both actors, player health and time. After opening Undertow with the keyboard, a simulated controller cancelled with B. On a second attempt the stick and A committed east. Each paid cast advanced from 3820 to 3830. The cooldown displays were 24 for Undertow, 44 for Rail Spike, 29 for Ground Surge and 17 for Oilmark.

Fresh Continue after each of the five paid keyboard casts retained the clock, traveler health and effects, pack, snake positions and health, visible ice, spent trap and cooldown. Resaving preserved the checked trap, puddle, flask and snake records. These checks make no claim about the lifetime of every terrain coating. Live rolls can change damage and the direction of a slip.

A separate copy of the traveler's regular save continued at 24337 with 11/43 HP and 32 inventory records. Resaving retained the zone, location, drams, tracked item counts, temper counts and three existing elemental properties. All four original save file hashes matched before and after.

## Checks and limits

Sixteen new tests reproduced the missing preview. Review and two further comparisons caught three more failures. A farmer could disappear behind a count, and both spells that affect open ground called an entire direction blocked when a usable tile preceded the wall. The first focused gameplay run passed 1,638 of 1,638, including all 19 earlier failures. Tests include all eight directions, visibility gaps, a moving or removed target, a large footprint, an invisible barrier, changing ability availability, the last in-range tile, no path recorded during aim and casts against a solid first tile.

A separate, wider check found the visual catalog test expected 49 castable spells and discovered 51. The initial combined run passed 346 of 347. The same test failed in a separate run against the unchanged files from 6cac6234f, with 35 of 36 passing. The two additional registered spells are Caustic Draw and Caustic Trail. Neither has an entry in SpellVisuals.json. Their art and the catalog check are unchanged. The final gameplay selection excluded the two catalog tests. The catalog failure remains open.

Four more checks reproduced the interrupted names in the two kinds of spell preview and the incorrect “You lays” message. The final 419 checks all passed, including all 23 cases which had failed during development. Of these 419, 364 overlap the prior gameplay run. Independent source review covered the handling of crowds, solid boundaries, hidden contacts and the final wording. An independent review of the recorded play confirmed which snake triggered the trap in each branch and checked both short names in Sill.

Local evidence is in ~/coo-verification/runs/CombatLine20261216. The private Apple silicon player was built with Unity 6000.3.4f1, with four warnings and no errors. The five pictures show the final private build. The crowded sidebar and hidden-contact cases were exercised in tests. The public Mac app was not replaced. Physical controller, Intel, Steam Deck and the complete game suite were outside this check.
