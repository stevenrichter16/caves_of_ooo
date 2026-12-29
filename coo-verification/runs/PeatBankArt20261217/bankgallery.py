from pathlib import Path
import sys, json, base64,struct
root=Path(__file__).parent
new=sys.argv[1]
page=(root/"comparison-template.html").read_text()
page=page.replace("Peat Works · Two passes in Unity","The Peat Works · New shorelines").replace("The Peat Works</h1>","Peat Works · New shorelines</h1>").replace("CAVES OF OOO &nbsp; / &nbsp; UNITY PLAYTEST","WORLD 2 &nbsp; / &nbsp; UNITY PLAYTEST")
page=page[:page.index('@media')] + page[page.index('</style>'):]
samples=[
 ('North pool','cove','22, 10 · Day','Compare the two inlets and the strip of grass at the narrowest part of the pool. The sheds, planks and notice are at the same coordinates.'),
 ('Crossing','causeway','40, 22 · Dawn','The dry route still runs straight north through the lower cut. At the boardwalk, the water reaches the planks and opens a view through the bank.'),
 ('East pool','east','50, 23 · Dusk','The reeds now grow on a dry spit that reaches out into the water. The raised bank beyond them breaks at the landing.'),
 ('Maw-toad','hit','62, 23 · Dark','The traveler attacks east. Same cell, turn and zoom. Damage rolls are independent.'),
 ('From the south','arrival','40, 24 · Dark','Both runs started outside the Works. This is the first view after the traveler steps across the zone boundary. The dark patches are outside current sight.')]
shots={}
rows=[]
for title,shot,where,note in samples:
 for suffix,folder in [('old','oldshore'),('new',new)]:
  png=(root/folder/(shot+'.png')).read_bytes()
  assert struct.unpack(">II",png[16:24])==(1440,900)
  shots[shot+suffix]="data:image/png;base64,"+base64.b64encode(png).decode('ascii')
 rows.append([title,shot+'old',shot+'new',where,note])
page=page[:page.index('const samples=')]+'const samples='+json.dumps(rows)+';\n'+page[page.index('const $='):]
page=page.replace('__IMAGES__',json.dumps(shots)).replace('split(50);','split(50);')
page=page[:page.index(" }else if(now===")]+' }\n'+page[page.index(' controls.append(pos)'):]
page=page.replace("const hours=['night','early','dawn','late','day'];",'')
(root/'Shorelines.html').write_text(page)
test=(root/'verify-comparison.html').read_text().split('<script>')[-1]
(root/'verify-shores.html').write_text(page.replace('</html>','<script>'+test))
(root/'check-shores.cjs').write_text((root/'gallerycheck.cjs').read_text().replace("verify-comparison.html","verify-shores.html").replace("Peat-Works.html","Shorelines.html").replace("[1440,900],[390,844]","[1440,900]"))
