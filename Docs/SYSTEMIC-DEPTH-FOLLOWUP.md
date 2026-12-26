# Seeing the consequences of an experiment

Follow-up to [Systemic depth](SYSTEMIC-DEPTH.md) on `claude/systemic-depth`, based on `2460601290a95066366d97f5d742729208200d5f`. Some of the ground, hearth and rite cases adapt earlier work on the separate investigation branch, particularly `a35770683`, `7c2cc2998`, `d2058819f`, `734970e37`, `9bcd48563`, `0cedf9749` and `2c9e57806`. No study recordings or campaign journals belong in this change.

## What changed for the player

- Wet metal can amplify an incoming shock once. A live object carries its remaining four-hop budget through save and load. A separate ground reaction can still catch someone standing on the path later. Copper on a bridge stays on its deck.
- A damaging spell, rite or harmful tonic asks before risking a visible non-hostile creature. Declining costs no turn, cooldown, flask or ink. Confirmation rechecks the action and the people in reach. The warning concerns the immediate, visible area. A future fire, a secondary electrical path or an unseen occupant can still be dangerous. Ordinary thrown objects retain their aiming preview.
- A jet wets the ground even where no creature stands. Jet Blast and Drench Lob can moisten exposed growing roots for up to ten rounds. A jet cools eligible player fires. Kindle lights suitable fuel and says when the coals have none. A diagonal spray checks the space between its expanding edges. Ground-bound casts refuse a cast from a walkway before payment. Same-level projectiles still work.
- First sight of a reaction earns one discovery. Seeing it actually hurt or freeze a creature can refine the same note. A visible puddle with a concealed or immune occupant supplies no evidence of a shock. One wave with several such tiles yields one notice. Existing saves retain discoveries and can acquire the stronger wording through observation.
- Look no longer assumes every waiting snake is waiting for you. An opaque wall now blocks the nearby flame check for animal avoidance and night spotting.
- At Sill, a keeper can tell you when an ordinary dried-meat sale fills the real shortfall while the third rabbit can still be spared. This is a statement about the current stock. Later trading can change it. Selling while signed up for a delivery leaves the promise open and the receipt says how to finish it.

## Short review cycle

Before changing a rule, name the observation the player should be able to make. Try the nearest counterexample, including cover, another floor, hidden targets, a failed payment or an already satisfied need. Use the real command and check its cost and consequence together. Inspect the resulting words at gameplay scale. Stop once the observation and counterexample are covered. Reconsider the scope only when a new failure changes what the player can infer or do.

### A field check that changed the design

In an isolated Mac player, a Stormcaller aimed Arc Bolt north at the well steward. Cancelling left the game at tick 10 with the ability ready. Farther west, the character saved at (25, 7) with 40 HP. A marlback scrabbler was three cells west. A bush occupied the intervening shot. All three paths below began from that position in the first build.

| Approach | Observed consequence |
| --- | --- |
| Close and attack with the dagger | The scrabbler died. The character had 17 HP left. |
| Arc Bolt immediately | The bush took the hit. The scrabbler advanced. This comparison stopped after the cast. |
| Jet Blast west, then Arc Bolt west, close and finish with the dagger | The bolt hit the bush. Charge spread through the water to the scrabbler, costing it 5 HP immediately, then 2 HP on its next shock tick and a turn to stun. The character finished at 40 HP. |

That last path originally said only that the jet sprayed ahead. The first empty tile and the occupied one also announced the same discovery twice. The follow-up reports the remaining visible water and combines the observations. This encounter already rewarded setting up the ground. Rolls and turns differed across paths, so the HP difference is an example of play, not a balance estimate. No change to melee damage, enemy health, torch duration, rest healing or spawn density follows from it.

### Boundaries

Surface ice can protect a crop from fire. Soil moisture has its own growth clock. Freezing that clock, changing off-screen growth, expanding gear durability and adding new enemies would each require their own design evidence. The field check also saw a villager die during a separate fight near the start. Check how often a new character can perceive and intervene before adjusting that encounter.

## Verification on 26 December 2026

Unity 6000.3.4f1, isolated Edit Mode copies and a separate keyboard-driven Mac player. The final player replay showed water on four tiles from the jet. The subsequent bolt produced one discovery and one award of 5 XP. A second approach to the well confirmed that cancelling the steward warning and then casting at a hostile in the opposite direction spent only the hostile cast.

The completed runs cover 3,921 distinct passing cases, using the last result per full test name. The broad run had 3,905 cases. Eight assertions in two new tests needed corrections. The cone preview requires actors with physical presence, and the rain message can be followed by a practice notice. Only those tests changed after that run. The final focused pass was 504 of 504 and covered all eight. A separate run added 16 passing Sill cases. The initial all-town freight run was stopped early and is excluded. This is targeted coverage.

Useful entry points for another review in Edit Mode include `ElectrifiedConductorTests`, `WorldLessonsTests`, `CreatureHabitTests`, `FireAndLightTests`, `AdjacentAttackConfirmationTests`, `ThrowCursorInputTests`, `ConeTargetingTests`, `CropWateringTests`, `FiniteHearthCoolingTests` and the `SillMeat`, `SillKeeperReads` and `SillProvisionerRecognizes` cases in `TradeFoundingTests`. The Sill checks used controlled trade situations. The Mac gameplay check covered the village, warnings and electrical encounter.
