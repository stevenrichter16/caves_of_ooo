# What the wicket told the traveler

The original seed-64 store already had two entrances and a stocked cache. In the compiled pre-change game at `da246b6ad`, the player stood at (31, 1), where a wall at (31, 2) hid the front wicket at (33, 4). The original wicket cell was both unexplored and out of view. Examine described close-set stone and small chips. The new test failed because it expected a taut wire. In the updated game, reading the visible wall at that same fork described the taut wire and raised arm, explained what makes the arm fall, and named the direction of each entrance. Opening the reader left both the current tick and the player’s energy unchanged. [Before, one expected failure](controlled-before.xml.gz) · [After, twelve passing cases](controlled-after.xml.gz)

## Four approaches to one cache

These are measurements from the compiled gameplay fixture. Each branch begins at the outside fork in `Overworld.11.11.0`. Within each condition, both branches load the same compressed game save. The safe response to the raised arm was to take the service route. When the arm had dropped, following the shorter front route kept both the traveler’s health and the extra walking time.

| Words read at fork | Entrance taken | Paid moves to reach cache | Ticks through taking all goods | Original spike damage | Additional ticks to withdraw to fork |
| --- | --- | ---: | ---: | ---: | ---: |
| Taut wire, arm high | Service | 13 | 147 | 0 | 90 |
| Taut wire, arm high | Front | 7 | 80 | 12 | 70 |
| Arm dropped, wire loose | Front | 7 | 80 | 0 | 70 |
| Arm dropped, wire loose | Service | 13 | 147 | 0 | 90 |

Taking the goods added one action to every branch. The service traveler gripped the actual 60-weight fallen beam, pulled twice at reduced speed, and released it clear of the entrance. Those two moves used 27 ticks together. Grip and release were free. Through pickup, taking service therefore cost 67 extra ticks in this controlled run. An armed-front traveler could knowingly spend health to save time. Once the original mechanism had fired, the same front crossing lost no health to it. Other creatures and newly placed hazards could still change a trip. [Four route traces](controlled-after.xml.gz)

Every branch emptied the same finite cache of one healing tonic, two salvaged timber, one fire moss, and two gold coins worth ten drams. Repeating a take yielded nothing. The traveler who took the armed front returned to the fork carrying the same goods at 28 of 40 HP. After saving and loading that result, they used the tonic they had just recovered. Ten further ticks brought this traveler back to 40 HP and left one fewer bottle. The healing roll and other naturally generated cache contents can vary. [Collection, withdrawal and treatment](controlled-after.xml.gz)

## What was controlled

The fixture generated the actual yard and its owners, placed an ordinary player at the decision point, and scheduled only that player for the measured routes. To establish the second condition, it positioned a **generated magpie** just outside the wicket before saving the armed state. From that save the fixture directed the bird’s real movement onto the original spike. Its 6 HP fell to zero and the spike disappeared. The spent-state save retained the result. The fixture chose the bird’s position and movement, so this part measures a controlled crossing. The fixture supplied no cache items, beam, or trap for the four routes. Both states in the comparison use the same load, body, and clock at the fork. [Setup and damage output](controlled-after.xml.gz)

Route selection used the words from the player’s Examine document. The fixture knew the map, used eight-direction shortest paths between the stated waypoints, and reloaded after each withdrawal to check the gate and physical possessions. It used the production movement, hauling, inventory and turn systems. Whether an unfamiliar player would notice the marker on screen requires observation of someone playing. Native keyboard evidence is recorded separately in the campaign.

## Checks on the limits of the clue

- After walking out of view, a previously explored wall could not supply an Examine document while the original spike fired. Saving and loading preserved the fog. Walking back into view exposed the dropped arm.
- A genuine jam spent one supplied piece of timber. The reader reported the wedge after saving and loading. Crossing the jammed original did no damage.
- Removing the untouched spike, moving it, or replacing it with another spike gave a disconnected reading. Moving the original wall also disconnected it. An ordinary replacement wall lacked the original reading.
- A separate pressure plate could share the armed original’s tile without moving its arm. After the original had fired, a separate spike on the approach still hurt the player. Adding a new spike directly on the old gate also left the original dropped reading truthful and dealt its own damage. The dropped arm records the firing of the original device.
- A controlled two-cell creature tripped the original spike when its leading cell reached the wicket, while its anchor stayed outside.
- A compressed v34 save whose yard was still unvisited generated the earlier unmarked wall with its original spike and beam. Saving and visiting that yard again preserved the same original trigger. [Focused cases and assertions](controlled-after.xml.gz)
