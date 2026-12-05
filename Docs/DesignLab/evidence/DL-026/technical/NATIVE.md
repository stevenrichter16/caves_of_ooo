# Native EditMode results

Unity 6000.3.4f1 ran the tests in an isolated project. The broad run at `431040ba9` passed 2,866 of 2,874 cases, with two failures and six inconclusive results. The two failures expected the independent Gantry grain recipient and Cinderhold smith to refuse deliveries by weight. The revised fixtures check both recruited and independent recipients, including a second delivery attempt after dismissal at the same configured weight limit. Both passed in the final run. [Broad results](unity-431040ba9-gate-145720.xml.gz)

The final run at `687ca418a` exercised 20 fixtures. Of 817 cases, 812 passed and five inventory ledger cases failed. All 303 cases in the seven consignment fixtures passed, as did the regional actions, barter, companion pack and gear, gallery and three disk-backed Continue cases for an overloaded recruit. The previous delivery reproduced the same five failures with identical assertions and values. [Final results](unity-687ca418a-focus-151813.xml.gz) · [Five-case comparison at 743dedd8d](unity-743dedd8d-focus-152512.xml.gz)

| Inventory behavior | What the failures show |
| --- | --- |
| Dagger rows | Three cases share the same symptom. Two matching carried daggers each occupy a row, including when they have the same temperature. With a third dagger equipped, the ledger shows three rows. Ordinary pack grouping treats the dagger’s clattering component as ineligible. The temperature and equipped-selection checks stop at the initial row count. |
| Dropping a counted stack | The two dried-meat stacks group and show five total units. Choosing Drop on the selected stack opens the quantity chooser. The fixture checks for a removed stack before confirming a quantity, while both stacks still belong to the player. |
| Inventory icons | CampGuard, CampPumpIntake, ClayFlask, GleanersSaleBox, GodRecipeBook, TonicFlask, WoodenHoe and WritingInkVial lack a dedicated icon. The shared fallback appears for those entries. |

Across the two candidate runs, 3,194 distinct cases have a latest observed result. Of those, 3,183 passed, five failed as above and six were inconclusive. Every one of the previous delivery gate’s 2,001 cases is accounted for. Its 1,946 passes stayed green and its 49 provisioner failures passed. The allocation counter could not detect an intentional allocation for Beating, Grovelands, Overwrit, Sodden, Spread or Stump on either delivery, so the six map measurements remain unverified. [Case-by-case comparison](native-gate-comparison.json)
