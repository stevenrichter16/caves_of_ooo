# Timber inspection and harvest checks

The first source, `d9eb6e79c`, failed to compile the test assembly. At line 114 of ConnectedTimberPalletTests, the test referenced the inaccessible Entity.SpatialZone property (CS1061). Unity exited before running tests. Revision `2cd196c43` checked the public zone cell instead.

Unity 6000.3.4f1 ran 300 EditMode cases against `2cd196c43ada2f4c9b02ea173a9d1e420bb34585` in the private Native Baseline Checks clone. All 300 passed, with zero failures, skips or inconclusive results. NUnit measured 28.761 seconds. The clone started at `687ca418a`. Its two gameplay scripts and two test files were synchronized from the candidate Git objects. [Native result](timber-2cd196c43.xml.gz)

| Fixture | Passed |
| --- | ---: |
| ConnectedHarvestActionTextTests | 2 |
| ConnectedHarvestHaulRollbackTests | 6 |
| ConnectedTimberPalletTests | 59 |
| CuttingToolGuideTests | 17 |
| DensityHarvestAdversarialTests | 20 |
| DensityHarvestNativeUiTests | 6 |
| DensityHarvestSecurityTests | 21 |
| GleanersFieldworkGenerationTests | 16 |
| MachineFieldWorkRigTests | 49 |
| MachineRigRelocationTests | 70 |
| PeatWorksFrameMarkTests | 11 |
| UseGuideTests | 23 |

The source reader reported three lengths for an ordinary tree, two for a dead tree and one for a hollow log. The harvest tests paid those counts, kept a sound carried or equipped hatchet and removed the cut object. A broken hatchet refused the action. Breaking the tool during an attempted cut left the log and its cargo in place. A committed chop dropped the tested cargo on the original cell. Old scenery gained the ordinary chop after loading, while a session replacement retained prior cuts and exact dropped contents.

The reader checks the source for fire, destruction and protection before offering a quantity. It prints a count only for a fixed, guaranteed positive yield within the supported range. These are source-review findings. The three new reader tests exercise the ordinary objects at their authored yields. A run of this size does not measure player discovery or changes in route choice.

**Review finding.** The first compiling hatchet guide says “Chopping removes the source.” The same guide recommends a fallen branch. One of the passing generation tests cuts that specific branch, receives one length and finds the same spent branch on the same tile. Its reader describes the trimmed end, and a second cut yields nothing. Restrict the removal claim to the standing tree, dead tree and hollow log. [Fixed branch behavior](../../../../../Assets/Scripts/Gameplay/World/DryBranchSite.cs) · [Native branch check](../../../../../Assets/Tests/EditMode/Gameplay/World/GleanersFieldworkGenerationTests.cs)

The SHA-256 of the decompressed XML is `cc2822fac7ab8ecd0bf6a2ca7c433b4d586d0a963c99418f7461eb01d982da93`.

Revision `71eb73bd9` added visible ranged Look and camp-box guidance. Of 665 native cases, 662 passed. The ordinary natural sources gave the expected count in visible Look and hid that count once the cell was remembered. Three cases failed. The new box guide capitalized the menu label that the existing guide test expects as “set down”. The knotflax dressing test expected a different opening sentence from the one the reader displayed. The machine-text export had no Docs output directory in this stripped test project. [Formative native result](timber-71eb73bd9.xml.gz)
