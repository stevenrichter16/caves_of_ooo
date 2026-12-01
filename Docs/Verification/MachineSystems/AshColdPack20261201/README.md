# Cool a hot surface without a false warning

The cold-pack and coating actions show a hostility warning when the
target has a brain that can react. Party and self-use already have
their own rules. The same owned brain governs the warning and the
action record.

## Old Mac comparison

The replay used the already-scraped bed of hot ash in the retained
Proofing Workshop, with its existing tools and raised health. No
extra salt or heat was supplied for this comparison. The old C menu
warned that a cold pack would provoke the ash. Choosing it at (47,4)
used one unit of Glacier Salt from stack 2183. At tick 2570 the ash's
temperature had fallen from 26.14 to −71.88 after ordinary upkeep.
The same ash still supplied steady heat, had three scale catches and
stood next to the same camp still. The carried two water remained.
[Old warning](old-ash-provokes.png)

## Revised Mac comparison

The same action now lists one item for the visible ash. F1 identifies
the same choice, and returning keeps it selected. One action again
used salt stack 2183 from eight to seven. The old and new saves agree
on the ash temperature, steady heat, three scale catches, adjacent
still and flask with two water. Fresh Continue kept the cooled state.
[Revised choice](cold-pack-ready.png) · [Action reader](cold-pack-reader.png) ·
[Result](cold-pack-applied.png)

## Native checks

The old source failed the two object cases for ash and a barrel.
Two creature controls passed. The final focused run passed all 213
cases across material actions, dousing, thermal rules and ignition.
The new cases check C and pack text, cooling, material debit, exact
personal hostility and the action record. An initial test harness
compile failure was corrected before the comparison. Independent
source review checked the owned recipient through the thermal effect.

The signed Apple Silicon and Intel build used `71e5e759ca9628ba7b21ca76b37ada49d3dad6f1`.
It built in 18.24 seconds with zero errors and four existing warnings.
Actual play ran on Apple M5. Independent gameplay review covered the
old and new private copies. Both checked all 866 normal saves, both
preferences and retained apps. The creature controls were native tests.
[Exact state and receipts](observations.json)
