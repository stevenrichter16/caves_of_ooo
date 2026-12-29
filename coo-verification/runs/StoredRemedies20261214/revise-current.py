from pathlib import Path
import json,tomllib,sys
r=Path.home()/'coo-verification/runs/StoredRemedies20261214'
cfg=Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml'
d=tomllib.loads(cfg.read_text());old=d['prompt']
if not (r/'prior-schedule.txt').exists():(r/'prior-schedule.txt').write_text(old)
paragraphs=old.split('\n\n')
def change(t,new):
 indexes=[i for i,s in enumerate(paragraphs) if s.startswith(t)];assert len(indexes)==1,t;paragraphs[indexes[0]]=new
key=sys.argv[1] if len(sys.argv)>1 else ''
msg='CURRENT WORK — Active every 30 minutes, simple expected actions first. Direct use of accessible stored cures shipped on main and in the public Mac at 7c72be000. 464/464 focused checks. In an isolated Brine Camp playtest the same sumpsieve pad cleared natural gas poisoning directly from the satchel or after ordinary withdrawal. Both took one turn, left the same 11/42 HP and kept the other two pads. Fresh Continue retained the result. All ten cure blueprints checked in native tests, including bottle returns and comparisons. The prior storage filters (43b324c30) and first archive conversations (340f4fffa) are now also in the public Mac. See Docs/Verification/MachineSystems/{StoredRemedies20261214,PackStorageCategories20261214,ArchiveFirstQuestions20261214}. Original four files were hash-verified. Keep the separate overnight shift paused.'
if key:msg+=' '+key
change('CURRENT WORK —',msg)
change('CURRENT PUBLIC MAC —','CURRENT PUBLIC MAC — ~/coo-builds/pack-and-archive-remedies-20261214/Caves of Ooo.app at 7c72be000. Universal, strict signature verified, original bundle identifier. Rollback is ~/coo-builds/wellmeet-and-field-medicine-20261214/Caves of Ooo.app at 33e663abd. Keep the named older releases, M3c, Steam Deck and normal saves under the retention policy below.')
if key:
 change('NEXT SIMPLE CHECK —','NEXT SIMPLE CHECK — At an ordinary shop try selling several identical loose goods to a buyer who can pay for some but not all. Can you see how many they can afford, change just the quantity, and finish the smaller sale from the same screen? Compare a rich and a nearly out-of-cash buyer and the same stack sold one at a time. Check standard cash purchase/sale vs negotiated trades and protected stock separately. Try real controls before changing code. Reuse existing trade work and fix a concrete missing action, misleading explanation or lost selection. Then choose a different everyday situation.')
else:
 change('NEXT SIMPLE CHECK —','NEXT SIMPLE CHECK — At Overworld.10.9.0, the traveler reached naturally generated iron strongbox 55505 with earned spare key 11460 in satchel 78577. Unlock refused. Withdrawing that key first opened the same chest at tick 24837. Root is validating the shared key lookup across doors, chests, holders and access controls, archive custodian rules and NPC movement. Reuse the iron-box-doorstep checkpoint in ~/coo-verification/runs/StoredRemedies20261214. Verify the same physical key, chest contents, actual opening and fresh Continue. This change is in progress; commit, verify and refresh the next check when accepted.')
prompt='\n\n'.join(paragraphs)
args=dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'],prompt=prompt)
(r/'next-schedule.txt').write_text(prompt);(r/'next-schedule-args.json').write_text(json.dumps(args))
