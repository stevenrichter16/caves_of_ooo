# When the first reply ends the fight

**Morrowfast, December 16.** Two sari-snakes closed on a bleeding traveler. The one south had four HP. The one southeast had fourteen and was soaked. After an ordinary miss, could the traveler tell which one was still a threat?

## A real purchase and a real mistake

We used the earned encounter at (59,9), turn 3610. The unmodified character had 18/44 HP, four skill points and Rejoinder. In the Skills screen we bought Pyromancy, Scorch Retort, Cryomancy and Frost Retort for one point apiece. We saved with all four purchases, then waited once. The south snake missed. Rejoinder took its last four HP, killed it and granted 21 XP. **After the award, the old log said that both flames and frost struck the snake.** Neither could take any more health. The southeast snake was still alive. A separate Wait before learning those powers showed the ordinary Rejoinder outcome.

The other useful comparison was a survivor. With complete heat resistance the southeast snake took three damage from cold. Without resistance it could lose six to two replies. The old text described both as successes and omitted the direction. A player comparing a new skill with a familiar one could easily conclude that both were equally useful.

## Choice

A traveler who just learned a passive needs to recognize its name. A practiced player needs to distinguish the two nearby creatures. A witness should only learn what was visible. A generic line after each skill got the order wrong. Suppressing later reactions on every miss would remove legitimate combinations. We kept the existing miss trigger and skill order. Each of the four responses now checks that both participants are alive, takes the same view of the scene as a direct hit, and reports the actual HP taken at the moment it changes. Zero damage is explicit without guessing which protection prevented it.

A false second strike, an extra reward, a name disclosed through cover or a lost second hit on a survivor would disprove this change. The design review singled out the difference between three listed damage and actual loss. The source review checked the shared path, direction, hidden participants and lethal order. We added controls for a veto and for a reaction that defeats the source during damage.

## After the change

At 3610, we loaded the old save with both learned responses in the updated player. Each Wait ended at 3620. The same scene can play out in several ways.

- **Both snakes missed.** The first south miss triggered Scorch for three and Frost for the last one. Death and a single 21 XP award followed. The remaining snake missed too. Rejoinder took six of its 14 HP, then fire and frost took three apiece. It survived at two HP. The first exchange had scrolled off the screenshot. The lines in order were “Your Scorch Retort hits sari-snake (south) for 3 damage!”, “Your Frost Retort hits sari-snake (south) for 1 damage!”, “sari-snake (south) is killed by you!” and “You gain 21 XP.”
- **Both snakes hit.** In two other ordinary retries neither retort activated. The player ended at seven and twelve HP respectively.
- **Controlled comparisons.** Against the southeast snake, Scorch reported no damage through full heat resistance, then Frost took three, leaving 11. Frost then Scorch against a susceptible snake left eight. So did Shock then Acid. The one-HP south snake did not attack in those trials. They do not prove a first-reply kill.
- **Earlier response.** The seventh ordinary retry reproduced the original event. The south snake missed. Rejoinder took its last four HP. One death, one 21 XP award and no further reply followed. The southeast snake stayed at 14 HP, hit for three, and bleeding cost the traveler one more HP. Both purchases, the survivor, the player’s 14 HP and the single reward line remained after Continue at 3620. The player’s health differed from the old fight because of the rolls.

Independent gameplay review compared the old kill, the two new ordinary outcomes and the controlled damage. The reviewer separately confirmed the exact Rejoinder comparison and the surviving snake after Continue.

![Frost Retort learned from the Skills screen. The traveler spent the last of four earned points.](1-learned.png)
![Before the fix, Rejoinder earned the kill and then both effects claimed another hit.](2-result.png)
![Same miss and lethal Rejoinder. The reward is followed by the other snake’s action, with no extra retorts.](3-result.png)
![After the first death, the other snake misses. Rejoinder and both elements hit the survivor.](4-result.png)
![Controlled heat immunity. Fire deals no damage. Frost deals three to the same southeast snake.](5-result.png)

## Verification and boundaries

The first 29 new EditMode checks failed against the old messages. The first broader run passed 705 of 706. The failed test had marked the neighbors visible without marking their tiles explored. The scene now represents two known neighbors. The final run passed 708 of 708, including 31 new cases. Coverage includes all four elements, partial and full resistance, stale and defeated participants, overkill, both reply orders, a concealed source, a concealed target, duplicate names, a veto and a reflected hit. No change to the ordinary cost, hit chance or skill point price.

Seven fresh Continue comparisons covered four paid-skill fights and three controls. Each matched time, player HP, visible actors and positions, surviving snakes and HP, skills in order, SP, equipment and the carried item ledger. Reopening a separate copy of the personal slot preserved its recorded turn, health, location, currency, inventory and tempered-item effects. All four original file hashes matched.

The game ran in a private Mac build with ordinary controls through GameBootstrap. The controlled variants changed the passive set, removed Rejoinder, raised dodge and gave the south snake one HP. The heat control added full heat resistance to the southeast snake. They were separate from the four earned purchases. Hidden actors, reflection and cancellation of damage were tested natively. No public package, Deck test or whole-game regression. Local raw logs and captures are in `~/coo-verification/runs/CombatRetort20261216`.
