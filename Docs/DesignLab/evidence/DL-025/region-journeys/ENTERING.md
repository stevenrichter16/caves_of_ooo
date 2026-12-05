# Entering the cell you just inspected

An unfamiliar simulated traveler began in regional Look with the cyan outline on the mixed river and fields west of Gantry. The amber traveler was still in town. Gameplay `f22df4298`, 1024 × 768 native game area. The full window PNG is 1024 × 824 including its title bar. The brief asked them to visit the place they were looking at. They received no control hint or coordinates from the coordinator. The same town save and game resolution are reserved for the revised wording. [Starting frame](narrow-look/view-004.png) · [Exact directions, inputs and reactions](narrow-look/PLAYER.txt)

The traveler correctly read cyan as the inspected place and amber as their position. Esc returned to Gantry. They moved one cell left and compared the full terrain list to the one they had seen in Look. Then the sidebar led them astray. “The sidebar says D enters my cell, so I expect D to put me on the ground.” D moved them east, back into Gantry. They recovered by moving west again and trying Shift+period. On the ground they recognized the rows and the water and stopped on the grass at turn 190. [Occupied countryside cell](narrow-look/view-006.png) · [Back in Gantry after D](narrow-look/view-007.png) · [Recovered ground](narrow-look/view-009.png)

The pixel font made the adjacent left bracket and greater-than sign resemble a capital D. D is a valid movement key. The candidate prints **[Shift+period] Enter your cell** on all three keyboard charts and spells out the physical key in help. The longer help retains the familiar greater-than symbol in parentheses. Movement and save data use their previous rules. Changing the whole font or remapping D would affect many other actions. The revision changes one recurring instruction. [Source change](https://github.com/stevenrichter16/caves_of_ooo/commit/3fb946e403c39ff6d05b46438246849e29c9cf98)

On `3fb946e40` a different unfamiliar traveler received the identical purpose, starting selection, profile and viewport. They read cyan and amber correctly, pressed Esc, stepped left and saw “Ground: uncharted.” Their first attempt to enter the cell was Shift+period. The game took them onto grass between crop rows and water. Both participants first sent the spelling `escape` to the test keyboard wrapper, which accepts `esc`. This was a wrapper input error. Only the earlier participant pressed an in-game movement key when intending to descend. [Revised travel hint](narrow-words/view-006.png) · [Ground](narrow-words/view-007.png) · [Player inputs](narrow-words/PLAYER.txt)

The first traveler reached the same western field on turn 190. The second reached it on turn 150 from the same turn-110 start. The difference is the two extra overland moves.

Both called the target [8,8] while looking at the narrow chart. The saved zone actually lies at [6,8]. They successfully used position, colors and the terrain list to recover it. A task that genuinely depends on reading a coordinate would answer a different question.

The builder continued the revised-label save inside the same 1024 × 768 standalone window. The shared physical key stayed visible in regional, compact and full-terrain travel. Looking east selected Gantry while the traveler stayed in the field. Esc and Shift+period descended into the previously visited field again. [Regional](entry-modes/view-001.png) · [Compact](entry-modes/view-002.png) · [Full terrain](entry-modes/view-003.png) · [Different Look target](entry-modes/view-005.png) · [Actual descent](entry-modes/view-007.png)

**Preserve** the amber/cyan distinction and the full terrain list. They let this player identify the right destination and recover after a wrong move.

**Problem** The old label cost a chart turn and temporarily put the player back in town.

**Next check** Observe the same labeling during a full outing from Gantry, including after a fresh Continue. The narrow comparison established correct first use by one different reader.
