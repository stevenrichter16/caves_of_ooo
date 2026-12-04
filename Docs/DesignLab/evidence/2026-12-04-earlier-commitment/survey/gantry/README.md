# Whose count reached the filter-sand job?

The seed-65, level-two traveler left Posy at tick 17640 with 86 drams, 41 HP and a 28/30 pack. Gantry, Wellmeet and the filter-sand pan were still unvisited. Three runs of the unchanged game used this same save.

| At Gantry | What the traveler did | What changed at Wellmeet |
| --- | --- | --- |
| Back six | Take the registrar’s concern. Walk to the posted manifest, read the sixth crate entry and report. Receive 10 drams. | The merchant has heard that cloth caravans can use Gantry again. |
| Countersign five | Take the concern, countersign the exchange’s count beside the registrar and report. Receive 10 drams. | The merchant has heard about the short count. |
| Decline | Refuse to judge. Keep the traveler’s original 86 drams. | No news about either count. |

On every route Sennel Stillcup, the original merchant in this managed world, offered the same job. The six-pound sealed sack at the filter pan (3,3) was the sole original `regional:65:wellmeet-filters:source`. The sack had no public container or separately lootable contents. The first overweight pickup failed. The traveler left both dried meats at the pan, picked up the sack, took it back to Sennel and received 12 drams and a fire clay. The handover consumed the original and raised shop stock from one silver sand to three. Return visits gave no second delivery.

Sennel uses barter. Buying exactly two sand back cost **5 trade value**. The actual trade gave the earned clay (1) and the traveler’s hand bellows (4). An alternate offer of the carried carrot and emberwheat seeds was enough (7). The traveler then spent both sand on the cracked pan scales, activating the ordinary ×0.97 market rate for the patch’s 900 ticks. Their untouched pack had contained no iron, binding, grit or loose sand. Dovrek’s native shelf held the complete lasting repair at a quoted barter value of 59, consisting of a stack of two iron spikes (39) and one binding (20). Outside this local inventory, coarse grit is an alternate loose ballast. The ordinary firm repair and the purchase of returned sand remain independent routes.

The previously recorded Gantry pale-salt import already let a traveler who backed six purchase pale salt at Gantry and forge a lasting weapon at Cinderhold. It did not interrupt the original sand delivery here. The undisturbed exchange archive at Gantry tick 2150, seed 65, is a second native starting point before both count and pan choices. The managed control from that archive also completed the named handover. The later Posy traveler is the matched comparison recorded above.

[Common Posy save pair](../../../2026-12-04-posy-harvest-choice/native/pick-return/) · [Original stock and forge play](../../../../../Verification/MachineSystems/GantryCaravanStock20261128/README.md) · [Three matched receipts](managed.log.gz) · [Earlier neutral delivery](exchange-2150.log.gz) · [Gantry actions](GantrySurvey.cs)

Run `python3 ../sill/replay.py gantry /path/to/EditModeRunner/bin/Debug/net8.0` here. It verifies the in-repository native save pair before replaying. Each branch uses ordinary spawned content and public action handlers through the managed game-core assembly. The driver moves the traveler and spends local movement turns. It does not run the complete Unity NPC/input clock. Generated names and step counts can differ in the Editor. The earlier Gantry archive’s save hash is `2eb1cd4c3b52a72489920d383dcb68c8178fd73285df035b0a2c16875eb8bec1`.
