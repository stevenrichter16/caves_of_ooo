# Which skill fits this opening?

At Morrowfast one sari-snake has lost ten HP. Another is visibly Soaked. Neither fact alone grants Shank its extra penetration. The previous tooltip offered examples of negative effects but no way to tell whether these two common situations qualified. Flurry promised three stacks of effects from one use.

The first comparison is in [the preceding encounter](../CombatReply20261216/README.md). In one turn Flurry missed twice, then landed a hit. Shank against a soaked target and Shank against a bleeding, confused target each spent one action. Neither damage roll establishes the size of the bonus. We checked the condition flags and count separately. Wetness is general. Bleeding has the negative flag, and applying it again can strengthen an existing bleed. A second application does not create a second count.

## Decision

A new player can read a positive example beside two exceptions. A returning player can still use the same hotkey without another prompt. The equipment requirement stays in view. Both entries rely on the existing live range and cooldown lines. The common range reader now says “1 cell” and keeps “6 cells” for an ability with longer range. Displaying a count from every effect on an enemy could reveal hidden information, so the descriptions use examples drawn from actual play.

## Verification

M opens Abilities and D opens Details. Both entries fit in the same view. Esc returned to the selected row. Reading both, closing the menu and cancelling Flurry all left tick 3610 and 18/44 HP unchanged. The committed south cast killed its target with the first hit. The remaining snake missed and took a separate Rejoinder. Continued play showed tick 3620, 15/44 HP, and 34 turns remaining on the 35-turn cooldown. This contrasts with the earlier three-attempt sequence.

A copy of the personal save round-tripped at 24337 with 11/43 HP, 705 drams, 32 pack entries and three temper effects. The original four files matched their saved hashes.

The two description checks failed on the previous content. Both entries also reproduced the singular range error. The native condition check verified that missing HP, wetness and two applications of bleeding contribute zero, zero and one respectively. All 247 focused checks then passed. They include the shared unlearned and learned readers, the plural range control, combat and hotbar tests. This was a private Mac check using ordinary keyboard input and a separate save copy. No new public build or full regression is claimed.

The local evidence is in `~/coo-verification/runs/CombatSkillTerms20261216`. The earlier encounter comparisons are in `~/coo-verification/runs/CombatReply20261216/next-skill.log`. The useful distinction for the next check is that an attempt, a hit and a lasting condition are different things. A player should be able to tell which one is guaranteed.

![The old description promised three stacks and listed the same cooldown twice.](1-flurry.png)
![The revised entry explains that each attempt can miss.](2-flurry.png)
![The revised entry distinguishes bleeding from missing HP and Soaked.](3-shank.png)
![After Continue, the description and remaining cooldown appear together.](4-after.png)
