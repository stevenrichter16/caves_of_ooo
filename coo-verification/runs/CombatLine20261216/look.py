from field import *
import re,sys
args=sys.argv[1:]
for src in args:
 a=read(r/src)
 pos=a['cells'][a['pid']]
 print(src,pos,a['metadata']['ActiveZoneID'],a['metadata']['Turn'])
 print([l for l in re.findall(rb'[A-Za-z_]{5,}',a['player']) if re.search(b'(Slam|Jet|Backdraft|Undertow|Surge|Blast|Pound|lash|Charge|Conk|Push|Throw|Drag|Toss|Shield|Coil|Hook)',l)][:21])
 print([(i,b,c) for i,c,b in entities(a,None) if b not in ('Grass','Bush','Tree','Reeds') and max(abs(pos[0]-c[0]),abs(pos[1]-c[1]))<4 or re.search('Trap|Snare|Rune|Plate|TripWire',b)][:24])
