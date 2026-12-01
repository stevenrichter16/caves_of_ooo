# See what fits before pressing Take

The pickup picker shows the selected stack's weight and your current
pack load in its existing status area. If that selection exceeds a
pickup weight limit, the same line shows how much. A loaded vessel
includes its contents and uses the existing vessel limit. An ordinary
item with no hard cap shows its weight and the current load. The same
Take action remains in control of reach, access and payment.

## The same Cinderhold crate on two Mac builds

Both builds continued the earned `spike-by-hand` save from the earlier
salvage trial. No items were supplied. The traveler stood at `(64,8)`
with 20 pounds carried and a hard 22-pound limit. The same three-pound
dry clay packet `19853` remained in crate `18295`.

| Checkpoint | Observed result |
| --- | --- |
| Before Take at 4270 | The old list showed the packet without a load cue. The new list showed `3 lb \| Pack 20/22 lb \| 1 lb over`. F1 and Escape returned to that selection and warning. |
| Refusal at 4270 | The player tried Take. The actual weight refusal replaced the preview. Time, health, pack load and the same packet stayed in place. |
| One pound down at 4270 | The traveler used ordinary Drop on one existing fire clay. Reopening the crate showed `3 lb \| Pack 19/22 lb` and the excess warning cleared. |
| Exact fit and ground picker | Ordinary Take transferred the same packet to reach 22 pounds. A sari-snake hit for three damage during the action. Opening the underfoot pile and moving its selection changed the warning from four pounds over for the sieve to one pound over for the fire clay. Both items stayed on the ground. |
| Fresh Continue | The crate remained empty. The packet stayed in the pack, and the original fire clay and sieve stayed on the ground. |

The useful decision fit in the existing status area. The traveler could
see that one pound was enough and put down one item instead of emptying
the pack or retrying blindly. The fuller reader still held the packet's
uses and screening details.

## Verification

The matched old run reproduced the absent load cues and stale selection
behavior. All 212 focused checks passed on the candidate. Native tests
also cover full stacks, exact fit, ordinary pickups with no hard cap,
a loaded vessel's stricter limit, wallet currency, and restoring the
same refusal after F1. Live Mac play took from the crate and browsed
the ground pile. Independent source and recorded-play reviews checked
selection, custody and the exact-fit result. The full-game regression
remains open.

The broader native run also found two older trade quote checks using a
five-argument reflection call. Both failed the same way on the pinned
baseline. Passing the existing sixth argument restored their assertions
without changing the trade reader. All 41 detail and pickup footer
checks passed in that test-only follow-up.

The signed universal Mac uses `bc73aa607`. It built on Apple M5 in
22.3 seconds with zero errors and four warnings. Both private runs
checked 866 normal save files, both preferences, their starting saves
and retained apps.

[Old pickup list](01-old-list.png) · [Before Take](02-one-pound-over.png) ·
[Exact fit](03-exact-fit.png) · [Ground selection](04-ground-selection.png) ·
[Empty crate after Continue](05-empty-after-continue.png) · [Exact records](observations.json)
