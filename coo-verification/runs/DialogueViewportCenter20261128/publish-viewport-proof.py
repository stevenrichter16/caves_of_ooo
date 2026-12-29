import hashlib,json,shutil
import xml.etree.ElementTree as Xml
from pathlib import Path

run=Path(__file__).resolve().parent
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/DialogueViewportCenter20261128'
read=lambda name:json.loads((run/(name+'.json')).read_text())['data']['result']
positions=read('actual-viewport')
assert max(abs(delta) for delta in positions['centerOffset'].values()) <= 1
assert read('tally-before')==read('tally-after')
green=Xml.parse(run/'green.xml').getroot()
assert green.get('passed')=='241' and green.get('failed')=='0'
red=Xml.parse(run/'red.xml').getroot()
assert red.get('failed')=='2'
guard=json.loads((run/'guard-after.json').read_text())
assert all(not section['changed'] for section in guard.values())
proof.mkdir()
image=proof/'centered-rack.png'
shutil.copy2(run/'screens'/'centered-rack.png',image)
(proof/'observations.json').write_text(json.dumps({
    'position':positions,'tally':read('tally-after'),'red':2,'passed':241,
    'screenSha256':hashlib.sha256(image.read_bytes()).hexdigest(),
    'normalFiles':guard,'preferences':json.loads((run/'preference-restoration.json').read_text())
},indent=2)+'\n')
(proof/'README.md').write_text("""# Conversation placement in the gameplay viewport

The active map camera supplies the center of the dialogue card, including
its sidebar, hotbar and letterbox offsets. The card scales proportionally
when the playable rectangle is narrower or shorter than the card. Pointer
targets use the same card transform after its position or scale changes.

Ordinary Continue at Tally loaded the earned save. Interact and Chat opened
Darret’s rack. The drawn card’s center matched the actual gameplay viewport
on both axes to within one screen pixel. Its bounds stayed inside the map
and the original stock, Ink, HP and tick matched after closing the card.

The two new placement cases failed against the original full-screen center.
All 241 focused cases passed after the change, including a narrow viewport,
viewport movement while open and the transformed reply hitbox.

[Centered rack](centered-rack.png) · [Measured viewport and card](observations.json)
""")
p=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
prior=p.read_text()
p.write_text("""**Conversation is centered in the gameplay map — November 28, 2026, America/Chicago.**
Darret’s continued rack card measured within one pixel of the actual
remaining map center, horizontally and vertically, with the sidebar and
hotbar beyond the card. The viewport reflow and pointer checks passed in
241 focused tests. [Actual card and coordinates](Verification/MachineSystems/DialogueViewportCenter20261128/README.md)

"""+prior)
