# Finding nearby ingredients

December 16, 2026 · Sill (40,12) · Private Mac player

Should a traveler leave camp for more clay when they already own some in the box to the west? A new arrival needs the location. A returning traveler may recognize a label. A traveler at the carrying limit needs to know if the box itself can finish the job.

The pack remains the only source for the ordinary Make button. Nearby supplies are a separate count. The first box with a working action takes precedence. Details lists alternatives. A green pack total for supplies elsewhere would make a promise the pack cannot keep. Automatic withdrawal could spend the wrong stock. The useful test is following the hint with a full pack without dropping anything.

## Play

The traveler stood beside a bench, fire and personal box. The earlier controlled setup supplied a bench kit, box, spike, two fish, spare flask and one additional clay. See [the previous trial](../BenchBoxTools20261216/README.md). The traveler read the God Recipe Book through the inventory on the normal and weight-limited branches.

- [Before](01-before.png) the known condenser recipe suggested gathering supplies with both inputs in the box. Taking only the spike left a message saying the player had zero clay. Taking both worked.
- [Split](02-split.png) the same condenser now distinguishes a carried spike from two stored clay. F1 gave the same location. Both ingredients carried removed the hint. Moving stock used ordinary pickup and cost time, so these are different states on the same branch.
- [At box](03-tools.png) the hearth nozzle showed the west box, one spike and two fire clay. Enter gave directions and kept tick 4310.
- [At the box](04-choice.png) the player confirmed the stored result via C, west. One turn made a hearth nozzle. Nearby snakes acted during the turn.
- [Fresh Continue](05-reloaded.png) at 4320 found the same box, one nozzle, both fish and the full water flask. Neither the spike nor any clay remained. The controlled hard limit stayed 19/19 lb.

On the earlier save the two separate clay lots failed the stacking rule. The saved values matched apart from identity and the location of the passive Commerce Part. Neither carried an origin stamp. Normalizing just that position on a temporary copy preserves the actual price, the order of active Parts and all existing label, payload and provenance constraints. The old unmerged lots now pay together.

## Scope

The eight single-tool cold-work recipes use the existing material plan and destination checks. Previewing never gathers a world action list or replaces an outstanding quote. Split sources remain separate. No save format change. A trial that implied a combined payment, revealed private stock or replaced a live choice would fail this design.

The 27 added tests failed before implementation following fixture correction. Focused EditMode run on Apple M5 and Unity 6000.3.4f1 passed 1,222 in 61.63 seconds with one opt-in generator skipped. Private Mac build succeeded with four warnings. Independent review covered design, implementation and play. The private keyboard pass did not cover physical controllers, Intel, frame times, the full regression or a public rebuild. The original saved files retained their four hashes. A separate copy continued and saved at 24337 with 11/43 HP, 32 inventory entries, worn gear and all three short-sword effects intact.

The screenshot header uses the 240 lb soft threshold while the box enforces the 19 lb test limit. The generic Make prompt gives directions for the box. Both labels need clarification in the following Craft with work. The split-stock nudge also needs to avoid suggesting that transferring items satisfies an absent station. Private evidence is under `~/coo-verification/runs/CampRecipeHints20261216`, including base.log, check-red.xml, hints2.xml, results and the isolated saves.
