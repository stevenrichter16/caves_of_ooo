# Local noise-body provenance receipts

Baseline local `266217727`; source and evidence remain unpushed. No Unity used.
See [the registered question and findings](../../LOCAL-NOISE-BODY-PROVENANCE-2026-12-02.md).

| Receipt | Actual result | Scope |
| --- | --- | --- |
| `noise-body-red.xml` | 5 passed / 9 failed | Original Noise code, 14 focused cases. |
| `noise-body-green.xml` | 14 passed | Corrected provenance, legacy, rollback, save and allocation controls. |
| `noise-body-regression.xml` | 418 passed | Wider hearing, source, AI, pursuit and bestiary selection. |
| `noise-body-mutant.xml` | 5 passed / 9 failed | Compiled original Noise source; exact original failure set. |
| `noise-body-final.xml` | 418 passed | Restored production code, zero failures/skips. |

Counts overlap. Native testing, independent review and ordinary encounter
behavior remain unverified. Authored body changes are controlled stimuli.
The allocation checks establish zero measured bytes in warmed plain .NET loops,
not Unity performance. The runner uses existing stubs and deterministic hash
substitutions, which do not establish Unity seed parity.

## Reproduce

Extract `core-receipts.tar.gz` into scratch. Set `COO_REPO` to this complete
source checkout and use the recorded SDK and available package cache.
The archive excludes compiled binaries and package dependencies.

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where '(class =~ /ColdFeedingSiteBuilderTests|SpreadGenerationReceiptTests|SpreadHaulingSourceTests|ScraperTests|DesignLabSoundCompetitionTests|DesignLabSoundDecoyTests|DesignLabHearingProvenanceTests|PaleHearingPolicyTests|DesignLabSoundBodyContactTests|DesignLabNoiseBodyProvenanceTests|FactionAITests|CombatInventoryPursuit|UpperBestiaryTests/) and method !~ /ExportSoundCompetition|ImportSoundCompetition/' \
  --result=reproduced.xml
```

For the mutation, copy `noise-body-mutant.csproj.txt` over the runner project,
rebuild, and select `class =~ /DesignLabNoiseBodyProvenanceTests/`. Expect nine
failures. Restore the final archived project afterward. The manifest pins exact
changed sources and every archived member, including raw failures/build logs.
