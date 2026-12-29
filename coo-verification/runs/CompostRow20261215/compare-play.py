from haulplay import *
def screen(dir,name):
 return ' '.join((r/(('direct-' if dir=='plain' else 'field-')+dir)/(name+'.labels.txt')).read_text().split())
def snapshot(s):return details(('direct-' if s=='plain-result' else 'field-')+s)
for scenario in ['weak','coffer','chest','plain','sled','back','cargo']:
 assert 'Done '+scenario in ((r/'played-brief.log').read_text()+(r/'direct-brief.log').read_text()),scenario
for name in ['actions','read']:
 weak=screen('weak',name);assert 'fixed shut' in weak and 'Requires Strength 14. You have 13.' in weak and ' g haul ' not in weak,weak
for name in ['ready','examine']:
 strong=screen('coffer',name);assert strong.count('Haul weight: 110 lb. Requires Strength 14. Speed 100 to 56.')==1,strong
assert 'Speed reduced by 44' in screen('coffer','pulled') and 'let go' in screen('coffer','pulled')
assert 'open' in screen('chest','actions') and 'fixed shut' not in screen('chest','actions')
assert snapshot('coffer-result')==snapshot('back-again')
assert '110 lb' in screen('back','arrival') and 'let go' not in screen('back','arrival')
for case in ('plain','sled'):
 before=screen(case,'locker');assert 'throw' not in before and 'open' in before and 'Speed 95 to 70' in before
 assert 'Speed reduced by '+('25' if case=='plain' else '14') in screen(case,'moved')
 assert goods(('direct-' if case=='plain' else 'field-')+case+'-result')==goods(sled)
for name in ['pack','world']:
 assert 'Hauling Speed 70 without the sled, 81 with it.' in screen('sled',name)
assert snapshot('sled-cancel')==details(sled)
assert snapshot('sled-result')==snapshot('cargo-again')
for scene,name in [('sled','at-load'),('cargo','arrival')]:
 assert 'Haul weight: 70 lb. Requires Strength 9. Speed 95 to 81.' in screen(scene,name)
assert 'Haul weight' not in screen('sled','start-haul-first') and 'Haul weight' not in screen('sled','start-haul-pile')
assert goods('field-cargo-again')==goods(sled)
a=details(sled)[0];b=snapshot('plain-result')[0];c=snapshot('sled-fitted')[0];d=snapshot('sled-result')[0]
print('elapsed, matched step',b-a,d-c,'with fitting',d-a)
assert screen('cargo','inside')
print('CHECKED')
