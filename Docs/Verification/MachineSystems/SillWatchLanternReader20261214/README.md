# Reading Sill’s watch lantern

Can a traveler standing beside a repaired lantern tell whether their work lasted and whether there is anything else worth doing? In a prior native player the repaired watch lantern showed only a physical description. The warden said it was out and offered to reforge it again if the player still had oil. That conversation could send someone back for supplies they had already provided.

The physical lantern now shows its saved state. A guttering lantern lists one ward oil to spend and the paper recipe to keep. A kindled lamp says the light will fade. Once the repair holds, the lamp points to the warden and a grimoire copy. After teaching, it identifies the trained warden. Someone happy with the steady light can keep the book and their money. Teaching introduces no extra light radius or requirement to return for upkeep.

![The guttering lantern and its repair bill](lantern-before.png)

## A book for the warden

On a copy of the existing traveler, the warden confirmed the repair and said he would keep a grimoire copy to learn his trade. With a spare ward oil and the original recipe still in the pack, the repaired warden offered no repeat oil handover. The traveler walked to Sill’s scribe and bought the one grimoire copy on the shelf for 41 drams. The purse fell from 669 to 628. This was the quote for that traveler at 42% trade performance.

![The scribe quotes the grimoire copy](scribe-price.png)

The traveler went back to the warden and gave him copy 53069. Recipe 90469 and the spare ward oil 52906 remained in the pack. On a fresh Continue the traveler walked to the same lantern, at (5,10), and examined it at tick 28977 with 34/43 HP and 628 drams. Its name was now *warden’s beacon*. Its description said the warden knew how to maintain it. The unrelated watch lantern beside the road at Quiet’s Door continued to show only its ordinary description.

![The same lantern after teaching and Continue](wardens-beacon.png)

## Verification

Apple M5, standalone native GameBootstrap player, ordinary movement, trading, conversation and Examine. Read-only save coordinates helped find people and the lamp. The physical guttering, steadily repaired, and warden-maintained lamps were examined on existing earned saves. Temporary kindling was exercised in native tests. One game day is 1,200 ticks. The 80-tick kindle remedy now reads “about 2 hours.” The same existing world-time formatter serves the legacy well and oven bills.

Before the change, six lantern reader cases and three warden cases failed in the targeted baseline runs. Final targeted run passed 347 of 347. It covers both Examine paths, all four stages, saved state before rendering, markers, unbound lookalikes, a different world, normal repair bills, trade and conversation. Independent source and recorded gameplay reviews confirmed the observed costs and all three physical readings. A copy of the current traveler continued and saved again at tick 24337 with 11/43 HP, 705 drams, 32 carried entries and all three effects on sword 2075. All four original save-file hashes matched. Local logs, private saves and native screenshots are in `~/coo-verification/runs/TallySeedAccount20261214`. The older ward-oil trip remains the provenance of the original lamp repair.
