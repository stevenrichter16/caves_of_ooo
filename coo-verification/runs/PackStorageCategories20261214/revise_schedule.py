from pathlib import Path
import json,tomllib,sys
r=Path.home()/'coo-verification/runs/PackStorageCategories20261214'
p=Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml'
d=tomllib.loads(p.read_text()); old=d['prompt']
(r/'prior-schedule.txt').write_text(old)
paragraphs=old.split('\n\n')
def replace(starts,body):
 ids=[i for i,para in enumerate(paragraphs) if para.startswith(starts)];assert len(ids)==1,(starts,ids);paragraphs[ids[0]]=body
replace('CURRENT WORK —', 'CURRENT WORK — Active every 30 minutes. The carried storage and lamp-oil categories shipped on main at 43b324c30: 412/412 focused checks. On a copied existing traveler, the exact key 11460 went into satchel 78577 next to pad 78578 and came back after Continue. The same earned lamp oil appears through Reagents and Materials. Quillhold and Salt-Vault first-contact dialogue shipped at '+sys.argv[1]+'. The traveler asked about Hollin’s map, declined then accepted her memory-marble, continued, and reached Teodra. She explained her ledger before offering mute-stone. Ordinary work and file questions no longer assume previous conversations. Both stones survived Continue, 100/100 focused checks. See Docs/Verification/MachineSystems/{PackStorageCategories20261214,ArchiveFirstQuestions20261214}. Current-save compatibility tested in isolation; four production files match their starting hashes. These are newer than the public Mac recorded below. Combine them with the next coherent public Mac milestone. Keep the separate overnight shift paused. Wellmeet personal commissions and direct knitmoss use remain verified at feee8d979 and 33e663abd. The former lamp-oil category regression is now resolved.')
replace('NEXT SIMPLE CHECK —','NEXT SIMPLE CHECK — A traveler carrying a satchel with a cure should be able to recognize and treat an actual matching condition. Compare using the loose item and opening the bag, in a copy of an earned play session. Inspect all ten CureTonic blueprints and their actual effects. Keep bottled remedies, dry dressings, healing, cures and other effects distinct. Use a real matching condition and an ineligible comparison. Establish the expected action, turn cost, remaining stack, exact owner, valid flask return and what survives Continue. Preserve the original save. Confirm the actual mismatch before choosing a fix. Then move to another small everyday action in a different system.')
prompt='\n\n'.join(paragraphs)
args=dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'],prompt=prompt)
(r/'next-schedule.txt').write_text(prompt);(r/'next-schedule-args.json').write_text(json.dumps(args))
