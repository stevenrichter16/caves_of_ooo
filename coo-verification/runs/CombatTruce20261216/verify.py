from scene import *
import xml.etree.ElementTree as et
def q(w,name,ext='obs'):return (r/w/(name+'.'+ext)).read_text().strip()
ident='concernguest:firsttent.clan:host'
def placed(src):
 a=read(r/src)
 return [(i,bp,a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items() if i==ident]
def bag(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 return sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume'),f(b,'Equipped')==p) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p or f(b,'Equipped')==p)
assert placed('old-working')==[] and ('concern:firsttent.clan:cord','FirstTentOathCord') in [(i,bp) for i,bp,raw in read(r/'old-working')['entries'].values()]
assert q('old-sworn','return')==q('trial-existing','resume')
assert q('trial-swear','protect')==q('trial-decline','retry')==q('guest-look','focus')==q('paid','resume')
assert 'hosted=1 state=Reportable' in q('trial-swear','protect') and 'cloth=2699 until=7420' in q('trial-swear','protect')
assert '3590 ticks remain' in q('guest-look','focus','txt')
assert q('trial-decline','beside')==q('trial-decline','cancel')==q('trial-decline','decline')
assert 'hosted=0 state=Working' in q('trial-decline','decline') and 'did not take hold' in q('trial-decline','decline','txt')
assert 'sworn=False hosted=0 state=Working' in q('unsworn','accept')
assert q('paid','collected')==q('paid-check','resume')
assert 'state=Done' in q('paid','collected') and 'cloth=2699 until=7420' in q('paid','collected')
assert q('paid','collected','txt').count('log: You gain 2200 XP.')==1 and 'advance to level 5!' in q('paid','collected','txt')
assert 'Collect reward' not in q('paid-check','revisit','labels.txt')
assert 'Extend the Cloth' in q('direction','terms','labels.txt') and 'Read the cord' in q('direction','other','labels.txt')
for src,dest in [('old-return','trial-existing-saved'),('old-working','trial-legacy-saved'),('trial-started-working','trial-swear-oath'),('trial-swear-oath','paid-end')]:
 assert bag(src)==bag(dest) and bag(src)
 assert len(placed(dest))==1
 print(src,dest,placed(dest),len(bag(src)))
assert placed('old-return')==placed('trial-existing-saved')
for label in ['red','trial','baseline','retained']:
 rt=et.parse(r/(label+'.xml')).getroot();print(label,rt.get('passed'),rt.get('failed'),rt.get('skipped'))
assert rt.get('failed')=='0' and rt.get('passed')=='550'
print('Verified')
