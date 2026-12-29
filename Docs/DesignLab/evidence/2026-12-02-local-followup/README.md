# Local cold-gallery and sound follow-up

Baseline `8cedd088c188108cc0daaab956fedd89bfb0ca86`. Local work only, at the
owner's explicit direction: no Unity and no pushing. This index reports
`CORE-RUN` evidence from the actual game core under the existing .NET runner.

| Receipt in `core-receipts.tar.gz` | Result | Meaning |
| --- | --- | --- |
| `gallery-red.xml` | 45 passed / 4 failed | New gallery content accepted enlarged or displaced bodies. |
| `gallery-expanded-red.xml` | 46 passed / 6 failed | The same gap also affected bones placed beside existing sources. |
| `gallery-green.xml` | 100 passed | Body guard plus source/ownership controls. |
| `gallery-mutation.xml` | 46 passed / 6 failed | Compiled always-true body guard reproduces exactly those six failures. |
| `combined-first.xml` | 244 passed | Restored guard, scraper adjacency, hearing/provenance and seven new multi-listener cases. |
| `persistence-first.xml` | 3 passed | Full-session memory/stock after load at ages 0, 79 and 80. |
| `restart-export.xml`, `restart-import.xml` | 1 passed each | Separate processes write and load the actual gzip session graph. |
| `combined-final.xml` | 247 passed, no failures/skips | Final combined selection, excluding the two separately executed explicit process probes. |

Counts overlap and must not be added together. The production repair is confined
to admission of single-cell content in ColdFeedingSiteBuilder. Sound competition
and persistence cases passed against the existing implementation; they are new
qualification, not sound bug fixes. Ordinary content and explicit `0,0` bodies
remain admitted. Larger or offset bodies require their own spatial plan.

The save fixture actually scrapes one unit, pays a quiet hush-strip step, throws
a Bone and advances one of two native hunters. On load it checks the original
emission location, 7/8 independent investigation budgets, Bone custody, one
RimeFlake, scraper retention and source depletion. Process IDs are recorded in
the logs and sidecar. The fixture disables hunter wandering, uses a constructed
zone and rebinds loaded Brain.CurrentZone; it supplies no saved memory fields.
No natural encounter probability, native Continue, rendering or feel is claimed.

## Reproduction

Extract the archive into a fresh scratch directory. It contains the runner
project, stubs, selection, patcher, mutation source and logs; no compiled binary
or dependency packages. Set `COO_REPO` to a complete checkout containing these
local changes. Use the installed SDK and a populated NuGet package cache.

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where '(class =~ /ColdFeedingSiteBuilderTests|SpreadGenerationReceiptTests|SpreadHaulingSourceTests|ScraperTests|DesignLabSoundCompetitionTests|DesignLabSoundDecoyTests|DesignLabHearingProvenanceTests|PaleHearingPolicyTests/) and method !~ /ExportSoundCompetition|ImportSoundCompetition/' \
  --result=reproduced.xml
```

For the restart probe, set `COO_SOUND_RESTART_PATH` to a **new** scratch pathname.
Invoke the runner with `--test=CavesOfOoo.Tests.DesignLabSoundCompetitionTests.ExportSoundCompetitionForFreshProcess`,
let that process exit, then invoke it again with
`--test=CavesOfOoo.Tests.DesignLabSoundCompetitionTests.ImportSoundCompetitionInFreshProcess`.
Use different XML destinations. Neither probe reads normal saves or preferences.

For the mutation, temporarily replace the production compile entry for
ColdFeedingSiteBuilder.cs with archived `MutantColdFeedingSiteBuilder.cs` in the
runner project, rebuild, and select ColdFeedingSiteBuilderTests. The mutant is
not in Assets and was not retained in the final assembly. Original-source RED
uses the same tests with the two builder source files from the baseline.

## Limits and retained setup failures

The first offline restore lacked the explicit existing package-cache path.
Subsequent restore succeeded. Two expanded-selection builds lacked test helper
dependencies and produced no XML. The final runner extracts FiftyWorldEventProbe
and LateFixturePickupProbe verbatim from their source files, avoiding their
native-only enclosing test suites; extraction provenance is included. All such
build logs remain in the archive and are not test passes.

`manifest.json` pins source and raw-member hashes. `dotnet-info.txt` records the
actual runtime. Stable hashing and presentation/Unity stubs remain the existing
runner limitations: exact Unity seed layouts, native serialization quirks,
native input and target-device timing are unverified. No Unity was invoked.
Independent review and native qualification remain pending.
