# Find carried storage in the pack

**Containers now includes the field satchel.** A carried camp box or base chest also appears when you filter for Containers. In the full pack those fixtures keep their place under Camp Equipment, so each carried item still appears once. Packaged lamp oil appears under Reagents and can also be found through the Materials filter.

## What the traveler did

On the previous native Mac player the Containers filter showed this traveler a waterskin and a tonic flask. Their field satchel was in Miscellaneous. In the corrected player the same filter showed all three. The traveler opened the satchel, chose **Stow from pack**, and put their spare iron key inside beside the knitmoss pad. After quitting and using Continue, they expanded the satchel, selected the key and chose **Take to pack**. The same key (11460) came back. The remaining pad (78578) stayed in satchel 78577. Both moves left the traveler at (73, 8), tick 24347, 15/43 HP and 705 drams.

The key belonged to the copied traveler. The satchel and pad came from the earlier controlled field-medicine playtest. In a separate branch the traveler’s two portions of purchased lamp oil appeared as one stack under Reagents in the full pack. Both the Reagents and Materials filters found that stack. The earlier player showed it only under Materials after it became a still input.

![Containers in the pack](containers-with-satchel.png)
![Expanded satchel and knitmoss pad before saving](key-inside.png)
![The original key selected inside the satchel after Continue](key-action.png)
![Two portions of lamp oil in Reagents](oil-filter.png)

## What else was checked

The native checks cover all five shipped load-bearing item holders, all twelve packed fixtures, all nine liquid-vessel blueprints, the lamp oil and close comparisons. The two freight packages retain their existing cargo rules. Liquid vessels are easy to find without gaining a loose-item stow action. Fixed scenery and tools retain their own roles. A full or locked holder remains recognizable and still enforces its access rules. Filtering exposes item categories and preserves content privacy.

Seven initial checks failed. The first broad run also found that a last healing drink from a satchel could highlight the newly returned flask. The selection now goes to the next previously visible item, or the previous one at the end of the list. All 412 focused checks passed on the final source.

A separate copy of the current traveler continued and resaved at tick 24337 with 11/43 HP, 705 drams, 32 carried entries and the Electrified, Poison and Wet effects on short sword 2075. All four production save files matched their starting hashes. The pack actions and oil filters were played on a private native Mac build. Other holders and the last-dose selection were checked by native tests. This slice made no change to the save format.
