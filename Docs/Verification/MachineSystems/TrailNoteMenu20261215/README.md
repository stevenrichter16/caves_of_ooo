# Seven notes, one trail menu

On the upper landing in Overworld.12.3.1, I checked the loose stone northeast of the traveler. Examine already called the rubble terrain. Walking on it cost one action. G said there was nothing to pick up and cost nothing. There are 155 rubble floors on this level and 157 one level down. Breaking walls can also create rubble. Treating every piece of the floor as a free supply of grit would crowd out actual bank gravel. The [Sill deposit](../SillGravelSieve20261128/README.md) already has its own finite material and a choice of gathering methods. I left the floor alone.

Standing there revealed a different problem. Seven consecutive silver-sand actions came before pouring and scattering grit on every clear tile. The player first decides whether to leave a note. The particular direction only matters after that choice.

C underfoot now shows **mark trail (1 silver sand) >>**. It opens the four directions and three personal notes. The words describe the traveler's message, without revealing what the cave contains. The pack still lists all seven directly. This costs a frequent marker one extra selection from C and saves six rows for everyone else. Blocked ground keeps one explanation without a submenu. The marking rule and the price are unchanged.

![One trail entry leaves Pour and Scatter grit in view.](1-underfoot.png)
![Choose the note and see what it costs before paying.](2-messages.png)
![After Continue, read the Exit note from the nearby stairs or brush it away.](3-return-mark.png)

## In the cave

- I used the same saved stairs at tick 9400, moved northeast from (40,12) onto rubble at (41,11) and opened C underfoot. Before the change there were ten actions including Examine. The same player now sees four. **Pour** and **Scatter grit** stayed accessible. I did not execute those two here.
- Open, Back and cancel preserved tick 9410 and silver sand 10241. Choosing **exit** spent exactly that one measure and produced the personal mark 72085 at 9420. Starting again and selecting Exit from the pack gave the same outcome.
- A fresh Continue kept mark 72085 on the same square. I stepped back to the stairs, read the mark to the northeast at 9430 and brushed it away. At 9440 there was no mark and no refunded sand.
- On the original camp square occupied by a torch, the direct unavailable row remained visible. Back kept tick 7550 and the silver sand. The earlier [blocked-ground comparison](../SandTrail20261215/README.md) covers the specific refusal.
- The cave comparison used the retained expedition with its own sand. No new supplies were added. This verifies the menu and the player's message. It says nothing about where a real exit lies.

## Verification

Eight native cases failed before grouping and 73 controls passed. The final 615 focused EditMode cases passed. They include all seven notes, cancellation and stale commands, the source of payment across two personally marked stacks, moving the actor or blocking the floor, and 132 fire and cooking checks. Only **exit** was placed in this live comparison. Independent design, source and recorded play reviews found no remaining blocker. A choice of message should be labeled by what it leaves in the world. Naming every row after the material would have hidden all seven choices.

Private GameBootstrap Mac player on Apple M5, Unity 6000.3.4f1. The private build completed with four warnings. A separate copy of the traveler matched tick 24337, position, 11/43 HP, 705 drams, the 32 carried entries and all three tracked temper effects after Continue and resave. Four normal save and backup hashes matched. No public package, full regression, frame-time, Intel, Deck or controller claim.

See `~/coo-verification/runs/PerchFieldSalt20261215/cave-landing.log` and `~/coo-verification/runs/TrailNoteMenu20261215` for red.xml, trial.xml, trial-build.log, trail-live.log, trial-save-compatibility.json and the recorded keyboard branches. Gallery sheet 87.
