# Timber, Look and camp-box checks

The final source is `159f027c5`. Unity 6000.3.4f1 ran each EditMode gate in the private Native Baseline Checks project. The receipts are the machine-generated NUnit XML. Each compressed file was decompressed and compared byte for byte with its original.

| Revision | What ran | Total | Passed | Failed | Skipped | Inconclusive |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| [2cd196c43](timber-2cd196c43.xml.gz) | First compiling candidate, 12 fixtures | 300 | 300 | 0 | 0 | 0 |
| [71eb73bd9](timber-71eb73bd9.xml.gz) | Ranged Look, tool guidance and camp-box wording | 665 | 662 | 3 | 0 | 0 |
| [051942cf6](timber-051942cf6.xml.gz) | Public town verges and five Cinderhold and bridge fixtures | 730 | 728 | 2 | 0 | 0 |
| [159f027c5](timber-159f027c5.xml.gz) | Release guides, recipe/harvest controls and six independent reads | 222 | 220 | 2 | 0 | 0 |
| [687ca418a](timber-687ca418a.xml.gz) | Unchanged starting revision, isolated dressing comparison | 1 | 0 | 1 | 0 | 0 |
| [159f027c5](timber-hearth-159f027c5.xml.gz) | Release, corrected hearth control | 1 | 1 | 0 | 0 | 0 |

These runs overlap. Each ran against the stated revision. The private test clone started at `687ca418a` and used the exact changed Git objects for each candidate. The first source, `d9eb6e79c`, stopped before tests when the new test referenced the inaccessible Entity.SpatialZone property (CS1061). The first compiling revision checked the public zone cell instead.

**Recorded failures.** The first expanded run selected an explicit machine-text exporter. Its output directory was absent in the stripped test project. The next run had a private Docs directory and the same generator succeeded. Two formative builds also capitalized the menu verb in the short carried-box guide, while the existing case requires lowercase “set down”. The release uses “Select the box in your pack to see where you can set down a cache.” The full carried/standing reader case passed on that source.

The remaining recipe failure occurs when its cursor reaches a knotflax bandage after the timber and cord rows. It expects “Apply it to a bleeding wound.” The game describes binding a wound or wicking a body coat. The same named case failed at the same assertion with the same actual text on the original `687ca418a` build. The camp-box sentence is the sole changed entry in that product summary switch. [Baseline result](timber-687ca418a.xml.gz)

**The hatchet and the wood.** The reader showed three lengths for an ordinary tree, two for a dead tree and one for a hollow log. The harvest tests paid those counts, preserved the carried or equipped hatchet and removed the cut object. Chopping a stocked hollow log dropped its cargo intact on the original tile. A tool broken during a cut left the source and cargo in place. Restoring earlier scenery with the old save shape supplied the ordinary chop action. A separate session replacement retained prior cuts and their exact dropped contents.

The first compiling guide said “Chopping removes the source.” The same guide recommended a fallen branch. A passing fieldwork case cut that branch, received one length and found the spent branch on the same tile. The reader described the trimmed end and a second cut yielded nothing. The later guide restricts removal to trees and hollow logs. [Branch behavior](../../../../../Assets/Scripts/Gameplay/World/DryBranchSite.cs) · [Fieldwork case](../../../../../Assets/Tests/EditMode/Gameplay/World/GleanersFieldworkGenerationTests.cs)

**Ranged Look.** The final gate read the three authored natural sources while visible, then read them after visibility was lost. Only the visible snapshots supplied the tool and yield. An independent check at seven cells found no fixed yield for chance-based, spent, indestructible or burning wood. The indestructible source said it could not be cut, and the burning source reported fire. The normal interaction and inventory tests retain the actual source, tool and cargo checks. Screen cropping and whether someone chooses to act on the information require a play observation.

**The camp box.** The recipe and carried guide now name the marked loading verge as an alternative to wild ground. Ordinary settlement ground is protected. The two actual exceptions are Cinderhold’s workshop verge and Morrowfast’s bridge verge. Existing placement checks still apply there. Cinderhold checked the marked tile and adjacent protected tiles. Morrowfast exercised setting down a real box via its menu and putting freight in it. The final notes change brings the detailed placement advice into agreement with the overview. [Placement rules](../../../../../Assets/Scripts/Gameplay/Installations/HeldPlaces.cs) · [Cinderhold checks](../../../../../Assets/Tests/EditMode/Gameplay/World/CinderholdCompositionTests.cs) · [Morrowfast checks](../../../../../Assets/Tests/EditMode/Gameplay/World/MorrowfastBridgeBayActionTests.cs)

The final narrow run also included six verification-only cases in the private test assembly. They changed no production or checked-in test source. The box test opened the production inventory Examine document and read both its overview and details-only “Use notes” section. Four cases exercised the adverse timber states above. The initial hearth control assumed its inventory document had the same section heading and failed before reading the text. A separate one-case run on the same source read the ordinary hearth’s “Use notes” through the production guide collector and confirmed it describes ordinary ground without offering the box’s town exception. Of the release run’s 216 checked-in cases, 215 passed and one reproduced on baseline. [Independent reads](independent-guide-read.cs.txt) · [Corrected control](hearth-guide-control.cs.txt)

> CampBox / How to use / Select the box in your pack to see where you can set down a cache. Use clear wild ground or a marked loading verge.

> CampBox / Use notes / Placement needs an empty spot on open ground with all eight surrounding cells clear of solids and hazards. Use unprotected surface ground in the Spread, the Sodden, the Beating or the Stump, or a marked loading verge. Stay off roads, at least 3 cells from the area edge and more than 2 cells from doors, stairs and wells.

> CampHearth / Use notes: Placement needs an empty spot on open ground with the four cells beside it clear of solids and hazards. Use unprotected surface ground in the Spread, the Sodden, the Beating or the Stump. Stay off roads, at least 3 cells from the area edge and more than 2 cells from doors, stairs and wells. You can keep 8 standing in one area and 32 in the world. With two or more kits, make camp here sets down those with room.
