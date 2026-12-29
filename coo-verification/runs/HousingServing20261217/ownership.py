from field import *
def verify(folder,who,public=False):
 a=read(r/folder);f=a['field_ref']; es=a['entries']
 def single(i):return next((k,b) for k,(ident,bp,b) in es.items() if ident==i)
 def source(i):return es[f(single(i)[1],'InInventory')][0]
 assert source('17685')==who
 assert source('fcb5d39678434365a33c08830dbf8d0b')=='17656'
 assert f(single('17685')[1],'StackCount')==3
 assert a['cells'][single('17671')[0]] == ((33,16) if public else (33,13))
 print(folder,a['metadata']['Turn'],who)
for name in ('common','trial-closed-there','second-open-there','inside-checkpoint','still-inside'):verify(name,'17671')
verify('trial-porch-there','17671',True)
verify('porch-paused','17684',True)
for name in ('arrived','paid','paidagain','released','after-delivery'):verify(name,'17672',name in ('arrived','paid','paidagain'))
