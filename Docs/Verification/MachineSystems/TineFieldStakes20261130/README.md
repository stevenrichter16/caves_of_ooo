# A rough-stake repair at Tine

Tine’s existing hand repair accepts two sound oak or rough field hafts,
in any mix. It uses two separate lengths of salvaged timber and keeps
the carried hatchet. The one-timber patch and the 45-dram Concord
workday remain available when their original conditions are met.

## Mac playtest

The traveler began in the original post-chopping archive at tick 2230
with hatchet `7420`, one rough field haft `7519`, and three salvaged
timber `10345`. Ordinary pack crafting spent one length to add a second
haft to `7519`. The last two lengths stayed in `10345`. The path used
ordinary atlas travel to Tine and three local steps to the original
weir `7497`. This run supplied no materials, gear or currency.

The previous Mac refused the hand repair at tick 2370 with zero oak
hafts. The new Mac loaded the exact save and counted both rough hafts.
The full reader showed two stakes, two timber and the kept hatchet.
It also showed the separate 150-turn patch and updated prose on this
older saved object. Browsing and backing out kept tick 2370.

The traveler mended at tick 2380. The original weir held, the two hafts
and two lengths were spent, and the original hatchet stayed in the pack.
Both merchants were out of perch before the traveler left for the
neighboring area. After returning and walking to Vellin Mosswick, Trade
showed four lake perch. The whole-stack quote was 46 drams. Fresh
Continue at tick 2700 kept the weir, original hatchet and four-fish
stock. No purchase or concern report was made in this run.

## Verification

The old source passed the 56 prior concern tests and failed five
new cases at the oak-only bill. With compatible stock enabled and
the old commit checks, both late-interruption cases still failed.
The final 358 focused tests passed. They include the mixed oak and
rough bill, wet-stock refusal, legacy reader text and custom text,
and the exact material refund if the hatchet is dropped or the Concord
is booked during the action. Two test fixtures in the initial broad
run needed the proper active site or isolated generation state.

Independent reviews checked the source and the recorded gameplay.
The signed universal Mac package uses runtime `3e923c55a` with zero
build errors and four warnings. The two private Mac runs verified 866
normal save files, restored playtest preferences, the source fixtures
and retained packages. Play ran on Apple Silicon.

[Exact checkpoints, test results and screenshot locations](observations.json)
