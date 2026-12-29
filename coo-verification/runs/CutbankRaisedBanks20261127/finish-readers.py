from routes import *
original=json.loads((ROOT/'unmodified-saved-prose.json').read_text())['data']['result']
for _ in range(3):
    state=call('current')
    if state['y']==3: break
    batch('UpArrow',state['y']-3)
current('before-post-northwest',x=20,y=3)
for _ in range(3):
    state=call('current')
    if state['x']==34: break
    batch('RightArrow',34-state['x'])
a=current('approach-post',x=34,y=3)
keys('L')
batch('RightArrow',2)
keys('UpArrow')
look=call('look','updated-look-post')
assert look['id']==original['post']['ID'] and (look['x'],look['y'])==(36,2),look
keys('Enter')
keys('X')
reader=call('reader','updated-post')
flat=' '.join(reader['lines']).lower()
assert reader['owner']==original['post']['ID'] and 'four drams' in flat and 'north boards' in flat and 'free dry detour' in flat,reader
print('post',reader,flush=True)
call('capture-post')
unchanged=call('notice-objects','after-read-prose')
assert {k:unchanged[k] for k in ('notice','post')}=={k:original[k] for k in ('notice','post')},unchanged
assert unchanged['tick']==a['tick'],unchanged
call('stop','new-reader-cleanup')
