# What took the last few HP?

At North Works, the traveler saw a sari-snake drop to 4 HP, die and give 42 XP. [The previous charge](../CombatCharge20261216/3-report.png) explained the last four points only after the reputation messages. Could the player tell which hit finished the fight or whether it was worth creating a flank?

## What changed

An ordinary hit, a skill bonus, bleeding and a reply can all happen in one turn. Combining them into one number would obscure the difference. The game now reports health lost when each hit takes effect. Nothing is added for an uncommitted bonus. Death, a reaction or a later heal cannot change that line. The existing net change in HP still drives the existing skill and equipment callbacks.

Each skill checks its own visible contact. Hidden targets get no bonus report. Reports about a visible victim of a hidden attack omit the skill name. The two material bonuses, Pale-Salt and Choir-Iron, use the same contact rule and retain their player-only reporting restriction. An observer can see a large creature's exposed edge even if the anchor is hidden. A visible flag alone on an unexplored cell is insufficient.

## Play comparisons

The private Mac player reopened the earlier ArmedWater checkpoint at (40,12) with the trap east of the traveler. The traveler previously bought Cudgel and Charging Strike and had one earned point left. Separate branches spent it in the Skills screen on Backstab, Ground Pound or Slam. The driver supplied a Cudgel for the corresponding skills and placed the second existing snake for the two-body comparisons. Backstab used the traveler's original gear. Neither enemy's HP nor the rolls were forced. The tests used hotbar keys, directions and the world log. Each action moved tick 3820 to 3830.

- **Before.** A flanked snake lost 12 of its 14 HP on the first hit. The player then saw death, 42 XP, reputation changes and a claim of 12 more damage. The first trial missed. The second demonstrated the problem.
- **After.** Backstab hit for 8. The log showed 6 HP remaining, then exactly 6 extra Backstab damage, then death and 42 XP once. Five additional attempts were needed to capture a lethal bonus. Other rolls included a miss and two kills on the initial hit.
- **Different finishing blows.** One flanked attack dealt 6 plus 6. The next 2 came from bleeding. In the unflanked comparison the initial hit dealt 7 and a later Rejoinder took the last 7. There was no Backstab bonus. A northward charge dealt 9 plus 4, leaving the first snake alive with 1 HP. The second one then triggered the trap.
- **Slam.** Previously the log called the second snake a wall. The new message named another sari-snake. The obstructing snake lost 4 HP and the pushed snake lost 5, leaving 10 and 9 respectively. The two loss lines still use the same species name. The player may need to inspect survivors to match each amount to a body.
- **Ground Pound.** Two neighboring snakes lost 3 and 2 HP. Each loss was visible before the corresponding stun. The old log listed stuns and omitted the damage. The first snake moving away before the second hit left only one adjacent snake by the second report.

## Evidence and limits

![Before the fix the log claims 12 more after death despite only 2 HP remaining](1-report.png)
![After the fix the log shows 8 plus the last 6, then death and 42 XP](2-report.png)
![In another fight bleeding takes the last 2 HP](3-report.png)
![Two sari-snakes collide and take separate losses](4-report.png)
![Ground Pound shows two separate losses before their stuns](5-report.png)

The first native comparison had 14 failures among 56 cases. After the first fix, 912 focused checks passed. Review added four visibility failures and a missing collision message. All 1,012 final checks passed without skips, including 36 combinations of four skills and 20 eligible authored items. The item comparison normalized incoming amounts to isolate reporting. Other tests covered a veto with unrelated damage, post-hit healing, clamped lethal damage, hidden participants, visible footprint edges and both item enhancements. The healing test checks HP both at impact and after the later heal.

Six fresh Continue comparisons matched the recorded traveler, position, equipment, inventory, drams, clock, cooldowns, trap, and snake identities, locations, HP and frozen states. These covered the lethal bonus, the later bleed, the unflanked reply, the surviving charge, Slam and Ground Pound. After Ground Pound, the two subject lines came back in a different order. Comparing by identity preserved all fields. The first set of follow-up commands accidentally repeated an unrelated trap action. Those runs were excluded and all six comparisons used explicit saved branches.

A separate Continue and re-save of a copy of the original traveler matched tick 24337, location, 11/43 HP, drams, 32 inventory entries and all three temper effects. The four original save files matched their recorded hashes.

Independent design and source review challenged visibility and the separation of damage reports from reaction accounting. Independent replay review checked the participants and timing. The Mac test build had four warnings and no errors. Apple M5, virtual controls, an isolated test app and selected encounters only. The two equipment bonuses were tested natively. No public build, Intel run, physical controller check, full regression or balance comparison is claimed. Check an actual concealed contact and a non-hostile in the path of a charge next.
