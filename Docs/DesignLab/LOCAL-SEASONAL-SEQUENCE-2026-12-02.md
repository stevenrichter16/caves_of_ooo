# Bounded local diagnosis: seasonal generation sequence

Registered against local `f433c454f`, before execution. No Unity or publishing.
Five original native SeasonalSeedFrame cases failed because generated frames or
stands were absent, then passed when rerun in isolation. Their first native
failure remains unresolved; core seed hashes differ from Unity.

First inspect the common generation boundary using the real FiftyWorldFixture,
OverworldZoneManager.CreateDetached(Factory, 64, true), and Overworld.2.6.0.
Compare cold versus explicitly loaded material-process registries, with repeated
fresh managers and recorded notice/frame/stand counts. The prior visible-station
fixture resets that registry; this is a candidate state dependency, not a cause.
If no dependence appears, retain the negative result. Bound the initial screen
to four generated zones. Do not make production changes without a repeatable
causal reproduction and contrasting state control. No native renderer shim or
passing substitute for the original five tests is permitted.

Initial screen: all four core-generated zones contain one notice, two rain
frames, two seed-frame Parts and one seasonal stand. Cold versus explicitly
loaded material-process registry does not reproduce missing source owners.
The first diagnostic compile used a nonexistent Filter.Channel member; the
corrected diagnostic uses the actual query API. No tests ran after that failed
compile. Next bounded check: run the exact preceding DesignLabVisibleStation
fixture in the same process, then these same four-zone traces. This checks its
other shared-state effects; it still is not the original native failure.

## Bounded outcome: not reproduced in core

All four zones after the exact preceding visible-station fixture also contained
one notice, two rain frames, two seed-frame Parts and one seasonal stand. The
combined execution contains 13 existing station cases plus two diagnostic cases,
all passing; each diagnostic generates two zones. Together the two runs inspect
eight fresh core zones. These trace cases are not substitutes for the original
five native tests, and their pass status is not seasonal gameplay qualification.

No production or repository test change follows this negative result. The
material-process initialization hypothesis is unsupported by these observations.
Other state dependencies and native-runtime differences remain open. Preserve
the original native failures without inventing a repair. A future permitted
native investigation should replay the original full case manifest, record the
missing owner's earliest generation stage, and compare exact shared state before
that stage. Source-only speculation does not identify its cause.

The owner checkout's recorded HEAD and all 87 baseline changed-file hashes
remain unchanged. The first trace process inherited the owner folder as its
working directory despite compiling only isolated sources and writing its
result explicitly to scratch; the sequence run pins its working directory to
the scratch runner. Subsequent commands retain that explicit working directory.
No Unity or publication occurred. Remote head and issue #14 remain unchanged.

[Exact diagnostic source and receipts](evidence/2026-12-02-seasonal-sequence/README.md).
