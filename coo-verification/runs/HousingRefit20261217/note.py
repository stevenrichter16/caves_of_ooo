from pathlib import Path
import shutil,hashlib,xml.etree.ElementTree as ET
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
root=Path(__file__).parent
ref='Verification/MachineSystems/HousingRefit20261217'
proof=d/ref
proof.mkdir(exist_ok=True)
entries={
 h:"When a red corner suggests taking up the north panel, use C to take up that panel. Fit the corner first. If the straight gap then suggests a door, open it and check the preview again. Green means the next panel fits.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"Two refusals in one Sill repair now give different advice. After the corner and the last straight panel, Continue kept the room enclosed. The visible detour rule still applies. Next check the supplies reported for two named camps in one area.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"The builder can suggest lifting a neighboring panel or opening a door. It uses visible installed pieces, actual carry capacity and the normal door permission. It never speculates about a path behind the door. The physical placement check, save format and machine dependencies stay the same.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"A removable panel can make room to fit a corner. A door beside the remaining gap can reveal a way around it. These are local options. Only the normal placement check can approve the next piece.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"I took out a corner and could not tell how to put it back. Build now suggests a specific panel to lift and, for a straight gap, a door to try. Red no longer says to confirm placement. In Sill the two refusals spent nothing. Lifting one piece, fitting two, opening and closing cost five turns. Opening before lifting also worked. C still works. Other shapes may give only the usual warning."
}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · Build with panels'
 title='## December 17 · Refit a corner'
 assert s.count(mid)==1 and title not in s
 link=('../' if f==h else '')+ref+'/README.md'
 s=s.replace(mid,title+'\n\n'+entry+' [Sill repair]('+link+').\n\n'+mid)
 f.write_text(s)
