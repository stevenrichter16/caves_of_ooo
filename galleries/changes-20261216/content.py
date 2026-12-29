import json,re,shutil,sys,hashlib,html
from pathlib import Path
from PIL import Image
out=Path(__file__).parent; dist=out/'site/dist';shots=dist/'shots';shots.mkdir(exist_ok=True)
data=json.loads((out/'index.json').read_text());notes=(out/'notes').read_text().strip().splitlines()
assert len(data)==len(notes)
info=[];md=[];captions=[];hashes=[]
lead=[1,1,1,2,2,3,2,3,2,1,2,2,3,2,1,2,1,1,2,1,2,2,3,1,1,2,1,1,1,2,2,3,1,2,2,3,1,1,2,3,2,2,2,2,2,2,1,2,2,3,3]
for row,note,preferred in zip(data,notes,lead):
 i=row['id'];topic,title,issue,fix,example=note.split('|')
 f=Path(row['docs'][0]);src=f.read_text()
 labels={name:t for t,name in re.findall(r'\[([^\n]+?)\]\(([^()]*?\.png)\)',src)}
 if i==50:labels={'1-before.png':'Before, the empty left hand gave no hint it would attack first.','2-roles.png':'The left fist leads. The right dagger has a 15% chance to swing.','3-choose.png':'Choose a slot shows both attack roles before the change.','4-contact.png':'The left dagger dealt 6 and the right fist added 1.','5-support.png':'One hand supports the greatsword. Only the right hand attacks.'}
 pics=[];flag=i<=29
 md+=['',f'## {i}. {title}', '',row['time']+' CT · '+('In the current Mac build' if flag else 'Tested in a private Mac build'),'',f'**Issue**  {issue}', '',f'**Fix**  {fix}', '',f'**Example**  {example}', '']
 for j,img in enumerate(sorted(row['images']),1):
  p=Path(img);cap=labels.get(p.name,'').strip()
  assert cap,(i,p.name,labels)
  cap=cap.replace('**','').replace('`','').replace('![','').replace('; ','. ')
  cap=re.sub(r'\.(\s+)([a-z])',lambda m:'. '+m[2].upper(),cap)
  link='shots/'+str(i).zfill(2)+'-'+str(j)+p.suffix
  shutil.copyfile(p,dist/link)
  with Image.open(p) as im:
   w,h=im.size;im.verify()
  hashes.append(hashlib.sha256(p.read_bytes()).hexdigest())
  pics.append([link,cap,w,h]);captions.append(f'{i}.{j} {cap}')
  md+=['!['+cap.replace('[','(').replace(']',')')+']('+str(p.resolve())+')', '',cap, '']
 assert 1<=preferred<=len(pics)
 info.append(dict(id=i,topic=topic,title=title,issue=issue,fix=fix,example=example,inApp=flag,time=row['time'],sha=row['sha'],pics=pics,lead=preferred-1))
(out/'captions.txt').write_text('\n'.join(captions));(out/'changes.md').write_text('# Caves of Ooo · December 16, 2026\n\n'+str(len(info))+' changes in Chicago time. The Mac build includes the first 29.\n'+'\n'.join(md)+'\n')
(dist/'changes.js').write_text('const notes = '+json.dumps(info,ensure_ascii=False,separators=(',',':'))+';\n')
print(len(info),'entries,',len(captions),'linked images;',len(set(hashes)),'unique hashes',sum(len(x) for x in captions),'characters')
