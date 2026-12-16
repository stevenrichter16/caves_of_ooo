# Can a glowmaw strike before it drops?

A traveler coming down the stairs at Overworld.12.3.2 walked 19 steps from (40,12) to (21,3). From there, L and three steps north in Look showed sandstone floor at (21,0). Escape and one real step north triggered the encounter. No actor, gear, effect or roll was supplied on this walk.

## The extra attack

On the old save, the creature’s ordinary brain ran before the part responsible for its ambush. While still invisible it moved from (21,0) to (22,1). On the next approach it missed, took 5 damage from Rejoinder and started bleeding. That message named it. Only then did it drop and attack again. A second counter left it at 5 of 14 HP.

![The old log shows an attack and Rejoinder, then the warning and a second attack.](1-before.png)

The ambush now uses the existing pending behavior check. This keeps the creature at its lure until the drop and gives it one attack action after revealing itself. That action still uses ordinary hand and reaction rules. On the final walk the traveler saw the drop first, then took 16 damage and lost 1 more HP to bleeding. A previous corrected attempt missed and drew a single counter. The natural rolls varied. No damage comparison relies on those rolls.

![Look at the actual hiding place shows sandstone floor.](2-look.png)

![The glowmaw has landed above the traveler. The log announces its drop before it hits.](3-reveal.png)

## When the traveler has cover

A second problem needed a separate comparison. Could a glowmaw land through an unbroken wall because there was empty floor behind the player? We restored the same approach at tick 9580 and returned the same creature to its original (21,0) perch. We set its random seed to 43. In each branch the player stepped from (21,3) to (21,2). For the wall we added sandstone on row 1 from x=18 through 23. For the gap we left out the block at (20,1).

| Passage | Previous landing | Current landing | Traveler HP before and after the fix |
| --- | --- | --- | --- |
| Open | (21,1) | (21,1) | 16 both times |
| Side opening | (20,1) | (20,1) | 16 both times |
| Sealed | (21,3), behind the traveler | Remains hidden at (21,0) | 16 then 27 |

The open and gap runs kept their first miss, 4 damage from Rejoinder and an 11 damage hit from the other hand. That second hand is a legal part of the same attack. The earlier hidden attack was a whole extra action.

![Before the fix the creature landed behind the traveler through a sealed divider.](4-through-wall.png)

![With the same wall in place the traveler now has 27 HP. The glowmaw remains above the wall.](5-blocked.png)

## Checks and limits

- First run had three failing cases and 20 passing controls. Independent review asked about peace, conversation and an occupied landing. Those three additional cases failed before the guards changed. A sealed diagonal corner already passed. All 13 glowmaw cases passed in the final focused run of 471 passes, one optional generator skipped and no failures.
- The actor checks its short path to the landing instead of using sight of the traveler. Walls, closed doors and sealed diagonal corners block it. Solid objects and other creatures on the landing block it too. A temporary truce uses the normal goal clock. No new saved fields or part ordering requirements.
- Fresh Continue and a second save matched the player’s position, HP, pack and worn items plus the glowmaw’s identity, position, visibility, drop and lure on all four outcomes. After another wait it stayed hidden behind the wall. Previously revealed creatures did not ambush again. On the next ordinary enemy turn, the traveler survived with 7 HP in the gap trial and died in the open and natural trials. Both deaths left the prior private saves intact. The separate traveler copy matched at tick 24337 with 32 pack entries and seven worn items. Four original save and backup hashes matched.
- Independent design review challenged using sight to model a ceiling route. Independent source review checked both follow-up guards. Gameplay review covered the initial corrected walk and terrain comparisons. The final walk and controls were replayed after those guards. An opening the creature can use is a better test of physical access than line of sight alone.
- Private Apple silicon Mac player with keyboard input. The terrain comparisons were controlled. This does not test every cave, establish how noticeable the light is, or cover every hidden status message. No public build, full regression, Intel run or performance claim.
