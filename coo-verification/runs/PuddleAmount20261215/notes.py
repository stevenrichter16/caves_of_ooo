import xml.etree.ElementTree as ET
from pathlib import Path
import sys,shutil
e=Path(__file__).resolve().parent
res=ET.parse(e/(sys.argv[1]+'.xml')).getroot()
assert res.attrib['result']=='Passed'
n=int(res.attrib['passed'])
assert n==int(res.attrib['total'])
assert len([a for a in res.iter('test-case') if 'PackAir' in a.get('name')])>=19
d=Path('Docs/Verification/MachineSystems/AirOutFromPack20261215');d.mkdir()
for old,new in [('check/old','before'),('proof-pack/first','pack'),('proof-cloth/choice','cloth'),('proof-again/forty-two','third'),('proof-reload/torch','continued')]:shutil.copyfile(e/(old+'.png'),d/(new+'.png'))
(d/'README.md').write_text((e/'receipt.md').read_text().replace('NATIVE_RESULT',f'{n}/{n} focused EditMode cases passed, including distinct wet tools and awnings, competing bellows work, hidden sources, weather changes, dry, frozen and stacked exceptions, late interruptions, and removing the final dampness.'))
link='[Play evidence](Verification/MachineSystems/AirOutFromPack20261215/README.md)'
for name,note in [
('MACHINE-SYSTEMS-EXECUTION-PLAN',f'**December 15 — Air out from the pack.** In a shower, both the carried torch and the west awning took one turn to go from 72% to 57%. Continue kept the same torch at 57% and later 27%. All {n} focused checks passed.'),
('MACHINE-SYSTEMS-DESIGN','**Choose the wet item or the surface.** The same Air out action checks dry footing, current weather and the selected adjacent shelf, standing awning or repaired guest-cloth. The number on the row shows how much moisture one turn removes. Other actions on a wet tool remain available when their own conditions hold.'),
('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','**Second pass — A wet torch in the rain.** Use nearby cover directly from the item, or browse the gear at the awning. Moving out of reach removes the choice. This expands access to existing surface work without adding a recipe or changing natural drying.')]:
 p=Path('Docs/'+name+'.md');s=p.read_text();p.write_text(note+' '+link+'\n\n'+s)
p=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md');s=p.read_text();i=s.index('## Next checks outdoors');j=s.index('## Explain an unavailable item action',i)
p.write_text(s[:i]+'''## Next checks outdoors

At 27% the wet torch still says it douses flame. Check the actual threshold, preview, and nearby-fire requirement against lighting from both sides of the range limit. Compare with other wet items before changing a general effect description. Warm hearth drying is a separate command. Follow with a different kind of outdoor action.

## Air out from a wet item

The carried torch and the standing awning both offered 72% to 57% in a shower. Two more turns reached 27% through Continue. Fixed shelves and repaired guest-cloth share the selected-item shortcut. '''+link+'\n\n'+s[j:])
