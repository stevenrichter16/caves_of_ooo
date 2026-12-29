from cost import *
verify_final = len(sys.argv)>1
def data(src):
 a=read(r/src);f=a['field_ref']
 pack={(i,bp):(f(b,'Volume'),f(b,'FuelMass'),f(b,'StackCount')or 1) for i,bp,b in a['entries'].values()if f(b,'InInventory')==a['pid']}
 d=next(b for i,bp,b in a['entries'].values() if i=='64927')
 torchkey=next(k for k in pack if k[1]=='Torch')
 fuel=struct.unpack('<f',struct.pack('<i',pack.pop(torchkey)[1]))[0]
 return pose(src,False),torchkey,pack,fuel,f(d,'Volume'),b'BurningEffect' in d,f(d,'Temperature')
start=data('walk-tar-beside')
assert start==data('leave-tar-kept')
assert start[0][0]==9540 and start[4]==95 and abs(start[3]-42)<0.0001
assert data('old-c-after')[3]==start[3] and data('old-pack-after')[3]==start[3]-1
a=data('surface-c-after');b=data('surface-pack-after');c=data('body-c-after')
assert a==b==data('surface-next-kept')
assert c==data('body-pack-after')==data('deep-next-kept')==data('old-deep-after')
for item in [a,b,c]:
 assert item[0]==(9550,(26,8),'27/42',0) and item[1:3]==start[1:3] and item[3]==start[3]-1 and item[4]==95
assert a[5]==False and c[5]==True
assert 'embers (3 turns), smoke cloud (2 turns)' in (r/'surface-next/resume.labels.txt').read_text()
assert 'burning at intensity' in (r/'deep-next/resume.labels.txt').read_text()
assert 'light the surface' not in (r/'brine-trip.log').read_text() and 'brine pool' in (r/'brine-trip.log').read_text()
print('OK paid once, two distinct targets, exact fuel, both reloads, cancel, brine')
draw=data('take-oil-full')
assert draw==data('pack-draw-saved')==data('oil-next-kept')
assert draw[4]==83 and draw[3]==start[3] and draw[2][('10242','LiquidFlask')][0]==12 and draw[2][('9873','LiquidFlask')][0]==1
print('OK C and pack light the seep, both fill 12/12 and leave 83')
if verify_final:
 assert a==data('paid-final-after')==data('retained-final-kept')
 print('Final private build paid and continued')
