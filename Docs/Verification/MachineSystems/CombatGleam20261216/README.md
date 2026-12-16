# Ward Gleam at North Works

## What should I do before the next hit?

The traveler has acid on them, charred leather armor, a charred torch in the pack and two sari-snakes nearby. Ward Gleam cleared charring from the armor. Nothing in the log said so. The traveler took 5 acid damage. In the same encounter with only the traveler corroding, the spell said “Nothing to cleanse.”

A learner needs to know which things count before spending a skill point. An equipped traveler needs to know what changed before the next attack. A traveler with no affected equipment should be able to decline the cast for free and find the personal rinse. Giving the spell a new personal cure would change that decision. Asking players to inspect every item afterward would make the decision harder.

The skill and book now say the spell affects equipped gear. A successful cast names the actual marks removed from the player's gear, once each. A free refusal names the equipment boundary. If the ordinary rinse recognizes remaining acid or corrosion, the log names **Rinse acid** and its two-water cost. This is advice, with no automatic water use or claim that water is available. The spell never promises to mend damage or extinguish fire.

## Controlled comparison

The private Mac player loaded an isolated North Works encounter at tick 3820, with 29/43 HP. The skill and conditions were supplied for the comparison. Each cast used the real hotbar, turn flow, log and enemy actions. The existing spring trap and snake reactions were left active. Damage varies between runs.

- **Worn and packed.** Leather armor accepted Charred and its combustibility went from 0.4 to 0.12. The spell restored 0.4. The packed torch stayed charred at 0.27. Personal corrosion remained. A buckler and a cudgel that rejected charring were useful negative controls.
- **More than one effect.** Corrosion on a held dagger and on the armor produced separate messages. Charring on the same armor had its own removal. A steel dagger did not accept charring.
- **No eligible item.** Clean gear, a marked spare alone and personal exposure alone warrant no turn or cooldown. The hint distinguishes personal exposure from an unaffected wearer.
- **Privacy.** Native cases exercise two marks on the same equipped item, with and without a player owner. Another wearer's items are never named by this spell.

The first six new cases failed before the change. An additional comparison caught two failures in five controls. Liquid acid alone did not get guidance, and a traveler with oil on their skin and ongoing corrosion was incorrectly described as coated in acid. The hint now uses the same exposure check as the real rinse. The final 586 focused EditMode cases passed, including both the standard and Quillhold loan grimoire. The mutation name in data has no separate implementation to count here.

## Results in the final private player

| Initial condition | Result after using the hotbar | Tick | Cooldown remaining |
| --- | --- | ---: | ---: |
| Personal corrosion, charred armor and packed torch | Armor cleared. The torch and personal corrosion remained. The traveler took 5 acid damage. | 3830 | 14 |
| 21 measures of liquid acid on the traveler | Free refusal with rinse hint. All 21 measures remained. | 3820 | 0 |
| Personal corrosion without a liquid coating | Free refusal with rinse hint. Corrosion remained. | 3820 | 0 |
| Corroding dagger, corroding and charred armor, packed charred torch | Three marks cleared with one line each. The torch was unchanged. | 3830 | 14 |
| Charred torch in the pack alone | Free refusal without a rinse hint. | 3820 | 0 |
| Clean wearer and gear | Free refusal without a rinse hint. | 3820 | 0 |

The rinse itself was not repeated in this branch. In the [Morrowfast comparison](../CombatAcid20261216/README.md), waiting cost four HP. Rinsing used two water and prevented that loss, while leaving the traveler wet and still rooted. Equipment care and personal treatment solve different problems.

Independent design review caught the need to test charring by itself. Source review distinguished a liquid film from direct corrosion. Gameplay review matched all the final marks, personal damage, time costs and visible results against the private Mac evidence. No public package or full regression was run.

Fresh Continue in five private launches matched the mixed, film-only, corrosion-only, multiple-mark and packed-spare outcomes. The comparisons covered zone, position, time, HP, visible enemies, pack, personal marks and liquid amount, equipment identities, marks, combustibility, ability ID, hotbar slot and cooldown. An additional copy of the traveler retained turn 24,337, 11/43 HP, 705 drams, 32 inventory entries and three effects on the tempered short sword. The four original save and backup files matched their pre-test hashes.

Three additional launches tested how a traveler learns the spell. Using supplied items, the traveler chose Read in Inventory on the ordinary grimoire and then, on another branch, on the Quillhold loan copy. On a third branch the traveler used supplied skill points to buy Spellcraft and Ward Gleam for one point each. All three put the skill on hotbar slot 4 in this save. Each cast cleared the equipped armor, left the spare torch charred and reached tick 3830 with 14 turns of recovery left. Finding, earning and returning the books were outside this test.

## Screenshots

Before the change, no message explained what the successful spell had changed.

![Silent gear recovery](1-before.png)

The same situation now shows the item and the personal rinse before the enemies act.

![Leather armor cleared while personal corrosion remains](2-after.png)

The refusal for clean equipment points to the separate personal treatment.

![Free refusal and water cost](3-personal.png)

Two corrosion effects and one charred mark are reported separately.

![Three marks cleared with a single cast](4-gear.png)

The skill card explains the choice before purchase.

![Ward Gleam in the field manual](5-manual.png)
