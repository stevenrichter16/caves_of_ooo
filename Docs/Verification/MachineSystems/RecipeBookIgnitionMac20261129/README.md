# Recipe book and ignition on Mac

The current standalone app is
`/Users/steven/coo-verification/builds/mac-44b75045e-20261129/CavesOfOoo.app`.
It packages remote main source `44b75045e`. The build verified 32,364
committed inputs, passed strict signing verification, and reported zero
errors and four warnings. Six binaries contain Apple Silicon and Intel
slices. Live play used Apple M5. Intel execution is open.

## Recipe book

Started a private Duelist on the first candidate, `a4da8c27c`. Recipes
showed the instruction to read a book. Used **Read recipe book** from the
one book in the starting pack. The catalogue showed 78 rows including
headings. Rough field haft stayed visible and unavailable, with one
salvaged timber listed in its requirements. Saved at tick 20 and used
Continue in a new process. The known list was still visible.

[Before reading](01-recipes-unread.png) ·
[Missing timber](02-recipe-missing-timber.png) ·
[After Continue](03-recipes-after-continue.png)

## Choose how to light the hearth

Continued a private copy of the supplied Boxed Torch Oil camp. Walked
three steps to the hearth, fed one timber and opened Ignite. The menu
offered the equipped torch and the three fire-moss in the pack. Used
Back and saved at tick 2430. This accounted for exactly the three
movement turns and one feed action from the tick 2390 checkpoint.

The first candidate placed Ignite below Examine on page two. The
native input test reproduced the order and passed after Ignite replaced
the old relight row in place. All 223 focused checks passed.

On the first candidate, selecting fire-moss advanced to tick 2440.
Fresh Continue kept a lit hearth with 9.75 fuel and two moss. On the
current package, continued the same tick 2430 save. Ignite was on the
first page. The torch choice also advanced to tick 2440, with 9.75
hearth fuel and all three moss retained.

[Ignite on the first page](04-ignite-on-first-page.png) ·
[Both source choices](05-ignite-chooser.png)

The packaged session did not establish in-world acquisition of this
camp or its tools. Hollow-log spill and dead-tree chopping are included
in the app and have automated coverage. Their interactive checks are open.

## Preservation

Both runs matched 866 normal save file hashes, and both game preference
domains matched their captured values after restoration. The first run
rewrote one preference file with those values. Both preference files
matched the pre-run bytes for the final package check. The test processes
stopped, the input fixtures matched, and all 26 retained apps matched
their pre-build file hashes. The prior playable milestone is
`mac-7477468e0-20261129`.

[Build, save and screenshot receipt](receipt.json)
