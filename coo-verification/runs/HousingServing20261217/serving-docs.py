from pathlib import Path
import shutil
m=Path(__file__).parent
docs=Path('Docs')
folder=docs/'Verification/MachineSystems/HousingServing20261217'
folder.mkdir(exist_ok=False)
images={'meal':'withdraw/proof-supper','sale':'hurt/proof-buyer-menu','visit':'watch/saw','slip':'check-pay/proof-slip-menu'}
for k,v in images.items():shutil.copyfile(m/(v+'.png'),folder/(k+'.png'))
(folder/'README.md').write_text("""# One serving at Peat Works

Can I feed an injured visitor without opening my pantry or slowing down a healthy buyer? A loose piece of meat in a pickup box used to stay private in all cases. It still does unless the owner chooses to share it.

## How to try it

1. Plan a fire clay pickup at your still. Leave a healing food in that camp box alongside the clay. Look at the box with **C**. Select **offer dried meat at the next clay pickup** or another eligible food. The offer is free. You can withdraw it at the same box.
2. Agree to the sale with Ressa. Check the serving, the walk and any door permission before agreeing. The offer covers one serving at this pickup. It grants no right to eat other food, use medicine or enter a private room.
3. After loading, a hurt Ressa can spend one action eating there. A healthy Ressa leaves the food and moves on immediately. On return, check the box for a dated receipt. The clay pays the same 16 drams either way.

![One serving at the camp box, with its healing range](meal.png)

![Ressa's sale shows the entry and meal terms](sale.png)

## What changed in play

The same real cutter, still, placed box and closed timber door from the [entry trial](../HousingPeat20261217/README.md) were used. Construction materials were supplied. Each injured comparison set Ressa to 11 of 20 HP at the rig at tick 5660. No scheduled injury or fatigue was added. The traveler stood south of her and booked the same clay. The trip was twelve steps each way plus opening and closing. Ten ticks was one action here.

| Visit | At loading, 5800 | One turn later | Back at the rig |
|---|---|---|---|
| Healthy with offer | 20 HP | Entered doorway, meat stayed | 5940, 20 HP |
| Injured, food private | 11 HP | Entered doorway, meat stayed | 5940, 11 HP |
| Injured with offer | 11 HP, saved and quit | Continued, ate at the box, 16 HP | Continued again, 5950, 16 HP |

In all three cases one payment became available at loading. In the interrupted case the traveler collected it back at the rig, saved, continued and walked back. The receipt and empty box agreed at 6040. Ressa still held both measures. No second payment appeared.

![Dated receipt on returning, with payment collected](slip.png)

### What if I change my mind?

- Withdrawing immediately at 5570 took no turn. Cancelling the clay sale during a different walk also retired its meal offer. The clay and meat stayed together, and the buyer recovered her 16 dram budget.
- For a close view the traveler walked ahead and opened the door. At 5770 Ressa was approaching. The reserved box refused to open but still allowed withdrawal. From the same save, withdrawing left Ressa at 11 HP with the food untouched. Keeping the offer let her eat at 5860, restoring 9 HP. This was a separate roll from the 5 HP above. Ressa left the door the traveler opened alone.
- From a fresh Continue at 5850 after pickup, the traveler collected the 16 drams at the box and withdrew the serving before Ressa's next action. Both commands were free. At 6010 the meat remained, Ressa was back with both measures, and payment was settled.

![Separate witnessed visit. Ressa loads the clay and eats on her next turn](visit.png)

## Design and evidence

Choosing at the box keeps the other contents private. The agreement repeats only the owner's offer. A single promise binds to the placed box, still, chosen item, named worker and order. A guard change leaves it alone. The sale releases the box before eating, so check the stock again. Even an identical replacement stack stays private. Permission ends on use, refusal or cancellation. The ordinary worker meal and pickup share checks on ownership and available stock. Neither a sale nor a serving grants a general care role.

The comparison would be weak if a healthy visit took longer or an old choice could consume a substitute. The first trials caught both protected food being eligible and a reserved box blocking withdrawal. Independent design and source review also caught the difference between creating a visible offer and remembering it when the still leaves sight. The lesson is to attach consent to what the visitor may use and keep the right to revoke it separate from opening storage.

Private Apple silicon GameBootstrap keyboard trials, 17 checked saves and 1,152 passing focused EditMode cases, including 42 new cases. Native coverage includes 14 ordinary healing foods, other effects excluded, partial stacks across save and reload, reservation changes, stale choices, guard changes and retreat at 5 HP. Severe injury can put recovery first. Directly observed visitor health changes used controlled injuries. No public package, Intel run, full regression, medical supplies, overnight service or general invitation is claimed. Independent source and recorded play review found no remaining blocker for the serving.

The existing traveler continued and saved again in a separate copy at 24337 with 11/43 HP, 32 pack entries and the same worn gear, currency and tempered sword effects. All four protected original hashes matched. Private records are in `~/coo-verification/runs/HousingServing20261217`, including the test XML, save comparisons and play logs.
""")
rows={
'DesignLab/HOUSING-DELIVERY.md':"Offer one healing food at the planned clay box. Ressa can eat it after pickup if hurt. She leaves it alone when healthy. Withdraw just the meal even while the box is reserved. A dated receipt tells you what she took.",
'PLAYER-ACTION-AUDIT-PLAN.md':"Can I feed the visitor and keep the rest of my food private? The clay pickup used to leave every serving untouched. Now the owner can offer one. In a matched private test an injured Ressa gained 5 HP after Continue. A healthy visitor and an injured one with no offer left the meat. Revocation after payment preserved both the 16 drams and the food.",
'MACHINE-SYSTEMS-DESIGN.md':"The peat still's pickup can carry an optional meal agreement. The worker spends one action at the loading square only if hurt and still allowed to use that exact serving. Box access, door permission and payment remain independent. A later medical offer needs its own reason to act.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"Ressa can accept one offered meal during her clay pickup. Healthy visits take the original time. In a separate witnessed visit she gained 9 HP at the box. A private box, a cancelled job and a withdrawn offer kept the food. Other amenities remain open.",
'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"One serving verified in private GameBootstrap. The same injured buyer with and without permission took one extra turn only when eating. Withdrawal worked before booking, during the walk and after payment. 1,152 focused passes, 17 checked saves, independent review, traveler-copy Continue and four protected hashes. Next compare a medical need with an ordinary wound. No new public Mac."
}
owned=(m/'owned').read_text().splitlines()
for relative,body in rows.items():
 p=docs/relative
 s=p.read_text()
 tag='## December 17 · A clay pickup behind a closed door'
 assert tag in s and 'HousingServing20261217' not in s
 if relative.startswith('DesignLab'):s=s.replace('Other workers and guest benefits remain open.', 'Ressa also used an offered serving when hurt. Medicine, overnight visits and return services remain open.')
 link=('../' if relative.startswith('DesignLab') else '')+'Verification/MachineSystems/HousingServing20261217/README.md'
 p.write_text(s.replace(tag,'## December 17 · One serving at Peat Works\n\n'+body+' [Trial and instructions]('+link+').\n\n'+tag,1))
 owned.append(str(p))
owned.extend(str(p) for p in sorted(folder.iterdir()))
(m/'all').write_text('\n'.join(owned)+'\n')
