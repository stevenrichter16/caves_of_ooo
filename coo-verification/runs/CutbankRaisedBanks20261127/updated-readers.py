from routes import *
start('start-fork')
current('new-reader-start',x=20,y=12,tick=7230,hp=42,mode='Normal')
original=call('notice-objects','unmodified-saved-prose')
assert 'Raised boards turn north' in original['notice']['raw']
assert 'A short dry crossing' in original['post']['raw']
keys('L')
batch('LeftArrow',2)
keys('UpArrow')
look=call('look','updated-look-notice')
assert look['id']==original['notice']['ID'] and (look['x'],look['y'])==(18,11),look
keys('Enter')
keys('X')
reader=call('reader','updated-notice')
flat=' '.join(reader['lines']).lower()
assert reader['owner']==original['notice']['ID'] and 'north boards cross watched ground' in flat and 'south bank is dry and free' in flat,reader
print('notice',reader,flush=True)
call('capture-notice')
keys('Escape')
if call('current')['mode']=='LookMode': keys('Escape')
current('new-reader-closed',x=20,y=12,tick=7230,mode='Normal')
batch('UpArrow',9)
current('before-post-northwest',x=20,y=3)
batch('RightArrow',14)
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
