from sequence import *
import struct
def xp(folder):
 a=read(r/folder);k=a['string']('Experience')*2+b'\x01\x00'
 raw=a['player'];assert raw.count(k)==1
 return (a['metadata']['Turn'],struct.unpack_from('<i',raw,raw.index(k)+len(k))[0],a['cells'][a['pid']],a['metadata']['HPSummary'])
def test(w,act):
 low(w,act)
 s=(r/w/'last.txt').read_text()
 lines=brief(s)
 k=max(i for i,l in enumerate(lines) if 'sari-snake is killed by you!' in l)
 assert k>=1 and lines[k+1]=='You gain 21 XP.',lines[-10:]
 if act=='tap Period':
  assert lines[k-1]=="sari-snake takes 1 bleed damage.",lines[-10:]
 else:
  assert 'hit sari-snake' in lines[k-1] and 'for 1 damage!' in lines[k-1],lines[-10:]
 back(w)
 base,paid,kept=[xp(i) for i in [source,w+'-paid',w+'-kept']]
 print(w,'XP check',base,paid,kept,flush=True)
 assert (base[:2],paid[:2],kept[:2])==((3720,405),(3730,426),(3740,426))
 assert base[2:]==paid[2:]==kept[2:]
def exchange():
 witness('review')
 reopen('review')
if __name__=='__main__':
 for op in sys.argv[1:]:
  if op=='witness':exchange()
  if op=='bleed':test('tick-damage','tap Period')
  if op=='hit':test('hit-damage','tap Numpad9')
