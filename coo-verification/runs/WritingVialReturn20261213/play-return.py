from drive import *
import runpy,json
f=runpy.run_path(str(r/'finish-play.py'))
def state(name):return json.loads(cmd(r/'read-vial.py',r/name))
def items(save,bp):return {i:v for i,v in save['pack'].items() if v['blueprint']==bp}
w='old-dose'
f['launch'](w,'earned-writing-vial-tonic')
f['open_food'](w,'mending tonic')
cmd(r/'play.py','pick',w,'Examine','wait 0.3;labels vessel-agreement')
words=' '.join((r/w/'vessel-agreement.labels.txt').read_text().split())
assert 'Drink to get an empty writing ink vial back.' in words and 'Throwing breaks' in words,words
f['game'](w);f['open_food'](w,'mending tonic')
cmd(r/'play.py','pick',w,'drink','wait 0.3')
f['game'](w);archive(w,'returned-shell')
before=state('earned-writing-vial-tonic');now=state('returned-shell')
assert '17123' in items(before,'BrewedTonic') and not items(now,'BrewedTonic')
vials=items(now,'WritingInkVial');assert len(vials)==1
vial=next(iter(vials));assert vials[vial]['volume']==0 and vials[vial]['capacity']==25 and not vials[vial]['ironGallPresent']
print('old dose, returned shell',vial,now['turn'],now['hp'],now['drams'],flush=True)
f['open_food'](w,'writing ink vial');cmd(r/'play.py','pick',w,'Examine','wait 0.3;labels returned-writing-vial')
f['game'](w);step(w,'quit')
w='rebrew';f['launch'](w,'returned-shell');archive(w,'returned-shell-continued')
assert state('returned-shell-continued')==now
s=step(w,'tap I;wait 0.2')
for i in range(8):
 if 'inventory pane=4 ' in s:break
 s=step(w,'tap Tab;wait 0.12')
assert 'inventory pane=4 ' in s
step(w,'tap B;wait 0.3;tap Down;tap Space;wait 0.15;labels second-sprig;tap Enter;wait 0.4')
f['game'](w);archive(w,'second-dose')
second=state('second-dose');doses=items(second,'BrewedTonic')
assert len(doses)==1 and not items(second,'WritingInkVial') and not items(second,'SeamleafSprig') and items(second,'SeamleafSeed')
dose=next(iter(doses));assert doses[dose]['writingVial'] and doses[dose]['mending'] and dose!='17123'
step(w,'quit')
w='second-continue';f['launch'](w,'second-dose');archive(w,'second-dose-continued');assert state('second-dose-continued')==second
print('persisted second dose',dose,'cash',second['drams'],flush=True)
step(w,'quit')
