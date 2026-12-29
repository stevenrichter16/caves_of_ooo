from pathlib import Path
import json
from marsh import gas,r
post=gas('air-second')[-1][0][-1]
assert post>0
caption='One wait later the same cloud reads '+str(post)+'.'
photos=[['air/first-menu.png','C shows density 60 above the bog mire.'],['air/second-inspect.png',caption],['select-buildup/first-menu.png','The old save with density 117 offers Examine once.']]
(r/'gallery-photos.json').write_text(json.dumps(photos,indent=2))
play=f"""The traveler on seed 65 was at (43,12) in Overworld.15.8.0, looking east at marsh gas over mire at (44,12). The original traveler lit mire in play. This reused checkpoint includes the previously supplied hand bellows. No new equipment, terrain or cloud was supplied here. The gas has the same identity across these checks.

In the final private build, C offered one Examine action and showed density 60. Inspecting left the clock at 7120 and health at 33/42. One ordinary wait advanced to 7130. The reader now showed {post}. A fresh Continue at 7130 retained that reading. Selecting marsh gas from Everything here also identified the correct cloud, with the filter warning on its own air line and bog mire below. The menu still offered the hand bellows.

Fresh launches on the two older saves showed 59 and 117, respectively. Both readings agreed with the saved cloud, cost no turn and kept the poison warning. The numbers describe concentration. They do not predict a dose. The earlier [fan trials](../LampveinFanPreview20261127/README.md) cover the cost of actively thinning a cloud."""
end="""Independent design, source and recorded play review covered the change. The isolated copy of the production traveler retained tick 24337, location, 11/43 HP, 705 drams, 32 inventory entries and the three tracked effects after Continue and saving. All four production file hashes matched. Private Mac GameBootstrap on Apple silicon using keyboard input. The build completed with four warnings. No public Mac refresh, hardware controller, Intel, performance or full regression claim.

The observations, test reports and private saves are in `~/coo-verification/runs/CloudContact20261215` and the before comparison is in `~/coo-verification/runs/StairDetour20261215/gaswalk.log` and `gasinspect.log`."""
(r/'proof.md').write_text((r/'evidence-pre.md').read_text().replace('PLAY\n',play+'\n').replace('COUNT','567 of 567').replace('LIMITS\n',end+'\n'))
rows=['Examining a cloud over mire','Walking around a visible hazard on the way to the stairs',(r/'next.txt').read_text().strip(),
'A traveler deciding whether to wait, detour or move the gas can inspect its present density. Contact risks come from the actual effects attached to that cloud. Existing filter advice stays visible. Poisonous air and the surface below occupy separate lines. Waiting may increase the amount, and even a thin cloud may be harmful.',
f'An older Brine Camp cloud gained one free Examine action. Density 60 became {post} after one wait and persisted through Continue. Two other saves from the same starting point showed 59 and 117 correctly. All 567 focused native checks passed. Private Mac only.',
'Compare a free inspection and a wait with the existing fan and bellows. Contact risk remains visible as the cloud changes. No new simulation or machine capability is claimed.',
'At Brine Camp a cloud above burning mire could be pushed but lacked Examine. The selected cloud now shows density in C and the contact risk in Examine. Tested all nine shipped gas definitions, a cloud without an active payload, hidden owners and existing saves. On returning, Everything here still separated the cloud, the mire and the grass.']
(r/'docs.json').write_text(json.dumps(rows,indent=2,ensure_ascii=False))
