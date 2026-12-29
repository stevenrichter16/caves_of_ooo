from pathlib import Path
import shutil,xml.etree.ElementTree as ET,json
r=Path.home()/'coo-verification/runs/StoredRemedies20261214'; repo=Path.cwd()
res=ET.parse(r/'key-green.xml').getroot();focused=ET.parse(r/'key-recheck.xml').getroot();prior=ET.parse(r/'key-prior-pursuit.xml').getroot()
def cases(tree):
 return {c.get('fullname'):(c.get('result'),c.findtext('failure/message','').strip()) for c in tree.findall('.//test-case')}
allcases=cases(res);allcases.update(cases(focused))
failures={k:v for k,v in allcases.items() if v[0]!='Passed'}
assert all(cases(prior).get(k)==v for k,v in failures.items())
total=len(allcases)-len(failures)
summary=f"{total} of {len(allcases)} distinct focused cases passed across the broad run and the final rerun. The stored-key archive scenario passed after the fixture activated its zone."
if failures: summary+=" The unrelated contained-enemy pursuit assertion also failed on the previous release: its test expects Chase after twelve turns and the actor reports Wander."
assert (r/'stored-key-reloaded').exists() and (r/'carried-key-current-compatibility.json').is_file()
v=repo/'Docs/Verification/MachineSystems/CarriedKeys20261214';v.mkdir(exist_ok=True)
for w,caption in [('key-direct','open-strongbox'),('key-continued','key-in-satchel')]:shutil.copyfile(r/w/(caption+'.png'),v/(caption+'.png'))
link='[Strongbox and satchel playtest](Verification/MachineSystems/CarriedKeys20261214/README.md)'
v.joinpath('README.md').write_text(f"""# Unlocking with a key in the satchel

A traveler walked to a naturally generated iron strongbox at (62,8), in Overworld.10.9.0. Their own spare iron key was tucked in a field satchel beside a knitmoss pad. Could the traveler use the familiar **Unlock** action while the key stayed there?

## Two ways to reach the same contents

Before the change, Unlock said the box was locked. Moving the same key into the loose pack and trying again opened it. Both branches began beside box 55505 at tick 24837, with 15/43 HP and 705 drams. The private fork used an existing traveler’s key 11460 and the field satchel 78577 and knitmoss pad 78578 supplied in the earlier inventory test. The box, its contents and the walk were ordinary world play.

In the corrected native Mac player, **C → northeast → Unlock** opened the strongbox with the key still inside the satchel. **Open** showed the gold and healing tonic already inside (55506 and 55518). A fresh Continue still offered Open. Expanding the satchel showed the same spare iron key. The saved box, its contents, the key’s holder, the other pad, HP and money matched after Continue. Both ways used the existing menu action at tick 24837. Bumping a closed keyed door retains its separate stationary action.

![Opening the iron strongbox](open-strongbox.png)
![The key in its field satchel after Continue](key-in-satchel.png)

## Which keys and locks count

All six shipped key blueprints and all eight keyed lock blueprints use the shared matching rule. Both iron keys open ordinary iron locks. The counter-store key, receiving counterfoil, quarantine inspection key and keeper’s key fit their own locks. Native tests cover satchels, packed camp boxes and packed base chests. A reachable loose key still has priority. A mismatch, sealed or reserved storage, a reserved key, a holder on the ground or an unauthorized door preserves the lock. No key is spent or moved. A locksmith payment and a guest locker claim have separate requirements.

NPC retreat prediction uses the same key lookup as the actual movement attempt. The archive’s journal and resealing action recognize the same keeper’s key. The register’s location, the traveler’s position and the archive’s earlier decisions remain separate conditions. The full custody test covers opening, resealing and reporting to both parties with the loose key and with the key stored.

Nine of 17 new checks failed on the previous version. {summary} The native Mac playtest covered the ordinary strongbox. The other locks, archive outcomes and NPC movement were exercised in native tests. The copied production traveler also continued and resaved with their 32 carried records, three tempered effects, 705 drams and 11/43 HP. The four original save files retained their hashes.

The player already knew the box was locked and had the right key. Remembering which pocket holds it added an extra menu trip without changing the result. Keeping the key in its holder also preserves the traveler’s packing choices. The comparison that would overturn this decision is a sealed or reserved kit granting use of a key that its owner could not reach.

The public Mac at `7c72be000` includes the earlier stored remedies, pack categories and first archive conversations. The carried-key playtest used a newer private build. Raw native saves, input and receipts are in `~/coo-verification/runs/StoredRemedies20261214`.
""")
for path,paragraph in [
 ('Docs/MACHINE-SYSTEMS-EXECUTION-PLAN.md',f'**December 14 — Unlock from the satchel.** A traveler used their existing spare key on a naturally generated iron strongbox. Carrying the key loose or inside a satchel opened the same contents at the same tick. Continue kept the strongbox unlocked and the key in its satchel. {total} distinct focused checks passed. '+link),
 ('Docs/MACHINE-SYSTEMS-DESIGN.md','**Keep a reusable key where the traveler packed it.** Opening a keyed lock can use a matching key in accessible carried storage. The same rule informs NPC movement and the keeper’s key check at Stillleaf. A locked kit, a freight reservation or a door belonging to someone else still limits access. '+link),
 ('Docs/WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','**Second pass — Carry the key past the crossing.** A traveler can unlock the iron strongbox they find on the road while keeping their key packed. NPCs can use the same rule on an accessible retreat door. '+link)]:
 p=repo/path;s=p.read_text();p.write_text(paragraph+'\n\n'+s)
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();i=s.index('## Ask an ordinary first question');s=s[:i]+'''## Unlock with a key in carried storage

Try Unlock on a visible keyed door or chest with the matching key in an accessible packed holder. Compare withdrawing the key first, then return after Continue. The box should open and the key should stay where it started. Use the same check across all matching key families and keep storage and door permissions intact. '''+link+'\n\n'+s[i:];p.write_text(s)
