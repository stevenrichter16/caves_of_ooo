# Body-contact perception: local core evidence

Baseline: local `56f4ee771`. The remote branch remains at `8cedd088c188108cc0daaab956fedd89bfb0ca86`.
No Unity, native player or publication. See the [registered question and review](../../LOCAL-BODY-PERCEPTION-2026-12-02.md).

| Archived receipt | Actual result | Scope |
| --- | --- | --- |
| `body-red.xml` | 4 passed / 7 failed | Six source failures and one overlapping-body fixture error, retained. |
| `body-red-corrected.xml` | 8 passed / 12 failed | Separated-body fixtures and expanded sight/hearing controls. |
| `body-green.xml` | 20 passed | Shared contact-query correction. |
| `body-regression.xml` | 398 passed, zero skips | Body, hearing, source, faction, pursuit and bestiary selection. |
| `body-mutation.xml` | 386 passed / 12 failed | Original-query source files compiled with the same selection; exact original failure set. |
| `body-restored.xml` | 22 passed | Restored correction, including two allocation checks. |
| `body-scheduler.xml` | 28 passed | Adds real scheduled paid throws across three energy phases, quiet/noisy pairs. |
| `body-final-mutation.xml` | 13 passed / 15 failed | Original-query mutation also fails the three noisy scheduled cases. |
| `body-final.xml` | 404 passed, zero failures/skips | Final source with all six scheduled cases. |

These are overlapping receipts, not additive coverage. The two single-cell and
large-body warmed allocation cases each execute 2,000 successful queries and
measure zero allocated bytes. They establish no native throughput or frame-time
result. The constructed bodies, fixed hearing radii, disabled wandering and
controlled scheduler phases are explicit fixtures, not ordinary-play observations.

## Reproduce

Extract `core-receipts.tar.gz` into a new scratch directory. Set `COO_REPO` to a
complete checkout with this local source. The archive includes the exact runner
project, stubs, test selection, deterministic patcher and original-query mutant
source, without dependency packages or compiled binaries. Restore from an
existing package cache with the recorded SDK (`dotnet-info.txt`).

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where '(class =~ /ColdFeedingSiteBuilderTests|SpreadGenerationReceiptTests|SpreadHaulingSourceTests|ScraperTests|DesignLabSoundCompetitionTests|DesignLabSoundDecoyTests|DesignLabHearingProvenanceTests|PaleHearingPolicyTests|DesignLabSoundBodyContactTests|FactionAITests|CombatInventoryPursuit|UpperBestiaryTests/) and method !~ /ExportSoundCompetition|ImportSoundCompetition/' \
  --result=reproduced.xml
```

For the compiled original-query mutation, replace the two production compile
entries for AIHelpers and HuntsBySoundPart with archived `OriginalAIHelpers.cs`
and `OriginalHuntsBySoundPart.cs`. Rebuild and select DesignLabSoundBodyContactTests.
Expected final mutation outcome: 13 passed / 15 failed. Restore the normal
project afterward. The archived final project already points at repaired source.

`manifest.json` pins all raw members and changed source. The existing Unity and
presentation stubs, deterministic hash substitution, and two verbatim extracted
test-helper classes retain their documented limits. Independent review, native
compile/play, native profiling and target-device behavior remain pending.
