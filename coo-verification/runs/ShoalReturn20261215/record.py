from note import *
assert len(records('release'))==325 and set(records('release').values())=={'Passed'}
assert (p/'release-save-compatibility.json').is_file()
record(['before','middle','soon','net','rings'],'''# When should I come back to the lake?

At Tine I was ready to leave. Both the bank and the net told me to try another pond or come back in a day. I waited once. Fish rings appeared and I could cast.

## The decision

On a first visit the ready cast still explains that it sends the shoal deep for a day. On a return visit the time left matters. “Try later” hides the difference between taking a walk and staying for one more look. The bank and carried net now suggest when to check for rings based on the last successful cast. With ten ticks or less remaining they say “very soon” because the length of a player's action can vary. The estimate costs no action and adds no permanent timer.

A set trap can still take fish from a shoal that's deep. Empty water keeps its quiet warning. If the shoal comes up thin, the net still refuses. The cue should help a player decide to stay near the end of the wait. It would mislead if a later stock draw restarted the forecast, or if it promised fish regardless of supply. Measure time from the event that caused the restriction.

## Same shore, same net

Continued the [earned Tine catch](../TineWeirCatchChoice20261213/README.md) at (39,9) with net 9283 and one lake perch in stack 14629. No items, time or stocks were injected. The cast at 8260 had left six fish at water 11971. Both comparisons began at 8270 and used 118 ordinary waits to reach 9450. These waits set up a comparison, not a suggested way to fish.

| Game tick | What I saw |
| --- | --- |
| 8270 | About 24 hours left. |
| 8860 | Check for rings in half a day. |
| 9450 | Continued a fresh session. The lake and the carried net both said “very soon”. Back kept the same time, cell, fish, net, stock and last cast. The earlier version still advised a day here. |
| 9460 | One wait brought back fish rings. I cast north and landed one perch. |
| 9470 | Fresh Continue kept the two perch in the original stack and net 9283. Replenishment and the new catch left six fish. The new last cast was 9460 and the lake again advised about 24 hours. |

## Scope

The three new checks failed against the old advice and the control passed. All 325 focused Unity checks passed after the change. Ordinary and cutlass perch, hidden shores, separate refill time, opening and closing both menus, early and exact return, thin and empty water were covered. Repair timing kept its existing wording using the same world clock formatter. No new saved fields. Real play covered lake perch, with cutlass and exceptional stocks checked in tests. No new trap catch or full regression claimed.

Independent design, source and recorded-play reviews completed. Apple M5, Unity 6000.3.4f1, private GameBootstrap Mac player. A separate copy of the normal traveler kept tick 24337, location, health, funds, 32 pack entries and the tempered item's three recorded effects through Continue and save. All four production file hashes matched. The public Mac predates these changes. No performance comparison.''',
'**December 15 — When to return to the lake.** At Tine the net and bank said “very soon” after Continue at 9450. One wait revealed rings and another cast. The same stack held two perch on fresh Continue at 9470. All 325 focused checks passed.',
'**Fishing time.** Estimate the return of fish rings from the last cast. Stock replenishment has its own clock. Quiet and thin water retain their own limits. Use the common world duration wording for the shore and temporary repairs.',
'**Outdoor decisions — stay at the lake or move on.** The bank and carried net give the same remaining time, with a set trap as an alternative while fish remain. Both perch types covered in tests and ordinary perch in live play.',
'Compare rinsing a visible acid coat with two measures in one container versus one in each of two carried containers. Try both the water and the affected square. Check whether transferring already solves this and whether a player can tell. Keep water finite, preserve other effects and avoid disclosing hidden targets.',
'When to look for fish rings','At Tine the earlier advice sent the player away for another day with one wait left. The estimated return now follows the actual cast and survives Continue.')
