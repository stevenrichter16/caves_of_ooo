from pathlib import Path
import json, re, subprocess, html, shutil
d=Path(__file__).resolve().parent
dist=Path.home()/'coo-verification/galleries/changes-20261216/existing/.sites-checkout/dist'
original=d/'journal-input'
repo=Path('/Users/steven/caves-of-ooo')
assert json.loads((dist.parent/'.openai/hosting.json').read_text())['project_id']=='appgprj_6b2221deaefc8191be6fa86b198eb415'
rows=[];notes=[]
def put(tag,ref,topic,title,issue,fix,example,lead):
 folder=repo/'Docs/Verification/MachineSystems'/('Combat'+tag+'20261216')
 receipt=(folder/'README.md').read_text()
 pairs=re.findall(r'^!\[(.+?)\]\(([^)]+\.png)\)',receipt,re.M)
 assert 3<=len(pairs)<=5 and len(list(folder.glob('*.png')))==len(pairs)
 when=subprocess.check_output(['git','show','-s','--format=%cd','--date=format-local:%H:%M',ref],cwd=repo,text=True).strip()
 idx=len(rows)+154
 pics=[];links=[]
 for i,(caption,filename) in enumerate(pairs,1):
  local='screens/'+str(idx)+'-'+str(i)+'.png'
  assert not (dist/local).exists() or (dist/local).read_bytes()==(folder/filename).read_bytes()
  shutil.copyfile(folder/filename,dist/local)
  pics.append([local,caption])
  links.append(f'<li><a href="{local}" data-src="{local}">{html.escape(caption)}</a></li>')
 notes.append('<h3>In the screenshots</h3><ol>'+''.join(links)+'</ol>')
 rows.append(dict(id=idx,topic=topic,title=title,before=issue,fix=fix,example=example,pics=pics,lead=lead,time=when,ref=ref,build='mac' if idx==154 else 'new'))
put('Drop','fbe40f122','Melee','Where did the dagger land?',
    'Disarm could announce a drop after the target moved away or the item had already changed hands.',
    'The game checks who is holding the item and whether the target is still in reach. An interrupted attempt leaves your turn and cooldown available.',
    'In a controlled test at Gleaners, the scrabbler moved away and kept its dagger. When it stayed put, one dagger fell at its feet and was still there after Continue.',1)
put('Protection','55c4476a2','Gear','Which hand does the buckler protect?',
    'The equipment header said AV 1 whichever hand held the buckler. It was easy to think every hit met that much armor.',
    'Each body part shows its own armor. Equipment, the sidebar and status show the range across parts an enemy can hit. Dodge still applies to the whole traveler.',
    'With the buckler on the left, a hit to that hand left 37 HP. Moving the same buckler to the right left the same hand exposed. That hit left 36 HP. Dodge stayed at 8 in both trials.',1)
put('Ambush','76d627144','Awareness','The glowmaw has to drop first',
    'A hidden glowmaw could attack before it dropped, give itself away in the log, then attack again. It could even land through a solid wall.',
    'The glowmaw waits until it can reach a landing. Its drop appears before its first attack. A gap still gives it a way in.',
    'Look showed sandstone floor until the traveler stepped closer. In a separate test, the traveler kept all 27 HP behind a sealed wall. Opening a gap let the glowmaw reach them.',2)
put('CompanionPassage',(d/'pushed-commit').read_text().strip()[:9],'Allies','Step aside as soon as the chase ends',
    'Kesset agreed to stay, but the game still treated the recruit as busy chasing a snake. Asking Kesset to move or opening the pack took an extra wait.',
    'Stay ends pursuit immediately. If there is a clear spot, Interact offers Step aside straight away. Asking for that move costs one turn. A strike already in progress still finishes.',
    'After Continue at turn 2280, Kesset could clear the path without a wait. The traveler then stepped into the vacated square while Kesset stayed in the new spot.',1)
def encode(x):return json.dumps(x,ensure_ascii=False,separators=(',',':'))
js=(original/'dec16.js').read_text().rstrip()+'\n'
js+='// The combat and recovery Mac build includes changes through the interrupted drop.\n'
js+='for (const fix of fixes) fix.build="mac";\nfixes.push(...'+encode(rows)+');\nnotes.push(...'+encode(notes)+');\n'
(dist/'dec16.js').write_text(js)
total=638+sum(len(x['pics']) for x in rows)
h=(original/'index.html').read_text().replace('153','157').replace('638',str(total)).replace('>51</span>','>55</span>')
(dist/'index.html').write_text(h)
js=(original/'app.js').read_text().replace('the Dec 16 Mac build','the Dec 16 combat and recovery Mac build')
(dist/'app.js').write_text(js)
print(total,[(x['id'],x['time'],x['ref'],len(x['pics'])) for x in rows])
