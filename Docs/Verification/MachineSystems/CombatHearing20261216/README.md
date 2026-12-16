# A quiet way past a pale hunter

At Gleaners’ dispatch yard, the same northwest step used to be audible only at a lucky point in the turn order. Both pale hunters now hear a bare step at their next scheduled opportunity. Waiting or stepping onto a hush strip gives neither a new position. A hunter already looking for you can keep searching its last contact.

## Matched private Mac play

The traveler started at (62,16) with 40 HP. Each hunter began at (62,12), with the stalker’s normal radius 10 or the matriarch’s 16. Both had speed 115. Each row used the same input and geometry for both hunters.

| Input | First listening turn | Before | After |
| --- | --- | --- | --- |
| Northwest at 497 | 506 | Both stayed still | Both moved to (61,13), tracking (61,15) |
| Northwest at 557 | 558 | Both followed | Both followed |
| Wait at either time | 506 or 558 | Both stayed still | Both stayed still |

The felt comparisons used the matriarch at 497 and the stalker at 557. Both stayed put. Fresh Continue kept the strip in Focus. Stepping east off it immediately made a new sound at (62,15) and both approached. The stalker had two actions before control returned. It heard the first step and was already searching on the second. After both bare-ground reloads, waiting reduced the search budget from six to five. Virtual controller northwest reproduced the bare stalker and quiet matriarch cases.

For a separate comparison, a traveler with controlled speed 200 could save at 502 after making noise at 497. Both fresh processes resumed with the same pending sound. Waiting let the stalker approach at 506. Moving quietly onto felt at (62,15) left it at (62,12), with no target. Neither branch carried a second use of that sound.

## What changed

A single global tick check expired before some actors could listen. Widening it for everyone would also inform late arrivals. Each in-range listener now receives the source and time of the sound it actually heard. Later noise beyond its reach cannot renew the entry. Leaving a tile invalidates that contact. An actor’s opportunity spends its own entries once, including on a blocked turn. New sounds during that action can survive for its next one. The age limit for the current hunters is one ordinary action, ten saved game ticks. The normal brain still decides which perceived creature matters.

The first repair exposed a second miss. An automatic idle child waited again on the following action, so even the first step off felt could be missed. An idle sound hunter now stays ready for its next turn. A previously saved wait can still finish once. Deliberate waits and existing search orders retain their duration.

## Verification and limits

The original focused run had nine failing cases. Independent review identified the out-of-range refresh and a separate test reproduced it. Both additional off-strip comparisons failed before the idle correction. The final focused run passed 640 tests with one opt-in contract generator skipped. Coverage includes both authored hearing variants, a normal observer, a large footprint, independent listeners, transits, silent returns, blocked turns and saved entity identity. Independent source and recorded-play reviews checked the narrow idle rule and the matched timing and save comparisons.

The private build used an earned yard save. The comparison removed two marlbacks and three birds on the copy, supplied one factory hunter, disabled random wandering, set hostility without a target and supplied felt where stated. Keyboard actions, time, AI, movement, Focus and Continue used the game. These are controlled encounters. The log in the images includes old yard messages. The blue creature’s position and Focus show the result. No natural encounter, strip acquisition, hardware controller, full suite, public launch or new public package is claimed.

An isolated copy of the traveler’s normal save retained tick 24337, 11/43 HP, position, currency, 32 pack entries and the three existing effects on item 2075. All four source file hashes matched again. Local evidence lives under `~/coo-verification/runs/CombatHearing20261216` in `measured.json`, `settled.xml`, `latest-*.log`, `final-comparison.json` and `newest-save-compatibility.json`.

![Before the fix the stalker stayed four rows above the traveler’s starting row despite a bare step.](1-after.png)
![The same northwest step now brings the pale stalker closer.](2-after.png)
![Focus shows a hush strip under the traveler. The matriarch stays still.](3-after.png)
![After Continue the traveler steps east onto grass. The matriarch moves closer.](4-follow.png)
![The faster traveler reaches felt before the stalker acts. It stays at the starting post.](5-felt.png)
