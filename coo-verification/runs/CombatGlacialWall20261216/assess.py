from pathlib import Path
from collections import Counter
import re, json, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parent
def obs(name,tag='cast'):
 return (r/name/(tag+'.obs')).read_text().strip()
def text(name,tag):
 return (r/name/(tag+'.txt')).read_text()
def seen(name,tag):
 return sorted(x for x in text(name,tag).splitlines() if x.startswith('subject '))
def ice(s):
 return [(int(x),int(y),int(t)) for x,y,t in re.findall(r'ice=\d+@(\d+),(\d+)/(\d+)',s)]
def score(role,coords):
 w='live-'+role
 start=obs(w,'base');end=obs(w)
 assert start==obs(w,'aim')
 assert start.startswith('3820 player=40,12/29 cooldown=0')
 assert 'input=Normal' in text(w,'cast')
 assert ice(end)==[(x,y,7) for x,y in coords],(role,end)
 if coords:
  assert end.startswith('3830 ') and 'cooldown=39 ' in end
  assert 'You raise '+str(len(coords))+' section' in text(w,'cast')
 else:
  assert start==end
  assert 'needs a clear path' in text(w,'cast') and 'No turn spent.' in text(w,'cast')
 if role in ('field','clear','thaw','gate','center','diag'):
  assert obs(w+'-again','continued')==end
  assert seen(w,'cast')==seen(w+'-again','continued')
  for p in ('effects=','patch frame=','pack:'):
   assert [x for x in text(w,'cast').splitlines() if x.startswith(p)]==[x for x in text(w+'-again','continued').splitlines() if x.startswith(p)],(role,p)
  first,again=json.loads((r/(w+'-again')/'inventory.json').read_text())
  assert first==again
 print(role,'OK',end)
if __name__=='__main__':
 full=[(42,y) for y in (11,12,13)];diagonal=[(43,13),(42,14),(41,15)]
 for k,v in dict(clear=full,thaw=full,center=full[::2],field=full[1:],gate=[],diag=diagonal,pillar=full[1:],corner=[],next=diagonal).items():
  score(k,v)
 assert len(seen('before-sight','still'))==2
 assert seen('live-clear','cast')==seen('live-still','still')==[]
 assert seen('live-still','melt')
 assert 'frozen=True' in text('live-center','cast') and 'frame=spent' in text('live-center','cast')
 assert obs('live-field','back')==obs('live-field','point')==obs('live-field','base')
 assert obs('live-next','cancel-mouse')==obs('live-next','base')
 assert 'input=AwaitingDirection' in text('live-next','click')
 assert obs('live-walk','base')==obs('live-clear','base')==obs('live-walk','back')
 assert '3840 player=38,12/' in obs('live-walk','further')
 assert '3840 player=39,12/' in obs('live-clear','retreat')
 assert len(ice(obs('live-thaw-again','last-ice')))==3
 for t,n in [('melt',3),('damp',1),('dry',0)]:
  s=obs('live-thaw-again',t)
  assert not ice(s)
  for x,y in full:
   key=f'wet={x},{y}/'
   assert (key+str(n) in s) if n else (key not in s),s
 def failures(key):
  return {c.attrib['fullname']:c.findtext('failure/message') for c in ET.parse(r/(key+'.xml')).findall('.//test-case[@result="Failed"]')}
 assert failures('wide')==failures('previous') and len(failures('wide'))==3
 print('All action comparisons and previous failures matched.')
