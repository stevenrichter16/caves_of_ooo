# Seasonal sequence: negative core diagnostic

No production change. [Question, observations and limits](../../LOCAL-SEASONAL-SEQUENCE-2026-12-02.md).

| Receipt | Observed execution | Generated owners |
| --- | --- | --- |
| `seasonal-screen.xml` | Two diagnostic cases; four zones | Every zone: 1 notice, 2 rain frames, 2 seed frames, 1 seasonal stand. |
| `seasonal-sequence.xml` | 13 existing station cases then two diagnostics; four zones | Same counts in every zone. |

The candidate registry initialization dependency did not reproduce. The five
original failing native SeasonalSeedFrame cases were NOT executed. No repaired
seasonal behavior or green native suite is claimed. The first diagnostic build
failed on a nonexistent query-filter member; its log remains, with no stale test
execution. The corrected source and exact runner are archived. Core hashing and
existing rendering stubs differ from native behavior.

To reproduce, extract into scratch and set `COO_REPO` to the complete source at
this checkpoint. With the recorded SDK and cached dependencies, run `patch.py`,
restore the project with `NuGet.Config`, and build. Only after build success:

```sh
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where 'class =~ /DesignLabVisibleStationTests|SeasonalInitializationProbeTests/' \
  --result=reproduced.xml
```

The diagnostic class is scratch-only and included verbatim inside the archive.
It is removed from the active runner after this bounded screen. Existing native
receipts remain the authoritative record of the unresolved original failure.
