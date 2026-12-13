# Keep the flask after giving first aid

Giving someone a bottled tonic now puts an empty flask of the recorded type back in the helper's pack. The same rule works when the patient is a willing civilian, companion or working porter. A brewer who used a clay flask receives an empty clay flask. Compatible empties can stack. Burn salve is spread from its wrapping and offers Apply. Existing saves pick up the corrected salve action.

## The scribe in Sill

The same private save started both runs at tick 2260. Kesset Lowbank had 13/20 HP after a sari-snake attack. The traveler had two healing tonics in stack 2706 and two ordinary liquid flasks. The original build and the candidate both used the same interaction from the cell immediately south of Kesset. [Treatment at 13 HP](sill-before.png)

| At tick 2270 | Earlier build | Updated build and fresh Continue |
| --- | --- | --- |
| Remaining medicine | One dose in stack 2706 | One dose in stack 2706 |
| Returned vessel | None | Empty four-unit tonic flask 12619 |
| Existing flasks | 9873 empty, 10242 holding 12 | Same two flasks and volumes |

Kesset reached 20/20 in the updated build. The traveler's own HP stayed at 40/40. After a fresh Continue the treatment option had disappeared for the healthy scribe.

## The working porter in Cinderhold

Brinna booked three fire-moss for seven drams and covered the four-dram fare. The traveler intercepted her porter after he picked up the moss. He had 9/28 HP. The menu offered dried meat, salt-cured perch and the healing tonic. The traveler gave him the tonic and kept both foods. [Choice on the road](choose-treatment.png)

The action took one turn. At tick 7600 the porter had recovered 15 HP and moved on. The traveler had an empty four-unit flask, ID 33209. Fresh Continue kept the same flask and the porter's 24/28 HP. He finished the delivery. The traveler collected seven drams from Brinna, taking the purse from five to twelve. [Porter after Continue](after-continue.png) · [Payment at Brinna's](delivery-payment.png)

The Sill replay used a copy of the earlier earned calm checkpoint. The Cinderhold replay started from the existing controlled wounded-porter fixture with a loaded camp box and a cured fish. This test supplied one ordinary healing tonic. Booking, walking, treatment, delivery and payment used GameBootstrap keyboard input in a private standalone Mac build on Apple M5. The four images are offscreen captures of the actual open menus. An independent reviewer checked the source, read the open menus and compared raw saved packs. All eight original fixture files matched their hashes afterward. [Saved state and menu receipts](receipt.json)

## Regression coverage

Ten initial cases reproduced missing returns, an invalid vessel accepted for treatment, or the old salve action. The final selection passed 708 of 709. It covered ordinary drinks, the actual clay flask used to brew the medicine, brewing again with that flask, prepared food, dressings, extra unrelated item actions, vetoes, late changes and old saved salve. The remaining case expects an injured companion to refuse raw lake perch. It failed identically against untouched main at `6d5a66ebb`. Both direct and cached meals use the same food rules, so that expectation warrants its own gameplay comparison.
