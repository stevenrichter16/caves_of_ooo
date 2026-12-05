# DL-037 native EditMode results

The focused release gate on `25a11e685bdae95a13c28f90e36c5772eebd664b` ran 444 cases across eight fixtures. **439 passed and five failed.** None were skipped or inconclusive. The archived XML decompresses to the exact native result file. [Release results](release-25a11e685.xml.gz)

## Campaign checks

All six tests added during DL-037 passed on the final candidate.

| Test | What the passing assertion covers |
| --- | --- |
| `TheDaggerOnlyTravelerCanSeeTheMissingArmorBeforeLeavingForResin` | Examine and the bench identify the missing piece for a traveler carrying only a dagger. |
| `WornCloakAndCarriedCapQuoteTheirNormalCoverageBeforePayment` | The bench distinguishes a worn cloak with no normal hit location from a carried cap that protects the head. The cap stays in the pack after treatment. |
| `MultiSlotCoverageUsesTheWearersCurrentAnatomyAndTheActualWornSlots` | The quote follows the claimed slots and changes with the wearer's targetable anatomy. |
| `LacqueredArmorKeepsItsQuotedValueThroughEquipReloadAndRemoval` | The carried leather armor quotes 4 AV, grants 4 when worn and still quotes 4 after reload and removal. |
| `LacqueredMultiSlotItemProjectsTheSameBonusAtEachClaimedLocation` | A treated two-hand shield quotes and grants 2 AV at each claimed hand. |
| `AvailableGearPaintsLacqueredArmorAtItsWornValueWhileStillInPack` | The painted Available Gear row shows +4 AV while the leather armor remains in the pack with its +1 bonus unapplied. |

## Inherited failures

Every failed case belongs to `InventoryLedgerInteractionTests`. The fully qualified test names and complete NUnit failure messages matched both archived DL-026 runs exactly. [DL-026 at 687ca418a](../../DL-026/technical/unity-687ca418a-focus-151813.xml.gz) · [DL-026 at 743dedd8d](../../DL-026/technical/unity-743dedd8d-focus-152512.xml.gz)

| Test | Failing assertion | Expected | Actual in all three runs |
| --- | --- | --- | --- |
| `CountedGroupsDistinctAdjacentFiniteThermalValuesNeverCollapseToOneKey` | Counted rows for two daggers initially at 25 degrees, “Fixture must first qualify for grouping.” | 1 | 2 |
| `CountedGroupsDoNotOverwritePhysicalStackCountAndDropOnlySelectedStack` | Physical pack object count after choosing Drop on the selected meat stack, before confirming a quantity | 1 | 2 |
| `CountedGroupsKeepEquippedOwnerSeparateAndSinglesCanSelectAnyMember` | Counted rows for two carried daggers and one equipped dagger | 2 | 3 |
| `CountedGroupsOtherAuditedMatchingKindsAlsoShareRows("Dagger")` | Counted rows for two matching carried daggers | 1 | 2 |
| `EveryPortableBlueprintAndStorageOwnerHasAnIcon` | Blueprints without a dedicated icon | Empty | CampGuard, CampPumpIntake, ClayFlask, GleanersSaleBox, GodRecipeBook, TonicFlask, WoodenHoe, WritingInkVial |

The first dagger test stops before changing the temperature. The equipped-dagger test stops before testing selection. Both leave those later assertions unexercised on this run.
