# Which hand attacks first?

December 16, 2026 · Gleaners’ dispatch yard · Private Mac GameBootstrap

The traveler put a dagger in the right hand, removed the hatchet from the left and walked into an injured marlback scrabbler. The [old equipment screen](1-before.png) said the left hand was empty. That fist actually hit first for 2. A second roll let the dagger join in for another 2.

## The decision before the next move

The [equipment screen](2-roles.png) now shows the main swing, each other hand’s chance to swing, and any hand that only supports an item. The percentage is the chance to **attempt** an additional attack in ordinary melee. Accuracy still decides whether it lands. A torch or buckler can leave a natural attack available. A [supporting hand](5-support.png) cannot add a fist.

Automatic placement previews the destination. [Choose a slot](3-choose.png) lets the player see both outcomes before deciding. The replacement prompt keeps the destination, role, displaced item and time cost together. A traveler can keep the hatchet as the main attack, switch to the dagger or simply go on fighting with empty hands. Automatically promoting the last held item would change an existing choice and could change a deliberately unarmed build.

Combat and the preview now use the same hand selection and ordering. Previewing a placement projects every claimed and vacated slot without rolling, equipping, sending action events or altering the active attack list. The starting build reader also respects the first claimed hand of a two-handed item. Natural attacks on other body parts retain their separate continuation rule. Skill eligibility, damage, odds and time costs are unchanged.

## One encounter, different choices

The [earlier equipment run](../CombatGear20261216/README.md) supplied the earned starting positions. At tick 497 the traveler at (62,16) had 40/40 HP and the adjacent scrabbler to the east had 9/15. Each committed attack advanced to tick 507. Equipment changes alone kept the clock at 497. The numbers below are individual rolls. They establish which hands attempted a swing. They cannot measure its probability or rank loadouts.

| Choice | What happened | Traveler HP | Scrabbler HP |
| --- | --- | --- | --- |
| Both hands empty | Pointed north and pressed LB. “No visible enemy there.” Nothing changed. Pointed east and pressed LB. Left fist dealt 1. | 33 | 8 |
| Only the right dagger | Left fist dealt 1. The dagger did not join this time. | 33 | 8 |
| Auto-equip the dagger beside the hatchet | Left hatchet missed. | 35 | 9 |
| Choose left and click Replace | [Left dagger dealt 6, then right fist dealt 1.](4-contact.png) | 40 | 2 |
| Back out of replacement with the controller | Hatchet stayed on the left, dagger in the pack. No attack and still tick 497. | 40 | 9 |
| Torch left, other hand free | Directed LB east. Left fist dealt 2. | 37 | 7 |
| Buckler right, other hand free | Left fist dealt 1 and right fist dealt 1. | 40 | 7 |
| Buckler left, dagger right | Left fist missed. | 33 | 9 |
| Greatsword placed right first | One right-hand hit for 9. One death and 20 XP. | 40 | 0 |

The last four comparisons each supplied one ordinary item and its placement in an isolated branch. They test the equipped result. The other branches used previously earned gear and normal equipment controls. Keyboard movement or the indicated controller input resolved all attacks. No contact, hit, damage or secondary roll was forced. Input was injected through the private player's normal input handlers. The gamepad and mouse checks used virtual devices.

## Verification and limits

- Independent design, code and recorded play reviews checked the role wording, the shared rules and the encounter. The first focused run had 13 expected failures and 14 passing controls. Review raised a risk to non-hand natural attacks. A separate failing case reproduced it. The fix restricts ordinary hand collection to hands while keeping attached natural strikes eligible elsewhere.
- The final Unity EditMode selection passed 970 tests with no failures. The optional saved-part contract generator was skipped. All 28 initial checks passed. The test discovered 47 hand-equippable blueprints and compared both placements of each to the actual attack list after equipping. It also covered shared supports, displacement, a detached primary hand, both UI modes and modified swing chances.
- Fresh Continue in nine new processes retained the turn, position, health, visible actors, equipment identities, hand roles and pack. Each was saved again for comparison. The two-handed result retained a single item across both slots. No save format changed.
- A separate copy of the traveler’s existing save kept turn 24337, 11/43 HP, 705 drams, 32 inventory entries, seven worn items and all three temper effects. The four original save and backup files matched their starting hashes.
- Private Apple M5 player at 1280 × 800, Unity 6000.3.4f1. Build completed with four warnings and no errors. No fresh public package, Intel or Deck run, full regression or performance benchmark. Natural attack continuation on other anatomy was exercised in native tests. The field results cover this player body against one live enemy.
- Local records are in `~/coo-verification/runs/CombatHands20261216`. See `red.xml`, `extra-red.xml`, `final.xml`, the before and after cases, each `re-*/match.txt` and `rescue-final-save-compatibility.json`.

The useful check for a future change is whether someone can tell what will attack before choosing a hand. If the log disagrees with the displayed first swing or a support hand adds an attack, the preview has failed. Next, compare what an armed opponent drops on Disarm with what they can still use on their next turn.
