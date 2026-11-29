# A short explanation for a missing Fill action

The visible pool menu gives one reason when all usable carried flasks
are full or hold another liquid. It names the liquid and suggests an
empty flask. The line disappears when an eligible flask can collect
from that pool. It shares the current source, purity, phase, reach and
carried-flask checks with regular Fill.

## Actual play

The private Peat Works Continue opened with the original flask holding
12 water. One diagonal step reached the north shed pool. The action menu
gave the short explanation at tick 3410. Reading the menu left both
liquids and the clock untouched. The traveler poured the same water onto
clear ground and reopened the exact pool. The explanation was gone and
the normal Fill row showed how much would fit. Filling transferred all
12 mire and left the 12 water at the chosen outlet.

The original runtime failed the five new expectations that require
feedback. The no-feedback counter and 13 existing cases passed.
All 400 targeted liquid, reader, action and field-site tests passed
with the change. Independent source review checked the shared predicates,
the disclosure and the lack of action or save changes.

[Full flask](01-full-flask.png) · [Available Fill](02-fill-available.png) · [Native and test observations](observations.json)

## Standalone Mac

The universal build from f7fa2cab1 continued the private Peat Works save
on Apple M5. One step reached the same pool and the real menu displayed
the explanation. The private save recorded tick 3410. All six packaged
binaries contain arm64 and x86_64 slices. The build had four warnings
and zero errors. The 23 retained apps and both normal preference files
matched their pretrial bytes. The Intel check verified the binaries.

[Standalone gameplay](mac-mire-pool.png) · [Build and preservation receipt](mac-package.json)
