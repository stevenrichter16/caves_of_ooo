# What left Maren’s counter

A traveler who has heard Holt’s full local account can now ask Maren to show them a dispatch, read it with her permission, and choose how much to tell Corvin. The tally records one paid load on the upland route. Its balance column is blank. Only the reader earns that observation in Field Notes. Maren keeps the paper.

### Three moments from one outing

| What Juniper wanted | What the game showed and what Juniper did |
| --- | --- |
| Check the old cellar story before speaking about someone | “I have only his word on that.” Juniper opened the storehouse crate, found meat, spark-root and two coins, and left its contents alone. Holt pointed out Maren to the east. [Old account](dl28-juniper/view-004.png) · [Crate](dl28-juniper/view-016.png) |
| Find out what the family actually sold | Juniper accepted Maren’s offer, chose the separate read action and inspected the resulting Field Note. “One paid load went upland. There is no balance figure.” They went to Petra for another account, then returned to Maren to ask what the load bought. Maren said meal and lamp oil. [Readable slip](dl28-juniper/view-021.png) · [Entry](dl28-juniper/view-022.png) · [Field Notes](dl28-juniper/view-023.png) |
| Tell Corvin enough for him to ask his own question | “I want to leave Holt out of it.” Residents offered directions to Maren alone. Juniper tried three other buildings, eventually found Corvin and chose to report one paid dispatch. They stopped when he tied a knot for it. [Failed inquiry](dl28-juniper/view-045.png) · [Report](dl28-juniper/view-056.png) · [Corvin’s response](dl28-juniper/view-058.png) |

Juniper was a fresh simulated player on gameplay `ce0cc99ad`. They had the earlier character’s save and ordinary controls. Their purpose was open-ended. The coordinator supplied no route or witness names. Their entire outing, including the search for the wrong cellar, is available in the [plain-text journal](dl28-juniper/PLAYER.txt). [Start at turn 3790](../DL-027/dl27-slate/return-replay) or [resume beside Corvin at 5050](dl28-juniper/disclosure-replay).

### What changed after this trip

The revised dialogue lets returning travelers ask Holt which store he counted. He dates the old count to three seasons ago. The original saved testimony remains alongside that clarification. Choosing to fold the tally withdraws the current invitation. After a reader asks about the sale, they can ask Maren how to recognize Corvin and ask residents where they saw him. A usual work area and an actual sighting have different meanings. [Old words and clarification](release-check/holt-field-notes.jpg) · [Closed invitation](release-check/folded-actions.jpg) · [Maren’s direction](release-check/corvin-direction.jpg).

The signed `ce0cc99ad` comparison began from turn 3440 with partial testimony and from turn 3790 with the full account. The partial account produced ordinary chat and trade. The full account let the reader decline, return, accept, save before reading, and read after a fresh launch. After another launch Corvin remembered the disclosure and the player kept one disclosure entry. The operator knew where both people lived. [Raw comparison](directed/PLAYER.txt) · [Saved consent](directed/consent-replay) · [Saved disclosure](directed/reported-replay) · [Receipt](directed/receipt.json).

On signed revision `27b6ade07`, a source-informed operator reproduced Holt’s clarification, withdrew and renewed consent, then asked Maren for Corvin’s description and directions. She distinguished where she last saw him walking from where he usually worked. The operator used prior route knowledge to reach him. His ordinary interaction menu recognized him, while Examine still showed generic elder details. [Release journal](release-check/PLAYER.txt) · [Recognized elder](release-check/recognized-corvin.jpg).

### What players did with the revision

On `27b6ade07`, Elm was asked to decide what to share with Corvin and find him. No one supplied a route. Elm asked how to recognize him and tried a resident's earlier southeast sighting. The first direction led to a smith who could not help. Holt had seen Corvin farther west. Elm followed that report, found the actual elder, limited the disclosure to the single paid cart, and saved at turn 4630. While walking, they accidentally destroyed a storehouse crate. [Plain-text outing](dl28-elm/PLAYER.txt) · [Matched directions and failed lead](dl28-elm/README.md).

In the first directed revisit Corvin tied a knot all over again. On the final signed release, the returning Juniper recorded their recollection before seeing a frame and chose to speak to him first. This time he felt the existing knot, remembered what they had told him, and kept the family discussion private. “I have my answer about whether he remembers; he has not told me if they spoke. I am happy to give them that privacy.” They saved and stopped. No additional delivery, timer or claim about an offscreen conversation was needed. [Own words and inputs](juniper-return/PLAYER.txt) · [Remembered knot](juniper-return/view-004.png) · [Saved return](juniper-return/replay).

### Release and disposition

Installed signed Mac gameplay source `5f76f4ffb8d63d7bfde25ae52bb4c654a9d844ea`. The staged player ran Juniper’s own save. The installed universal bundle booted to its title, and the four preexisting quicksave files retained their bytes. The final native EditMode run passed **184 of 184** across eleven fixtures. It covered consent, separate reader identity, legacy testimony, loss of sight during selection, repeat reads and disclosure, old and absent household identities, directions, ordinary interaction and Save/Continue. No world-generation or inventory schema changes. [Compressed native XML](technical/house-5f76f4ffb.xml.gz) · [Build identity](technical/release/installed-build.json) · [Installed title](technical/release/installed-title.png).

**Keep** the split between what Holt said, what the player read, and what they choose to share. **Problem observed**: an old saved log can still assert that the stock is intact, and the storehouse has no cellar a traveler can inspect to settle the current balance. Holt’s optional clarification helped a directed reader interpret the old claim. **Next check**: observe a human returning to an older full-account save. If they search the old store without finding or trusting the clarification, reconsider how the dated source is surfaced. These native sessions establish simulated choices and technical persistence. They do not establish human retention.
